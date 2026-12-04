using Ion.Engine.Telemetry;
using Ion.Engine.Plc;
using Ion.Hardware.Core;
using Ion.Hardware.Temperature;
using Microsoft.Extensions.Logging;

namespace Ion.Engine.Facades;

/// <summary>IHardwareFacade 默认实现。</summary>
public sealed class HardwareFacade : IHardwareFacade
{
    private readonly IHardwareManager _hardwareManager;
    private readonly ITemperatureController _temperatureController;
    private readonly ITemperatureTelemetryService _telemetryService;
    private readonly ILogger<HardwareFacade> _logger;
    private readonly PlcAccessService? _plcAccess;
    private readonly SemaphoreSlim _lifecycle = new(1, 1);
    private bool _initialized;
    private bool _running;
    private bool _shutdown;

    public HardwareFacade(
        IHardwareManager hardwareManager,
        ITemperatureController temperatureController,
        ITemperatureTelemetryService telemetryService,
        ILogger<HardwareFacade> logger,
        PlcAccessService? plcAccess = null)
    {
        _hardwareManager = hardwareManager;
        _temperatureController = temperatureController;
        _telemetryService = telemetryService;
        _logger = logger;
        _plcAccess = plcAccess;

        // 注册进管理器，使 Devices 在初始化前即可枚举（调试界面可看到未初始化状态）
        _hardwareManager.Register(_temperatureController);
        if (plcAccess?.Controller is { } plc) _hardwareManager.Register(plc, order: 1);
    }

    public IReadOnlyList<IDevice> Devices => _hardwareManager.Devices;

    public TemperatureSnapshot? LatestSnapshot => _telemetryService.LatestSnapshot;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_shutdown, this);
            if (_running) return;
            if (_initialized)
            {
                await ReconnectCoreAsync(cancellationToken).ConfigureAwait(false);
                return;
            }
            _logger.LogInformation("硬件初始化开始");
            try
            {
            await _hardwareManager.InitializeAllAsync(cancellationToken).ConfigureAwait(false);
            _initialized = true;
            StartSampling();
            _logger.LogInformation("硬件初始化完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "硬件初始化失败");
                await ShutdownCoreAsync().ConfigureAwait(false);
                throw;
            }
        }
        finally { _lifecycle.Release(); }
    }

    public async Task ReconnectAsync(CancellationToken cancellationToken = default)
    {
        await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_shutdown, this);
            if (!_initialized) throw new InvalidOperationException("硬件尚未初始化。");
            await ReconnectCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally { _lifecycle.Release(); }
    }

    private async Task ReconnectCoreAsync(CancellationToken cancellationToken)
    {
        await StopSamplingAsync().ConfigureAwait(false);
        await _hardwareManager.ReconnectAllAsync(cancellationToken).ConfigureAwait(false);
        StartSampling();
    }

    private void StartSampling()
    {
        _telemetryService.Start();
        _plcAccess?.Start();
        _running = true;
    }

    private Task StopSamplingAsync()
    {
        _running = false;
        return Task.WhenAll(_plcAccess?.StopAsync() ?? Task.CompletedTask, _telemetryService.StopAsync());
    }

    public async Task ShutdownAsync(CancellationToken cancellationToken = default)
    {
        await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_shutdown) await ShutdownCoreAsync().ConfigureAwait(false);
        }
        finally { _lifecycle.Release(); }
    }

    private async Task ShutdownCoreAsync()
    {
        _shutdown = true;
        _logger.LogInformation("硬件下电开始");
        try { await StopSamplingAsync().ConfigureAwait(false); }
        finally { await _hardwareManager.ShutdownAsync().ConfigureAwait(false); }
        _logger.LogInformation("硬件下电完成");
    }

    public async Task ReconfigureTemperatureAsync(TemperatureControllerOptions options, CancellationToken cancellationToken = default)
    {
        await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_shutdown, this);
            await _temperatureController.ApplyConfigurationAsync(options, cancellationToken).ConfigureAwait(false);
        }
        finally { _lifecycle.Release(); }
    }
}
