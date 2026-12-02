namespace Ion.Hardware.Temperature.ZTIO;

/// <summary>ZTIO 温控仪 Modbus 保持寄存器地址表与量纲换算。</summary>
internal static class ZtioRegisterMap
{
    public const int ChannelCount = 3;

    // 每通道连续 3 个寄存器
    public const int Temperature = 0x0000;     // 实测温度 ×0.1°C
    public const int Output = 0x000D;          // 输出功率 ×0.1%
    public const int AtStatus = 0x0061;        // 自动整定状态 0/1
    public const int RunOrStop = 0x006D;       // 总开关 0/1（单寄存器）
    public const int SetTemperature = 0x008E;  // 设定温度 ×0.1°C
    public const int RatioBand = 0x0092;       // 比例带 ×0.1°C
    public const int IntegralTime = 0x0096;    // 积分时间 s（无换算）
    public const int DerivativeTime = 0x009A;  // 微分时间 s（无换算）
    public const int Mode = 0x0142;            // 1=监视器 3=控制
    public const int Uplimit = 0x0182;         // 设定温度上限 ×0.1°C
    public const int OutputUplimit = 0x026A;   // 输出限幅上限 ×0.1%
    public const int OutputLowlimit = 0x026E;  // 输出限幅下限 ×0.1%

    public const int ModeMonitor = 1;
    public const int ModeControl = 3;

    public const decimal TemperatureScale = 10m;
    public const decimal OutputScale = 10m;
    public const decimal RatioBandScale = 10m;
    public const decimal UplimitScale = 10m;
    public const decimal OutputLimitScale = 10m;
}
