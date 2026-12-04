namespace Ion.Hardware.Plc.Models;

/// <summary>PLC 运动轴实时反馈块（对应 .st*MotorState_s，189 字节）。</summary>
public sealed record MotorAxisReadData
{
    public double ActualPosition { get; init; }
    public double ModuloActualPosition { get; init; }
    public double ActualVelocity { get; init; }
    public double PositionDifference { get; init; }
    public double SetPosition { get; init; }
    public double SetVelocity { get; init; }
    public double SetAcceleration { get; init; }
    public double TargetPosition { get; init; }
    public double ModuloSetPosition { get; init; }
    public double UpdateCycleTime { get; init; }

    public uint StateDWord { get; init; }
    public uint ErrorCode { get; init; }
    public uint AxisState { get; init; }
    public uint AxisModeConfirmation { get; init; }
    public uint HomingState { get; init; }
    public uint CoupleState { get; init; }
    public uint SvbEntries { get; init; }
    public uint SafEntries { get; init; }
    public uint AxisId { get; init; }
    public uint OperatingModeDWord { get; init; }
    public int ModuloActualTurns { get; init; }
    public int ModuloSetTurns { get; init; }
    public uint CycleCounter { get; init; }
    public uint NcCycleCounter { get; init; }
    public uint ErrorId { get; init; }

    public ushort ActiveControlLoopIndex { get; init; }
    public ushort ControlLoopIndex { get; init; }
    public ushort CommandNumber { get; init; }
    public ushort CommandState { get; init; }

    public byte UpdateTaskIndex { get; init; }

    public bool Error { get; init; }
    public bool ErrorStop { get; init; }
    public bool Disabled { get; init; }
    public bool Stopping { get; init; }
    public bool StandStill { get; init; }
    public bool DiscreteMotion { get; init; }
    public bool ContinuousMotion { get; init; }
    public bool SynchronizedMotion { get; init; }
    public bool Homing { get; init; }
    public bool ConstantVelocity { get; init; }
    public bool Accelerating { get; init; }
    public bool Decelerating { get; init; }
    public bool Operational { get; init; }
    public bool ControlLoopClosed { get; init; }
    public bool HasJob { get; init; }
    public bool HasBeenStopped { get; init; }
    public bool NewTargetPosition { get; init; }
    public bool InPositionArea { get; init; }
    public bool InTargetPosition { get; init; }
    public bool Protected { get; init; }
    public bool Homed { get; init; }
    public bool HomingBusy { get; init; }
    public bool MotionCommandsLocked { get; init; }
    public bool SoftLimitMinExceeded { get; init; }
    public bool SoftLimitMaxExceeded { get; init; }
    public bool Moving { get; init; }
    public bool PositiveDirection { get; init; }
    public bool NegativeDirection { get; init; }
    public bool NotMoving { get; init; }
    public bool Compensating { get; init; }
    public bool ExternalSetpointGeneratorEnabled { get; init; }
    public bool ExternalLatchValid { get; init; }
    public bool CamDataQueued { get; init; }
    public bool CamTableQueued { get; init; }
    public bool CamScalingPending { get; init; }
    public bool CommandBuffered { get; init; }
    public bool PointToPointMode { get; init; }
    public bool DriveDeviceError { get; init; }
    public bool IoDataInvalid { get; init; }
    public bool Coupled { get; init; }
}
