using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ion.Hardware.Core;

/// <summary>
/// IDevice 的基类实现：负责状态机、StateChanged 事件、并发串行化（Gate）、
/// 连续通信失败计数与故障标记，并把状态迁移写入 ILogger。
/// </summary>
public abstract class DeviceBase : IDevice
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _stateLock = new();
    private DeviceState _state = DeviceState.Uninitialized;
    private int _consecutiveFailures;
    private bool _disposed;

    protected DeviceBase(string name, ILogger? logger = null)
    {
        Name = string.IsNullOrWhiteSpace(name) ? GetType().Name : name;
        Logger = logger ?? NullLogger.Instance;
    }

    public string Name { get; }

    public DeviceState State
    {
        get { lock (_stateLock) return _state; }
    }

    public event EventHandler<DeviceStateChangedEventArgs>? StateChanged;

    /// <summary>状态迁移等设备日志出口，由组合根注入（Serilog 后端）。</summary>
    protected ILogger Logger { get; }

    /// <summary>连续通信失败达到该值后进入 Faulted 状态。</summary>
    protected virtual int MaxConsecutiveFailures => 5;

    /// <summary>串行化连接/断开/重配置/读写的信号量。</summary>
    protected SemaphoreSlim Gate => _gate;

    protected abstract Task InitializeCoreAsync(CancellationToken cancellationToken);

    protected abstract Task ConnectCoreAsync(CancellationToken cancellationToken);

    protected abstract Task DisconnectCoreAsync(CancellationToken cancellationToken);

    protected virtual Task ResetCoreAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected virtual ValueTask DisposeCoreAsync() => ValueTask.CompletedTask;

    public Task InitializeAsync(CancellationToken cancellationToken = default)
        => RunExclusiveAsync(InitializeCoreAsync, cancellationToken);

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (State == DeviceState.Connected) return;
            await ConnectCoreAsync(cancellationToken).ConfigureAwait(false);
            ResetFailureCounter();
            SetState(DeviceState.Connected, "已连接");
        }
        finally { _gate.Release(); }
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await DisconnectCoreAsync(cancellationToken).ConfigureAwait(false);
            SetState(DeviceState.Disconnected, "已断开");
        }
        finally { _gate.Release(); }
    }

    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ResetFailureCounter();
            await ResetCoreAsync(cancellationToken).ConfigureAwait(false);
            if (State == DeviceState.Faulted || State == DeviceState.Disconnected)
                SetState(DeviceState.Initialized, "已复位");
        }
        finally { _gate.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (State == DeviceState.Connected)
            {
                try { await DisconnectCoreAsync(CancellationToken.None).ConfigureAwait(false); }
                catch { /* 释放阶段忽略 */ }
            }
            await DisposeCoreAsync().ConfigureAwait(false);
            SetState(DeviceState.Disposed, "已释放");
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>串行执行一个操作（自动获取/释放 Gate）。</summary>
    protected async Task RunExclusiveAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { await action(cancellationToken).ConfigureAwait(false); }
        finally { _gate.Release(); }
    }

    /// <summary>串行执行一个操作并返回结果（自动获取/释放 Gate）。</summary>
    protected async Task<T> RunExclusiveAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { return await action(cancellationToken).ConfigureAwait(false); }
        finally { _gate.Release(); }
    }

    /// <summary>驱动在通信失败时调用：连续失败达到阈值后进入 Faulted。</summary>
    protected void ReportCommunicationFailure(Exception? error = null)
    {
        if (Interlocked.Increment(ref _consecutiveFailures) >= MaxConsecutiveFailures)
            SetState(DeviceState.Faulted, $"连续 {MaxConsecutiveFailures} 次通信失败", error);
    }

    /// <summary>驱动在通信成功后调用，重置失败计数。</summary>
    protected void ReportCommunicationSuccess() => Interlocked.Exchange(ref _consecutiveFailures, 0);

    private void ResetFailureCounter() => Interlocked.Exchange(ref _consecutiveFailures, 0);

    protected void SetState(DeviceState next, string? reason = null, Exception? error = null)
    {
        DeviceState previous;
        lock (_stateLock)
        {
            previous = _state;
            if (previous == next) return;
            _state = next;
        }

        if (error is not null)
        {
            Logger.LogError(error, "{Device} 状态变更：{Previous} → {Current}（{Reason}）", Name, previous, next, reason);
        }
        else
        {
            Logger.LogInformation("{Device} 状态变更：{Previous} → {Current}（{Reason}）", Name, previous, next, reason);
        }

        StateChanged?.Invoke(this, new DeviceStateChangedEventArgs(previous, next, reason, error));
    }
}
