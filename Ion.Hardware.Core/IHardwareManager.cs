namespace Ion.Hardware.Core;

/// <summary>
/// 硬件管理器：按依赖顺序初始化/连接所有设备，安全下电时反序断开释放。
/// 由组合根（Ion.Shell）负责把设备实例按顺序注册进来。
/// </summary>
public interface IHardwareManager
{
    /// <summary>已注册的设备（按初始化顺序）。</summary>
    IReadOnlyList<IDevice> Devices { get; }

    /// <summary>注册一个设备。order 越小越先初始化、越晚下电。</summary>
    void Register(IDevice device, int order = 0);

    /// <summary>按顺序执行 InitializeAsync → ConnectAsync。</summary>
    Task InitializeAllAsync(CancellationToken cancellationToken = default);

    /// <summary>反序断开后顺序重连，保留已初始化的设备实例。</summary>
    Task ReconnectAllAsync(CancellationToken cancellationToken = default);

    /// <summary>反序执行 DisconnectAsync → DisposeAsync。</summary>
    Task ShutdownAsync(CancellationToken cancellationToken = default);
}
