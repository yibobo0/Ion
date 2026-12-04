namespace Ion.Hardware.Core;

/// <summary>IHardwareManager 的默认实现：按注册顺序初始化、反序下电。</summary>
public sealed class HardwareManager : IHardwareManager
{
    private readonly List<(IDevice Device, int Order)> _entries = new();

    public IReadOnlyList<IDevice> Devices
    {
        get
        {
            lock (_entries) return _entries.OrderBy(e => e.Order).Select(e => e.Device).ToArray();
        }
    }

    public void Register(IDevice device, int order = 0)
    {
        ArgumentNullException.ThrowIfNull(device);
        lock (_entries)
        {
            if (_entries.Any(e => ReferenceEquals(e.Device, device))) return;
            _entries.Add((device, order));
        }
    }

    public async Task InitializeAllAsync(CancellationToken cancellationToken = default)
    {
        foreach (IDevice device in Devices)
        {
            await device.InitializeAsync(cancellationToken).ConfigureAwait(false);
            await device.ConnectAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task ReconnectAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<IDevice> devices = Devices;
        try
        {
            foreach (IDevice device in devices.Reverse())
                await device.DisconnectAsync(cancellationToken).ConfigureAwait(false);
            foreach (IDevice device in devices)
                await device.ConnectAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            foreach (IDevice device in devices.Reverse())
            {
                try { await device.DisconnectAsync().ConfigureAwait(false); }
                catch { /* 继续断开其余设备并保留原始错误。 */ }
            }
            throw;
        }
    }

    public async Task ShutdownAsync(CancellationToken cancellationToken = default)
    {
        foreach (IDevice device in Devices.Reverse())
        {
            try { await device.DisconnectAsync(cancellationToken).ConfigureAwait(false); }
            catch { /* 下电阶段忽略单设备异常 */ }

            try { await device.DisposeAsync().ConfigureAwait(false); }
            catch { }
        }

        lock (_entries) _entries.Clear();
    }
}
