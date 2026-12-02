using Ion.Hardware.Core;

namespace Ion.Hardware.Temperature;

/// <summary>
/// 温控仪品类抽象（物理单位、零 UI、零 Ion.Engine 依赖）。
/// 遥测采用拉取式（ReadSnapshotAsync），低频状态变化走 IDevice.StateChanged。
/// </summary>
public interface ITemperatureController : IDevice
{
    int ChannelCount { get; }

    /// <summary>当前生效配置（只读）。</summary>
    TemperatureControllerOptions Options { get; }

    /// <summary>读取全通道快照。通信失败抛 <see cref="DeviceCommunicationException"/>。</summary>
    Task<TemperatureSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default);

    /// <summary>运行中变更连接配置：断开旧连接 → 交换生效配置 → 重建传输 → 重连。</summary>
    Task ApplyConfigurationAsync(TemperatureControllerOptions options, CancellationToken cancellationToken = default);

    /// <summary>设置通道设定温度（°C）。</summary>
    Task SetSetpointAsync(int channel, decimal celsius, CancellationToken cancellationToken = default);

    /// <summary>设置通道 PID 参数。</summary>
    Task SetPidAsync(int channel, PidParameters pid, CancellationToken cancellationToken = default);

    /// <summary>设置输出限幅（%）。</summary>
    Task SetOutputLimitsAsync(int channel, decimal lowPercent, decimal highPercent, CancellationToken cancellationToken = default);

    /// <summary>使能/关闭通道控制。</summary>
    Task SetChannelEnabledAsync(int channel, bool enabled, CancellationToken cancellationToken = default);

    /// <summary>启动/停止自动整定（AT）。</summary>
    Task SetAutoTuneAsync(int channel, bool enabled, CancellationToken cancellationToken = default);
}
