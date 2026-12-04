namespace Ion.Hardware.Plc.Models;

/// <summary>机械手实时状态快照（136 字节结构体布局）。</summary>
public sealed record RobotReadData
{
    public double ArmPosition { get; init; }
    public double ThetaPosition { get; init; }
    public double ZPosition { get; init; }

    public short Status { get; init; }

    public bool RobotComOk { get; init; }
    public bool ArmOriginSearchOk { get; init; }
    public bool ThetaOriginSearchOk { get; init; }
    public bool ZOriginSearchOk { get; init; }
    public bool RobotInitOk { get; init; }
    public bool RobotCanOperate { get; init; }

    public bool ArmOriginSearching { get; init; }
    public bool ThetaOriginSearching { get; init; }
    public bool AxisZOriginSearching { get; init; }

    public bool ArmOriginReturning { get; init; }
    public bool ThetaOriginReturning { get; init; }
    public bool ZOriginReturning { get; init; }

    public bool ArmAtOrigin { get; init; }
    public bool ThetaAtOrigin { get; init; }
    public bool AxisZAtOrigin { get; init; }

    public short PointMoving { get; init; }
    public bool OperationStopping { get; init; }
    public bool EmergencyStop { get; init; }

    public string CurrentCommandFeedback { get; init; } = string.Empty;

    public bool ThetaJogCW { get; init; }
    public bool ThetaJogCCW { get; init; }
    public bool ArmJogCW { get; init; }
    public bool ArmJogCCW { get; init; }
    public bool AxisZJogCW { get; init; }
    public bool AxisZJogCCW { get; init; }
}
