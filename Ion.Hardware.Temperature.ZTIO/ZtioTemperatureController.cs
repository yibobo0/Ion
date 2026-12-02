using System.IO.Ports;
using Ion.Hardware.Core;
using Ion.Hardware.Temperature;
using Ion.Hardware.Temperature.ZTIO.Modbus;
using Microsoft.Extensions.Logging;

namespace Ion.Hardware.Temperature.ZTIO;

/// <summary>ZTIO 温控仪驱动：Modbus RTU over 串口。</summary>
public sealed class ZtioTemperatureController : DeviceBase, ITemperatureController
{
    private readonly ILogger<ZtioTemperatureController> _logger;
    private TemperatureControllerOptions _options;
    private ModbusRtuClient? _client;

    public ZtioTemperatureController(TemperatureControllerOptions options, ILogger<ZtioTemperatureController> logger)
        : base("ZTIO 温控仪", logger)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public int ChannelCount => ZtioRegisterMap.ChannelCount;

    public TemperatureControllerOptions Options => _options;

    protected override Task InitializeCoreAsync(CancellationToken cancellationToken)
    {
        _client = BuildClient(_options);
        return Task.CompletedTask;
    }

    protected override async Task ConnectCoreAsync(CancellationToken cancellationToken)
    {
        ModbusRtuClient client = _client ?? throw new InvalidOperationException("温控仪尚未初始化");
        await client.OpenAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // 握手：读 1 个寄存器验证从站响应
            await client.ReadHoldingRegistersAsync(ZtioRegisterMap.Temperature, 1, cancellationToken).ConfigureAwait(false);
            Logger.LogInformation("温控仪连接成功：{PortName} {BaudRate} 从站 {SlaveNumber}", _options.PortName, _options.BaudRate, _options.SlaveNumber);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "温控仪连接握手失败：{PortName}", _options.PortName);
            await client.CloseAsync().ConfigureAwait(false);
            throw;
        }
    }

    protected override async Task DisconnectCoreAsync(CancellationToken cancellationToken)
    {
        if (_client != null)
            await _client.CloseAsync().ConfigureAwait(false);
    }

    protected override async ValueTask DisposeCoreAsync()
    {
        if (_client != null)
            await _client.DisposeAsync().ConfigureAwait(false);
        _client = null;
    }

    public Task<TemperatureSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default)
        => RunExclusiveAsync(ReadSnapshotCoreAsync, cancellationToken);

    private async Task<TemperatureSnapshot> ReadSnapshotCoreAsync(CancellationToken cancellationToken)
    {
        ModbusRtuClient client = GetConnectedClient();

        try
        {
            // 温度 + 输出：0x0000 起 16 个（覆盖 0x0000~0x000F）
            int[] tempAndOutput = await client.ReadHoldingRegistersAsync(ZtioRegisterMap.Temperature, 16, cancellationToken).ConfigureAwait(false);
            // 开关 + AT：0x0061 起 13 个（覆盖到 0x006D）
            int[] switchInfo = await client.ReadHoldingRegistersAsync(ZtioRegisterMap.AtStatus, 13, cancellationToken).ConfigureAwait(false);
            // PID + 设定温度：0x008E 起 15 个
            int[] pid = await client.ReadHoldingRegistersAsync(ZtioRegisterMap.SetTemperature, 15, cancellationToken).ConfigureAwait(false);
            // 模式：0x0142 起 3 个
            int[] mode = await client.ReadHoldingRegistersAsync(ZtioRegisterMap.Mode, 3, cancellationToken).ConfigureAwait(false);
            // 温度上限：0x0182 起 3 个
            int[] uplimit = await client.ReadHoldingRegistersAsync(ZtioRegisterMap.Uplimit, 3, cancellationToken).ConfigureAwait(false);
            // 输出限幅：0x026A 起 7 个（覆盖上下限）
            int[] outLimits = await client.ReadHoldingRegistersAsync(ZtioRegisterMap.OutputUplimit, 7, cancellationToken).ConfigureAwait(false);

            int outputOffset = ZtioRegisterMap.Output - ZtioRegisterMap.Temperature;     // 13
            int runOrStopOffset = ZtioRegisterMap.RunOrStop - ZtioRegisterMap.AtStatus;  // 12
            bool isControllerOn = switchInfo[runOrStopOffset] == 1;

            var channels = new TemperatureChannel[ChannelCount];
            for (int ch = 0; ch < ChannelCount; ch++)
            {
                int m = mode[ch];
                channels[ch] = new TemperatureChannel
                {
                    TemperatureCelsius = tempAndOutput[ch] / ZtioRegisterMap.TemperatureScale,
                    OutputPercent = tempAndOutput[outputOffset + ch] / ZtioRegisterMap.OutputScale,
                    IsAutoTuning = switchInfo[ch] == 1,
                    SetpointCelsius = pid[ch] / ZtioRegisterMap.TemperatureScale,
                    Pid = new PidParameters(
                        pid[4 + ch] / ZtioRegisterMap.RatioBandScale,
                        pid[8 + ch],
                        pid[12 + ch]),
                    Mode = m,
                    IsEnabled = m == ZtioRegisterMap.ModeControl && isControllerOn,
                    SetpointUpperCelsius = uplimit[ch] / ZtioRegisterMap.UplimitScale,
                    OutputUpperPercent = outLimits[ch] / ZtioRegisterMap.OutputLimitScale,
                    OutputLowerPercent = outLimits[4 + ch] / ZtioRegisterMap.OutputLimitScale,
                };
            }

            ReportCommunicationSuccess();
            return new TemperatureSnapshot(DateTimeOffset.Now, channels);
        }
        catch (DeviceCommunicationException ex)
        {
            ReportCommunicationFailure(ex);
            throw;
        }
        catch (InvalidOperationException)
        {
            ReportCommunicationFailure();
            throw;
        }
    }

    public Task ApplyConfigurationAsync(TemperatureControllerOptions options, CancellationToken cancellationToken = default)
    {
        if (options is null) throw new ArgumentNullException(nameof(options));
        return RunExclusiveAsync(token => ApplyConfigurationCoreAsync(options, token), cancellationToken);
    }

    private async Task ApplyConfigurationCoreAsync(TemperatureControllerOptions options, CancellationToken cancellationToken)
    {
        bool wasConnected = State == DeviceState.Connected;

        if (wasConnected)
        {
            await DisconnectCoreAsync(cancellationToken).ConfigureAwait(false);
            SetState(DeviceState.Disconnected, "配置变更，断开旧连接");
        }

        if (_client != null)
            await _client.DisposeAsync().ConfigureAwait(false);

        _options = options;
        _client = BuildClient(options);

        if (wasConnected)
        {
            await ConnectCoreAsync(cancellationToken).ConfigureAwait(false);
            SetState(DeviceState.Connected, "配置变更后重连");
        }

        _logger.LogInformation(
            "温控仪配置已更新：{PortName} {BaudRate} {Format}",
            options.PortName, options.BaudRate, options.ParityStopBitsDataBits);
    }

    public Task SetSetpointAsync(int channel, decimal celsius, CancellationToken cancellationToken = default)
        => RunExclusiveAsync(
            token => WriteRegisterAsync(ZtioRegisterMap.SetTemperature + channel, (int)Math.Round(celsius * ZtioRegisterMap.TemperatureScale), channel, token),
            cancellationToken);

    public Task SetPidAsync(int channel, PidParameters pid, CancellationToken cancellationToken = default)
        => RunExclusiveAsync(async token =>
        {
            EnsureChannel(channel);
            ModbusRtuClient client = GetConnectedClient();
            await client.WriteHoldingRegistersAsync(ZtioRegisterMap.RatioBand + channel, new[] { (int)Math.Round(pid.RatioBandCelsius * ZtioRegisterMap.RatioBandScale) }, token).ConfigureAwait(false);
            await client.WriteHoldingRegistersAsync(ZtioRegisterMap.IntegralTime + channel, new[] { pid.IntegralSeconds }, token).ConfigureAwait(false);
            await client.WriteHoldingRegistersAsync(ZtioRegisterMap.DerivativeTime + channel, new[] { pid.DerivativeSeconds }, token).ConfigureAwait(false);
        }, cancellationToken);

    public Task SetOutputLimitsAsync(int channel, decimal lowPercent, decimal highPercent, CancellationToken cancellationToken = default)
        => RunExclusiveAsync(async token =>
        {
            EnsureChannel(channel);
            ModbusRtuClient client = GetConnectedClient();
            await client.WriteHoldingRegistersAsync(ZtioRegisterMap.OutputLowlimit + channel, new[] { (int)Math.Round(lowPercent * ZtioRegisterMap.OutputLimitScale) }, token).ConfigureAwait(false);
            await client.WriteHoldingRegistersAsync(ZtioRegisterMap.OutputUplimit + channel, new[] { (int)Math.Round(highPercent * ZtioRegisterMap.OutputLimitScale) }, token).ConfigureAwait(false);
        }, cancellationToken);

    public Task SetChannelEnabledAsync(int channel, bool enabled, CancellationToken cancellationToken = default)
        => RunExclusiveAsync(
            token => WriteRegisterAsync(ZtioRegisterMap.Mode + channel, enabled ? ZtioRegisterMap.ModeControl : ZtioRegisterMap.ModeMonitor, channel, token),
            cancellationToken);

    public Task SetAutoTuneAsync(int channel, bool enabled, CancellationToken cancellationToken = default)
        => RunExclusiveAsync(
            token => WriteRegisterAsync(ZtioRegisterMap.AtStatus + channel, enabled ? 1 : 0, channel, token),
            cancellationToken);

    private async Task WriteRegisterAsync(int address, int value, int channel, CancellationToken cancellationToken)
    {
        EnsureChannel(channel);
        ModbusRtuClient client = GetConnectedClient();
        await client.WriteHoldingRegistersAsync(address, new[] { value }, cancellationToken).ConfigureAwait(false);
    }

    private ModbusRtuClient GetConnectedClient()
    {
        if (State != DeviceState.Connected)
            throw new DeviceCommunicationException("温控仪未连接，无法读写");
        return _client ?? throw new DeviceCommunicationException("温控仪未初始化");
    }

    private static void EnsureChannel(int channel)
    {
        if (channel < 0 || channel >= ZtioRegisterMap.ChannelCount)
            throw new ArgumentOutOfRangeException(nameof(channel), $"通道号必须在 0~{ZtioRegisterMap.ChannelCount - 1} 之间");
    }

    private static ModbusRtuClient BuildClient(TemperatureControllerOptions options)
    {
        if (options.SlaveNumber is < 1 or > 247)
            throw new ArgumentOutOfRangeException(nameof(options), "从站号必须在 1~247 之间");

        (int dataBits, Parity parity, StopBits stopBits) = ParseComFormat(options.ParityStopBitsDataBits);
        return new ModbusRtuClient(
            options.PortName,
            options.BaudRate,
            parity,
            dataBits,
            stopBits,
            (byte)options.SlaveNumber);
    }

    private static (int dataBits, Parity parity, StopBits stopBits) ParseComFormat(string format)
    {
        if (string.IsNullOrWhiteSpace(format) || format.Length < 3)
            throw new ArgumentException($"无效的串口格式：{format}", nameof(format));

        if (!int.TryParse(format.Substring(0, 1), out int dataBits))
            throw new ArgumentException($"无效的数据位：{format}", nameof(format));

        Parity parity = char.ToUpperInvariant(format[1]) switch
        {
            'N' => Parity.None,
            'O' => Parity.Odd,
            'E' => Parity.Even,
            _ => throw new ArgumentException($"无效的校验位：{format[1]}", nameof(format)),
        };

        StopBits stopBits = format[2] switch
        {
            '1' => StopBits.One,
            '2' => StopBits.Two,
            _ => throw new ArgumentException($"无效的停止位：{format[2]}", nameof(format)),
        };

        return (dataBits, parity, stopBits);
    }
}
