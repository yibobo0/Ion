using Ion.Core.Entities;
using Ion.Engine.Pipeline;
using Ion.Hardware.Core;
using Ion.Hardware.Temperature;
using Microsoft.Extensions.Logging;

namespace Ion.Engine.Telemetry;

/// <summary>
/// 温控遥测循环：按固定节拍拉取 ITemperatureController.ReadSnapshotAsync，
/// 更新内存只读快照并把每条通道采样投递给 TelemetryPipeline。
/// 严禁在毫秒级循环里发事件聚合器——UI 侧轮询 LatestSnapshot。
/// </summary>
public sealed class TemperatureTelemetryService : ITemperatureTelemetryService
{
    private readonly ITemperatureController _controller;
    private readonly TelemetryPipeline _pipeline;
    private readonly ILogger<TemperatureTelemetryService> _logger;
    private readonly TimeSpan _interval;
    private CancellationTokenSource? _cts;
    private Task? _loopTask;
    private readonly object _latestLock = new();
    private TemperatureSnapshot? _latest;

    public TemperatureTelemetryService(
        ITemperatureController controller,
        TelemetryPipeline pipeline,
        ILogger<TemperatureTelemetryService> logger,
        TimeSpan? interval = null)
    {
        _controller = controller;
        _pipeline = pipeline;
        _logger = logger;
        _interval = interval ?? TimeSpan.FromMilliseconds(100);
    }

    public TemperatureSnapshot? LatestSnapshot
    {
        get { lock (_latestLock) return _latest; }
    }

    public void Start()
    {
        if (_loopTask is not null)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _loopTask = Task.Run(() => LoopAsync(_cts.Token));
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts = null;
        _loopTask = null;
    }

    private async Task LoopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("温控遥测循环启动，节拍 {Interval}ms", (int)_interval.TotalMilliseconds);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                TemperatureSnapshot snapshot = await _controller.ReadSnapshotAsync(cancellationToken).ConfigureAwait(false);
                lock (_latestLock) _latest = snapshot;

                for (int i = 0; i < snapshot.Channels.Count; i++)
                {
                    TemperatureChannel channel = snapshot.Channels[i];
                    _pipeline.TryPublish(new TemperatureSample
                    {
                        Timestamp = snapshot.Timestamp.LocalDateTime,
                        Channel = i,
                        TemperatureCelsius = channel.TemperatureCelsius,
                        SetpointCelsius = channel.SetpointCelsius,
                        OutputPercent = channel.OutputPercent,
                    });
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (DeviceCommunicationException ex)
            {
                _logger.LogWarning("温控遥测通信失败：{Message}", ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "温控遥测读取异常");
            }

            try
            {
                await Task.Delay(_interval, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("温控遥测循环结束");
    }

    public ValueTask DisposeAsync()
    {
        Stop();
        return ValueTask.CompletedTask;
    }
}
