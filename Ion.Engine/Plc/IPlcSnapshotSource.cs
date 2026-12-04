using Ion.Hardware.Plc;

namespace Ion.Engine.Plc;

/// <summary>最近一次完整的 PLC 采样。未连接、读取失败或停用时返回空。</summary>
public interface IPlcSnapshotSource
{
    PlcSnapshot? LatestSnapshot { get; }
}
