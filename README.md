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

## 权限模型

页面清单集中在 `PermissionCatalog.Pages`，是权限的唯一来源：启动时同步进 `sys_permission` 表，角色勾选即为该清单中的页面。新增业务页面时，在清单里加一行、注册导航，再到「角色权限」中勾选即可。

## 当前状态

- 已完成：Prism 模块化骨架、登录与会话、用户管理、角色与页面级权限、SQLite 持久化。
- 进行中：硬件层（相机 / 运动控制）目前为接口与占位实现，尚未接入真机 SDK；`README` 中的 Mock 实现可用于无硬件调试。

## 许可

尚未指定开源许可证。
