using Ion.Hardware.Core;

namespace Ion.Hardware.Plc;

/// <summary>一个 PLC Runtime 的设备契约。全部 11 轴、双机械手、双静电吸盘、BSG 与传片原语共享其连接和生命周期。</summary>
public interface IPlcController : IDevice
{
    /// <summary>读取一轮全量 PLC 硬件反馈。任何必需数据块读取失败时整轮失败。</summary>
    Task<PlcSnapshot> ReadSnapshotAsync(CancellationToken cancellationToken = default);

    IPlcAxis GetAxis(PlcAxisId axisId);
    IPlcRobot GetRobot(RobotSide side);
    IPlcEchuck GetEchuck(EchuckId chuckId);
    IPlcBsg Bsg { get; }
    IPlcTransfer Transfer { get; }

    /// <summary>向 PLC 写入指定机械手的参数查询请求。等价于 GetRobot(side).RequestParametersAsync。</summary>
    Task RequestRobotParametersAsync(RobotSide side, CancellationToken cancellationToken = default);
}
