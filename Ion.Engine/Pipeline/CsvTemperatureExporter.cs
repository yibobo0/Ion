using System.Globalization;
using System.Text;
using Ion.Core.Entities;

namespace Ion.Engine.Pipeline;

/// <summary>
/// 温控采样 CSV 导出器：按天生成文件、追加写入。由 Pipeline 后台消费者调用，不阻塞遥测节拍。
/// </summary>
public sealed class CsvTemperatureExporter
{
    private readonly string _directory;
    private readonly object _fileLock = new();

    public CsvTemperatureExporter(string directory)
    {
        _directory = directory;
    }

    public void Append(IReadOnlyList<TemperatureSample> samples)
    {
        if (samples is null || samples.Count == 0)
        {
            return;
        }

        lock (_fileLock)
        {
            Directory.CreateDirectory(_directory);
            string file = Path.Combine(_directory, $"Temperature_{DateTime.Now:yyyy-MM-dd}.csv");
            bool isNew = !File.Exists(file);

            using var writer = new StreamWriter(file, append: true, Encoding.UTF8);
            if (isNew)
            {
                writer.WriteLine("Time,Channel,Temperature,Output,SetTemperature");
            }

            foreach (TemperatureSample sample in samples)
            {
                writer.WriteLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{sample.Timestamp:yyyy-MM-dd HH:mm:ss},{sample.Channel},{sample.TemperatureCelsius:0.0},{sample.OutputPercent:0.0},{sample.SetpointCelsius:0.0}"));
            }
        }
    }
}
