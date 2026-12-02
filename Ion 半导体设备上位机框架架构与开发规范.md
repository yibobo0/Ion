1. 解决方案分层与目录职责

```plaintext
Ion/
├── Ion.Shell/                        # [装配层] 唯一启动入口、DI 容器组装、模块加载、appsettings.json
├── Ion.Modules.*                     # [表现层] Prism UI 模块（仅负责交互、绑定与视图导航）
│   ├── Ion.Modules.Initialization/   #   启动自检、硬件初始化流水线
│   ├── Ion.Modules.Login/            #   登录认证弹窗与会话入口
│   ├── Ion.Modules.Main/             #   主壳框架、导航栏、顶部 E10 状态条、Home/About
│   ├── Ion.Modules.Operation/        #   自动/手动操作、实时图像、IO 监控、单轴点动
│   ├── Ion.Modules.Analysis/         #   良率统计、OEE/E10 耗时分布、检测历史图表
│   ├── Ion.Modules.Settings/         #   Recipe 配方、点位示教、硬件参数配置
│   └── Ion.Modules.Administration/   #   用户、角色与 RBAC 权限管理
├── Ion.Engine/                       # [设备引擎层] SEMI E10 状态机、安全联锁、工位流程、报警、配方下发
├── Ion.Services/                     # [管理服务层] 认证、用户/角色、历史查询、报表导出等非实时业务
├── Ion.Infrastructure/               # [基础设施层] IonDbContext、仓储、日志、文件/配置持久化
├── Ion.Hardware.*                    # [硬件驱动层] 统一设备契约 -> 品类抽象 -> 厂商驱动 / Mock
│   ├── Ion.Hardware.Core/            #   IDevice、DeviceState、IHardwareManager、硬件事件基类
│   ├── Ion.Hardware.Camera/          #   ICamera、ImageFrame（内存池化）
│   │   ├── Ion.Hardware.Camera.Basler/
│   │   ├── Ion.Hardware.Camera.Hikvision/
│   │   └── Ion.Hardware.Camera.Mock/
│   └── Ion.Hardware.Motion/          #   IMotionController、IAxis、IIoService（纯物理单位）
│       ├── Ion.Hardware.Motion.Googol/
│       └── Ion.Hardware.Motion.Mock/
├── Ion.Core/                         # [领域契约层] 实体、E10/权限枚举、核心接口、全局配置模型（零 UI 依赖）
├── Ion.Shared/                       # [通用工具层] 跨层纯算法、Result 模型、线程/扩展工具
└── Ion.Shared.UI/                    # [公共 UI 层] RegionNames、公共 WPF 控件、样式字典、转换器
```

边界收口约定
- **`Ion.Core` 保持零 UI 依赖**：将 `Ion.Core/Constants/RegionNames.cs` 迁移至 `Ion.Shared.UI`；`Ion.Core` 仅保留数据库实体、领域模型、全局枚举（含 E10 状态与权限码）与跨层契约。
    
- **`Ion.Services` 与 `Ion.Engine` 严格分家**：
    
    - `Ion.Services` 只管“人、权限、历史账本”（Auth、User、Role、数据查询、导出）。
        
    - `Ion.Engine` 只管“机、状态、安全、节拍”（E10 状态机、联锁、报警、多工位自动流程、手动控制门面）。
        
- **预留上位机通信扩展口**：后续对接 Fab 工厂 MES/EAP（SECS/GEM E30 / GEM300）时，单独新增 `Ion.Host.SecsGem` 项目，仅订阅 `Ion.Engine` 暴露的 E10 状态事件、报警事件与数据采集接口，禁止侵入 `Ion.Engine` 内部流程。
## 2. 项目依赖红线（Dependency Rules）

依赖方向必须保持**单向无环**，违反以下红线的引用一律禁止：

