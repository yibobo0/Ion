using Ion.Hardware.Core;
using Ion.Hardware.Temperature;
using Microsoft.Extensions.Logging;

namespace Ion.Hardware.Temperature.Mock;

/// <summary>温控仪 Mock：模拟升温曲线与噪声，支持断线/故障注入，保证脱机跑通全流程。</summary>
public sealed class MockTemperatureController : DeviceBase, ITemperatureController
{
    private readonly ILogger<MockTemperatureController> _logger;
    private readonly Random _random = new();
    private readonly decimal[] _temperature;
    private readonly decimal[] _setpoint;
    private readonly bool[] _enabled;
    private readonly bool[] _autoTuning;
    private TemperatureControllerOptions _options;
    private volatile bool _injectFault;
    private double _faultProbability;

    public MockTemperatureController(TemperatureControllerOptions options, ILogger<MockTemperatureController> logger)
        : base("温控仪(Mock)", logger)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        int n = Math.Max(1, options.ChannelCount);
        _temperature = new decimal[n];
        _setpoint = Enumerable.Repeat(25m, n).ToArray();
        _enabled = new bool[n];
        _autoTuning = new bool[n];
    }

    public int ChannelCount => _temperature.Length;

    public TemperatureControllerOptions Options => _options;

    /// <summary>故障注入概率（0~1），用于测试断线恢复。</summary>
    public double FaultProbability
    {
        get => _faultProbability;
        set => _faultProbability = Math.Clamp(value, 0, 1);
    }

    /// <summary>强制注入一次通信故障（下次读抛出）。</summary>
    public void InjectFault() => _injectFault = true;

    protected override Task InitializeCoreAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected override async Task ConnectCoreAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(100, cancellationToken).ConfigureAwait(false); // 模拟连接耗时
    }

    protected override Task DisconnectCoreAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<TemperatureSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default)
        => RunExclusiveAsync(ReadSnapshotCoreAsync, cancellationToken);

    private Task<TemperatureSnapshot> ReadSnapshotCoreAsync(CancellationToken cancellationToken)
    {
        if (_injectFault || _random.NextDouble() < _faultProbability)
        {
            _injectFault = false;
            var fault = new DeviceCommunicationException("Mock 注入的通信故障");
            ReportCommunicationFailure(fault);
            throw fault;
        }

        var channels = new TemperatureChannel[ChannelCount];
        for (int ch = 0; ch < ChannelCount; ch++)
        {
            decimal target = _enabled[ch] ? _setpoint[ch] : 25m;
            _temperature[ch] += (target - _temperature[ch]) * 0.05m + ((decimal)_random.NextDouble() - 0.5m) * 0.2m;

            channels[ch] = new TemperatureChannel
            {
                TemperatureCelsius = Math.Round(_temperature[ch], 1),
                SetpointCelsius = _setpoint[ch],
                OutputPercent = _enabled[ch] ? Math.Clamp(Math.Abs(target - _temperature[ch]) * 5m, 0m, 100m) : 0m,
                IsEnabled = _enabled[ch],
                IsAutoTuning = _autoTuning[ch],
                Mode = _enabled[ch] ? 3 : 1,
                Pid = new PidParameters(10m, 60, 10),
                OutputUpperPercent = 100m,
                OutputLowerPercent = 0m,
                SetpointUpperCelsius = 400m,
            };
        }

        ReportCommunicationSuccess();
        return Task.FromResult(new TemperatureSnapshot(DateTimeOffset.Now, channels));
    }

    public Task ApplyConfigurationAsync(TemperatureControllerOptions options, CancellationToken cancellationToken = default)
    {
        if (options is null) throw new ArgumentNullException(nameof(options));
        return RunExclusiveAsync(_ =>
        {
            _options = options;
            _logger.LogInformation("温控仪 Mock 配置已更新");
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public Task SetSetpointAsync(int channel, decimal celsius, CancellationToken cancellationToken = default)
        => RunExclusiveAsync(_ => { EnsureChannel(channel); _setpoint[channel] = celsius; return Task.CompletedTask; }, cancellationToken);

    public Task SetPidAsync(int channel, PidParameters pid, CancellationToken cancellationToken = default)
        => RunExclusiveAsync(_ => { EnsureChannel(channel); return Task.CompletedTask; }, cancellationToken);

    public Task SetOutputLimitsAsync(int channel, decimal lowPercent, decimal highPercent, CancellationToken cancellationToken = default)
        => RunExclusiveAsync(_ => { EnsureChannel(channel); return Task.CompletedTask; }, cancellationToken);

    public Task SetChannelEnabledAsync(int channel, bool enabled, CancellationToken cancellationToken = default)
        => RunExclusiveAsync(_ => { EnsureChannel(channel); _enabled[channel] = enabled; return Task.CompletedTask; }, cancellationToken);

    public Task SetAutoTuneAsync(int channel, bool enabled, CancellationToken cancellationToken = default)
        => RunExclusiveAsync(_ => { EnsureChannel(channel); _autoTuning[channel] = enabled; return Task.CompletedTask; }, cancellationToken);

    private void EnsureChannel(int channel)
    {
        if (channel < 0 || channel >= ChannelCount)
            throw new ArgumentOutOfRangeException(nameof(channel));
    }
}
