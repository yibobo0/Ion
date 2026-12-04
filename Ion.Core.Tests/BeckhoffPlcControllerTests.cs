using System.Buffers.Binary;
using System.Text;
using Ion.Hardware.Core;
using Ion.Hardware.Plc;
using Ion.Hardware.Plc.Beckhoff;
using Ion.Hardware.Plc.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ion.Core.Tests;

public sealed class BeckhoffPlcControllerTests
{
    // 1 IO + 1 Interlock + 11 AxisState + 11 AxisInitFsm + 2 RobotState + 2 RobotInitFsm
    // + 2 EchuckState + 1 BsgState + 24 TransferFsm + 1 TwistFsm + 2 MapFsm + 2 Heartbeats = 60
    private const int ExpectedHotHandleCount = 60;

    [Fact]
    public async Task ConnectReadsFullSnapshotAndReleasesAllHotAndCachedHandlesOnDisconnect()
    {
        var session = new FakeAdsSession();
        PopulateDefaultHotReadBlocks(session);

        session.SetReadBlock(BeckhoffPlcController.Symbols.IOState, BuildIoPayload(actualTemp: 235, setTemp: 250, emergencyStop: true));
        session.SetReadBlock(BeckhoffPlcController.Symbols.InterlockState, BuildInterlockPayload(motionInit: true, allowTwisting: true));
        session.SetReadBlock(BeckhoffPlcController.Symbols.LeftElevatorState, BuildAxisPayload(actualPos: 42.5, homed: true));
        session.SetReadBlock(BeckhoffSymbolMap.Axes[PlcAxisId.TargetSwitch].State, BuildAxisPayload(actualPos: 180.0, homed: true));
        session.SetReadBlock(BeckhoffSymbolMap.Robots[RobotSide.Right].State, BuildRobotPayload(armPos: 77.5, feedback: "READY"));
        session.SetReadBlock(BeckhoffSymbolMap.Echucks[EchuckId.B].State, BuildEchuckPayload(catched: true, phaseAVoltage: 1200.5));
        session.SetReadBlock(BeckhoffSymbolMap.Bsg.State, BuildBsgPayload(opened: true, tankGauge: 6.25));
        session.SetReadBlock(BeckhoffSymbolMap.TransferRoutes[TransferRoute.LeftRobotToBuffer].FsmState, BuildFsmPayload(errorId: 0, endOk: true));

        await using var plc = CreateController(session);

        await Assert.ThrowsAsync<DeviceCommunicationException>(() => plc.ReadSnapshotAsync());

        await plc.InitializeAsync();
        Assert.Equal(DeviceState.Initialized, plc.State);

        await plc.ConnectAsync();
        Assert.Equal(DeviceState.Connected, plc.State);
        Assert.Equal(ExpectedHotHandleCount, session.ActiveHandles.Count);

        PlcSnapshot snapshot = await plc.ReadSnapshotAsync();
        Assert.Equal(235, snapshot.IO.ActualTemperature);
        Assert.Equal(250, snapshot.IO.SetTemperature);
        Assert.True(snapshot.IO.EmergencyStop);
        Assert.True(snapshot.Interlocks.MotionInitialized);
        Assert.True(snapshot.Interlocks.AllowTwisting);

        Assert.Equal(11, snapshot.Axes.Count);
        Assert.Equal(42.5, snapshot.LeftElevator.ActualPosition);
        Assert.True(snapshot.LeftElevator.Homed);
        Assert.Equal(180.0, snapshot.Axes[PlcAxisId.TargetSwitch].ActualPosition);

        Assert.Equal(2, snapshot.Robots.Count);
        Assert.Equal(77.5, snapshot.Robots[RobotSide.Right].ArmPosition);
        Assert.Equal("READY", snapshot.Robots[RobotSide.Right].CurrentCommandFeedback);

        Assert.Equal(2, snapshot.Echucks.Count);
        Assert.True(snapshot.Echucks[EchuckId.B].Catched);
        Assert.Equal(1200.5, snapshot.Echucks[EchuckId.B].PhaseAVoltage);

        Assert.True(snapshot.Bsg.Opened);
        Assert.Equal(6.25, snapshot.Bsg.TankGaugeValue);

        Assert.Equal(11, snapshot.Fsms.AxisInit.Count);
        Assert.Equal(2, snapshot.Fsms.RobotInit.Count);
        Assert.Equal(24, snapshot.Fsms.Transfers.Count);
        Assert.True(snapshot.Fsms.Transfers[TransferRoute.LeftRobotToBuffer].EndOk);

        // 触发按需缓存句柄写入，验证断开时热路径句柄 + 缓存句柄一并释放。
        await plc.RequestRobotParametersAsync(RobotSide.Left);
        await plc.RequestRobotParametersAsync(RobotSide.Right);
        Assert.Equal([1], session.GetLastWrite(BeckhoffPlcController.Symbols.QueryLeftRobotPara));
        Assert.Equal([1], session.GetLastWrite(BeckhoffPlcController.Symbols.QueryRightRobotPara));
        Assert.Equal(ExpectedHotHandleCount + 2, session.ActiveHandles.Count);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => plc.RequestRobotParametersAsync((RobotSide)99));

