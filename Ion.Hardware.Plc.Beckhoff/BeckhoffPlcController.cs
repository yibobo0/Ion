using System.Buffers.Binary;
using System.Collections.ObjectModel;
using System.Text;
using Ion.Hardware.Core;
using Ion.Hardware.Plc.Models;
using Microsoft.Extensions.Logging;

namespace Ion.Hardware.Plc.Beckhoff;

/// <summary>Beckhoff TwinCAT ADS PLC 驱动：单连接托管全量 11 轴、双机械手、双静电吸盘、BSG 与传片原语。</summary>
public sealed class BeckhoffPlcController : DeviceBase, IPlcController
{
    /// <summary>常用基础符号快捷常量（兼容已有测试与诊断引用）。</summary>
    internal static class Symbols
    {
        internal const string IOState = BeckhoffSymbolMap.IOState;
        internal const string InterlockState = BeckhoffSymbolMap.InterlockState;
        internal static readonly string LeftElevatorState = BeckhoffSymbolMap.Axes[PlcAxisId.LeftElevator].State;
        internal const string ConnectHeart = BeckhoffSymbolMap.ConnectHeart;
        internal const string ConnectedToggle = BeckhoffSymbolMap.ConnectedToggle;
        internal static readonly string QueryLeftRobotPara = BeckhoffSymbolMap.Robots[RobotSide.Left].QueryParameters;
        internal static readonly string QueryRightRobotPara = BeckhoffSymbolMap.Robots[RobotSide.Right].QueryParameters;
    }

    private static readonly byte[] TrueByte = [1];
    private static readonly byte[] FalseByte = [0];

    private readonly string _amsNetId;
    private readonly int _adsPort;
    private readonly IAdsSession _session;
    private readonly TimeSpan _counterHeartbeatInterval;
    private readonly TimeSpan _toggleHeartbeatInterval;

    private readonly Dictionary<PlcAxisId, IPlcAxis> _axes;
    private readonly Dictionary<RobotSide, IPlcRobot> _robots;
    private readonly Dictionary<EchuckId, IPlcEchuck> _echucks;

    private readonly byte[] _ioBuffer = new byte[BeckhoffSnapshotDecoder.IOSize];
    private readonly byte[] _interlockBuffer = new byte[BeckhoffSnapshotDecoder.InterlockSize];
    private readonly byte[] _axisBuffer = new byte[BeckhoffSnapshotDecoder.AxisSize];
    private readonly byte[] _robotBuffer = new byte[BeckhoffSnapshotDecoder.RobotSize];
    private readonly byte[] _echuckBuffer = new byte[BeckhoffSnapshotDecoder.EchuckSize];
    private readonly byte[] _bsgBuffer = new byte[BeckhoffSnapshotDecoder.BsgSize];
    private readonly byte[] _fsmBuffer = new byte[BeckhoffSnapshotDecoder.FsmSize];

    private HotHandleSet? _hotHandles;
    private readonly Dictionary<string, uint> _cachedHandles = new(StringComparer.Ordinal);
    private CancellationTokenSource? _heartbeatCts;
    private Task _heartbeatTask = Task.CompletedTask;
    private short _connectHeart;
    private bool _connectedToggle;

    public BeckhoffPlcController(string amsNetId, int adsPort, ILogger<BeckhoffPlcController> logger)
        : this(
            amsNetId,
            adsPort,
            new TwinCatAdsSession(),
            logger,
            TimeSpan.FromMilliseconds(200),
            TimeSpan.FromSeconds(1))
    {
    }

