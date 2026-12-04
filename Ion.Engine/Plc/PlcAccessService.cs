using Ion.Hardware.Plc;
using Ion.Hardware.Plc.Models;
using Microsoft.Extensions.Logging;

namespace Ion.Engine.Plc;

/// <summary>由硬件门面启停，共享一个 PLC 驱动与最新完整快照，并为全量部件命令提供会话与串行化保护。</summary>
public sealed class PlcAccessService : IPlcSnapshotSource, IPlcCommands
{
    private readonly ILogger<PlcAccessService> _logger;
    private readonly TimeSpan _interval;
    private readonly object _sessionLock = new();
    private readonly SemaphoreSlim _commandGate = new(1, 1);

    private readonly Dictionary<PlcAxisId, IPlcAxis> _axes;
    private readonly Dictionary<RobotSide, IPlcRobot> _robots;
    private readonly Dictionary<EchuckId, IPlcEchuck> _echucks;

    private CancellationTokenSource? _session;
    private Task _polling = Task.CompletedTask;
    private PlcSnapshot? _latest;

    public PlcAccessService(IPlcController? controller, ILogger<PlcAccessService> logger, TimeSpan? interval = null)
    {
        Controller = controller;
        _logger = logger;
        _interval = interval ?? TimeSpan.FromMilliseconds(200);
        if (_interval <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(interval));

        _axes = Enum.GetValues<PlcAxisId>().ToDictionary(id => id, id => (IPlcAxis)new GuardedPlcAxis(this, id));
        _robots = Enum.GetValues<RobotSide>().ToDictionary(side => side, side => (IPlcRobot)new GuardedPlcRobot(this, side));
        _echucks = Enum.GetValues<EchuckId>().ToDictionary(id => id, id => (IPlcEchuck)new GuardedPlcEchuck(this, id));
        Bsg = new GuardedPlcBsg(this);
        Transfer = new GuardedPlcTransfer(this);
    }

    internal IPlcController? Controller { get; }

    public PlcSnapshot? LatestSnapshot => Volatile.Read(ref _latest);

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

    internal void Start()
    {
        if (Controller is null) return;
        lock (_sessionLock)
        {
            if (_session is not null) return;
            _session = new CancellationTokenSource();
            CancellationToken token = _session.Token;
            _polling = Task.Run(() => PollAsync(Controller, token));
        }
    }

    internal async Task StopAsync()
    {
        CancellationTokenSource? session;
        lock (_sessionLock)
        {
            session = _session;
            _session = null;
            Volatile.Write(ref _latest, null);
        }

        if (session is null) return;
        using (session)
        {
            await session.CancelAsync().ConfigureAwait(false);
            await _polling.ConfigureAwait(false);
            // 等待已进入驱动的命令退出，再允许门面断开连接。
            await _commandGate.WaitAsync().ConfigureAwait(false);
            _commandGate.Release();
        }
    }

    public Task RequestRobotParametersAsync(RobotSide side, CancellationToken cancellationToken = default)
        => GetRobot(side).RequestParametersAsync(cancellationToken);

    private async Task ExecuteCommandAsync(Func<IPlcController, CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        IPlcController controller = Controller ?? throw new InvalidOperationException("PLC 未启用。");
        CancellationTokenSource linked = CreateLinkedSessionToken(cancellationToken);

        using (linked)
        {
            await _commandGate.WaitAsync(linked.Token).ConfigureAwait(false);
            try
            {
                linked.Token.ThrowIfCancellationRequested();
                await action(controller, linked.Token).ConfigureAwait(false);
            }
            finally { _commandGate.Release(); }
        }
    }

    private async Task<T> ExecuteCommandAsync<T>(Func<IPlcController, CancellationToken, Task<T>> action, CancellationToken cancellationToken)
    {
        IPlcController controller = Controller ?? throw new InvalidOperationException("PLC 未启用。");
        CancellationTokenSource linked = CreateLinkedSessionToken(cancellationToken);

        using (linked)
        {
            await _commandGate.WaitAsync(linked.Token).ConfigureAwait(false);
            try
            {
                linked.Token.ThrowIfCancellationRequested();
                return await action(controller, linked.Token).ConfigureAwait(false);
            }
            finally { _commandGate.Release(); }
        }
    }

