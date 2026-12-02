namespace Ion.Hardware.Core;

/// <summary>IHardwareManager 的默认实现：按注册顺序初始化、反序下电。</summary>
public sealed class HardwareManager : IHardwareManager
{
    private readonly List<(IDevice Device, int Order)> _entries = new();

    public IReadOnlyList<IDevice> Devices => _entries
        .OrderBy(e => e.Order)
        .Select(e => e.Device)
        .ToList();

    public void Register(IDevice device, int order = 0)
    {
        ArgumentNullException.ThrowIfNull(device);
        if (_entries.Any(e => ReferenceEquals(e.Device, device)))
            return;
        _entries.Add((device, order));
    }

    public async Task InitializeAllAsync(CancellationToken cancellationToken = default)
    {
        foreach ((IDevice device, _) in _entries.OrderBy(e => e.Order))
        {
            await device.InitializeAsync(cancellationToken).ConfigureAwait(false);
            await device.ConnectAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task ShutdownAsync(CancellationToken cancellationToken = default)
    {
        foreach ((IDevice device, _) in _entries.OrderByDescending(e => e.Order))
        {
            try { await device.DisconnectAsync(cancellationToken).ConfigureAwait(false); }
            catch { /* 下电阶段忽略单设备异常 */ }

            try { await device.DisposeAsync().ConfigureAwait(false); }
            catch { }
        }

        _entries.Clear();
    }
}
