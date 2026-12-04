namespace Ion.Hardware.Plc.Models;

/// <summary>PLC I/O 反馈块（对应 .stIOState_s，46 字节）。</summary>
public sealed record IOData
{
    public short ActualTemperature { get; init; }
    public short SetTemperature { get; init; }

    public bool RightElevatorBrake { get; init; }
    public bool LeftElevatorBrake { get; init; }
    public bool RightElevatorMinLimit { get; init; }
    public bool RightElevatorMaxLimit { get; init; }
    public bool LeftElevatorMinLimit { get; init; }
    public bool LeftElevatorMaxLimit { get; init; }

    public bool LeftRobotEnable { get; init; }
    public bool RightRobotEnable { get; init; }
    public bool LeftRobotPower { get; init; }
    public bool LeftRobotArmOrigin { get; init; }
    public bool LeftRobotOrigin { get; init; }
    public bool LeftRobotError { get; init; }
    public bool LeftRobotReady { get; init; }
    public bool LeftRobotBusy { get; init; }

    public bool RightRobotPower { get; init; }
    public bool RightRobotArmOrigin { get; init; }
    public bool RightRobotOrigin { get; init; }
    public bool RightRobotError { get; init; }
    public bool RightRobotReady { get; init; }
    public bool RightRobotBusy { get; init; }

    public bool LeftRobotCheckIn { get; init; }
    public bool RightRobotCheckIn { get; init; }
    public bool LeftRobotCheckOutTarget { get; init; }
    public bool RightRobotCheckOutTarget { get; init; }

    public bool LeftWaferOut1 { get; init; }
    public bool LeftWaferOut2 { get; init; }
    public bool RightWaferOut1 { get; init; }
    public bool RightWaferOut2 { get; init; }

    public bool LeftCassetteSignal { get; init; }
    public bool RightCassetteSignal { get; init; }
    public bool LeftMapSignal { get; init; }
    public bool RightMapSignal { get; init; }

    public bool RotateMotorCalibrationCam { get; init; }
    public bool TiltMotorCalibrationCam { get; init; }
    public bool LiftMotorCalibrationCam { get; init; }
    public bool PinMotorCalibrationCam { get; init; }
    public bool PinMotorMax { get; init; }
    public bool PressMotorCalibrationCam { get; init; }

    public bool LeftRobotClearError { get; init; }
    public bool RightRobotClearError { get; init; }
    public bool EmergencyStop { get; init; }
    public bool ScanMotorCheckSafer { get; init; }
}
