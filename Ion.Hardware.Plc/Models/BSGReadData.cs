namespace Ion.Hardware.Plc.Models;

/// <summary>BSG（背冷气路）实时状态快照（56 字节结构体布局）。</summary>
public sealed record BSGReadData
{
    public bool Idle { get; init; }
    public bool Error { get; init; }
    public bool Prepared { get; init; }
    public bool Opened { get; init; }
    public bool Preparing { get; init; }
    public bool Opening { get; init; }
    public bool Closing { get; init; }
    public bool PumpRunning { get; init; }
    public bool PumpError { get; init; }
    public bool PumpNormal { get; init; }
    public bool TankVentValveOpened { get; init; }
    public bool TankPumpValveOpened { get; init; }
    public bool CoolingValveOpened { get; init; }
    public bool CoolingLineValveOpened { get; init; }
    public bool FluorineLeak { get; init; }

    public double PumpGaugeValue { get; init; }
    public double TankGaugeValue { get; init; }
    public double CoolingLineGaugeValue { get; init; }
    public double FluorineFlowmeterValue { get; init; }
    public double TankRecipeValue { get; init; }
}