    internal BeckhoffPlcController(
        string amsNetId,
        int adsPort,
        IAdsSession session,
        ILogger<BeckhoffPlcController> logger,
        TimeSpan? counterHeartbeatInterval = null,
        TimeSpan? toggleHeartbeatInterval = null)
        : base($"PLC (Beckhoff {amsNetId}:{adsPort})", logger)
    {
        if (string.IsNullOrWhiteSpace(amsNetId))
            throw new ArgumentException("AmsNetId 不能为空。", nameof(amsNetId));
        if (adsPort is < 1 or > ushort.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(adsPort), "AdsPort 必须在 1 到 65535 之间。");

        _amsNetId = amsNetId.Trim();
        _adsPort = adsPort;
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _counterHeartbeatInterval = counterHeartbeatInterval ?? TimeSpan.FromMilliseconds(200);
        _toggleHeartbeatInterval = toggleHeartbeatInterval ?? TimeSpan.FromSeconds(1);

        if (_counterHeartbeatInterval < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(counterHeartbeatInterval));
        if (_toggleHeartbeatInterval < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(toggleHeartbeatInterval));

        _axes = BeckhoffSymbolMap.Axes.ToDictionary(
            kvp => kvp.Key,
            kvp => (IPlcAxis)new BeckhoffPlcAxis(this, kvp.Key, kvp.Value));
        _robots = BeckhoffSymbolMap.Robots.ToDictionary(
            kvp => kvp.Key,
            kvp => (IPlcRobot)new BeckhoffPlcRobot(this, kvp.Key, kvp.Value));
        _echucks = BeckhoffSymbolMap.Echucks.ToDictionary(
            kvp => kvp.Key,
            kvp => (IPlcEchuck)new BeckhoffPlcEchuck(this, kvp.Key, kvp.Value));
        Bsg = new BeckhoffPlcBsg(this, BeckhoffSymbolMap.Bsg);
        Transfer = new BeckhoffPlcTransfer(this);
    }

    public IPlcBsg Bsg { get; }

    public IPlcTransfer Transfer { get; }

    public IPlcAxis GetAxis(PlcAxisId axisId)
        => _axes.TryGetValue(axisId, out IPlcAxis? axis)
            ? axis
            : throw new ArgumentOutOfRangeException(nameof(axisId));

    public IPlcRobot GetRobot(RobotSide side)
        => _robots.TryGetValue(side, out IPlcRobot? robot)
            ? robot
            : throw new ArgumentOutOfRangeException(nameof(side));

    public IPlcEchuck GetEchuck(EchuckId chuckId)
        => _echucks.TryGetValue(chuckId, out IPlcEchuck? echuck)
            ? echuck
            : throw new ArgumentOutOfRangeException(nameof(chuckId));

    protected override Task InitializeCoreAsync(CancellationToken cancellationToken)
    {
        if (State == DeviceState.Uninitialized)
            SetState(DeviceState.Initialized, "已初始化");
        return Task.CompletedTask;
    }

    protected override async Task ConnectCoreAsync(CancellationToken cancellationToken)
    {
        await StopHeartbeatsAsync().ConfigureAwait(false);
        await ReleaseAllHandlesAsync(CancellationToken.None).ConfigureAwait(false);

        await _session.ConnectAsync(_amsNetId, _adsPort, cancellationToken).ConfigureAwait(false);
        try
        {
            HotHandleSet handles = await CreateHotHandlesAsync(cancellationToken).ConfigureAwait(false);
            _hotHandles = handles;
            _connectHeart = 0;
            _connectedToggle = false;
            StartHeartbeats();
        }
        catch
        {
            await ReleaseAllHandlesAsync(CancellationToken.None).ConfigureAwait(false);
            await SafeDisconnectSessionAsync().ConfigureAwait(false);
            throw;
        }
    }

    protected override async Task DisconnectCoreAsync(CancellationToken cancellationToken)
    {
        await StopHeartbeatsAsync().ConfigureAwait(false);
        await ReleaseAllHandlesAsync(CancellationToken.None).ConfigureAwait(false);
        await SafeDisconnectSessionAsync().ConfigureAwait(false);
    }

    protected override async ValueTask DisposeCoreAsync()
    {
        await StopHeartbeatsAsync().ConfigureAwait(false);
        await ReleaseAllHandlesAsync(CancellationToken.None).ConfigureAwait(false);
        await _session.DisposeAsync().ConfigureAwait(false);
    }

