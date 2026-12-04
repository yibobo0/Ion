namespace Ion.Hardware.Plc;

/// <summary>PLC 托管的单个运动轴控制契约。与所属 PLC 共享连接和生命周期。</summary>
public interface IPlcAxis
{
    PlcAxisId AxisId { get; }

    /// <summary>是否支持通过速度表（.arrMotorVelo_cs）设置目标速度。</summary>
    bool SupportsVelocitySetting { get; }

    Task EnableAsync(CancellationToken cancellationToken = default);
    Task DisableAsync(CancellationToken cancellationToken = default);
    Task HomeAsync(CancellationToken cancellationToken = default);
    Task MoveAbsoluteAsync(double position, CancellationToken cancellationToken = default);
    Task MoveRelativeAsync(double distance, CancellationToken cancellationToken = default);
    Task SetVelocityAsync(double velocity, CancellationToken cancellationToken = default);
    Task SetOverrideAsync(double overridePercent, CancellationToken cancellationToken = default);
    Task StartJogForwardAsync(CancellationToken cancellationToken = default);
    Task StopJogForwardAsync(CancellationToken cancellationToken = default);
    Task StartJogBackwardAsync(CancellationToken cancellationToken = default);
    Task StopJogBackwardAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
    Task ResetAlarmAsync(CancellationToken cancellationToken = default);
    Task StartInitAsync(CancellationToken cancellationToken = default);
    Task StopInitAsync(CancellationToken cancellationToken = default);
}
