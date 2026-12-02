using System.IO.Ports;
using Ion.Hardware.Core;

namespace Ion.Hardware.Temperature.ZTIO.Modbus;

/// <summary>
/// ZTIO 温控仪专用 Modbus RTU 客户端：串口异步读写、CRC16 校验、异常帧检测。
/// 属于 ZTIO 厂商驱动的具体通讯协议实现，不对外复用。
/// </summary>
public sealed class ModbusRtuClient : IAsyncDisposable
{
    private readonly SemaphoreSlim _ioLock = new(1, 1);
    private readonly TimeSpan _timeout;
    private readonly string _portName;
    private readonly int _baudRate;
    private readonly Parity _parity;
    private readonly int _dataBits;
    private readonly StopBits _stopBits;
    private readonly byte _slaveId;
    private SerialPort? _port;
    private bool _disposed;

    public ModbusRtuClient(
        string portName,
        int baudRate,
        Parity parity,
        int dataBits,
        StopBits stopBits,
        byte slaveId,
        TimeSpan? timeout = null)
    {
        _portName = portName ?? throw new ArgumentNullException(nameof(portName));
        _baudRate = baudRate;
        _parity = parity;
        _dataBits = dataBits;
        _stopBits = stopBits;
        _slaveId = slaveId;
        _timeout = timeout ?? TimeSpan.FromMilliseconds(500);
    }

    public bool IsOpen => _port?.IsOpen == true;

    public async Task OpenAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        if (IsOpen) return;

        _port = new SerialPort(_portName, _baudRate, _parity, _dataBits, _stopBits)
        {
            ReadTimeout = (int)_timeout.TotalMilliseconds,
            WriteTimeout = (int)_timeout.TotalMilliseconds,
        };
        _port.Open();

