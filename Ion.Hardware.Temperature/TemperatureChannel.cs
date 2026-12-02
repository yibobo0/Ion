namespace Ion.Hardware.Temperature;

/// <summary>单个温控通道的只读快照（物理单位，纯 POCO，无 UI 依赖）。</summary>
public sealed record TemperatureChannel
{
    /// <summary>实测温度，°C。</summary>
    public decimal TemperatureCelsius { get; init; }

    /// <summary>设定温度，°C。</summary>
    public decimal SetpointCelsius { get; init; }

    /// <summary>输出功率，%。</summary>
    public decimal OutputPercent { get; init; }

    /// <summary>通道是否处于控制模式（使能）。</summary>
    public bool IsEnabled { get; init; }

    /// <summary>是否正在自动整定（AT）。</summary>
    public bool IsAutoTuning { get; init; }

    /// <summary>原始模式码（厂商定义，保留用于诊断：1=监视器，3=控制）。</summary>
    public int Mode { get; init; }

    /// <summary>PID 参数。</summary>
    public PidParameters Pid { get; init; }

    /// <summary>输出限幅上限，%。</summary>
    public decimal OutputUpperPercent { get; init; }

    /// <summary>输出限幅下限，%。</summary>
    public decimal OutputLowerPercent { get; init; }

    /// <summary>设定温度上限，°C。</summary>
    public decimal SetpointUpperCelsius { get; init; }
}