|**当前层**|**允许引用的层**|**严格禁止引用的层**|
|---|---|---|
|`Ion.Core` / `Ion.Shared`|仅 .NET BCL 及纯基础包|任何其他 `Ion.*` 项目、任何 WPF/UI 程序集|
|`Ion.Shared.UI`|`Ion.Core`、`Ion.Shared`、WPF/Prism|`Ion.Infrastructure`、`Ion.Services`、`Ion.Engine`、`Ion.Hardware.*`|
|`Ion.Hardware.Core`|`Ion.Core`、`Ion.Shared`|`Ion.Infrastructure`、`Ion.Engine`、UI|
|`Ion.Hardware.Camera/Motion`（抽象）|`Ion.Hardware.Core`、`Ion.Core`、`Ion.Shared`|厂商 SDK、具体驱动实现、`Ion.Engine`|
|`Ion.Hardware.*.Basler/Googol/Mock`|对应的品类抽象层 + 厂商 SDK|其他厂商驱动、`Ion.Engine`、`Ion.Services`、UI|
|`Ion.Infrastructure`|`Ion.Core`、`Ion.Shared`|`Ion.Engine`、`Ion.Hardware.*`、UI|
|`Ion.Services`|`Ion.Core`、`Ion.Shared`、`Ion.Infrastructure`|`Ion.Hardware.*` 具体驱动、UI|
|`Ion.Engine`|`Ion.Core`、`Ion.Shared`、`Ion.Hardware.Core/Camera/Motion`（仅抽象）、`Ion.Infrastructure`（或通过仓储接口）|任何厂商驱动（`Basler`/`Hikvision`/`Googol`）、任何 WPF/UI、`Ion.Modules.*`|
|`Ion.Modules.*`|`Ion.Core`、`Ion.Shared`、`Ion.Shared.UI`、`Ion.Services`、`Ion.Engine`（优先通过门面接口）|**其他 `Ion.Modules.*` 模块**、`Ion.Infrastructure`、`Ion.Hardware.*` 具体驱动|
|`Ion.Shell`|所有需要装配的项目（唯一组合根）|不得承载业务逻辑，仅做 DI 注册、模块目录与配置绑定|

> **铁律 1（模块零互引）**：`Ion.Modules.Operation` 不能直接引用 `Ion.Modules.Settings` 或 `Ion.Modules.Analysis`。模块间通信只能通过 Prism `IEventAggregator`、导航参数 `NavigationParameters` 或共享状态服务完成。
> 
> **铁律 2（驱动零泄漏）**：除 `Ion.Shell` 外，全仓库禁止任何项目引用 `Ion.Hardware.*.Basler/Hikvision/Googol/Mock`。驱动切换完全由 `appsettings.json` 驱动。

## 3. 全局 SEMI E10 设备状态模型规范

半导体设备既要满足 Fab 对 **OEE / MTBF / MTBA** 的标准统计，又要满足底层工控流程的精确调度，因此采用“E10 主状态 + 运行子状态”双层模型。

### 3.1 状态定义与权限/行为约束

|**E10 主状态**|**枚举名**|**典型子状态（EquipmentSubState）**|**三色灯建议**|**允许的操作与锁定规则**|
|---|---|---|---|---|
|**非排产**|`NST` (Non-Scheduled)|`Uninitialized`、`Initializing`、`Offline`|熄灭 / 蓝灯|仅允许执行初始化/回零；禁止启动生产与手动动轴|
|**待机**|`SBY` (Standby)|`Idle`、`WaitingMaterial`、`Homing`|黄灯常亮|允许一键启动自动生产、切换 Recipe、切换至 `ENG` 或 `SDT`|
|**生产**|`PRD` (Productive)|`Running`、`Pausing`、`Paused`、`Stopping`|绿灯常亮（暂停闪烁）|**强制锁定**：单轴点动、手动 IO、关键轴参数与 Recipe 编辑；仅允许暂停/继续/停止/急停|
|**工程**|`ENG` (Engineering)|`ManualDebug`、`Teaching`、`Calibration`|蓝灯常亮|**权限门禁**：需 Engineer 及以上角色；允许在安全联锁保护下点动、示教、单步测试|
|**计划停机**|`SDT` (Scheduled Downtime)|`Maintenance`、`RecipeChangeover`、`Warmup`|黄灯慢闪|需记录停机子原因（PM/换型）；禁止自动生产|
|**非计划停机**|`UDT` (Unscheduled Downtime)|`Alarm`、`EStop`、`HardwareFault`|红灯闪烁 + 蜂鸣|立即挂起/终止自动工位、轴安全停机；**必须先消除故障并执行人工 Reset** 才能回到 `SBY`/`NST`|

### 3.2 状态机治理铁律

1. **单一写入源（Single Source of Truth）**：全局唯一的 `IEquipmentStateMachine` 驻留在 `Ion.Engine`。任何 UI、工位或硬件驱动**严禁**直接修改状态值，只能调用 `RequestTransitionAsync(targetState, subState, reason, operatorId)`。
    
2. **显式迁移表（Whitelist Transitions）**：非法跳转必须被状态机拒绝并记录日志（例如：`PRD` 不能直接跳入 `ENG`，必须先经 `Stopping` → `SBY`；`UDT` 不能直接跳入 `PRD`，必须经 `Reset` 回到 `SBY` 或 `NST`）。
    
