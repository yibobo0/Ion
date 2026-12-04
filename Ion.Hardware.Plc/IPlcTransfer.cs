namespace Ion.Hardware.Plc;

/// <summary>PLC 内置传片、Mapping 与定向状态机的硬件原语控制契约（不含上层工艺/统计业务）。</summary>
public interface IPlcTransfer
{
    Task StartRouteAsync(TransferRoute route, TransferRouteOptions? options = null, CancellationToken cancellationToken = default);
    Task StopRouteAsync(TransferRoute route, CancellationToken cancellationToken = default);
    Task StartAutoTransferAsync(AutoTransferMode mode, CancellationToken cancellationToken = default);
    Task StopAutoTransferAsync(CancellationToken cancellationToken = default);
    Task StartMapAsync(RobotSide side, short cassetteType = 1, CancellationToken cancellationToken = default);
    Task StopMapAsync(RobotSide side, CancellationToken cancellationToken = default);
    Task StartWaferTwistAsync(bool fromLeft, double angle, CancellationToken cancellationToken = default);
    Task StopWaferTwistAsync(CancellationToken cancellationToken = default);
    Task ClearPlcErrorAsync(CancellationToken cancellationToken = default);
}