        // USB-Serial 适配器打开后需要短暂稳定
        await Task.Delay(150, cancellationToken).ConfigureAwait(false);
    }

    public Task CloseAsync()
    {
        if (_port != null)
        {
            try { if (_port.IsOpen) _port.Close(); } catch { }
            try { _port.Dispose(); } catch { }
            _port = null;
        }
        return Task.CompletedTask;
    }

    public async Task<int[]> ReadHoldingRegistersAsync(int startAddress, int quantity, CancellationToken cancellationToken)
    {
        if (startAddress is < 0 or > 0xFFFF) throw new ArgumentOutOfRangeException(nameof(startAddress));
        if (quantity is <= 0 or > 125) throw new ArgumentOutOfRangeException(nameof(quantity));

        await _ioLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var request = new byte[8];
            request[0] = _slaveId;
            request[1] = 0x03;                       // 读保持寄存器
            request[2] = (byte)(startAddress >> 8);
            request[3] = (byte)startAddress;
            request[4] = (byte)(quantity >> 8);
            request[5] = (byte)quantity;
            AppendCrc(request, 6);
            await WriteRawAsync(request, cancellationToken).ConfigureAwait(false);

            int expected = 5 + quantity * 2;
            var response = new byte[expected];
            int read = await ReadExactAsync(response, cancellationToken).ConfigureAwait(false);
            if (read < expected)
                throw new DeviceCommunicationException("Modbus 从机无响应（读保持寄存器）");

            ValidateCrc(response, read);
            CheckErrorResponse(response, 0x83);

            var result = new int[quantity];
            for (int i = 0; i < quantity; i++)
                result[i] = (short)((response[3 + i * 2] << 8) | response[4 + i * 2]);
            return result;
        }
        catch (DeviceCommunicationException) { throw; }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException)
        {
            throw new DeviceCommunicationException("Modbus RTU 读超时");
        }
        catch (Exception ex)
        {
            throw new DeviceCommunicationException("Modbus RTU 读失败", ex);
        }
        finally { _ioLock.Release(); }
    }

    public async Task WriteHoldingRegistersAsync(int startAddress, int[] values, CancellationToken cancellationToken)
    {
        if (startAddress is < 0 or > 0xFFFF) throw new ArgumentOutOfRangeException(nameof(startAddress));
        if (values is null || values.Length is 0 or > 123) throw new ArgumentOutOfRangeException(nameof(values));

        await _ioLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            int byteCount = values.Length * 2;
            var request = new byte[9 + byteCount];
            request[0] = _slaveId;
            request[1] = 0x10;                       // 写多个保持寄存器
            request[2] = (byte)(startAddress >> 8);
            request[3] = (byte)startAddress;
            request[4] = (byte)(values.Length >> 8);
            request[5] = (byte)values.Length;
            request[6] = (byte)byteCount;
            for (int i = 0; i < values.Length; i++)
            {
                request[7 + i * 2] = (byte)(values[i] >> 8);
                request[8 + i * 2] = (byte)values[i];
            }
            AppendCrc(request, request.Length - 2);
            await WriteRawAsync(request, cancellationToken).ConfigureAwait(false);

            var response = new byte[8];
            int read = await ReadExactAsync(response, cancellationToken).ConfigureAwait(false);
            if (read < 8)
                throw new DeviceCommunicationException("Modbus 从机无响应（写保持寄存器）");

            ValidateCrc(response, read);
            CheckErrorResponse(response, 0x90);
        }
        catch (DeviceCommunicationException) { throw; }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException)
        {
            throw new DeviceCommunicationException("Modbus RTU 写超时");
        }
        catch (Exception ex)
        {
            throw new DeviceCommunicationException("Modbus RTU 写失败", ex);
        }
        finally { _ioLock.Release(); }
    }

    private async Task WriteRawAsync(byte[] data, CancellationToken cancellationToken)
    {
        SerialPort port = EnsureOpenPort();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_timeout);
        await port.BaseStream.WriteAsync(data, 0, data.Length, timeoutCts.Token).ConfigureAwait(false);
    }

    private async Task<int> ReadExactAsync(byte[] buffer, CancellationToken cancellationToken)
    {
        SerialPort port = EnsureOpenPort();
        port.DiscardInBuffer();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_timeout);

        int total = 0;
        while (total < buffer.Length)
        {
            int n = await port.BaseStream.ReadAsync(buffer.AsMemory(total), timeoutCts.Token).ConfigureAwait(false);
            if (n == 0) break;
            total += n;
        }
        return total;
    }

    private SerialPort EnsureOpenPort()
    {
        SerialPort? port = _port;
        if (port is null || !port.IsOpen)
            throw new DeviceCommunicationException("串口未打开");
        return port;
    }

    private void ValidateCrc(byte[] frame, int length)
    {
        if (length < 4) throw new DeviceCommunicationException("Modbus 响应帧过短");
        ushort expected = ComputeCrc16(frame.AsSpan(0, length - 2));
        ushort actual = (ushort)(frame[length - 1] << 8 | frame[length - 2]);
        if (expected != actual)
            throw new DeviceCommunicationException("Modbus 响应 CRC 校验失败");
    }

    private static void CheckErrorResponse(byte[] frame, byte errorFunctionCode)
    {
        if (frame.Length >= 3 && frame[1] == errorFunctionCode)
        {
            string description = frame[2] switch
            {
                1 => "功能码不支持",
                2 => "寄存器地址无效",
                3 => "寄存器数量无效",
                4 => "设备故障",
                _ => "未知 Modbus 错误",
            };
            throw new DeviceCommunicationException($"Modbus 异常响应：{description}");
        }
    }

    private static void AppendCrc(byte[] frame, int length)
    {
        ushort crc = ComputeCrc16(frame.AsSpan(0, length));
        frame[length] = (byte)(crc & 0xFF);
        frame[length + 1] = (byte)(crc >> 8);
    }

    private static ushort ComputeCrc16(ReadOnlySpan<byte> data)
    {
        ushort crc = 0xFFFF;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++)
                crc = (crc & 1) != 0 ? (ushort)((crc >> 1) ^ 0xA001) : (ushort)(crc >> 1);
        }
        return crc;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(ModbusRtuClient));
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        await CloseAsync().ConfigureAwait(false);
        _ioLock.Dispose();
    }
}
