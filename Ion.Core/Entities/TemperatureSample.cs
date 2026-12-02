using SqlSugar;

namespace Ion.Core.Entities
{
    /// <summary>温控仪采样记录：供遥测落库与 CSV 导出使用。</summary>
    [SugarTable("temperature_sample")]
    public class TemperatureSample
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Id { get; set; }

        public DateTime Timestamp { get; set; }

        public int Channel { get; set; }

        /// <summary>实测温度，°C。</summary>
        [SugarColumn(DecimalDigits = 2)]
        public decimal TemperatureCelsius { get; set; }

        /// <summary>设定温度，°C。</summary>
        [SugarColumn(DecimalDigits = 2)]
        public decimal SetpointCelsius { get; set; }

        /// <summary>输出功率，%。</summary>
        [SugarColumn(DecimalDigits = 2)]
        public decimal OutputPercent { get; set; }
    }
}
