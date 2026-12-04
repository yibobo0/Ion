using Ion.Hardware.Core;

namespace Ion.Hardware.Temperature;

/// <summary>温控仪全通道一次性只读快照。</summary>
public readonly record struct TemperatureSnapshot(
    DateTimeOffset Timestamp,
    IReadOnlyList<TemperatureChannel> Channels) : ISnapshot;
