namespace Ion.Hardware.Plc.Models;

/// <summary>机械手单个示教点位坐标（编号 1..30）。</summary>
public sealed record RobotPointPosition(
    int PointNumber,
    double Arm,
    double Theta,
    double Z);

/// <summary>机械手参数块（792 字节参数结构体 + 5 工位 Z 轴抬升距离）。</summary>
public sealed record RobotParametersData
{
    public double ArmHighSpeed { get; init; }
    public double ArmLowSpeed { get; init; }
    public double ArmAcceleration { get; init; }

    public double ThetaHighSpeed { get; init; }
    public double ThetaLowSpeed { get; init; }
    public double ThetaAcceleration { get; init; }

    public double AxisZHighSpeed { get; init; }
    public double AxisZLowSpeed { get; init; }
    public double AxisZAcceleration { get; init; }

    public IReadOnlyList<RobotPointPosition> Points { get; init; } = Array.Empty<RobotPointPosition>();
    public IReadOnlyList<double> PickUpAxisZDistances { get; init; } = Array.Empty<double>();
}
