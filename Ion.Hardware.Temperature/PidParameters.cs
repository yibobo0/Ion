namespace Ion.Hardware.Temperature;

/// <summary>PID 参数（物理单位）。</summary>
public readonly record struct PidParameters(
    decimal RatioBandCelsius,
    int IntegralSeconds,
    int DerivativeSeconds);
