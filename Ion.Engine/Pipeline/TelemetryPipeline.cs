using System.Threading.Channels;
using Ion.Core.Contracts;
using Ion.Core.Entities;
using Microsoft.Extensions.Logging;

namespace Ion.Engine.Pipeline;

/// <summary>
/// 基于 Channel&lt;T&gt; 的异步落盘管道：遥测循环只负责投递，本类后台消费者批量落库 + 导出 CSV，
/// 主工艺/遥测循环绝不等待数据库 IO。
/// </summary>
public sealed class TelemetryPipeline : IAsyncDisposable
{
    private const int FlushBatchSize = 50;

    private readonly Channel<TemperatureSample> _channel;
    private readonly ITemperatureSampleRepository _repository;
    private readonly CsvTemperatureExporter _csvExporter;
    private readonly ILogger<TelemetryPipeline> _logger;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _consumerTask;

    public TelemetryPipeline(
        ITemperatureSampleRepository repository,
        CsvTemperatureExporter csvExporter,
        ILogger<TelemetryPipeline> logger)
    {
        _repository = repository;
        _csvExporter = csvExporter;
        _logger = logger;

        _channel = Channel.CreateBounded<TemperatureSample>(new BoundedChannelOptions(5000)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.DropWrite,
        });

        _consumerTask = Task.Run(ConsumeAsync);
    }

    /// <summary>投递一条采样；队列满时丢弃（遥测优先，不阻塞）。</summary>
    public bool TryPublish(TemperatureSample sample) => _channel.Writer.TryWrite(sample);

    private async Task ConsumeAsync()
    {
        var batch = new List<TemperatureSample>();

        try
        {
            while (await _channel.Reader.WaitToReadAsync(_cts.Token).ConfigureAwait(false))
            {
                while (_channel.Reader.TryRead(out TemperatureSample? sample))
                {
                    batch.Add(sample);
                }

                if (batch.Count >= FlushBatchSize)
                {
                    await FlushAsync(batch).ConfigureAwait(false);
                    batch.Clear();
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 正常退出
        }

        if (batch.Count > 0)
        {
            await FlushAsync(batch).ConfigureAwait(false);
        }
    }

    private async Task FlushAsync(List<TemperatureSample> batch)
    {
        try
        {
            await _repository.InsertAsync(batch).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "温控采样落库失败，共 {Count} 条", batch.Count);
        }

        try
        {
            _csvExporter.Append(batch);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "温控采样 CSV 导出失败");
        }
    }

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        _channel.Writer.TryComplete();
        try { await _consumerTask.ConfigureAwait(false); }
        catch { /* 忽略 */ }
        _cts.Dispose();
    }
}