    private CancellationTokenSource CreateLinkedSessionToken(CancellationToken cancellationToken)
    {
        lock (_sessionLock)
        {
            if (_session is null) throw new InvalidOperationException("PLC 未连接。");
            return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _session.Token);
        }
    }

    private async Task PollAsync(IPlcController controller, CancellationToken token)
    {
        bool readFailed = false;
        try
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    PlcSnapshot sample = await controller.ReadSnapshotAsync(token).ConfigureAwait(false);
                    lock (_sessionLock)
                    {
                        if (_session is not null) Volatile.Write(ref _latest, sample);
                    }
                    readFailed = false;
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    Volatile.Write(ref _latest, null);
                    if (!readFailed) _logger.LogWarning(ex, "PLC 快照读取失败");
                    readFailed = true;
                }
                await Task.Delay(_interval, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private sealed class GuardedPlcAxis(PlcAccessService service, PlcAxisId axisId) : IPlcAxis
    {
        public PlcAxisId AxisId => axisId;

        public bool SupportsVelocitySetting => service.Controller?.GetAxis(axisId).SupportsVelocitySetting ?? false;

        public Task EnableAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).EnableAsync(t), ct);

        public Task DisableAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).DisableAsync(t), ct);

        public Task HomeAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).HomeAsync(t), ct);

        public Task MoveAbsoluteAsync(double position, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).MoveAbsoluteAsync(position, t), ct);

        public Task MoveRelativeAsync(double distance, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).MoveRelativeAsync(distance, t), ct);

        public Task SetVelocityAsync(double velocity, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).SetVelocityAsync(velocity, t), ct);

        public Task SetOverrideAsync(double overridePercent, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).SetOverrideAsync(overridePercent, t), ct);

        public Task StartJogForwardAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).StartJogForwardAsync(t), ct);

        public Task StopJogForwardAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).StopJogForwardAsync(t), ct);

        public Task StartJogBackwardAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).StartJogBackwardAsync(t), ct);

        public Task StopJogBackwardAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).StopJogBackwardAsync(t), ct);

        public Task StopAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).StopAsync(t), ct);

        public Task ResetAlarmAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).ResetAlarmAsync(t), ct);

        public Task StartInitAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).StartInitAsync(t), ct);

        public Task StopInitAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetAxis(axisId).StopInitAsync(t), ct);
    }

    private sealed class GuardedPlcRobot(PlcAccessService service, RobotSide side) : IPlcRobot
    {
        public RobotSide Side => side;

        public Task StartInitAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).StartInitAsync(t), ct);

        public Task StopInitAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).StopInitAsync(t), ct);

        public Task EnableAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).EnableAsync(t), ct);

        public Task DisableAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).DisableAsync(t), ct);

        public Task SearchOriginAsync(RobotAxis axis, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).SearchOriginAsync(axis, t), ct);

        public Task ReturnOriginAsync(RobotAxis axis, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).ReturnOriginAsync(axis, t), ct);

        public Task MoveAbsoluteAsync(RobotAxis axis, double position, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).MoveAbsoluteAsync(axis, position, t), ct);

        public Task JogAsync(RobotAxis axis, RobotJogDirection direction, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).JogAsync(axis, direction, t), ct);

        public Task StopAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).StopAsync(t), ct);

        public Task ClearErrorAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).ClearErrorAsync(t), ct);

        public Task SendRawCommandAsync(string command, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).SendRawCommandAsync(command, t), ct);

        public Task MoveToPointAsync(ushort pointNumber, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).MoveToPointAsync(pointNumber, t), ct);

        public Task SetPointAsync(ushort pointNumber, double armPosition, double thetaPosition, double zPosition, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).SetPointAsync(pointNumber, armPosition, thetaPosition, zPosition, t), ct);

        public Task SavePointsAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).SavePointsAsync(t), ct);

        public Task SaveParametersAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).SaveParametersAsync(t), ct);

        public Task SetAxisMotionParameterAsync(RobotAxis axis, RobotMotionParameter parameter, ushort value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).SetAxisMotionParameterAsync(axis, parameter, value, t), ct);

        public Task SetPickUpZDistanceAsync(int stationNumber, double distance, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).SetPickUpZDistanceAsync(stationNumber, distance, t), ct);

        public Task RequestParametersAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).RequestParametersAsync(t), ct);

        public Task<RobotParametersData> ReadParametersAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetRobot(side).ReadParametersAsync(t), ct);
    }

    private sealed class GuardedPlcEchuck(PlcAccessService service, EchuckId chuckId) : IPlcEchuck
    {
        public EchuckId ChuckId => chuckId;

        public Task CatchAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).CatchAsync(t), ct);

        public Task ReleaseAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).ReleaseAsync(t), ct);

        public Task ResetAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).ResetAsync(t), ct);

        public Task ZeroCapacitanceAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).ZeroCapacitanceAsync(t), ct);

        public Task ResetZeroAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).ResetZeroAsync(t), ct);

        public Task SetOffsetEnabledAsync(bool enabled, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetOffsetEnabledAsync(enabled, t), ct);

        public Task SetOffsetSourceAsync(EchuckSource source, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetOffsetSourceAsync(source, t), ct);

        public Task SetOffsetPolarityAsync(EchuckPolarity polarity, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetOffsetPolarityAsync(polarity, t), ct);

        public Task SetAmplitudeSourceAsync(EchuckSource source, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetAmplitudeSourceAsync(source, t), ct);

        public Task SetPolaritySwitchEnabledAsync(bool enabled, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetPolaritySwitchEnabledAsync(enabled, t), ct);

        public Task SetOperatingModeAsync(EchuckOperatingMode mode, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetOperatingModeAsync(mode, t), ct);

        public Task SetCapacitanceRangeAsync(short mode, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetCapacitanceRangeAsync(mode, t), ct);

        public Task SetOffsetValueAsync(short value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetOffsetValueAsync(value, t), ct);

        public Task SetAmplitudeValueAsync(short value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetAmplitudeValueAsync(value, t), ct);

        public Task SetOverCurrentThresholdAsync(double value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetOverCurrentThresholdAsync(value, t), ct);

        public Task SetWaferPresentThresholdAsync(double value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetWaferPresentThresholdAsync(value, t), ct);

        public Task SetWaferClampedThresholdAsync(double value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetWaferClampedThresholdAsync(value, t), ct);

        public Task SetCatchedDelayTimeAsync(double value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetCatchedDelayTimeAsync(value, t), ct);

        public Task SetReleasedDelayTimeAsync(double value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetReleasedDelayTimeAsync(value, t), ct);

        public Task SetCatchedVoltageThresholdAsync(short value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetCatchedVoltageThresholdAsync(value, t), ct);

        public Task SetReleasedVoltageThresholdAsync(short value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.GetEchuck(chuckId).SetReleasedVoltageThresholdAsync(value, t), ct);
    }

    private sealed class GuardedPlcBsg(PlcAccessService service) : IPlcBsg
    {
        public Task PrepareAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.PrepareAsync(t), ct);

        public Task OpenAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.OpenAsync(t), ct);

        public Task CloseAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.CloseAsync(t), ct);

        public Task StopAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.StopAsync(t), ct);

        public Task ResetAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.ResetAsync(t), ct);

        public Task StartPumpAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.StartPumpAsync(t), ct);

        public Task StopPumpAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.StopPumpAsync(t), ct);

        public Task SetPumpValveAsync(bool open, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.SetPumpValveAsync(open, t), ct);

        public Task SetVentValveAsync(bool open, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.SetVentValveAsync(open, t), ct);

        public Task SetCoolingValveAsync(bool open, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.SetCoolingValveAsync(open, t), ct);

        public Task SetCoolingLineValveAsync(bool open, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.SetCoolingLineValveAsync(open, t), ct);

        public Task SetTankRecipeValueAsync(double value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.SetTankRecipeValueAsync(value, t), ct);

        public Task SetRecipeValueRangeAsync(double value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.SetRecipeValueRangeAsync(value, t), ct);

        public Task SetMinimumThresholdAsync(double value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.SetMinimumThresholdAsync(value, t), ct);

        public Task SetMaximumThresholdAsync(double value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.SetMaximumThresholdAsync(value, t), ct);

        public Task SetInflateLeadValueAsync(double value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.SetInflateLeadValueAsync(value, t), ct);

        public Task SetExhaustLeadValueAsync(double value, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.SetExhaustLeadValueAsync(value, t), ct);

        public Task<BsgConfigData> ReadConfigAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Bsg.ReadConfigAsync(t), ct);
    }

    private sealed class GuardedPlcTransfer(PlcAccessService service) : IPlcTransfer
    {
        public Task StartRouteAsync(TransferRoute route, TransferRouteOptions? options = null, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Transfer.StartRouteAsync(route, options, t), ct);

        public Task StopRouteAsync(TransferRoute route, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Transfer.StopRouteAsync(route, t), ct);

        public Task StartAutoTransferAsync(AutoTransferMode mode, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Transfer.StartAutoTransferAsync(mode, t), ct);

        public Task StopAutoTransferAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Transfer.StopAutoTransferAsync(t), ct);

        public Task StartMapAsync(RobotSide side, short cassetteType = 1, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Transfer.StartMapAsync(side, cassetteType, t), ct);

        public Task StopMapAsync(RobotSide side, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Transfer.StopMapAsync(side, t), ct);

        public Task StartWaferTwistAsync(bool fromLeft, double angle, CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Transfer.StartWaferTwistAsync(fromLeft, angle, t), ct);

        public Task StopWaferTwistAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Transfer.StopWaferTwistAsync(t), ct);

        public Task ClearPlcErrorAsync(CancellationToken ct = default)
            => service.ExecuteCommandAsync((c, t) => c.Transfer.ClearPlcErrorAsync(t), ct);
    }
}
