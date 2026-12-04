namespace Ion.Hardware.Plc.Models;

/// <summary>静电吸盘实时状态快照（88 字节结构体布局）。</summary>
public sealed record EChuckReadData
{
    public bool Catched { get; init; }
    public bool Released { get; init; }
    public bool Error { get; init; }
    public bool Ready { get; init; }
    public bool OffsetEnabled { get; init; }
    public bool OffsetSourceInternal { get; init; }
    public bool OffsetPolarityPositive { get; init; }
    public bool AmplitudeSourceInternal { get; init; }
    public bool PolaritySwitchEnabled { get; init; }
    public bool OperatingMode { get; init; }
    public bool ClampWafer { get; init; }

    public short CRange { get; init; }
    public short OffsetValue { get; init; }
    public short AmplitudeValue { get; init; }
    public short WaferStatus { get; init; }

    public double CMonitor { get; init; }
    public double PhaseAVoltage { get; init; }
    public double PhaseBVoltage { get; init; }
    public double PhaseACurrent { get; init; }
    public double PhaseBCurrent { get; init; }
    public double OverCurrent { get; init; }
    public double WaferPresentThreshold { get; init; }
    public double WaferClampedThreshold { get; init; }
}
