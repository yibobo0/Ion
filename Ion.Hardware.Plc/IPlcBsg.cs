namespace Ion.Hardware.Plc;

/// <summary>BSG 配置标量参数与错误文本（按需读取）。</summary>
public sealed record BsgConfigData
{
    public double RecipeValueRange { get; init; }
    public double MinimumThreshold { get; init; }
    public double MaximumThreshold { get; init; }
    public double InflateLeadValue { get; init; }
    public double ExhaustLeadValue { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
}

/// <summary>PLC 托管的 BSG（背冷气路）控制契约。</summary>
public interface IPlcBsg
{
    Task PrepareAsync(CancellationToken cancellationToken = default);
    Task OpenAsync(CancellationToken cancellationToken = default);
    Task CloseAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
    Task ResetAsync(CancellationToken cancellationToken = default);
    Task StartPumpAsync(CancellationToken cancellationToken = default);
    Task StopPumpAsync(CancellationToken cancellationToken = default);
    Task SetPumpValveAsync(bool open, CancellationToken cancellationToken = default);
    Task SetVentValveAsync(bool open, CancellationToken cancellationToken = default);
    Task SetCoolingValveAsync(bool open, CancellationToken cancellationToken = default);
    Task SetCoolingLineValveAsync(bool open, CancellationToken cancellationToken = default);
    Task SetTankRecipeValueAsync(double value, CancellationToken cancellationToken = default);
    Task SetRecipeValueRangeAsync(double value, CancellationToken cancellationToken = default);
    Task SetMinimumThresholdAsync(double value, CancellationToken cancellationToken = default);
    Task SetMaximumThresholdAsync(double value, CancellationToken cancellationToken = default);
    Task SetInflateLeadValueAsync(double value, CancellationToken cancellationToken = default);
    Task SetExhaustLeadValueAsync(double value, CancellationToken cancellationToken = default);

    /// <summary>按需读取 BSG 配置参数标量与错误文本。</summary>
    Task<BsgConfigData> ReadConfigAsync(CancellationToken cancellationToken = default);
}
