using Ion.Engine.Facades;
using Ion.Engine.Plc;
using Ion.Engine.Telemetry;
using Ion.Hardware.Core;
using Ion.Hardware.Plc;
using Ion.Hardware.Plc.Mock;
using Ion.Hardware.Temperature;
using Ion.Hardware.Temperature.Implementations;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ion.Core.Tests;

public sealed class PlcAccessTests
{
    [Fact]
    public async Task PollingAndWorkflowShareOneDeviceAcrossReconnect()
    {
        var manager = new HardwareManager();
        var plc = new MockPlcController(NullLogger<MockPlcController>.Instance);
        var access = new PlcAccessService(plc, NullLogger<PlcAccessService>.Instance, TimeSpan.FromMilliseconds(10));
        IPlcSnapshotSource snapshots = access;
        IPlcCommands commands = access;
        var facade = new HardwareFacade(manager, new NullTemperatureController(),
            new TemperatureTelemetryStub(), NullLogger<HardwareFacade>.Instance, access);
        try
        {
            await facade.InitializeAsync();
            await WaitForAsync(() => snapshots.LatestSnapshot is not null);
            await commands.RequestRobotParametersAsync(RobotSide.Right);
            plc.SimulateCommunicationLoss = true;
            await WaitForAsync(() => plc.State == DeviceState.Faulted && snapshots.LatestSnapshot is null);
            plc.SimulateCommunicationLoss = false;
            await facade.ReconnectAsync();
            await WaitForAsync(() => snapshots.LatestSnapshot is not null);
            Assert.Same(plc, Assert.Single(manager.Devices.OfType<IPlcController>()));
            await commands.RequestRobotParametersAsync(RobotSide.Left);

            // 验证引擎层门面下的全量逻辑子部件命令（轴、机械手、静电吸盘、BSG、传片）。
            await commands.GetAxis(PlcAxisId.TargetRotate).MoveAbsoluteAsync(65.0);
            await commands.GetRobot(RobotSide.Left).MoveAbsoluteAsync(RobotAxis.Arm, 120.0);
            await commands.GetEchuck(EchuckId.A).CatchAsync();
            await commands.Bsg.OpenAsync();
            await commands.Transfer.StartRouteAsync(TransferRoute.LeftRobotToTargetA, new TransferRouteOptions(PreHeat: true));

            await WaitForAsync(() =>
                snapshots.LatestSnapshot is { } s &&
                s.Axes[PlcAxisId.TargetRotate].ActualPosition == 65.0 &&
                s.Robots[RobotSide.Left].ArmPosition == 120.0 &&
                s.Echucks[EchuckId.A].Catched &&
                s.Bsg.Opened &&
                s.Fsms.Transfers[TransferRoute.LeftRobotToTargetA].EndOk);
        }
        finally
        {
            await facade.ShutdownAsync();
        }
        Assert.Null(snapshots.LatestSnapshot);
        Assert.Equal(DeviceState.Disposed, plc.State);
        Assert.Empty(manager.Devices);
    }

    [Fact]
    public async Task FailedReconnectCanBeRetriedWithoutRecreatingTheDevice()
    {
        var manager = new HardwareManager();
        var plc = new MockPlcController(NullLogger<MockPlcController>.Instance);
        var access = new PlcAccessService(plc, NullLogger<PlcAccessService>.Instance);
        var facade = new HardwareFacade(manager, new NullTemperatureController(),
            new TemperatureTelemetryStub(), NullLogger<HardwareFacade>.Instance, access);
        try
        {
            await facade.InitializeAsync();
            plc.SimulateCommunicationLoss = true;
            await Assert.ThrowsAsync<DeviceCommunicationException>(() => facade.ReconnectAsync());
            Assert.Null(access.LatestSnapshot);
            Assert.DoesNotContain(manager.Devices, device => device.State == DeviceState.Connected);
            plc.SimulateCommunicationLoss = false;
            await facade.ReconnectAsync();
            await WaitForAsync(() => access.LatestSnapshot is not null);
        }
        finally
        {
            await facade.ShutdownAsync();
        }
    }

    [Fact]
    public async Task DisabledPlcHasNoSnapshotAndRejectsQueries()
    {
        var access = new PlcAccessService(null, NullLogger<PlcAccessService>.Instance);
        Assert.Null(((IPlcSnapshotSource)access).LatestSnapshot);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => ((IPlcCommands)access).RequestRobotParametersAsync(RobotSide.Left));
    }

    private static async Task WaitForAsync(Func<bool> predicate)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!predicate())
            await Task.Delay(10, timeout.Token);
    }

    private sealed class TemperatureTelemetryStub : ITemperatureTelemetryService
    {
        public TemperatureSnapshot? LatestSnapshot => null;
        public void Start() { }
        public void Stop() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