        await plc.DisconnectAsync();
        Assert.Equal(DeviceState.Disconnected, plc.State);
        Assert.Empty(session.ActiveHandles);
        Assert.False(session.IsConnected);
    }

    [Fact]
    public async Task AllSubDevicesWriteExactAdsSymbolsAndCleanUpTransientHandles()
    {
        var session = new FakeAdsSession();
        PopulateDefaultHotReadBlocks(session);

        // 配置按需读取数据块：左机械手参数 + BSG 配置标量。
        byte[] robotPara = new byte[BeckhoffSnapshotDecoder.RobotParametersSize];
        BinaryPrimitives.WriteDoubleLittleEndian(robotPara.AsSpan(0, 8), 250.0);
        BinaryPrimitives.WriteDoubleLittleEndian(robotPara.AsSpan(72, 8), 10.5);
        byte[] robotUpDist = new byte[BeckhoffSnapshotDecoder.RobotUpDistanceSize];
        BinaryPrimitives.WriteDoubleLittleEndian(robotUpDist.AsSpan(16, 8), 4.25);
        session.SetReadBlock(BeckhoffSymbolMap.Robots[RobotSide.Left].Parameters, robotPara);
        session.SetReadBlock(BeckhoffSymbolMap.Robots[RobotSide.Left].UpDistanceArray, robotUpDist);

        session.SetReadBlock(BeckhoffSymbolMap.Bsg.RecipeValueRange, EncodeDouble(0.5));
        session.SetReadBlock(BeckhoffSymbolMap.Bsg.MinimumThreshold, EncodeDouble(1.0));
        session.SetReadBlock(BeckhoffSymbolMap.Bsg.MaximumThreshold, EncodeDouble(10.0));
        session.SetReadBlock(BeckhoffSymbolMap.Bsg.InflateLeadValue, EncodeDouble(0.2));
        session.SetReadBlock(BeckhoffSymbolMap.Bsg.ExhaustLeadValue, EncodeDouble(0.3));
        byte[] errMsg = new byte[BeckhoffSnapshotDecoder.PlcStringSize];
        Encoding.Latin1.GetBytes("BSG_WARN").CopyTo(errMsg, 0);
        session.SetReadBlock(BeckhoffSymbolMap.Bsg.ErrorMessage, errMsg);

        await using var plc = CreateController(session);
        await plc.InitializeAsync();
        await plc.ConnectAsync();

        // 1. 运动轴：绝对定位 + 速度表（瞬态句柄）+ 冷却轴不支持速度表但支持 Override。
        IPlcAxis switchAxis = plc.GetAxis(PlcAxisId.TargetSwitch);
        Assert.True(switchAxis.SupportsVelocitySetting);
        await switchAxis.EnableAsync();
        await switchAxis.MoveAbsoluteAsync(90.5);
        await switchAxis.SetVelocityAsync(15.0);
        Assert.Equal([1], session.GetLastWrite(".bPower_SwitchMotor_c"));
        Assert.Equal(90.5, BinaryPrimitives.ReadDoubleLittleEndian(session.GetLastWrite(".lrAbsPos_SwitchMotor_c")));
        Assert.Equal([1], session.GetLastWrite(".bMoveAbs_SwitchMotor_c"));
        Assert.Equal(15.0, BinaryPrimitives.ReadDoubleLittleEndian(session.GetLastWrite(".arrMotorVelo_cs[9]")));
        Assert.False(session.HasActiveHandleFor(".arrMotorVelo_cs[9]")); // 瞬态句柄必须立即释放。

        IPlcAxis leftCooling = plc.GetAxis(PlcAxisId.LeftCooling);
        Assert.False(leftCooling.SupportsVelocitySetting);
        await Assert.ThrowsAsync<NotSupportedException>(() => leftCooling.SetVelocityAsync(10.0));
        await leftCooling.SetOverrideAsync(50.0);
        Assert.Equal(50.0, BinaryPrimitives.ReadDoubleLittleEndian(session.GetLastWrite(".lrOverride_LeftCoolingMotor_c")));

        // 2. 机械手：绝对定位掩码、Z 点动小写 w 符号、点位写入瞬态句柄、原始指令字符串、按需参数读取。
        IPlcRobot leftRobot = plc.GetRobot(RobotSide.Left);
        await leftRobot.MoveAbsoluteAsync(RobotAxis.Theta, 123.4);
        Assert.Equal(123.4, BinaryPrimitives.ReadDoubleLittleEndian(session.GetLastWrite(".lrLRobotAbsMoveThetaPos_c")));
        Assert.Equal((short)2, BinaryPrimitives.ReadInt16LittleEndian(session.GetLastWrite(".iLRobotAbsMoveAxis_c")));
        Assert.Equal([1], session.GetLastWrite(".bLRobotAbsoluteMove_c"));

        await leftRobot.JogAsync(RobotAxis.Z, RobotJogDirection.Forward);
        Assert.Equal([1], session.GetLastWrite(".bLRobotAxisZJogCw_c"));

        await leftRobot.SetPointAsync(5, 10.0, 20.0, 30.0);
        Assert.Equal((ushort)5, BinaryPrimitives.ReadUInt16LittleEndian(session.GetLastWrite(".iLRobotPointSet_c")));
        Assert.Equal(10.0, BinaryPrimitives.ReadDoubleLittleEndian(session.GetLastWrite(".arrLeftRobotPoints_cs[1,5]")));
        Assert.Equal(20.0, BinaryPrimitives.ReadDoubleLittleEndian(session.GetLastWrite(".arrLeftRobotPoints_cs[2,5]")));
        Assert.Equal(30.0, BinaryPrimitives.ReadDoubleLittleEndian(session.GetLastWrite(".arrLeftRobotPoints_cs[3,5]")));
        Assert.False(session.HasActiveHandleFor(".arrLeftRobotPoints_cs[1,5]"));

        await leftRobot.SetAxisMotionParameterAsync(RobotAxis.Arm, RobotMotionParameter.AutoSpeed, 80);
        Assert.Equal((ushort)80, BinaryPrimitives.ReadUInt16LittleEndian(session.GetLastWrite(".uiSetLArmHS_c")));

        await leftRobot.SendRawCommandAsync("HOME");
        Assert.Equal("HOME\0", Encoding.Latin1.GetString(session.GetLastWrite(".strLRobotSendCmd_c")));
        Assert.Equal([1], session.GetLastWrite(".bLRobotSendCmd_c"));

        RobotParametersData readParams = await leftRobot.ReadParametersAsync();
        Assert.Equal(250.0, readParams.ArmHighSpeed);
        Assert.Equal(10.5, readParams.Points[0].Arm);
        Assert.Equal(4.25, readParams.PickUpAxisZDistances[2]);

        // 3. 静电吸盘：验证历史拼写/大小写及 2 字节电压阈值。
        IPlcEchuck chuckA = plc.GetEchuck(EchuckId.A);
        await chuckA.CatchAsync();
        await chuckA.SetOffsetSourceAsync(EchuckSource.Internal);
        await chuckA.SetCatchedDelayTimeAsync(2.5);
        await chuckA.SetCatchedVoltageThresholdAsync(850);
        Assert.Equal([1], session.GetLastWrite(".bEChuckACatch_c"));
        Assert.Equal([1], session.GetLastWrite(".bSetEChuckAOffsetSoureInt_c"));
        Assert.Equal(2.5, BinaryPrimitives.ReadDoubleLittleEndian(session.GetLastWrite(".lrEchuckACatchedDelayTime")));
        Assert.Equal((short)850, BinaryPrimitives.ReadInt16LittleEndian(session.GetLastWrite(".lrEChuckACatchedVoltageThreshold")));

        // 4. BSG：验证 CLose 大小写及按需配置读取。
        await plc.Bsg.SetCoolingLineValveAsync(false);
        await plc.Bsg.SetTankRecipeValueAsync(12.5);
        Assert.Equal([1], session.GetLastWrite(".bBSGCoolingLineValveCLose_c"));
        Assert.Equal(12.5, BinaryPrimitives.ReadDoubleLittleEndian(session.GetLastWrite(".lrBSGTankRecipeValue_cs")));

        BsgConfigData bsgConfig = await plc.Bsg.ReadConfigAsync();
        Assert.Equal(0.5, bsgConfig.RecipeValueRange);
        Assert.Equal("BSG_WARN", bsgConfig.ErrorMessage);

        // 5. 传片原语：带槽位路由、带预热路由、Buffer(Spare) 路由、自动传片、Mapping 与定向。
        await plc.Transfer.StartRouteAsync(TransferRoute.LeftElevatorToLeftRobot, new TransferRouteOptions(WaferSlot: 7, CassetteType: 2));
        Assert.Equal((short)7, BinaryPrimitives.ReadInt16LittleEndian(session.GetLastWrite(".iLWaferNumber_c")));
        Assert.Equal((short)2, BinaryPrimitives.ReadInt16LittleEndian(session.GetLastWrite(".iLeftCassetteType_c")));
        Assert.Equal([1], session.GetLastWrite(".bStart_LElevatorToLRobot_c"));

        await plc.Transfer.StartRouteAsync(TransferRoute.RightRobotToTargetB, new TransferRouteOptions(PreHeat: true));
        Assert.Equal([1], session.GetLastWrite(".bNeedPreHeat_cs"));
        Assert.Equal([1], session.GetLastWrite(".bStart_RRobotToTarget2_c"));

        await plc.Transfer.StartRouteAsync(TransferRoute.LeftRobotToBuffer);
        Assert.Equal([1], session.GetLastWrite(".bStart_LRobotToSpare_c"));

        await plc.Transfer.StartAutoTransferAsync(AutoTransferMode.RightSingleRobot);
        Assert.Equal([0], session.GetLastWrite(".bIfUseLeftElevator_c"));
        Assert.Equal([1], session.GetLastWrite(".bStartSingleRightTransfer_c"));

        await plc.Transfer.StartWaferTwistAsync(fromLeft: true, angle: 45.0);
        Assert.Equal([1], session.GetLastWrite(".bWaferTwistFromL_c"));
        Assert.Equal(45.0, BinaryPrimitives.ReadDoubleLittleEndian(session.GetLastWrite(".lrTwistAngle_c")));
        Assert.Equal([1], session.GetLastWrite(".bStartWaferTwist_c"));

        await plc.DisconnectAsync();
        Assert.Empty(session.ActiveHandles);
    }

    [Fact]
    public async Task FailedHandleCreationRollsBackAlreadyCreatedHandlesAndDisconnects()
    {
        var session = new FakeAdsSession
        {
            FailHandleSymbol = BeckhoffSymbolMap.Echucks[EchuckId.A].State,
        };

        await using var plc = CreateController(session);

        await plc.InitializeAsync();
        await Assert.ThrowsAsync<DeviceCommunicationException>(() => plc.ConnectAsync());

        Assert.Equal(DeviceState.Initialized, plc.State);
        Assert.Empty(session.ActiveHandles);
        Assert.False(session.IsConnected);
    }

    [Fact]
    public async Task ShortReadOrReadErrorsLeadToRecoverableFaultAndReconnect()
    {
        var session = new FakeAdsSession();
        PopulateDefaultHotReadBlocks(session);
        session.SetReadBlock(BeckhoffPlcController.Symbols.LeftElevatorState, new byte[188]); // 缺少最后 1 字节。

        await using var plc = CreateController(session);

        await plc.InitializeAsync();
        await plc.ConnectAsync();

        for (int i = 0; i < 5; i++)
            await Assert.ThrowsAsync<DeviceCommunicationException>(() => plc.ReadSnapshotAsync());

        Assert.Equal(DeviceState.Faulted, plc.State);

        session.SetReadBlock(BeckhoffPlcController.Symbols.LeftElevatorState, BuildAxisPayload(18.25, homed: true));
        await plc.DisconnectAsync();
        await plc.ConnectAsync();

        PlcSnapshot recovered = await plc.ReadSnapshotAsync();
        Assert.Equal(18.25, recovered.LeftElevator.ActualPosition);
        Assert.Equal(DeviceState.Connected, plc.State);
    }

    [Fact]
    public async Task HeartbeatsMaintainCounterAndToggleWhileConnectedAndStopCleanlyOnDisconnect()
    {
        var session = new FakeAdsSession();
        PopulateDefaultHotReadBlocks(session);

        await using var plc = new BeckhoffPlcController(
            "127.0.0.1.1.1",
            851,
            session,
            NullLogger<BeckhoffPlcController>.Instance,
            counterHeartbeatInterval: TimeSpan.FromMilliseconds(15),
            toggleHeartbeatInterval: TimeSpan.FromMilliseconds(15));

        await plc.InitializeAsync();
        await plc.ConnectAsync();

        await WaitForAsync(() =>
            session.GetWriteCount(BeckhoffPlcController.Symbols.ConnectHeart) >= 2 &&
            session.GetWriteCount(BeckhoffPlcController.Symbols.ConnectedToggle) >= 2);

        byte[][] counterWrites = session.GetWrites(BeckhoffPlcController.Symbols.ConnectHeart);
        short first = BinaryPrimitives.ReadInt16LittleEndian(counterWrites[0]);
        short second = BinaryPrimitives.ReadInt16LittleEndian(counterWrites[1]);
        Assert.Equal((short)(first + 1), second);

        byte[][] toggleWrites = session.GetWrites(BeckhoffPlcController.Symbols.ConnectedToggle);
        Assert.Equal((byte)1, toggleWrites[0][0]);
        Assert.Equal((byte)0, toggleWrites[1][0]);

        await plc.DisconnectAsync();
        int counterCountAfterDisconnect = session.GetWriteCount(BeckhoffPlcController.Symbols.ConnectHeart);
        int toggleCountAfterDisconnect = session.GetWriteCount(BeckhoffPlcController.Symbols.ConnectedToggle);

        await Task.Delay(50);
        Assert.Equal(counterCountAfterDisconnect, session.GetWriteCount(BeckhoffPlcController.Symbols.ConnectHeart));
        Assert.Equal(toggleCountAfterDisconnect, session.GetWriteCount(BeckhoffPlcController.Symbols.ConnectedToggle));
    }

    private static BeckhoffPlcController CreateController(FakeAdsSession session) =>
        new(
            "127.0.0.1.1.1",
            851,
            session,
            NullLogger<BeckhoffPlcController>.Instance,
            counterHeartbeatInterval: TimeSpan.Zero,
            toggleHeartbeatInterval: TimeSpan.Zero);

    private static void PopulateDefaultHotReadBlocks(FakeAdsSession session)
    {
        session.SetReadBlock(BeckhoffSymbolMap.IOState, new byte[BeckhoffSnapshotDecoder.IOSize]);
        session.SetReadBlock(BeckhoffSymbolMap.InterlockState, new byte[BeckhoffSnapshotDecoder.InterlockSize]);

        foreach (AxisSymbolProfile axis in BeckhoffSymbolMap.Axes.Values)
        {
            session.SetReadBlock(axis.State, new byte[BeckhoffSnapshotDecoder.AxisSize]);
            session.SetReadBlock(axis.InitFsmState, new byte[BeckhoffSnapshotDecoder.FsmSize]);
        }

        foreach (RobotSymbolProfile robot in BeckhoffSymbolMap.Robots.Values)
        {
            session.SetReadBlock(robot.State, new byte[BeckhoffSnapshotDecoder.RobotSize]);
            session.SetReadBlock(robot.InitFsmState, new byte[BeckhoffSnapshotDecoder.FsmSize]);
        }

        foreach (EchuckSymbolProfile echuck in BeckhoffSymbolMap.Echucks.Values)
        {
            session.SetReadBlock(echuck.State, new byte[BeckhoffSnapshotDecoder.EchuckSize]);
        }

        session.SetReadBlock(BeckhoffSymbolMap.Bsg.State, new byte[BeckhoffSnapshotDecoder.BsgSize]);

        foreach (TransferRouteProfile route in BeckhoffSymbolMap.TransferRoutes.Values)
        {
            session.SetReadBlock(route.FsmState, new byte[BeckhoffSnapshotDecoder.FsmSize]);
        }

        session.SetReadBlock(BeckhoffSymbolMap.WaferTwistFsmState, new byte[BeckhoffSnapshotDecoder.FsmSize]);
        session.SetReadBlock(BeckhoffSymbolMap.LeftMapFsmState, new byte[BeckhoffSnapshotDecoder.FsmSize]);
        session.SetReadBlock(BeckhoffSymbolMap.RightMapFsmState, new byte[BeckhoffSnapshotDecoder.FsmSize]);
    }

    private static byte[] EncodeDouble(double value)
    {
        byte[] bytes = new byte[sizeof(double)];
        BinaryPrimitives.WriteDoubleLittleEndian(bytes, value);
        return bytes;
    }

    private static byte[] BuildIoPayload(short actualTemp, short setTemp, bool emergencyStop)
    {
        var payload = new byte[BeckhoffSnapshotDecoder.IOSize];
        BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(0, 2), actualTemp);
        BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(2, 2), setTemp);
        payload[44] = emergencyStop ? (byte)1 : (byte)0;
        return payload;
    }

    private static byte[] BuildInterlockPayload(bool motionInit, bool allowTwisting)
    {
        var payload = new byte[BeckhoffSnapshotDecoder.InterlockSize];
        payload[0] = motionInit ? (byte)1 : (byte)0;
        payload[22] = allowTwisting ? (byte)1 : (byte)0;
        return payload;
    }

    private static byte[] BuildAxisPayload(double actualPos, bool homed)
    {
        var payload = new byte[BeckhoffSnapshotDecoder.AxisSize];
        BinaryPrimitives.WriteDoubleLittleEndian(payload.AsSpan(0, 8), actualPos);
        payload[169] = homed ? (byte)1 : (byte)0;
        return payload;
    }

    private static byte[] BuildRobotPayload(double armPos, string feedback)
    {
        var payload = new byte[BeckhoffSnapshotDecoder.RobotSize];
        BinaryPrimitives.WriteDoubleLittleEndian(payload.AsSpan(0, 8), armPos);
        Encoding.Latin1.GetBytes(feedback).CopyTo(payload, 45);
        return payload;
    }

    private static byte[] BuildEchuckPayload(bool catched, double phaseAVoltage)
    {
        var payload = new byte[BeckhoffSnapshotDecoder.EchuckSize];
        payload[0] = catched ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteDoubleLittleEndian(payload.AsSpan(32, 8), phaseAVoltage);
        return payload;
    }

    private static byte[] BuildBsgPayload(bool opened, double tankGauge)
    {
        var payload = new byte[BeckhoffSnapshotDecoder.BsgSize];
        payload[3] = opened ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteDoubleLittleEndian(payload.AsSpan(24, 8), tankGauge);
        return payload;
    }

    private static byte[] BuildFsmPayload(int errorId, bool endOk)
    {
        var payload = new byte[BeckhoffSnapshotDecoder.FsmSize];
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(0, 4), errorId);
        payload[5] = endOk ? (byte)1 : (byte)0;
        return payload;
    }

    private static async Task WaitForAsync(Func<bool> predicate)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!predicate())
            await Task.Delay(10, timeout.Token);
    }

    private sealed class FakeAdsSession : IAdsSession
    {
        private readonly object _sync = new();
        private readonly Dictionary<uint, string> _handleToSymbol = new();
        private readonly Dictionary<string, byte[]> _readBlocks = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<byte[]>> _writes = new(StringComparer.Ordinal);
        private uint _nextHandle = 1;

        public bool IsConnected { get; private set; }

        public string? FailHandleSymbol { get; set; }

        public IReadOnlyCollection<uint> ActiveHandles
        {
            get { lock (_sync) return _handleToSymbol.Keys.ToArray(); }
        }

        public bool HasActiveHandleFor(string symbol)
        {
            lock (_sync) return _handleToSymbol.Values.Contains(symbol, StringComparer.Ordinal);
        }

        public void SetReadBlock(string symbol, byte[] data)
        {
            lock (_sync) _readBlocks[symbol] = data.ToArray();
        }

        public byte[] GetLastWrite(string symbol)
        {
            lock (_sync) return _writes[symbol][^1].ToArray();
        }

        public byte[][] GetWrites(string symbol)
        {
            lock (_sync) return _writes.TryGetValue(symbol, out List<byte[]>? list) ? list.Select(b => b.ToArray()).ToArray() : [];
        }

        public int GetWriteCount(string symbol)
        {
            lock (_sync) return _writes.TryGetValue(symbol, out List<byte[]>? list) ? list.Count : 0;
        }

        public Task ConnectAsync(string amsNetId, int adsPort, CancellationToken cancellationToken)
        {
            IsConnected = true;
            return Task.CompletedTask;
        }

        public Task DisconnectAsync(CancellationToken cancellationToken)
        {
            IsConnected = false;
            return Task.CompletedTask;
        }

        public Task<uint> CreateVariableHandleAsync(string symbolName, CancellationToken cancellationToken)
        {
            if (!IsConnected)
                throw new DeviceCommunicationException("ADS 未连接");
            if (string.Equals(symbolName, FailHandleSymbol, StringComparison.Ordinal))
                throw new DeviceCommunicationException($"模拟句柄创建失败：{symbolName}");

            lock (_sync)
            {
                uint handle = _nextHandle++;
                _handleToSymbol[handle] = symbolName;
                return Task.FromResult(handle);
            }
        }

        public Task DeleteVariableHandleAsync(uint handle, CancellationToken cancellationToken)
        {
            lock (_sync) _handleToSymbol.Remove(handle);
            return Task.CompletedTask;
        }

        public Task<int> ReadAsync(uint handle, Memory<byte> buffer, CancellationToken cancellationToken)
        {
            if (!IsConnected)
                throw new DeviceCommunicationException("ADS 未连接");

            lock (_sync)
            {
                if (!_handleToSymbol.TryGetValue(handle, out string? symbol))
                    throw new DeviceCommunicationException($"无效句柄：{handle}");
                if (!_readBlocks.TryGetValue(symbol, out byte[]? data))
                    throw new DeviceCommunicationException($"未配置读数据：{symbol}");

                int copyLength = Math.Min(buffer.Length, data.Length);
                data.AsSpan(0, copyLength).CopyTo(buffer.Span);
                return Task.FromResult(copyLength);
            }
        }

        public Task WriteAsync(uint handle, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
        {
            if (!IsConnected)
                throw new DeviceCommunicationException("ADS 未连接");

            lock (_sync)
            {
                if (!_handleToSymbol.TryGetValue(handle, out string? symbol))
                    throw new DeviceCommunicationException($"无效句柄：{handle}");
                if (!_writes.TryGetValue(symbol, out List<byte[]>? list))
                {
                    list = [];
                    _writes[symbol] = list;
                }
                list.Add(data.ToArray());
                return Task.CompletedTask;
            }
        }

        public ValueTask DisposeAsync()
        {
            IsConnected = false;
            lock (_sync) _handleToSymbol.Clear();
            return ValueTask.CompletedTask;
        }
    }
}
