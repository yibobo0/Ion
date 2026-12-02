using Ion.Core.Contracts;
using Ion.Core.Entities;
using Ion.Infrastructure.Data;

namespace Ion.Infrastructure.Repositories
{
    /// <summary>温度采样仓储：批量写入 SQLite。</summary>
    public sealed class TemperatureSampleRepository : ITemperatureSampleRepository
    {
        private readonly IonDbContext _dbContext;

        public TemperatureSampleRepository(IonDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task InsertAsync(IReadOnlyList<TemperatureSample> samples)
        {
            if (samples is null || samples.Count == 0)
            {
                return;
            }

            await _dbContext.Db.Insertable(samples.ToList()).ExecuteCommandAsync();
        }
    }
}
