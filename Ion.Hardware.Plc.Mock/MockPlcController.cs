using Ion.Hardware.Core;
using Ion.Hardware.Plc.Models;
using Microsoft.Extensions.Logging;

namespace Ion.Hardware.Plc.Mock;

/// <summary>PLC 的全量内存仿真驱动，支持 11 轴、双机械手、双静电吸盘、BSG 与传片状态机。</summary>
public sealed class MockPlcController : DeviceBase, IPlcController
{
    private readonly Dictionary<PlcAxisId, MockAxisState> _axisStates = new();
    private readonly Dictionary<PlcAxisId, IPlcAxis> _axes = new();
    private readonly Dictionary<RobotSide, MockRobotState> _robotStates = new();
    private readonly Dictionary<RobotSide, IPlcRobot> _robots = new();
    private readonly Dictionary<EchuckId, MockEchuckState> _echuckStates = new();
    private readonly Dictionary<EchuckId, IPlcEchuck> _echucks = new();
    private readonly Dictionary<TransferRoute, MotionFsmData> _transferFsms = new();

    private BSGReadData _bsgState = new() { Idle = true, PumpNormal = true };
    private BsgConfigData _bsgConfig = new()
    {
        RecipeValueRange = 1.0,
        MinimumThreshold = 0.2,
        MaximumThreshold = 10.0,
        InflateLeadValue = 0.5,
        ExhaustLeadValue = 0.5,
    };
    private MotionFsmData _waferTwistFsm = new();
    private MotionFsmData _leftMapFsm = new();
    private MotionFsmData _rightMapFsm = new();
    private int _sampleIndex;

    public MockPlcController(ILogger<MockPlcController>? logger = null, string name = "模拟 PLC")
        : base(name, logger)
    {
        foreach (var axisId in Enum.GetValues<PlcAxisId>())
        {
            _axisStates[axisId] = new MockAxisState();
            _axes[axisId] = new MockPlcAxis(this, axisId);
        }

        foreach (var side in Enum.GetValues<RobotSide>())
        {
            _robotStates[side] = new MockRobotState();
            _robots[side] = new MockPlcRobot(this, side);
        }

        foreach (var chuckId in Enum.GetValues<EchuckId>())
        {
            _echuckStates[chuckId] = new MockEchuckState();
            _echucks[chuckId] = new MockPlcEchuck(this, chuckId);
        }

        foreach (var route in Enum.GetValues<TransferRoute>())
        {
            _transferFsms[route] = new MotionFsmData();
        }

        Bsg = new MockPlcBsg(this);
        Transfer = new MockPlcTransfer(this);
    }

    public bool SimulateCommunicationLoss { get; set; }

    public IPlcBsg Bsg { get; }

    public IPlcTransfer Transfer { get; }

    public IPlcAxis GetAxis(PlcAxisId axisId)
        => _axes.TryGetValue(axisId, out var axis)
            ? axis
            : throw new ArgumentOutOfRangeException(nameof(axisId), axisId, null);

    public IPlcRobot GetRobot(RobotSide side)
        => _robots.TryGetValue(side, out var robot)
            ? robot
            : throw new ArgumentOutOfRangeException(nameof(side), side, null);

    public IPlcEchuck GetEchuck(EchuckId chuckId)
        => _echucks.TryGetValue(chuckId, out var chuck)
            ? chuck
            : throw new ArgumentOutOfRangeException(nameof(chuckId), chuckId, null);

    protected override Task InitializeCoreAsync(CancellationToken cancellationToken)
    {
        SetState(DeviceState.Initialized, "已初始化");
        return Task.CompletedTask;
    }

    protected override Task ConnectCoreAsync(CancellationToken cancellationToken)
    {
        if (SimulateCommunicationLoss)
            throw new DeviceCommunicationException("模拟 PLC 无法建立连接。");

        return Task.CompletedTask;
    }

