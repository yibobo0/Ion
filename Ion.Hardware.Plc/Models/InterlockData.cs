namespace Ion.Hardware.Plc.Models;

/// <summary>PLC 联锁许可反馈块（对应 .stInterLockData_s，23 字节）。</summary>
public sealed record InterlockData
{
    public bool MotionInitialized { get; init; }
    public bool AllowLeftRobotGetWaferFromLeftElevator { get; init; }
    public bool AllowLeftRobotPutWaferToLeftElevator { get; init; }
    public bool AllowLeftRobotGetWaferFromTwistor { get; init; }
    public bool AllowLeftRobotPutWaferToTwistor { get; init; }
    public bool AllowLeftRobotGetWaferFromTarget { get; init; }
    public bool AllowLeftRobotPutWaferToTarget { get; init; }
    public bool AllowLeftRobotGetWaferFromLeftCooling { get; init; }
    public bool AllowLeftRobotPutWaferToLeftCooling { get; init; }
    public bool AllowRightRobotGetWaferFromRightElevator { get; init; }
    public bool AllowRightRobotPutWaferToRightElevator { get; init; }
    public bool AllowRightRobotGetWaferFromTwistor { get; init; }
    public bool AllowRightRobotPutWaferToTwistor { get; init; }
    public bool AllowRightRobotGetWaferFromTarget { get; init; }
    public bool AllowRightRobotPutWaferToTarget { get; init; }
    public bool AllowRightRobotGetWaferFromRightCooling { get; init; }
    public bool AllowRightRobotPutWaferToRightCooling { get; init; }
    public bool AllowLeftMap { get; init; }
    public bool AllowRightMap { get; init; }
    public bool AllowLeftElevatorMove { get; init; }
    public bool AllowRightElevatorMove { get; init; }
    public bool CanAutoTransport { get; init; }
    public bool AllowTwisting { get; init; }
}
