using Ion.Hardware.Plc.Models;

namespace Ion.Hardware.Plc;

/// <summary>PLC 托管的单侧机械手控制与参数读取契约。</summary>
public interface IPlcRobot
{
    RobotSide Side { get; }

    Task StartInitAsync(CancellationToken cancellationToken = default);
    Task StopInitAsync(CancellationToken cancellationToken = default);
    Task EnableAsync(CancellationToken cancellationToken = default);
    Task DisableAsync(CancellationToken cancellationToken = default);
    Task SearchOriginAsync(RobotAxis axis, CancellationToken cancellationToken = default);
    Task ReturnOriginAsync(RobotAxis axis, CancellationToken cancellationToken = default);
    Task MoveAbsoluteAsync(RobotAxis axis, double position, CancellationToken cancellationToken = default);
    Task JogAsync(RobotAxis axis, RobotJogDirection direction, CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
    Task ClearErrorAsync(CancellationToken cancellationToken = default);
    Task SendRawCommandAsync(string command, CancellationToken cancellationToken = default);
    Task MoveToPointAsync(ushort pointNumber, CancellationToken cancellationToken = default);
    Task SetPointAsync(ushort pointNumber, double armPosition, double thetaPosition, double zPosition, CancellationToken cancellationToken = default);
    Task SavePointsAsync(CancellationToken cancellationToken = default);
    Task SaveParametersAsync(CancellationToken cancellationToken = default);
    Task SetAxisMotionParameterAsync(RobotAxis axis, RobotMotionParameter parameter, ushort value, CancellationToken cancellationToken = default);
    Task SetPickUpZDistanceAsync(int stationNumber, double distance, CancellationToken cancellationToken = default);

    /// <summary>向 PLC 触发参数查询请求（仅触发 PLC 刷新参数区）。</summary>
    Task RequestParametersAsync(CancellationToken cancellationToken = default);

    /// <summary>按需读取机械手参数块与各工位 Z 轴抬升距离。</summary>
    Task<RobotParametersData> ReadParametersAsync(CancellationToken cancellationToken = default);
}