3. **E10 耗时自动记账**：每次状态变更自动向持久化管道写入一条 `EquipmentStateLog`（含 `PreviousState`、`CurrentState`、`SubState`、`ReasonCode`、`StartTime`、`DurationMs`、`Operator`），直接供 `Ion.Modules.Analysis` 渲染设备稼动率与停机帕累托图，同时天然对齐 SECS/GEM 的状态事件上报。
    

## 4. `Ion.Engine` 内部组织与设计规范

`Ion.Engine` 是整个上位机的大脑，必须按职责切分内部子目录，禁止写成几千行的 `MachineManager.cs`“上帝类”：

Plaintext

```
Ion.Engine/
├── StateMachine/      # E10 状态机、合法迁移表、状态变更记账器
├── Interlocks/        # 安全联锁引擎（规则注册、动作前置校验、阻断原因返回）
├── Alarms/            # 报警中心（Warning/Critical 分级、三色灯联动、复位清除）
├── Stations/          # StationBase 基类 + 各独立工艺工位（如 LoadStation、InspectionStation）
├── Recipes/           # 配方加载、校验、参数批量下发到 Camera/Motion
├── Pipeline/          # 基于 Channel<T> 的异步数据落盘与高频状态快照发布
└── Facades/           # 暴露给 UI 的受控门面（IMachineControlFacade、IManualControlFacade）
```

### 核心编码约束

- **动作前必过联锁（Interlock First）**：所有具有物理风险的指令（轴运动、回零、气缸/真空电磁阀输出）必须先经过 `IInterlockService.Evaluate(actionKey)`；联锁规则优先采用配置驱动或独立规则类，禁止在按钮命令里散落 `if (doorOpen)`。
    
- **工位基于 `StationBase` 编写**：
    
    - 每个并行工位是一个独立的异步状态循环，步骤使用明确枚举（`Step`），严禁 `Thread.Sleep`（必须使用支持 `CancellationToken` 的 `Task.Delay`）。
        
    - 每个动作节点前后调用 `await CheckPauseOrAbortAsync(ct)`，保证点击“暂停”时设备在安全检查点平稳停下，而非硬杀线程。
        
    - 工位间通过有界队列（`Channel<TransferItem>`）或信号量交接物料，禁止工位之间互相直接调用私有方法。
        
- **落盘不卡节拍**：单片检测结果、传感器曲线、报警记录写入 `Channel<T>`，由后台消费者批量提交到 `IonDbContext`，主工艺循环绝不等待数据库 IO。
    
- **UI 只碰 Facade**：`OperationViewModel` 通过 `IMachineControlFacade` 下发“启动/暂停/停止/复位/切模式”，通过 `IManualControlFacade` 下发“单轴点动/单次拍照”。门面内部统一做 **权限校验 + E10 状态检查 + 联锁检查 + 操作审计日志**。
    

## 5. `Ion.Hardware.*` 硬件层设计规范

1. **统一生命周期（`Ion.Hardware.Core`）**：
    
    - 所有设备实现 `IDevice`：`InitializeAsync()`、`ConnectAsync()`、`DisconnectAsync()`、`ResetAsync()`、`Dispose()`。
        
    - 硬件状态变化或断线通过事件上抛给 `Ion.Engine` 的 `AlarmManager` 统一处理，**硬件层严禁弹窗、严禁直接改写 E10 状态**。
        
    - `IHardwareManager` 按依赖顺序执行初始化（由 `Ion.Modules.Initialization` 驱动进度展示）与安全下电（先停轴断使能，再停相机与 IO）。
        
2. **品类抽象隔离厂商差异**：
    
    - **`Ion.Hardware.Motion`**：所有对外 API 一律使用**物理单位**（`mm`、`°`、`mm/s`、`mm/s²`），脉冲当量与软限位配置在轴参数中由底层换算；提供 `MoveAbsAndWaitAsync(pos, vel, timeout, ct)`，内部统一处理到位判定、超时与急停中断。
        
    - **`Ion.Hardware.Camera`**：封装统一 `ImageFrame`（宽高、像素格式、时间戳、`ArrayPool<byte>` 托管缓冲，实现 `IDisposable`），在驱动层完成 Basler/海康非托管缓冲区的安全拷贝与释放，避免大对象堆（LOH）内存暴涨导致 WPF 卡顿。
        
