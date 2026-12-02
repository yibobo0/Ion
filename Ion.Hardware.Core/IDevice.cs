namespace Ion.Hardware.Core;

/// <summary>
/// 所有硬件设备的统一生命周期契约。实现必须无 UI、无 Ion.Engine 依赖。
/// 配置通过构造函数注入强类型 POCO，生命周期方法保持全品类统一签名。
/// </summary>
public interface IDevice : IAsyncDisposable
{
    /// <summary>设备显示名称（用于初始化进度、日志与诊断）。</summary>
    string Name { get; }

    /// <summary>当前状态。</summary>
    DeviceState State { get; }

    /// <summary>状态变化事件（低频：连接/断开/故障），供 AlarmManager 订阅。</summary>
    event EventHandler<DeviceStateChangedEventArgs>? StateChanged;

    /// <summary>初始化：校验配置、分配资源。不建立通信。</summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>建立通信连接（串口/网口等）。</summary>
    Task ConnectAsync(CancellationToken cancellationToken = default);

    /// <summary>断开通信连接。</summary>
    Task DisconnectAsync(CancellationToken cancellationToken = default);

    /// <summary>复位设备（消除故障态/重试连接）。</summary>
    Task ResetAsync(CancellationToken cancellationToken = default);
}
