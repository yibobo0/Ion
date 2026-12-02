using Ion.Core.Entities;

namespace Ion.Core.Contracts
{
    /// <summary>温度采样记录的仓储契约，由 Ion.Infrastructure 实现。</summary>
    public interface ITemperatureSampleRepository
    {
        Task InsertAsync(IReadOnlyList<TemperatureSample> samples);
    }
}
