using Ion.Hardware.Temperature;

namespace Ion.Engine.Telemetry;

/// <summary>温控遥测循环：周期拉取快照并投递到落盘管道。</summary>
public interface ITemperatureTelemetryService : IAsyncDisposable
{
    /// <summary>最新只读快照（UI 用 DispatcherTimer 拉取）。</summary>
    TemperatureSnapshot? LatestSnapshot { get; }

    void Start();

    void Stop();

    Task StopAsync()
    {
        Stop();
        return Task.CompletedTask;
    }
}
