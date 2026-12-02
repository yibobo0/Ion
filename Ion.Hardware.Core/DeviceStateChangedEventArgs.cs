namespace Ion.Hardware.Core;

/// <summary>设备状态变更事件参数。</summary>
public sealed class DeviceStateChangedEventArgs : EventArgs
{
    public DeviceStateChangedEventArgs(DeviceState previous, DeviceState current, string? reason = null, Exception? error = null)
    {
        Previous = previous;
        Current = current;
        Reason = reason;
        Error = error;
    }

    public DeviceState Previous { get; }
    public DeviceState Current { get; }
    public string? Reason { get; }
    public Exception? Error { get; }
}
