using Ion.Hardware.Plc;

namespace Ion.Engine.Plc;

/// <summary>经由引擎层门面与会话令牌保护的全量 PLC 命令入口。</summary>
public interface IPlcCommands
{
    IPlcAxis GetAxis(PlcAxisId axisId);
    IPlcRobot GetRobot(RobotSide side);
    IPlcEchuck GetEchuck(EchuckId chuckId);
    IPlcBsg Bsg { get; }
    IPlcTransfer Transfer { get; }

    /// <summary>请求 PLC 查询指定机械手的参数。</summary>
    Task RequestRobotParametersAsync(RobotSide side, CancellationToken cancellationToken = default);
}
