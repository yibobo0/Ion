using Ion.Engine.Telemetry;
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

    public HardwareFacade(
        IHardwareManager hardwareManager,
        ITemperatureController temperatureController,
        ITemperatureTelemetryService telemetryService,
        ILogger<HardwareFacade> logger)
    {
        _hardwareManager = hardwareManager;
        _temperatureController = temperatureController;
        _telemetryService = telemetryService;
        _logger = logger;

        // 注册进管理器，使 Devices 在初始化前即可枚举（调试界面可看到未初始化状态）
        _hardwareManager.Register(_temperatureController);
    }

    public IReadOnlyList<IDevice> Devices => _hardwareManager.Devices;

    public TemperatureSnapshot? LatestSnapshot => _telemetryService.LatestSnapshot;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("硬件初始化开始");
        try
        {
            await _hardwareManager.InitializeAllAsync(cancellationToken).ConfigureAwait(false);
            _telemetryService.Start();
            _logger.LogInformation("硬件初始化完成");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "硬件初始化失败");
            throw;
        }
    }

    public async Task ShutdownAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("硬件下电开始");
        _telemetryService.Stop();
        await _hardwareManager.ShutdownAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("硬件下电完成");
    }

    public Task ReconfigureTemperatureAsync(TemperatureControllerOptions options, CancellationToken cancellationToken = default)
        => _temperatureController.ApplyConfigurationAsync(options, cancellationToken);
}
