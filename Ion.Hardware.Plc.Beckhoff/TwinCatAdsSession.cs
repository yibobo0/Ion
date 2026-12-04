using Ion.Hardware.Core;
using TwinCAT.Ads;

namespace Ion.Hardware.Plc.Beckhoff;

internal interface IAdsSession : IAsyncDisposable
{
    bool IsConnected { get; }

    Task ConnectAsync(string amsNetId, int adsPort, CancellationToken cancellationToken);

    Task DisconnectAsync(CancellationToken cancellationToken);

    Task<uint> CreateVariableHandleAsync(string symbolName, CancellationToken cancellationToken);

    Task DeleteVariableHandleAsync(uint handle, CancellationToken cancellationToken);

    Task<int> ReadAsync(uint handle, Memory<byte> buffer, CancellationToken cancellationToken);

    Task WriteAsync(uint handle, ReadOnlyMemory<byte> data, CancellationToken cancellationToken);
}

internal sealed class TwinCatAdsSession : IAdsSession
{
    private const int DefaultTimeoutMs = 3000;
    private AdsClient? _client;

    public bool IsConnected => _client?.IsConnected == true;

    public async Task ConnectAsync(string amsNetId, int adsPort, CancellationToken cancellationToken)
    {
        if (!AmsNetId.TryParse(amsNetId, out AmsNetId? netId) || netId is null)
            throw new DeviceCommunicationException($"无效的 Beckhoff AmsNetId：{amsNetId}");

        await DisposeClientAsync().ConfigureAwait(false);

        var client = new AdsClient { Timeout = DefaultTimeoutMs };
        try
        {
            var address = new AmsAddress(netId, adsPort);
            await client.ConnectAsync(address, cancellationToken).ConfigureAwait(false);

            ResultReadDeviceState state = await client.ReadStateAsync(cancellationToken).ConfigureAwait(false);
            if (!state.Succeeded)
                throw new DeviceCommunicationException($"Beckhoff ADS 握手失败（{address}）：{state.ErrorCode}");

            _client = client;
        }
        catch (OperationCanceledException)
        {
            client.Dispose();
            throw;
        }
        catch (DeviceCommunicationException)
        {
            client.Dispose();
            throw;
        }
        catch (Exception ex)
        {
            client.Dispose();
            throw new DeviceCommunicationException($"Beckhoff ADS 连接失败（{amsNetId}:{adsPort}）：{ex.Message}", ex);
        }
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken)
    {
        AdsClient? client = _client;
        _client = null;
        if (client is null) return;

        try
        {
            if (client.IsConnected)
                await client.DisconnectAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            client.Dispose();
        }
    }

    public async Task<uint> CreateVariableHandleAsync(string symbolName, CancellationToken cancellationToken)
    {
        AdsClient client = RequireClient();
        try
        {
            ResultHandle result = await client.CreateVariableHandleAsync(symbolName, cancellationToken).ConfigureAwait(false);
            if (!result.Succeeded)
                throw new DeviceCommunicationException($"创建 ADS 句柄失败（{symbolName}）：{result.ErrorCode}");
            return result.Handle;
        }
        catch (OperationCanceledException) { throw; }
        catch (DeviceCommunicationException) { throw; }
        catch (Exception ex)
        {
            throw new DeviceCommunicationException($"创建 ADS 句柄异常（{symbolName}）：{ex.Message}", ex);
        }
    }

    public async Task DeleteVariableHandleAsync(uint handle, CancellationToken cancellationToken)
    {
        AdsClient? client = _client;
        if (client is null || !client.IsConnected || handle == 0) return;

        try
        {
            await client.DeleteVariableHandleAsync(handle, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { throw; }
        catch
        {
            // 释放阶段忽略已失效的句柄错误，避免阻断其余句柄与连接释放。
        }
    }

    public async Task<int> ReadAsync(uint handle, Memory<byte> buffer, CancellationToken cancellationToken)
    {
        AdsClient client = RequireClient();
        try
        {
            ResultReadBytes result = await client.ReadAsync(handle, buffer.Length, cancellationToken).ConfigureAwait(false);
            if (!result.Succeeded)
                throw new DeviceCommunicationException($"ADS 读取失败（handle={handle}）：{result.ErrorCode}");
            int length = result.Data.Length;
            if (length > buffer.Length)
                throw new DeviceCommunicationException($"ADS 返回字节数超出缓冲区（handle={handle}，期望≤{buffer.Length}，实际={length}）。");
            result.Data.Span.CopyTo(buffer.Span);
            return length;
        }
        catch (OperationCanceledException) { throw; }
        catch (DeviceCommunicationException) { throw; }
        catch (Exception ex)
        {
            throw new DeviceCommunicationException($"ADS 读取异常（handle={handle}）：{ex.Message}", ex);
        }
    }

    public async Task WriteAsync(uint handle, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        AdsClient client = RequireClient();
        try
        {
            ResultWrite result = await client.WriteAsync(handle, data, cancellationToken).ConfigureAwait(false);
            if (!result.Succeeded)
                throw new DeviceCommunicationException($"ADS 写入失败（handle={handle}）：{result.ErrorCode}");
        }
        catch (OperationCanceledException) { throw; }
        catch (DeviceCommunicationException) { throw; }
        catch (Exception ex)
        {
            throw new DeviceCommunicationException($"ADS 写入异常（handle={handle}）：{ex.Message}", ex);
        }
    }

    public ValueTask DisposeAsync() => DisposeClientAsync();

    private AdsClient RequireClient()
    {
        if (_client is null || !_client.IsConnected)
            throw new DeviceCommunicationException("Beckhoff ADS 尚未连接。");
        return _client;
    }

    private async ValueTask DisposeClientAsync()
    {
        AdsClient? client = _client;
        _client = null;
        if (client is null) return;

        try
        {
            if (client.IsConnected)
                await client.DisconnectAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // 释放阶段忽略断开异常。
        }
        finally
        {
            client.Dispose();
        }
    }
}