    public Task<PlcSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default)
        => RunExclusiveAsync(ReadSnapshotCoreAsync, cancellationToken);

    public Task RequestRobotParametersAsync(RobotSide side, CancellationToken cancellationToken = default)
        => GetRobot(side).RequestParametersAsync(cancellationToken);

    internal Task WriteBoolCommandAsync(string symbol, bool value, CancellationToken cancellationToken)
        => ExecuteExclusiveIoAsync(
            ct => WriteBoolCachedCoreAsync(symbol, value, ct),
            $"写入 {symbol}",
            cancellationToken);

    internal Task WriteInt16CommandAsync(string symbol, short value, CancellationToken cancellationToken)
        => ExecuteExclusiveIoAsync(
            ct => WriteInt16CachedCoreAsync(symbol, value, ct),
            $"写入 {symbol}",
            cancellationToken);

    internal Task WriteUInt16CommandAsync(string symbol, ushort value, CancellationToken cancellationToken)
        => ExecuteExclusiveIoAsync(
            ct => WriteUInt16CachedCoreAsync(symbol, value, ct),
            $"写入 {symbol}",
            cancellationToken);

    internal Task WriteDoubleCommandAsync(string symbol, double value, CancellationToken cancellationToken)
        => ExecuteExclusiveIoAsync(
            ct => WriteDoubleCachedCoreAsync(symbol, value, ct),
            $"写入 {symbol}",
            cancellationToken);

    internal Task ExecuteExclusiveIoAsync(
        Func<CancellationToken, Task> operation,
        string actionDescription,
        CancellationToken cancellationToken)
        => RunExclusiveAsync(async ct =>
        {
            RequireConnectedHandles();
            try
            {
                await operation(ct).ConfigureAwait(false);
                ReportCommunicationSuccess();
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (DeviceCommunicationException ex)
            {
                ReportCommunicationFailure(ex);
                throw;
            }
            catch (Exception ex)
            {
                var error = new DeviceCommunicationException($"{actionDescription}失败：{ex.Message}", ex);
                ReportCommunicationFailure(error);
                throw error;
            }
        }, cancellationToken);

    internal Task<T> ExecuteExclusiveIoAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        string actionDescription,
        CancellationToken cancellationToken)
        => RunExclusiveAsync(async ct =>
        {
            RequireConnectedHandles();
            try
            {
                T result = await operation(ct).ConfigureAwait(false);
                ReportCommunicationSuccess();
                return result;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (DeviceCommunicationException ex)
            {
                ReportCommunicationFailure(ex);
                throw;
            }
            catch (Exception ex)
            {
                var error = new DeviceCommunicationException($"{actionDescription}失败：{ex.Message}", ex);
                ReportCommunicationFailure(error);
                throw error;
            }
        }, cancellationToken);

    internal async Task WriteBoolCachedCoreAsync(string symbol, bool value, CancellationToken cancellationToken)
    {
        uint handle = await GetOrCreateCachedHandleAsync(symbol, cancellationToken).ConfigureAwait(false);
        await _session.WriteAsync(handle, value ? TrueByte : FalseByte, cancellationToken).ConfigureAwait(false);
    }

    internal async Task WriteInt16CachedCoreAsync(string symbol, short value, CancellationToken cancellationToken)
    {
        uint handle = await GetOrCreateCachedHandleAsync(symbol, cancellationToken).ConfigureAwait(false);
        byte[] payload = new byte[sizeof(short)];
        BinaryPrimitives.WriteInt16LittleEndian(payload, value);
        await _session.WriteAsync(handle, payload, cancellationToken).ConfigureAwait(false);
    }

    internal async Task WriteUInt16CachedCoreAsync(string symbol, ushort value, CancellationToken cancellationToken)
    {
        uint handle = await GetOrCreateCachedHandleAsync(symbol, cancellationToken).ConfigureAwait(false);
        byte[] payload = new byte[sizeof(ushort)];
        BinaryPrimitives.WriteUInt16LittleEndian(payload, value);
        await _session.WriteAsync(handle, payload, cancellationToken).ConfigureAwait(false);
    }

    internal async Task WriteDoubleCachedCoreAsync(string symbol, double value, CancellationToken cancellationToken)
    {
        uint handle = await GetOrCreateCachedHandleAsync(symbol, cancellationToken).ConfigureAwait(false);
        byte[] payload = new byte[sizeof(double)];
        BinaryPrimitives.WriteDoubleLittleEndian(payload, value);
        await _session.WriteAsync(handle, payload, cancellationToken).ConfigureAwait(false);
    }

    internal async Task WritePlcAnsiStringCachedCoreAsync(string symbol, string value, CancellationToken cancellationToken)
    {
        uint handle = await GetOrCreateCachedHandleAsync(symbol, cancellationToken).ConfigureAwait(false);
        byte[] textBytes = Encoding.Latin1.GetBytes(value);
        byte[] payload = new byte[textBytes.Length + 1];
        textBytes.CopyTo(payload, 0);
        await _session.WriteAsync(handle, payload, cancellationToken).ConfigureAwait(false);
    }

    internal async Task WriteDoubleTransientCoreAsync(string symbol, double value, CancellationToken cancellationToken)
    {
        uint handle = await _session.CreateVariableHandleAsync(symbol, cancellationToken).ConfigureAwait(false);
        try
        {
            byte[] payload = new byte[sizeof(double)];
            BinaryPrimitives.WriteDoubleLittleEndian(payload, value);
            await _session.WriteAsync(handle, payload, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            await _session.DeleteVariableHandleAsync(handle, CancellationToken.None).ConfigureAwait(false);
        }
    }

    internal async Task<int> ReadCachedCoreAsync(string symbol, Memory<byte> buffer, CancellationToken cancellationToken)
    {
        uint handle = await GetOrCreateCachedHandleAsync(symbol, cancellationToken).ConfigureAwait(false);
        return await _session.ReadAsync(handle, buffer, cancellationToken).ConfigureAwait(false);
    }

    internal async Task<double> ReadDoubleCachedCoreAsync(string symbol, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[sizeof(double)];
        int read = await ReadCachedCoreAsync(symbol, buffer, cancellationToken).ConfigureAwait(false);
        return DecodeOrWrap(() =>
        {
            if (read != sizeof(double))
                throw new InvalidDataException($"LREAL 字节长度不匹配：期望 {sizeof(double)}，实际 {read}。");
            return BinaryPrimitives.ReadDoubleLittleEndian(buffer);
        }, symbol);
    }

    internal async Task<string> ReadPlcAnsiStringCachedCoreAsync(string symbol, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[BeckhoffSnapshotDecoder.PlcStringSize];
        int read = await ReadCachedCoreAsync(symbol, buffer, cancellationToken).ConfigureAwait(false);
        return BeckhoffSnapshotDecoder.DecodePlcAnsiString(buffer.AsSpan(0, read));
    }

    internal static T DecodeOrWrap<T>(Func<T> decode, string symbol)
    {
        try
        {
            return decode();
        }
        catch (InvalidDataException ex)
        {
            throw new DeviceCommunicationException($"解析 ADS 数据块失败（{symbol}）：{ex.Message}", ex);
        }
    }

    private async Task<PlcSnapshot> ReadSnapshotCoreAsync(CancellationToken cancellationToken)
    {
        HotHandleSet handles = RequireConnectedHandles();
        try
        {
            int ioRead = await _session.ReadAsync(handles.IOState, _ioBuffer, cancellationToken).ConfigureAwait(false);
            IOData io = DecodeOrWrap(
                () => BeckhoffSnapshotDecoder.DecodeIO(_ioBuffer.AsSpan(0, ioRead)),
                BeckhoffSymbolMap.IOState);

            int interlockRead = await _session.ReadAsync(handles.InterlockState, _interlockBuffer, cancellationToken).ConfigureAwait(false);
            InterlockData interlocks = DecodeOrWrap(
                () => BeckhoffSnapshotDecoder.DecodeInterlocks(_interlockBuffer.AsSpan(0, interlockRead)),
                BeckhoffSymbolMap.InterlockState);

            var axes = new Dictionary<PlcAxisId, MotorAxisReadData>(BeckhoffSymbolMap.AllAxes.Length);
            foreach (PlcAxisId axisId in BeckhoffSymbolMap.AllAxes)
            {
                int axisRead = await _session.ReadAsync(handles.AxisStates[axisId], _axisBuffer, cancellationToken).ConfigureAwait(false);
                axes[axisId] = DecodeOrWrap(
                    () => BeckhoffSnapshotDecoder.DecodeAxis(_axisBuffer.AsSpan(0, axisRead)),
                    BeckhoffSymbolMap.Axes[axisId].State);
            }

            var robots = new Dictionary<RobotSide, RobotReadData>(BeckhoffSymbolMap.AllRobots.Length);
            foreach (RobotSide side in BeckhoffSymbolMap.AllRobots)
            {
                int robotRead = await _session.ReadAsync(handles.RobotStates[side], _robotBuffer, cancellationToken).ConfigureAwait(false);
                robots[side] = DecodeOrWrap(
                    () => BeckhoffSnapshotDecoder.DecodeRobot(_robotBuffer.AsSpan(0, robotRead)),
                    BeckhoffSymbolMap.Robots[side].State);
            }

            var echucks = new Dictionary<EchuckId, EChuckReadData>(BeckhoffSymbolMap.AllEchucks.Length);
            foreach (EchuckId chuckId in BeckhoffSymbolMap.AllEchucks)
            {
                int echuckRead = await _session.ReadAsync(handles.EchuckStates[chuckId], _echuckBuffer, cancellationToken).ConfigureAwait(false);
                echucks[chuckId] = DecodeOrWrap(
                    () => BeckhoffSnapshotDecoder.DecodeEchuck(_echuckBuffer.AsSpan(0, echuckRead)),
                    BeckhoffSymbolMap.Echucks[chuckId].State);
            }

            int bsgRead = await _session.ReadAsync(handles.BsgState, _bsgBuffer, cancellationToken).ConfigureAwait(false);
            BSGReadData bsg = DecodeOrWrap(
                () => BeckhoffSnapshotDecoder.DecodeBsg(_bsgBuffer.AsSpan(0, bsgRead)),
                BeckhoffSymbolMap.Bsg.State);

            var axisInitFsms = new Dictionary<PlcAxisId, MotionFsmData>(BeckhoffSymbolMap.AllAxes.Length);
            foreach (PlcAxisId axisId in BeckhoffSymbolMap.AllAxes)
            {
                axisInitFsms[axisId] = await ReadFsmCoreAsync(
                    handles.AxisInitFsms[axisId],
                    BeckhoffSymbolMap.Axes[axisId].InitFsmState,
                    cancellationToken).ConfigureAwait(false);
            }

            var robotInitFsms = new Dictionary<RobotSide, MotionFsmData>(BeckhoffSymbolMap.AllRobots.Length);
            foreach (RobotSide side in BeckhoffSymbolMap.AllRobots)
            {
                robotInitFsms[side] = await ReadFsmCoreAsync(
                    handles.RobotInitFsms[side],
                    BeckhoffSymbolMap.Robots[side].InitFsmState,
                    cancellationToken).ConfigureAwait(false);
            }

            var transferFsms = new Dictionary<TransferRoute, MotionFsmData>(BeckhoffSymbolMap.AllTransferRoutes.Length);
            foreach (TransferRoute route in BeckhoffSymbolMap.AllTransferRoutes)
            {
                transferFsms[route] = await ReadFsmCoreAsync(
                    handles.TransferFsms[route],
                    BeckhoffSymbolMap.TransferRoutes[route].FsmState,
                    cancellationToken).ConfigureAwait(false);
            }

            MotionFsmData waferTwistFsm = await ReadFsmCoreAsync(
                handles.WaferTwistFsm,
                BeckhoffSymbolMap.WaferTwistFsmState,
                cancellationToken).ConfigureAwait(false);
            MotionFsmData leftMapFsm = await ReadFsmCoreAsync(
                handles.LeftMapFsm,
                BeckhoffSymbolMap.LeftMapFsmState,
                cancellationToken).ConfigureAwait(false);
            MotionFsmData rightMapFsm = await ReadFsmCoreAsync(
                handles.RightMapFsm,
                BeckhoffSymbolMap.RightMapFsmState,
                cancellationToken).ConfigureAwait(false);

            var fsms = new PlcFsmSnapshot(
                new ReadOnlyDictionary<PlcAxisId, MotionFsmData>(axisInitFsms),
                new ReadOnlyDictionary<RobotSide, MotionFsmData>(robotInitFsms),
                new ReadOnlyDictionary<TransferRoute, MotionFsmData>(transferFsms),
                waferTwistFsm,
                leftMapFsm,
                rightMapFsm);

            ReportCommunicationSuccess();
            return new PlcSnapshot(
                DateTimeOffset.UtcNow,
                io,
                interlocks,
                new ReadOnlyDictionary<PlcAxisId, MotorAxisReadData>(axes),
                new ReadOnlyDictionary<RobotSide, RobotReadData>(robots),
                new ReadOnlyDictionary<EchuckId, EChuckReadData>(echucks),
                bsg,
                fsms);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DeviceCommunicationException ex)
        {
            ReportCommunicationFailure(ex);
            throw;
        }
        catch (Exception ex)
        {
            var error = new DeviceCommunicationException($"读取 PLC 快照失败：{ex.Message}", ex);
            ReportCommunicationFailure(error);
            throw error;
        }
    }

    private async Task<MotionFsmData> ReadFsmCoreAsync(uint handle, string symbol, CancellationToken cancellationToken)
    {
        int read = await _session.ReadAsync(handle, _fsmBuffer, cancellationToken).ConfigureAwait(false);
        return DecodeOrWrap(
            () => BeckhoffSnapshotDecoder.DecodeFsm(_fsmBuffer.AsSpan(0, read)),
            symbol);
    }

    private async Task<HotHandleSet> CreateHotHandlesAsync(CancellationToken cancellationToken)
    {
        var created = new List<uint>(64);
        try
        {
            uint io = await CreateTrackedAsync(BeckhoffSymbolMap.IOState, created, cancellationToken).ConfigureAwait(false);
            uint interlock = await CreateTrackedAsync(BeckhoffSymbolMap.InterlockState, created, cancellationToken).ConfigureAwait(false);

            var axisStates = new Dictionary<PlcAxisId, uint>(BeckhoffSymbolMap.AllAxes.Length);
            var axisInitFsms = new Dictionary<PlcAxisId, uint>(BeckhoffSymbolMap.AllAxes.Length);
            foreach (PlcAxisId axisId in BeckhoffSymbolMap.AllAxes)
            {
                AxisSymbolProfile profile = BeckhoffSymbolMap.Axes[axisId];
                axisStates[axisId] = await CreateTrackedAsync(profile.State, created, cancellationToken).ConfigureAwait(false);
                axisInitFsms[axisId] = await CreateTrackedAsync(profile.InitFsmState, created, cancellationToken).ConfigureAwait(false);
            }

            var robotStates = new Dictionary<RobotSide, uint>(BeckhoffSymbolMap.AllRobots.Length);
            var robotInitFsms = new Dictionary<RobotSide, uint>(BeckhoffSymbolMap.AllRobots.Length);
            foreach (RobotSide side in BeckhoffSymbolMap.AllRobots)
            {
                RobotSymbolProfile profile = BeckhoffSymbolMap.Robots[side];
                robotStates[side] = await CreateTrackedAsync(profile.State, created, cancellationToken).ConfigureAwait(false);
                robotInitFsms[side] = await CreateTrackedAsync(profile.InitFsmState, created, cancellationToken).ConfigureAwait(false);
            }

            var echuckStates = new Dictionary<EchuckId, uint>(BeckhoffSymbolMap.AllEchucks.Length);
            foreach (EchuckId chuckId in BeckhoffSymbolMap.AllEchucks)
            {
                echuckStates[chuckId] = await CreateTrackedAsync(BeckhoffSymbolMap.Echucks[chuckId].State, created, cancellationToken).ConfigureAwait(false);
            }

            uint bsgState = await CreateTrackedAsync(BeckhoffSymbolMap.Bsg.State, created, cancellationToken).ConfigureAwait(false);

            var transferFsms = new Dictionary<TransferRoute, uint>(BeckhoffSymbolMap.AllTransferRoutes.Length);
            foreach (TransferRoute route in BeckhoffSymbolMap.AllTransferRoutes)
            {
                transferFsms[route] = await CreateTrackedAsync(BeckhoffSymbolMap.TransferRoutes[route].FsmState, created, cancellationToken).ConfigureAwait(false);
            }

            uint waferTwistFsm = await CreateTrackedAsync(BeckhoffSymbolMap.WaferTwistFsmState, created, cancellationToken).ConfigureAwait(false);
            uint leftMapFsm = await CreateTrackedAsync(BeckhoffSymbolMap.LeftMapFsmState, created, cancellationToken).ConfigureAwait(false);
            uint rightMapFsm = await CreateTrackedAsync(BeckhoffSymbolMap.RightMapFsmState, created, cancellationToken).ConfigureAwait(false);
            uint connectHeart = await CreateTrackedAsync(BeckhoffSymbolMap.ConnectHeart, created, cancellationToken).ConfigureAwait(false);
            uint connectedToggle = await CreateTrackedAsync(BeckhoffSymbolMap.ConnectedToggle, created, cancellationToken).ConfigureAwait(false);

            return new HotHandleSet(
                io,
                interlock,
                axisStates,
                robotStates,
                echuckStates,
                bsgState,
                axisInitFsms,
                robotInitFsms,
                transferFsms,
                waferTwistFsm,
                leftMapFsm,
                rightMapFsm,
                connectHeart,
                connectedToggle,
                created.ToArray());
        }
        catch
        {
            for (int i = created.Count - 1; i >= 0; i--)
                await _session.DeleteVariableHandleAsync(created[i], CancellationToken.None).ConfigureAwait(false);
            throw;
        }
    }

    private async Task<uint> CreateTrackedAsync(string symbolName, List<uint> created, CancellationToken cancellationToken)
    {
        uint handle = await _session.CreateVariableHandleAsync(symbolName, cancellationToken).ConfigureAwait(false);
        created.Add(handle);
        return handle;
    }

    private async Task<uint> GetOrCreateCachedHandleAsync(string symbolName, CancellationToken cancellationToken)
    {
        if (_cachedHandles.TryGetValue(symbolName, out uint existing))
            return existing;

        uint handle = await _session.CreateVariableHandleAsync(symbolName, cancellationToken).ConfigureAwait(false);
        _cachedHandles[symbolName] = handle;
        return handle;
    }

    private async Task ReleaseAllHandlesAsync(CancellationToken cancellationToken)
    {
        uint[] cached = _cachedHandles.Values.ToArray();
        _cachedHandles.Clear();
        for (int i = cached.Length - 1; i >= 0; i--)
            await _session.DeleteVariableHandleAsync(cached[i], cancellationToken).ConfigureAwait(false);

        HotHandleSet? hot = _hotHandles;
        _hotHandles = null;
        if (hot is null) return;

        for (int i = hot.OrderedHandles.Length - 1; i >= 0; i--)
            await _session.DeleteVariableHandleAsync(hot.OrderedHandles[i], cancellationToken).ConfigureAwait(false);
    }

    private async Task SafeDisconnectSessionAsync()
    {
        try
        {
            await _session.DisconnectAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // 断开或回滚阶段忽略底层断开异常。
        }
    }

    private void StartHeartbeats()
    {
        if (_counterHeartbeatInterval == TimeSpan.Zero && _toggleHeartbeatInterval == TimeSpan.Zero)
            return;

        _heartbeatCts = new CancellationTokenSource();
        CancellationToken token = _heartbeatCts.Token;

        var loops = new List<Task>(2);
        if (_counterHeartbeatInterval > TimeSpan.Zero)
            loops.Add(RunCounterHeartbeatAsync(token));
        if (_toggleHeartbeatInterval > TimeSpan.Zero)
            loops.Add(RunToggleHeartbeatAsync(token));

        _heartbeatTask = Task.WhenAll(loops);
    }

    private async Task StopHeartbeatsAsync()
    {
        CancellationTokenSource? cts = _heartbeatCts;
        Task task = _heartbeatTask;
        _heartbeatCts = null;
        _heartbeatTask = Task.CompletedTask;

        if (cts is null) return;

        using (cts)
        {
            await cts.CancelAsync().ConfigureAwait(false);
            try
            {
                await task.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    private async Task RunCounterHeartbeatAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(_counterHeartbeatInterval);
        byte[] payload = new byte[sizeof(short)];
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                await TryWriteHeartbeatAsync(handles =>
                {
                    short next = unchecked(_connectHeart++);
                    BinaryPrimitives.WriteInt16LittleEndian(payload, next);
                    return _session.WriteAsync(handles.ConnectHeart, payload, token);
                }, BeckhoffSymbolMap.ConnectHeart, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
    }

    private async Task RunToggleHeartbeatAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(_toggleHeartbeatInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                await TryWriteHeartbeatAsync(handles =>
                {
                    _connectedToggle = !_connectedToggle;
                    return _session.WriteAsync(handles.ConnectedToggle, _connectedToggle ? TrueByte : FalseByte, token);
                }, BeckhoffSymbolMap.ConnectedToggle, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
    }

    private async Task TryWriteHeartbeatAsync(Func<HotHandleSet, Task> writeAction, string symbol, CancellationToken token)
    {
        try
        {
            await Gate.WaitAsync(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            if (token.IsCancellationRequested || State != DeviceState.Connected || _hotHandles is not { } handles || !_session.IsConnected)
                return;

            await writeAction(handles).ConfigureAwait(false);
            ReportCommunicationSuccess();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Beckhoff PLC 心跳写入失败（{Symbol}）", symbol);
            ReportCommunicationFailure(ex);
        }
        finally
        {
            Gate.Release();
        }
    }

    private HotHandleSet RequireConnectedHandles()
    {
        if (State != DeviceState.Connected || !_session.IsConnected || _hotHandles is not { } handles)
            throw new DeviceCommunicationException($"PLC 当前状态为 {State}，无法读写。");
        return handles;
    }

    private sealed record HotHandleSet(
        uint IOState,
        uint InterlockState,
        IReadOnlyDictionary<PlcAxisId, uint> AxisStates,
        IReadOnlyDictionary<RobotSide, uint> RobotStates,
        IReadOnlyDictionary<EchuckId, uint> EchuckStates,
        uint BsgState,
        IReadOnlyDictionary<PlcAxisId, uint> AxisInitFsms,
        IReadOnlyDictionary<RobotSide, uint> RobotInitFsms,
        IReadOnlyDictionary<TransferRoute, uint> TransferFsms,
        uint WaferTwistFsm,
        uint LeftMapFsm,
        uint RightMapFsm,
        uint ConnectHeart,
        uint ConnectedToggle,
        uint[] OrderedHandles);
}
