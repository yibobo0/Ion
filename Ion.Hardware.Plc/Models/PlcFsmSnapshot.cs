namespace Ion.Hardware.Plc.Models;

/// <summary>PLC 各类状态机（轴初始化、机械手初始化、单步传片、定向与 Mapping）的完整快照。</summary>
public sealed record PlcFsmSnapshot(
    IReadOnlyDictionary<PlcAxisId, MotionFsmData> AxisInit,
    IReadOnlyDictionary<RobotSide, MotionFsmData> RobotInit,
    IReadOnlyDictionary<TransferRoute, MotionFsmData> Transfers,
    MotionFsmData WaferTwist,
    MotionFsmData LeftMap,
    MotionFsmData RightMap);