3. **Mock 驱动视为一等公民**：
    
    - `Ion.Hardware.Camera.Mock` 必须支持从本地目录循环读取真实样本图，并可模拟触发延时与采图失败。
        
    - `Ion.Hardware.Motion.Mock` 必须模拟运动耗时、实时位置插值以及虚拟 DI/急停注入，确保无真机环境下能完整跑通 `Initialization` → `Login` → `Operation` → `Analysis` 全链路。
        

## 6. `Ion.Modules.*` 与 UI 线程治理规范

1. **模块规范化**：每个 `Ion.Modules.*` 必须具备 `<Name>Module.cs`（补齐 `Ion.Modules.Operation` 的模块类与 `ViewModels` 目录），在 `RegisterTypes` 中完成视图导航注册。
    
2. **高频数据 vs 低频事件分离**：
    
    - **高频遥测**（轴当前坐标、IO 实时电平、相机预览帧）：由 `Ion.Engine.Pipeline` 以 10~20ms 更新内存只读快照（`MachineTelemetrySnapshot`），UI 侧使用 `DispatcherTimer` 按 50~100ms 拉取刷新。**严禁**在硬件回调线程或毫秒级循环里发 Prism `EventAggregator`。
        
    - **低频事件**（E10 状态变更、报警产生/消除、单颗料检测完成）：通过 `EventAggregator` 配合 `ThreadOption.UIThread` 订阅，驱动顶部状态栏、报警弹窗与 `AnalysisView` 增量刷新。
        
3. **Code-Behind 约束**：`.xaml.cs` 中只允许纯视图交互逻辑（如密码框安全传递、ScottPlot 图表控件刷新与鼠标十字线交互），严禁出现数据库调用、硬件控制或工艺判断。
    
4. **权限与状态双绑定**：关键操作按钮（启停、示教、参数保存、账号管理）同时绑定 `SessionService` 权限与 `E10State` 允许状态，做到无权限隐藏/禁用、运行态防误触。
    

## 7. 开发防乱速查表（“新代码应该放哪？”）

每次准备新建类或写新功能前，先按此表对号入座：

|**你要写的东西**|**应该放的项目与目录**|**常见放错位置（禁止）**|
|---|---|---|
|数据库表实体、E10 枚举、全局配置 POCO|`Ion.Core/Entities`、`Enums`、`Configuration`|放进 `Ion.Infrastructure` 或 `Ion.Modules.*`|
|Prism Region 名称、公共样式、自定义控件|`Ion.Shared.UI`|留在 `Ion.Core` 或重复复制到各 Module|
|固高卡 P/Invoke、海康/Basler SDK 封装|`Ion.Hardware.Motion.Googol` / `Camera.*`|直接在 `Ion.Engine` 或 `Operation` 调用 SDK|
|安全门/光栅/防撞联锁判断|`Ion.Engine/Interlocks`|写在 `OperationViewModel` 按钮命令里|
|设备自动运行步骤（取料→定位→拍照→判定）|`Ion.Engine/Stations`|写在 `Ion.Services` 或 `OperationView.xaml.cs`|
|报警分级、三色灯控制、故障停机联动|`Ion.Engine/Alarms` & `StateMachine`|写在硬件驱动层或 UI 弹窗里|
|用户/角色 CRUD、历史检测记录分页查询|`Ion.Services`|混进 `Ion.Engine`|
|图表渲染、列表筛选、界面导航|`Ion.Modules.Analysis` / 对应 Module|在 ViewModel 里直接拼 SQL 或操作 `IonDbContext`|

## 8. 日常提交自检清单（PR / Commit Gate）

在每次 `git commit` 前快速核对以下 6 条，守住底线项目就不会乱：

1. **查 `.csproj` 引用**：本次是否引入了违反第 2 节依赖红线的项目引用？
    
2. **查 E10 状态写入**：本次是否有绕过 `IEquipmentStateMachine` 直接修改设备状态的代码？
    
3. **查物理安全**：新增的轴运动或 IO 输出动作，是否已接入 `IInterlockService` 前置检查且在 `PRD` 态做好了手动锁定？
    
4. **查非阻塞与可取消**：工位流程与硬件等待中是否存在 `Thread.Sleep`、`.Result`/`.Wait()` 死锁风险，或忽略 `CancellationToken` 的死循环？
    
5. **查内存与 UI 刷新**：相机采图缓冲是否确定会 `Dispose`？轴位置/IO 状态是否走了快照轮询而非高频事件轰炸？
    
6. **查 Mock 兼容性**：新增的硬件接口能力，是否同步补齐了对应的 `*.Mock` 实现，保证脱机可编译、可启动、可跑流程？