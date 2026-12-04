# Ion 视觉控制平台

基于 **.NET 10 + WPF** 的工业视觉控制上位机框架。采用 Prism 模块化架构，内置登录、用户管理与角色权限，硬件层（相机 / 运动控制）通过接口抽象，可替换真实厂商实现或 Mock 实现。

![登录界面](shots/01-login.png)
![主界面](shots/02-main.png)

## 技术栈

| 分类 | 选型 |
| --- | --- |
| 运行时 | .NET 10（`net10.0` / `net10.0-windows`） |
| UI | WPF + [WPF-UI](https://github.com/lepoco/wpfui) 4.3（Fluent 设计语言） |
| 架构 | [Prism](https://prismlibrary.com/) 9 + DryIoc，模块化 + MVVM |
| 数据 | SqlSugarCore + SQLite（CodeFirst 建表） |
| 测试 | xUnit |

## 项目结构

```
Ion.slnx
├─ Ion.Shell                    启动外壳：Prism Application、登录后进主窗口
├─ Core/                        领域与基础设施
│  ├─ Ions.Core                实体（User/Role/Permission）、权限目录、口令哈希、配置模型
│  ├─ Ion.Infrastructure       SQLite 上下文、建表与种子数据
│  ├─ Ion.Services             认证、会话、用户、角色等业务服务
│  ├─ Ion.Shared               通用共享类型
│  └─ Ion.Shared.UI            UI 共享资源
├─ Modules/                     业务模块（Prism IModule）
│  ├─ Ion.Modules.Initialization  配置加载 → 建库建表 → 种子数据（最先加载）
│  ├─ Ion.Modules.Login           登录窗口
│  ├─ Ion.Modules.Main            主框架视图
│  └─ Ion.Modules.Administration  首页 / 用户管理 / 角色权限
├─ Hardware/                    硬件抽象与厂商实现
│  ├─ Ion.Hardware.Core         硬件通用约定
│  ├─ Ion.Hardware.Plc          PLC 设备契约和快照，Beckhoff / Mock 实现
│  ├─ Ion.Hardware.Camera       ┄ 相机接口；Basler / Hikvision / Mock 实现
│  └─ Ion.Hardware.Motion       ┄ 运动控制接口；Googol / Mock 实现
└─ Ion.Core.Tests               xUnit 测试
```

## 快速开始

环境要求：Windows + [.NET 10 SDK](https://dotnet.microsoft.com/download)。

```powershell
# 还原并编译
dotnet build Ion.slnx

# 运行
dotnet run --project Ion.Shell
```

首次启动会自动创建 SQLite 数据库并写入种子数据，默认位置为 `<输出目录>/Data/ion.db`。

默认管理员账号：

| 用户名 | 口令 |
| --- | --- |
| `admin` | `admin123` |

> 该口令仅用于本地开发调试，正式部署前请立即修改。

## 配置

`Ion.Shell/appsettings.json`：

```json
{
  "App": {
    "CompanyName": "Ion 智能装备有限公司",
    "ProductName": "Ion 视觉控制平台",
    "Version": "1.0.0",
    "DatabasePath": ""
  }
}
```

数据库路径优先级：环境变量 `ION_DB_PATH` > `App:DatabasePath` > 默认 `Data/ion.db`。

## PLC 设备接入

登录后打开「设备调试」可以观察 PLC 连接状态和轮询数据。默认配置选择 `Mock`。现场部署时，在 `Hardware:Plc` 下选择 `Driver = Beckhoff`，填写现有 PLC Runtime 的 `AmsNetId` 和 `AdsPort`，并确认上位机和 PLC 已配置对应的 ADS 路由。禁用 PLC 时设置 `IsEnable = false`。

| 本期点表 | 设备层含义 |
| --- | --- |
| `.stIOState_s` | 46 字节的 I/O 反馈，含原始温度值、限位和急停输入 |
| `.stInterLockData_s` | 23 字节的 PLC 联锁反馈 |
| `.stLElevatorMotorState_s` | 189 字节的左片库轴反馈，含位置、速度和错误码 |
| `.iConnectHeart`、`.bIfConnected_cs` | 连接期间维护的计数心跳和翻转位 |
| `.bQueryLRobotPara`、`.bQueryRRobotPara` | 显式请求左、右机械手查询参数 |

`IHardwareManager` 管理设备生命周期。`PlcAccessService` 对同一台 `IPlcController` 轮询，一轮完整读取后发布不可变快照。快照时间是主机完成本轮采集的时间，三个数据块来自分别执行的 ADS 读取。界面注入 `IPlcSnapshotSource`，直接读取最近的快照。

```csharp
// 调试页或状态显示。null 表示当前没有可用样本。
var position = snapshots.LatestSnapshot?.LeftElevator.ActualPosition;

// 需要查询机械手参数的流程注入 IPlcCommands。
await commands.RequestRobotParametersAsync(RobotSide.Left, cancellationToken);
```

查询方法返回时，驱动已完成请求位的写入。后续如增加需要判断到位、超时、互斥的运动流程，由 Engine 的工位服务负责这些条件和步骤，复用同一设备的命令接口。Beckhoff 的符号、句柄、字节布局只出现在厂商驱动中。添加新点时可对照现有解码测试，用已知字节验证字段类型、顺序和长度，再接入快照。

## 权限模型

页面清单集中在 `PermissionCatalog.Pages`，是权限的唯一来源：启动时同步进 `sys_permission` 表，角色勾选即为该清单中的页面。新增业务页面时，在清单里加一行、注册导航，再到「角色权限」中勾选即可。

## 当前状态

- 已完成：Prism 模块化骨架、登录与会话、用户管理、角色与页面级权限、SQLite 持久化。
- 进行中：硬件层（相机 / 运动控制）目前为接口与占位实现，尚未接入真机 SDK；`README` 中的 Mock 实现可用于无硬件调试。

## 许可

尚未指定开源许可证。
