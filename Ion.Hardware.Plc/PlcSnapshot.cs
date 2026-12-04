using Ion.Hardware.Core;
using Ion.Hardware.Plc.Models;

namespace Ion.Hardware.Plc;

/// <summary>主机完成本轮采集的时间以及该轮读取的全量 PLC 硬件反馈。</summary>
public sealed record PlcSnapshot(
    DateTimeOffset Timestamp,
    IOData IO,
    InterlockData Interlocks,
    IReadOnlyDictionary<PlcAxisId, MotorAxisReadData> Axes,
    IReadOnlyDictionary<RobotSide, RobotReadData> Robots,
    IReadOnlyDictionary<EchuckId, EChuckReadData> Echucks,
    BSGReadData Bsg,
    PlcFsmSnapshot Fsms) : ISnapshot
{
    /// <summary>左片库轴实时反馈快捷入口。</summary>
    public MotorAxisReadData LeftElevator => Axes[PlcAxisId.LeftElevator];
}