    protected override Task DisconnectCoreAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<PlcSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default)
        => ExecuteConnectedAsync(() =>
        {
            var tick = ++_sampleIndex;
            var io = new IOData
            {
                ActualTemperature = 25,
                SetTemperature = 25,
                LeftRobotEnable = true,
                RightRobotEnable = true,
                LeftRobotPower = true,
                RightRobotPower = true,
                LeftRobotReady = true,
                RightRobotReady = true,
            };

            var interlocks = new InterlockData();

            var axes = new Dictionary<PlcAxisId, MotorAxisReadData>(_axisStates.Count);
            var axisInit = new Dictionary<PlcAxisId, MotionFsmData>(_axisStates.Count);
            foreach (var (axisId, state) in _axisStates)
            {
                axes[axisId] = state.Snapshot;
                axisInit[axisId] = state.InitFsm;
            }

            var robots = new Dictionary<RobotSide, RobotReadData>(_robotStates.Count);
            var robotInit = new Dictionary<RobotSide, MotionFsmData>(_robotStates.Count);
            foreach (var (side, state) in _robotStates)
            {
                robots[side] = state.Snapshot with { Status = (short)(tick % 1000) };
                robotInit[side] = state.InitFsm;
            }

            var echucks = new Dictionary<EchuckId, EChuckReadData>(_echuckStates.Count);
            foreach (var (chuckId, state) in _echuckStates)
            {
                echucks[chuckId] = state.Snapshot;
            }

            var fsms = new PlcFsmSnapshot(
                axisInit,
                robotInit,
                new Dictionary<TransferRoute, MotionFsmData>(_transferFsms),
                _waferTwistFsm,
                _leftMapFsm,
                _rightMapFsm);

            return new PlcSnapshot(
                DateTimeOffset.UtcNow,
                io,
                interlocks,
                axes,
                robots,
                echucks,
                _bsgState,
                fsms);
        }, cancellationToken);

    public Task RequestRobotParametersAsync(RobotSide side, CancellationToken cancellationToken = default)
        => GetRobot(side).RequestParametersAsync(cancellationToken);

    private Task<T> ExecuteConnectedAsync<T>(Func<T> action, CancellationToken cancellationToken)
        => RunExclusiveAsync(_ =>
        {
            EnsureConnected();
            if (SimulateCommunicationLoss)
                throw HandleSimulatedLoss();

            var result = action();
            ReportCommunicationSuccess();
            return Task.FromResult(result);
        }, cancellationToken);

    private Task ExecuteConnectedAsync(Action action, CancellationToken cancellationToken)
        => RunExclusiveAsync(_ =>
        {
            EnsureConnected();
            if (SimulateCommunicationLoss)
                throw HandleSimulatedLoss();

            action();
            ReportCommunicationSuccess();
            return Task.CompletedTask;
        }, cancellationToken);

    private void EnsureConnected()
    {
        if (State != DeviceState.Connected)
            throw new DeviceCommunicationException($"PLC 当前状态为 {State}，无法执行操作。");
    }

    private DeviceCommunicationException HandleSimulatedLoss()
    {
        var ex = new DeviceCommunicationException("模拟 PLC 通信中断。");
        ReportCommunicationFailure(ex);
        return ex;
    }

    private sealed class MockAxisState
    {
        public MotorAxisReadData Snapshot { get; set; } = new()
        {
            Homed = true,
            Operational = true,
            StandStill = true,
            NotMoving = true,
            InTargetPosition = true,
        };
        public double OverridePercent { get; set; } = 100;
        public MotionFsmData InitFsm { get; set; } = new();
    }

    private sealed class MockRobotState
    {
        public RobotReadData Snapshot { get; set; } = new()
        {
            RobotComOk = true,
            RobotInitOk = true,
            RobotCanOperate = true,
            ArmOriginSearchOk = true,
            ThetaOriginSearchOk = true,
            ZOriginSearchOk = true,
        };
        public MotionFsmData InitFsm { get; set; } = new();
        public double ArmHighSpeed { get; set; } = 100;
        public double ArmLowSpeed { get; set; } = 20;
        public double ArmAcceleration { get; set; } = 50;
        public double ThetaHighSpeed { get; set; } = 100;
        public double ThetaLowSpeed { get; set; } = 20;
        public double ThetaAcceleration { get; set; } = 50;
        public double ZHighSpeed { get; set; } = 100;
        public double ZLowSpeed { get; set; } = 20;
        public double ZAcceleration { get; set; } = 50;
        public RobotPointPosition[] Points { get; } = Enumerable.Range(1, 30)
            .Select(i => new RobotPointPosition(i, 0, 0, 0))
            .ToArray();
        public double[] PickUpZDistances { get; } = new double[5];

        public RobotParametersData ToParametersData() => new()
        {
            ArmHighSpeed = ArmHighSpeed,
            ArmLowSpeed = ArmLowSpeed,
            ArmAcceleration = ArmAcceleration,
            ThetaHighSpeed = ThetaHighSpeed,
            ThetaLowSpeed = ThetaLowSpeed,
            ThetaAcceleration = ThetaAcceleration,
            AxisZHighSpeed = ZHighSpeed,
            AxisZLowSpeed = ZLowSpeed,
            AxisZAcceleration = ZAcceleration,
            Points = Points.ToArray(),
            PickUpAxisZDistances = PickUpZDistances.ToArray(),
        };
    }

    private sealed class MockEchuckState
    {
        public EChuckReadData Snapshot { get; set; } = new() { Ready = true, Released = true };
    }

    private sealed class MockPlcAxis(MockPlcController owner, PlcAxisId axisId) : IPlcAxis
    {
        public PlcAxisId AxisId => axisId;

        public bool SupportsVelocitySetting => axisId is not (PlcAxisId.LeftCooling or PlcAxisId.RightCooling);

        public Task EnableAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                s.Snapshot = s.Snapshot with { Disabled = false, Operational = true };
            }, cancellationToken);

        public Task DisableAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                s.Snapshot = s.Snapshot with { Disabled = true, Operational = false };
            }, cancellationToken);

        public Task HomeAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                s.Snapshot = s.Snapshot with { ActualPosition = 0, TargetPosition = 0, Homed = true, InTargetPosition = true };
            }, cancellationToken);

        public Task MoveAbsoluteAsync(double position, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                s.Snapshot = s.Snapshot with { ActualPosition = position, TargetPosition = position, InTargetPosition = true };
            }, cancellationToken);

        public Task MoveRelativeAsync(double distance, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                var target = s.Snapshot.ActualPosition + distance;
                s.Snapshot = s.Snapshot with { ActualPosition = target, TargetPosition = target, InTargetPosition = true };
            }, cancellationToken);

        public Task SetVelocityAsync(double velocity, CancellationToken cancellationToken = default)
        {
            if (!SupportsVelocitySetting)
                throw new NotSupportedException($"轴 {axisId} 不支持通过速度表设置速度。");

            return owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                s.Snapshot = s.Snapshot with { SetVelocity = velocity, ActualVelocity = velocity };
            }, cancellationToken);
        }

        public Task SetOverrideAsync(double overridePercent, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._axisStates[axisId].OverridePercent = overridePercent;
            }, cancellationToken);

        public Task StartJogForwardAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                s.Snapshot = s.Snapshot with { Moving = true, NotMoving = false, PositiveDirection = true, NegativeDirection = false };
            }, cancellationToken);

        public Task StopJogForwardAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                s.Snapshot = s.Snapshot with { Moving = false, NotMoving = true, PositiveDirection = false };
            }, cancellationToken);

        public Task StartJogBackwardAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                s.Snapshot = s.Snapshot with { Moving = true, NotMoving = false, PositiveDirection = false, NegativeDirection = true };
            }, cancellationToken);

        public Task StopJogBackwardAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                s.Snapshot = s.Snapshot with { Moving = false, NotMoving = true, NegativeDirection = false };
            }, cancellationToken);

        public Task StopAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                s.Snapshot = s.Snapshot with { Moving = false, NotMoving = true, StandStill = true, HasBeenStopped = true };
            }, cancellationToken);

        public Task ResetAlarmAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._axisStates[axisId];
                s.Snapshot = s.Snapshot with { Error = false, ErrorCode = 0, ErrorId = 0 };
            }, cancellationToken);

        public Task StartInitAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._axisStates[axisId].InitFsm = new MotionFsmData { Running = false, EndOk = true };
            }, cancellationToken);

        public Task StopInitAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._axisStates[axisId].InitFsm = new MotionFsmData();
            }, cancellationToken);
    }

    private sealed class MockPlcRobot(MockPlcController owner, RobotSide side) : IPlcRobot
    {
        public RobotSide Side => side;

        public Task StartInitAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._robotStates[side];
                s.InitFsm = new MotionFsmData { EndOk = true };
                s.Snapshot = s.Snapshot with { RobotInitOk = true, RobotCanOperate = true };
            }, cancellationToken);

        public Task StopInitAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._robotStates[side].InitFsm = new MotionFsmData();
            }, cancellationToken);

        public Task EnableAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._robotStates[side];
                s.Snapshot = s.Snapshot with { RobotCanOperate = true };
            }, cancellationToken);

        public Task DisableAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._robotStates[side];
                s.Snapshot = s.Snapshot with { RobotCanOperate = false };
            }, cancellationToken);

        public Task SearchOriginAsync(RobotAxis axis, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._robotStates[side];
                s.Snapshot = axis switch
                {
                    RobotAxis.Arm => s.Snapshot with { ArmOriginSearchOk = true, ArmAtOrigin = true, ArmPosition = 0 },
                    RobotAxis.Theta => s.Snapshot with { ThetaOriginSearchOk = true, ThetaAtOrigin = true, ThetaPosition = 0 },
                    RobotAxis.Z => s.Snapshot with { ZOriginSearchOk = true, AxisZAtOrigin = true, ZPosition = 0 },
                    _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null),
                };
            }, cancellationToken);

        public Task ReturnOriginAsync(RobotAxis axis, CancellationToken cancellationToken = default)
            => SearchOriginAsync(axis, cancellationToken);

        public Task MoveAbsoluteAsync(RobotAxis axis, double position, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._robotStates[side];
                s.Snapshot = axis switch
                {
                    RobotAxis.Arm => s.Snapshot with { ArmPosition = position },
                    RobotAxis.Theta => s.Snapshot with { ThetaPosition = position },
                    RobotAxis.Z => s.Snapshot with { ZPosition = position },
                    _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null),
                };
            }, cancellationToken);

        public Task JogAsync(RobotAxis axis, RobotJogDirection direction, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._robotStates[side];
                bool fwd = direction == RobotJogDirection.Forward;
                s.Snapshot = axis switch
                {
                    RobotAxis.Arm => s.Snapshot with { ArmJogCW = fwd, ArmJogCCW = !fwd },
                    RobotAxis.Theta => s.Snapshot with { ThetaJogCW = fwd, ThetaJogCCW = !fwd },
                    RobotAxis.Z => s.Snapshot with { AxisZJogCW = fwd, AxisZJogCCW = !fwd },
                    _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null),
                };
            }, cancellationToken);

        public Task StopAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._robotStates[side];
                s.Snapshot = s.Snapshot with
                {
                    ArmJogCW = false,
                    ArmJogCCW = false,
                    ThetaJogCW = false,
                    ThetaJogCCW = false,
                    AxisZJogCW = false,
                    AxisZJogCCW = false,
                    OperationStopping = true,
                };
            }, cancellationToken);

        public Task ClearErrorAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._robotStates[side];
                s.Snapshot = s.Snapshot with { EmergencyStop = false };
            }, cancellationToken);

        public Task SendRawCommandAsync(string command, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(command);
            return owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._robotStates[side];
                s.Snapshot = s.Snapshot with { CurrentCommandFeedback = command };
            }, cancellationToken);
        }

        public Task MoveToPointAsync(ushort pointNumber, CancellationToken cancellationToken = default)
        {
            if (pointNumber is < 1 or > 30)
                throw new ArgumentOutOfRangeException(nameof(pointNumber), pointNumber, "点位编号必须在 1..30 之间。");

            return owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._robotStates[side];
                var pt = s.Points[pointNumber - 1];
                s.Snapshot = s.Snapshot with
                {
                    PointMoving = (short)pointNumber,
                    ArmPosition = pt.Arm,
                    ThetaPosition = pt.Theta,
                    ZPosition = pt.Z,
                };
            }, cancellationToken);
        }

        public Task SetPointAsync(ushort pointNumber, double armPosition, double thetaPosition, double zPosition, CancellationToken cancellationToken = default)
        {
            if (pointNumber is < 1 or > 30)
                throw new ArgumentOutOfRangeException(nameof(pointNumber), pointNumber, "点位编号必须在 1..30 之间。");

            return owner.ExecuteConnectedAsync(() =>
            {
                owner._robotStates[side].Points[pointNumber - 1] = new RobotPointPosition(pointNumber, armPosition, thetaPosition, zPosition);
            }, cancellationToken);
        }

        public Task SavePointsAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() => { }, cancellationToken);

        public Task SaveParametersAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() => { }, cancellationToken);

        public Task SetAxisMotionParameterAsync(RobotAxis axis, RobotMotionParameter parameter, ushort value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._robotStates[side];
                switch (axis, parameter)
                {
                    case (RobotAxis.Arm, RobotMotionParameter.AutoSpeed): s.ArmHighSpeed = value; break;
                    case (RobotAxis.Arm, RobotMotionParameter.ManualSpeed): s.ArmLowSpeed = value; break;
                    case (RobotAxis.Arm, RobotMotionParameter.Acceleration): s.ArmAcceleration = value; break;
                    case (RobotAxis.Theta, RobotMotionParameter.AutoSpeed): s.ThetaHighSpeed = value; break;
                    case (RobotAxis.Theta, RobotMotionParameter.ManualSpeed): s.ThetaLowSpeed = value; break;
                    case (RobotAxis.Theta, RobotMotionParameter.Acceleration): s.ThetaAcceleration = value; break;
                    case (RobotAxis.Z, RobotMotionParameter.AutoSpeed): s.ZHighSpeed = value; break;
                    case (RobotAxis.Z, RobotMotionParameter.ManualSpeed): s.ZLowSpeed = value; break;
                    case (RobotAxis.Z, RobotMotionParameter.Acceleration): s.ZAcceleration = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(axis));
                }
            }, cancellationToken);

        public Task SetPickUpZDistanceAsync(int stationNumber, double distance, CancellationToken cancellationToken = default)
        {
            if (stationNumber is < 1 or > 5)
                throw new ArgumentOutOfRangeException(nameof(stationNumber), stationNumber, "工位编号必须在 1..5 之间。");

            return owner.ExecuteConnectedAsync(() =>
            {
                owner._robotStates[side].PickUpZDistances[stationNumber - 1] = distance;
            }, cancellationToken);
        }

        public Task RequestParametersAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() => { }, cancellationToken);

        public Task<RobotParametersData> ReadParametersAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() => owner._robotStates[side].ToParametersData(), cancellationToken);
    }

    private sealed class MockPlcEchuck(MockPlcController owner, EchuckId chuckId) : IPlcEchuck
    {
        public EchuckId ChuckId => chuckId;

        public Task CatchAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { Catched = true, Released = false };
            }, cancellationToken);

        public Task ReleaseAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { Catched = false, Released = true };
            }, cancellationToken);

        public Task ResetAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { Error = false, Ready = true };
            }, cancellationToken);

        public Task ZeroCapacitanceAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { CMonitor = 0 };
            }, cancellationToken);

        public Task ResetZeroAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() => { }, cancellationToken);

        public Task SetOffsetEnabledAsync(bool enabled, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { OffsetEnabled = enabled };
            }, cancellationToken);

        public Task SetOffsetSourceAsync(EchuckSource source, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { OffsetSourceInternal = source == EchuckSource.Internal };
            }, cancellationToken);

        public Task SetOffsetPolarityAsync(EchuckPolarity polarity, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { OffsetPolarityPositive = polarity == EchuckPolarity.Positive };
            }, cancellationToken);

        public Task SetAmplitudeSourceAsync(EchuckSource source, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { AmplitudeSourceInternal = source == EchuckSource.Internal };
            }, cancellationToken);

        public Task SetPolaritySwitchEnabledAsync(bool enabled, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { PolaritySwitchEnabled = enabled };
            }, cancellationToken);

        public Task SetOperatingModeAsync(EchuckOperatingMode mode, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { OperatingMode = mode == EchuckOperatingMode.JohnsenRahbek };
            }, cancellationToken);

        public Task SetCapacitanceRangeAsync(short mode, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { CRange = mode };
            }, cancellationToken);

        public Task SetOffsetValueAsync(short value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { OffsetValue = value };
            }, cancellationToken);

        public Task SetAmplitudeValueAsync(short value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { AmplitudeValue = value };
            }, cancellationToken);

        public Task SetOverCurrentThresholdAsync(double value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { OverCurrent = value };
            }, cancellationToken);

        public Task SetWaferPresentThresholdAsync(double value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { WaferPresentThreshold = value };
            }, cancellationToken);

        public Task SetWaferClampedThresholdAsync(double value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                var s = owner._echuckStates[chuckId];
                s.Snapshot = s.Snapshot with { WaferClampedThreshold = value };
            }, cancellationToken);

        public Task SetCatchedDelayTimeAsync(double value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() => { }, cancellationToken);

        public Task SetReleasedDelayTimeAsync(double value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() => { }, cancellationToken);

        public Task SetCatchedVoltageThresholdAsync(short value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() => { }, cancellationToken);

        public Task SetReleasedVoltageThresholdAsync(short value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() => { }, cancellationToken);
    }

    private sealed class MockPlcBsg(MockPlcController owner) : IPlcBsg
    {
        public Task PrepareAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { Idle = false, Prepared = true };
            }, cancellationToken);

        public Task OpenAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { Idle = false, Opened = true };
            }, cancellationToken);

        public Task CloseAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { Idle = true, Opened = false };
            }, cancellationToken);

        public Task StopAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { Idle = true, Opening = false, Preparing = false, Closing = false };
            }, cancellationToken);

        public Task ResetAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { Error = false };
                owner._bsgConfig = owner._bsgConfig with { ErrorMessage = string.Empty };
            }, cancellationToken);

        public Task StartPumpAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { PumpRunning = true, PumpNormal = true };
            }, cancellationToken);

        public Task StopPumpAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { PumpRunning = false };
            }, cancellationToken);

        public Task SetPumpValveAsync(bool open, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { TankPumpValveOpened = open };
            }, cancellationToken);

        public Task SetVentValveAsync(bool open, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { TankVentValveOpened = open };
            }, cancellationToken);

        public Task SetCoolingValveAsync(bool open, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { CoolingValveOpened = open };
            }, cancellationToken);

        public Task SetCoolingLineValveAsync(bool open, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { CoolingLineValveOpened = open };
            }, cancellationToken);

        public Task SetTankRecipeValueAsync(double value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgState = owner._bsgState with { TankRecipeValue = value };
            }, cancellationToken);

        public Task SetRecipeValueRangeAsync(double value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgConfig = owner._bsgConfig with { RecipeValueRange = value };
            }, cancellationToken);

        public Task SetMinimumThresholdAsync(double value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgConfig = owner._bsgConfig with { MinimumThreshold = value };
            }, cancellationToken);

        public Task SetMaximumThresholdAsync(double value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgConfig = owner._bsgConfig with { MaximumThreshold = value };
            }, cancellationToken);

        public Task SetInflateLeadValueAsync(double value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgConfig = owner._bsgConfig with { InflateLeadValue = value };
            }, cancellationToken);

        public Task SetExhaustLeadValueAsync(double value, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._bsgConfig = owner._bsgConfig with { ExhaustLeadValue = value };
            }, cancellationToken);

        public Task<BsgConfigData> ReadConfigAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() => owner._bsgConfig, cancellationToken);
    }

    private sealed class MockPlcTransfer(MockPlcController owner) : IPlcTransfer
    {
        public Task StartRouteAsync(TransferRoute route, TransferRouteOptions? options = null, CancellationToken cancellationToken = default)
        {
            if (!owner._transferFsms.ContainsKey(route))
                throw new ArgumentOutOfRangeException(nameof(route), route, null);

            return owner.ExecuteConnectedAsync(() =>
            {
                owner._transferFsms[route] = new MotionFsmData { EndOk = true };
            }, cancellationToken);
        }

        public Task StopRouteAsync(TransferRoute route, CancellationToken cancellationToken = default)
        {
            if (!owner._transferFsms.ContainsKey(route))
                throw new ArgumentOutOfRangeException(nameof(route), route, null);

            return owner.ExecuteConnectedAsync(() =>
            {
                owner._transferFsms[route] = new MotionFsmData();
            }, cancellationToken);
        }

        public Task StartAutoTransferAsync(AutoTransferMode mode, CancellationToken cancellationToken = default)
        {
            if (!Enum.IsDefined(mode))
                throw new ArgumentOutOfRangeException(nameof(mode), mode, null);

            return owner.ExecuteConnectedAsync(() => { }, cancellationToken);
        }

        public Task StopAutoTransferAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() => { }, cancellationToken);

        public Task StartMapAsync(RobotSide side, short cassetteType = 1, CancellationToken cancellationToken = default)
        {
            if (!Enum.IsDefined(side))
                throw new ArgumentOutOfRangeException(nameof(side), side, null);

            return owner.ExecuteConnectedAsync(() =>
            {
                if (side == RobotSide.Left)
                    owner._leftMapFsm = new MotionFsmData { EndOk = true };
                else
                    owner._rightMapFsm = new MotionFsmData { EndOk = true };
            }, cancellationToken);
        }

        public Task StopMapAsync(RobotSide side, CancellationToken cancellationToken = default)
        {
            if (!Enum.IsDefined(side))
                throw new ArgumentOutOfRangeException(nameof(side), side, null);

            return owner.ExecuteConnectedAsync(() =>
            {
                if (side == RobotSide.Left)
                    owner._leftMapFsm = new MotionFsmData();
                else
                    owner._rightMapFsm = new MotionFsmData();
            }, cancellationToken);
        }

        public Task StartWaferTwistAsync(bool fromLeft, double angle, CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._waferTwistFsm = new MotionFsmData { EndOk = true };
            }, cancellationToken);

        public Task StopWaferTwistAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                owner._waferTwistFsm = new MotionFsmData();
            }, cancellationToken);

        public Task ClearPlcErrorAsync(CancellationToken cancellationToken = default)
            => owner.ExecuteConnectedAsync(() =>
            {
                foreach (var key in owner._transferFsms.Keys.ToList())
                    owner._transferFsms[key] = new MotionFsmData();

                owner._waferTwistFsm = new MotionFsmData();
                owner._leftMapFsm = new MotionFsmData();
                owner._rightMapFsm = new MotionFsmData();
            }, cancellationToken);
    }
}
