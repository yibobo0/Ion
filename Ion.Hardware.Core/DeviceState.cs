namespace Ion.Hardware.Core;

/// <summary>
/// 设备生命周期状态。状态只能由 <see cref="DeviceBase"/> 统一流转并上抛 StateChanged 事件，
/// 严禁硬件驱动或业务代码直接修改。
/// </summary>
public enum DeviceState
{
    /// <summary>未初始化。</summary>
    Uninitialized = 0,

    /// <summary>已初始化（配置已校验、资源已分配），但尚未连接。</summary>
    Initialized = 1,

    /// <summary>已连接，可正常收发。</summary>
    Connected = 2,

    /// <summary>已断开（主动断开或断线后被标记）。</summary>
    Disconnected = 3,

    /// <summary>故障（连续通信失败等），需复位后重连。</summary>
    Faulted = 4,

    /// <summary>已释放。</summary>
    Disposed = 5,
}
