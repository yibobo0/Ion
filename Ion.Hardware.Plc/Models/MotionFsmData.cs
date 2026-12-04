namespace Ion.Hardware.Plc.Models;

/// <summary>PLC 运动/传片/初始化状态机反馈（7 字节布局）。</summary>
public sealed record MotionFsmData
{
    public int ErrorId { get; init; }
    public bool Running { get; init; }
    public bool EndOk { get; init; }
    public bool EndError { get; init; }
}
