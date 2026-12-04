using Ion.Hardware.Core;
using Ion.Hardware.Plc;
using Ion.Hardware.Plc.Mock;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ion.Core.Tests;

public sealed class PlcControllerTests
{
    [Fact]
    public async Task ReconnectingTheSameControllerRestoresReadsAndCommands()
    {
        await using var plc = new MockPlcController(NullLogger<MockPlcController>.Instance);
        await Assert.ThrowsAsync<DeviceCommunicationException>(() => plc.ReadSnapshotAsync());
        await plc.InitializeAsync();
        Assert.Equal(DeviceState.Initialized, plc.State);
        await plc.ConnectAsync();
        var first = await plc.ReadSnapshotAsync();
        await plc.RequestRobotParametersAsync(RobotSide.Left);
        await plc.DisconnectAsync();
        await Assert.ThrowsAsync<DeviceCommunicationException>(() => plc.RequestRobotParametersAsync(RobotSide.Right));
        await plc.ConnectAsync();
        var second = await plc.ReadSnapshotAsync();
        Assert.True(second.Timestamp >= first.Timestamp);
        Assert.NotSame(first, second);
        await plc.RequestRobotParametersAsync(RobotSide.Right);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => plc.RequestRobotParametersAsync((RobotSide)10));
    }

    [Fact]
    public async Task CommunicationFailuresLeadToARecoverableFault()
    {
        await using var plc = new MockPlcController(NullLogger<MockPlcController>.Instance);
        await plc.InitializeAsync();
        await plc.ConnectAsync();
        plc.SimulateCommunicationLoss = true;
        for (int i = 0; i < 5; i++)
            await Assert.ThrowsAsync<DeviceCommunicationException>(() => plc.ReadSnapshotAsync());
        Assert.Equal(DeviceState.Faulted, plc.State);
        plc.SimulateCommunicationLoss = false;
        await plc.ResetAsync();
        await plc.ConnectAsync();
        Assert.NotNull(await plc.ReadSnapshotAsync());
    }
}
