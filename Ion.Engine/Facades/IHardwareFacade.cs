using Ion.Hardware.Core;
using Ion.Hardware.Temperature;

namespace Ion.Engine.Facades;

/// <summary>
/// 暴露给 UI（Module）的硬件受控门面：初始化/下电、温控遥测快照、运行中改配置。
/// 上层只碰这个门面，不直接碰具体驱动。
/// </summary>
public interface IHardwareFacade
{
    /// <summary>已注册设备（含状态），供调试界面展示。</summary>
    IReadOnlyList<IDevice> Devices { get; }

    /// <summary>最新温控快照（UI 轮询）。</summary>
    TemperatureSnapshot? LatestSnapshot { get; }

    /// <summary>初始化并连接全部设备，启动遥测。</summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>暂停采样，断开并重连原设备，成功后恢复采样。</summary>
    Task ReconnectAsync(CancellationToken cancellationToken = default);

    /// <summary>停止遥测并反序下电。</summary>
    Task ShutdownAsync(CancellationToken cancellationToken = default);

    /// <summary>运行中变更温控仪连接配置（断旧连→换参→重连）。</summary>
    Task ReconfigureTemperatureAsync(TemperatureControllerOptions options, CancellationToken cancellationToken = default);
}
