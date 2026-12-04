namespace Ion.Hardware.Plc;

/// <summary>PLC 托管的 11 个运动轴标识。</summary>
public enum PlcAxisId
{
    LeftElevator,
    RightElevator,
    OrientLift,
    OrientTwist,
    TargetPin,
    TargetPress,
    TargetRotate,
    TargetTilt,
    TargetSwitch,
    LeftCooling,
    RightCooling,
}

/// <summary>左右机械手/片库侧别。</summary>
public enum RobotSide
{
    Left,
    Right,
}

/// <summary>机械手单轴标识。</summary>
public enum RobotAxis
{
    Arm,
    Theta,
    Z,
}

/// <summary>机械手点动方向（Forward 对应 CW/伸出，Backward 对应 CCW/缩回）。</summary>
public enum RobotJogDirection
{
    Forward,
    Backward,
}

/// <summary>机械手轴运动参数项（高速、低速、加速度）。</summary>
public enum RobotMotionParameter
{
    AutoSpeed,
    ManualSpeed,
    Acceleration,
}

/// <summary>静电吸盘标识。</summary>
public enum EchuckId
{
    A,
    B,
}

/// <summary>静电吸盘偏置/幅值控制源。</summary>
public enum EchuckSource
{
    Internal,
    External,
}

/// <summary>静电吸盘偏置极性。</summary>
public enum EchuckPolarity
{
    Positive,
    Negative,
}

/// <summary>静电吸盘工作模式（库仑型 / 约翰逊-拉贝克型）。</summary>
public enum EchuckOperatingMode
{
    Coulomb,
    JohnsenRahbek,
}

/// <summary>PLC 内置单步传片路径标识。</summary>
public enum TransferRoute
{
    LeftElevatorToLeftRobot,
    LeftRobotToLeftElevator,
    LeftRobotToLeftCooling,
    LeftCoolingToLeftRobot,
    LeftRobotToTwistor,
    TwistorToLeftRobot,
    LeftRobotToTargetA,
    TargetAToLeftRobot,
    LeftRobotToTargetB,
    TargetBToLeftRobot,
    LeftRobotToBuffer,
    BufferToLeftRobot,

    RightElevatorToRightRobot,
    RightRobotToRightElevator,
    RightRobotToRightCooling,
    RightCoolingToRightRobot,
    RightRobotToTwistor,
    TwistorToRightRobot,
    RightRobotToTargetA,
    TargetAToRightRobot,
    RightRobotToTargetB,
    TargetBToRightRobot,
    RightRobotToBuffer,
    BufferToRightRobot,
}

/// <summary>PLC 自动传片模式。</summary>
public enum AutoTransferMode
{
    LeftDualRobot,
    RightDualRobot,
    LeftSingleRobot,
    RightSingleRobot,
}

/// <summary>单步传片启动时的 PLC 参数。</summary>
public sealed record TransferRouteOptions(
    short WaferSlot = 1,
    short CassetteType = 1,
    bool PreHeat = false);
