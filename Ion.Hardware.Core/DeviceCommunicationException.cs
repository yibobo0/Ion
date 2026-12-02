namespace Ion.Hardware.Core;

/// <summary>
/// 设备通信异常（串口/网络读写超时、CRC 校验失败、从机无响应等）。
/// 驱动在通信失败时抛出，由上层（Ion.Engine）统一判定断线与重连。
/// </summary>
public class DeviceCommunicationException : Exception
{
    public DeviceCommunicationException() { }

    public DeviceCommunicationException(string message) : base(message) { }

    public DeviceCommunicationException(string message, Exception innerException) : base(message, innerException) { }
}
