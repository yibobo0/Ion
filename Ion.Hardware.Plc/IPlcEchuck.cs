namespace Ion.Hardware.Plc;

/// <summary>PLC 托管的静电吸盘（EChuck A / B）控制契约。</summary>
public interface IPlcEchuck
{
    EchuckId ChuckId { get; }

    Task CatchAsync(CancellationToken cancellationToken = default);
    Task ReleaseAsync(CancellationToken cancellationToken = default);
    Task ResetAsync(CancellationToken cancellationToken = default);
    Task ZeroCapacitanceAsync(CancellationToken cancellationToken = default);
    Task ResetZeroAsync(CancellationToken cancellationToken = default);
    Task SetOffsetEnabledAsync(bool enabled, CancellationToken cancellationToken = default);
    Task SetOffsetSourceAsync(EchuckSource source, CancellationToken cancellationToken = default);
    Task SetOffsetPolarityAsync(EchuckPolarity polarity, CancellationToken cancellationToken = default);
    Task SetAmplitudeSourceAsync(EchuckSource source, CancellationToken cancellationToken = default);
    Task SetPolaritySwitchEnabledAsync(bool enabled, CancellationToken cancellationToken = default);
    Task SetOperatingModeAsync(EchuckOperatingMode mode, CancellationToken cancellationToken = default);
    Task SetCapacitanceRangeAsync(short mode, CancellationToken cancellationToken = default);
    Task SetOffsetValueAsync(short value, CancellationToken cancellationToken = default);
    Task SetAmplitudeValueAsync(short value, CancellationToken cancellationToken = default);
    Task SetOverCurrentThresholdAsync(double value, CancellationToken cancellationToken = default);
    Task SetWaferPresentThresholdAsync(double value, CancellationToken cancellationToken = default);
    Task SetWaferClampedThresholdAsync(double value, CancellationToken cancellationToken = default);
    Task SetCatchedDelayTimeAsync(double value, CancellationToken cancellationToken = default);
    Task SetReleasedDelayTimeAsync(double value, CancellationToken cancellationToken = default);
    Task SetCatchedVoltageThresholdAsync(short value, CancellationToken cancellationToken = default);
    Task SetReleasedVoltageThresholdAsync(short value, CancellationToken cancellationToken = default);
}
