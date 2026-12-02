namespace Ion.Hardware.Temperature;

/// <summary>
/// 温控仪配置 POCO（由 appsettings.json 的 "Hardware:TemperatureController" 段绑定）。
/// 不可变；运行时改配置 = 构造一份新实例并调用 ApplyConfigurationAsync。
/// </summary>
public sealed record TemperatureControllerOptions
{
    public bool IsEnable { get; init; } = true;

    /// <summary>驱动名：ZTIO / Mock。</summary>
    public string Driver { get; init; } = "Mock";

    public string PortName { get; init; } = "COM3";

    public int BaudRate { get; init; } = 19200;

    /// <summary>数据位/校验/停止位，如 "8N1"。</summary>
    public string ParityStopBitsDataBits { get; init; } = "8N1";

    public int SlaveNumber { get; init; } = 1;

    public int ChannelCount { get; init; } = 3;
}
