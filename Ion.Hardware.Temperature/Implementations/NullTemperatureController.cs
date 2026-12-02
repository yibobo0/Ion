using Ion.Hardware.Core;

namespace Ion.Hardware.Temperature.Implementations;

/// <summary>未启用温控仪时的空实现：始终可用、无副作用，保证脱机可编译可运行。</summary>
public sealed class NullTemperatureController : DeviceBase, ITemperatureController
{
    private readonly IReadOnlyList<TemperatureChannel> _channels;
    private TemperatureControllerOptions _options;

    public NullTemperatureController() : base("温控仪(未启用)")
    {
        _options = new TemperatureControllerOptions { IsEnable = false, Driver = "Null" };
        _channels = Enumerable.Range(0, 3).Select(_ => new TemperatureChannel()).ToArray();
    }

    public int ChannelCount => _channels.Count;

    public TemperatureControllerOptions Options => _options;

    protected override Task InitializeCoreAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected override Task ConnectCoreAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected override Task DisconnectCoreAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<TemperatureSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new TemperatureSnapshot(DateTimeOffset.Now, _channels));

    public Task ApplyConfigurationAsync(TemperatureControllerOptions options, CancellationToken cancellationToken = default)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        return Task.CompletedTask;
    }

    public Task SetSetpointAsync(int channel, decimal celsius, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task SetPidAsync(int channel, PidParameters pid, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task SetOutputLimitsAsync(int channel, decimal lowPercent, decimal highPercent, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task SetChannelEnabledAsync(int channel, bool enabled, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task SetAutoTuneAsync(int channel, bool enabled, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
