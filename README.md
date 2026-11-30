<div align="center">

# SmartEdge-HMI · 工业边缘网关监控系统

<p align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 8" />
  <img src="https://img.shields.io/badge/WPF-Windows-0078D6?logo=windows&logoColor=white" alt="WPF" />
  <img src="https://img.shields.io/badge/SQLite-WAL%20Mode-003B57?logo=sqlite&logoColor=white" alt="SQLite" />
  <img src="https://img.shields.io/badge/Serilog-Structured%20Logging-FF6A00?logo=serilog&logoColor=white" alt="Serilog" />
  <img src="https://img.shields.io/badge/ScottPlot-5.1-00BFFF" alt="ScottPlot" />
  <br/>
  <img src="https://img.shields.io/badge/Modbus-RTU%20CRC16-important" alt="Modbus RTU" />
  <img src="https://img.shields.io/badge/watchdog-named%20pipe-blue" alt="Watchdog" />
  <a href="https://github.com/YiQiuAcc/SmartEdgeHMI/actions/workflows/ci.yml">
    <img src="https://github.com/YiQiuAcc/SmartEdgeHMI/actions/workflows/ci.yml/badge.svg" alt="CI" />
  </a>
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/License-MIT-green" alt="MIT License" />
  </a>
</p>

**基于 .NET 8 WPF 构建的工业边缘上位机，具备 ArrayPool 缓冲复用的流式协议解析、LTTB 百万级降采样与双进程 Watchdog 守护。配套 ESP 固件与 Node.js 虚拟设备模拟器，覆盖完整开发-仿真-部署链路。**

<br/>

<img src="docs/assets/modbus-connection.gif" alt="SmartEdge-HMI 主界面演示" width="850" />

<br/><br/>

**[下载 Release (v1.2.1)](https://github.com/YiQiuAcc/SmartEdgeHMI/releases/download/v1.2.1/SmartEdgeHMI-1.2.1-win-x64.zip) | 最新版 `v1.2.1` 已发布 | [技术栈](#技术栈) | [完整开发路线](#路线图)**

</div>

<br/>

## 核心特性演示

<table width="100%" style="table-layout: fixed;">
  <tr>
    <th width="50%" align="center">LTTB 海量数据流畅渲染</th>
    <th width="50%" align="center">ISA-18.2 报警状态机交互</th>
  </tr>
  <tr>
    <td align="center"><img src="docs/assets/lttb-downsampling.gif" width="400" alt="LTTB 数据降采样"/><br/><i>10 万条演示遥测 / 5000 点回看</i></td>
    <td align="center"><img src="docs/assets/isa18-alarm-state-machine.gif" width="400" alt="ISA-18.2 状态机"/><br/><i>UNACK → RTN_UNACK → NORMAL</i></td>
  </tr>
  <tr>
    <td><b>突破性能瓶颈</b>：针对海量历史趋势，底层采用 LTTB 算法，将百万级采样点压缩至千点级（100 万点 → 1000 点单次实测 13.8 ms / 分配 7.87 KB，i7-12650H · Windows 11 · .NET 11 运行时；产品目标框架为 net8.0，LTTB 与 SQLite 写入两组已在 .NET 8.0.34 复测，差异 <7%，见<a href="docs/performance-benchmarks.md">性能基准</a>）；2026-11-30 实测 WPF 合成帧率 85–87 FPS（实时 / 历史 1000 点 / 2654 点），图表数据重绘仍按 33 ms（约 30 FPS）定时驱动，未单独统计重绘次数。</td>
    <td><b>工业级报警模型</b>：严格遵循 ISA-18.2 国际标准，实现"未确认/已确认/恢复"的完整闭环，并由独立线程安全分发至 UI。</td>
  </tr>
  <tr>
    <th align="center">运行时多语言无缝切换 (i18n)</th>
    <th align="center">Watchdog 守护进程防护</th>
  </tr>
  <tr>
    <td align="center"><img src="docs/assets/i18n-switching.gif" width="400" alt="国际化切换"/><br/><i>中 / 英实时切换</i></td>
    <td align="center"><img src="https://img.shields.io/badge/Daemon-Active-success?style=for-the-badge&logo=dependabot" width="150" style="margin:80px 0;"/><br/><i>(守护进程为纯后台运行)</i></td>
  </tr>
  <tr>
    <td><b>高度工程化</b>：基于 <code>MarkupExtension</code> 与 <code>ResourceDictionary</code> 实现零闪烁的动态语言切换，无需重启程序。</td>
    <td><b>高可用性保障</b>：主程序与守护进程通过命名管道 (Named Pipe) 维持心跳，实现崩溃秒级自愈与互斥锁 (Mutex) 防呆启动。</td>
  </tr>
  <tr>
    <td colspan="2" align="center">
      <b>v1.2.1 设备控制（阈值回读 / LED）</b><br/>
      <img src="docs/assets/v121-device-control.gif" width="850" alt="阈值回读与 LED 控制"/>
      <br/><i>真机 COM4：阈值 60→30→60 °C，界面「设备阈值」回读；板载 LED 亮/灭。</i>
    </td>
  </tr>
</table>

<p align="center"><i>界面 GIF 已于 2026-11-30 ~ 12-01 按 v1.2.1 重录；LTTB 场景使用 10 万条演示遥测。</i></p>

<br/>

## TL;DR · 太长不看

| 特性                    | 说明                                                                                                                 |
| ----------------------- | -------------------------------------------------------------------------------------------------------------------- |
| **双协议实时通信**      | JSON-Lines（Pipe 无锁流式解析）+ Modbus RTU（半字节查表 CRC16），通过 `IProtocolParser` 接口 + Keyed DI 解耦协议切换 |
| **指令下发通道**        | `DeviceCommunicationCoordinator` 统一管理指令下发，支持设备复位、阈值调整、LED 控制等操作                            |
| **缓冲复用数据通道**    | `Channel<T>` 解耦串口读/写 + `ArrayPool` 缓冲复用实现粘包处理（按零中间分配设计，分配表现未实测）；LTTB 降采样实测每次调用 7.87 KB，见[性能基准](#工程证据) |
| **百万级趋势渲染**      | LTTB（Largest Triangle Three Buckets）降采样算法，100 万点压缩至 1000 点（单次实测 13.8 ms，见[性能基准](#工程证据)），首尾保留 + 三角形面积筛选 |
| **边缘触发报警**        | ISA-18.2 状态机（UNACK → ACK → RTN_UNACK → NORMAL），恢复迟滞防抖机制                                                |
| **SQLite WAL 双缓冲**   | Channel 批量入队（50 条 / 1s 窗口）→ 异步事务刷盘，WAL+NORMAL 批量写实测约 14.8 万行/秒（加查询复合索引后；加索引前约 19.6 万，见[性能基准](#工程证据)），读写分离零锁冲突 |
| **查询全部下推到 SQL**  | 报警历史/报警上下文/趋势查询不再整表读入内存：报警历史 118 µs（旧实现 8.6 ms）、报警上下文 1.1 ms（旧实现 412 ms + 分配 86.7 MB）、趋势 20 万行分配从 80 MB 降到 0.75 MB（见[性能基准](#工程证据)） |
| **数据保留策略**        | 遥测默认保留 30 天、5000 行/批分批删除、200 批安全上限；报警默认不删（审计），可配置，见[数据保留](docs/data-retention.md) |
| **Watchdog 双进程守护** | 命名管道心跳检测，主进程无响应时自动强制重启                                                                         |
| **全链路异步**          | 从 `BaseStream.ReadAsync` → `Pipe.Writer.WriteAsync` → `ValueTask` 协议解析，零 sync-over-async                      |
| **ESP8266 真实固件**    | 支持 WiFi 网页仪表盘 + Modbus RTU 串口双模通信，温湿度仿真引擎 + 板载 LED 控制                                       |
| **虚拟设备模拟器**      | Node.js 双模模拟器，无需硬件即可完成全链路功能验证                                                                   |

---

## 架构概览

### 分层架构

```mermaid
graph TB
    subgraph "Presentation Layer (WPF)"
        MV[MonitorViewModel]
        CV[ConnectionViewModel]
        AHV[AlarmHistoryViewModel]
        TV[TrendViewModel]
        LCV[LogConsoleViewModel]
        CHV[ChartViewModel]
        MainV[MainViewModel]
    end

    subgraph "Core Domain Layer"
        ASM[AlarmStateMachine<br/>ISA-18.2]
        DSC[DeviceStateContainer<br/>状态快照]
        SS[SettingsService]
        LOC[LocalizationService]
    end

    subgraph "Communication Layer"
        DCC[DeviceCommunicationCoordinator<br/>指令下发]
        JSON[JsonProtocolParser<br/>Pipe 流式解析]
        MOD[ModbusProtocolParser<br/>CRC16 + Pipe 轮询]
        IProto["IProtocolParser (Keyed DI)"]
    end

    subgraph "Transport Layer"
        SPS[SerialPortService<br/>ISerialPortService]
        RP[生产者 ReadPortLoop<br/>等待数据]
        FP[消费者 ForwardDataLoop<br/>转发到 Parser]
    end

    subgraph "Data Layer"
        SQL[SqliteRepository<br/>IAlarmRepository + ITelemetryRepository]
        LTTB[LttbDownsampler<br/>百万级降采样]
        Filter[AlarmHistoryFilter<br/>多条件过滤]
    end

    subgraph "System Services"
        WD["Watchdog 进程<br/>(独立 exe)"]
        HC[WatchdogHeartbeatClient<br/>3s 间隔心跳]
        LOG[Serilog<br/>异步文件 + UI Sink]
        I18n[LocalizationService<br/>中/英国际化]
    end

    subgraph "Firmware & Simulator"
        ESP[ESP8266 固件<br/>WiFi + Modbus RTU]
        SIM[Node.js 模拟器<br/>JSON / Modbus 双模]
    end

    SPS --> RP
    SPS --> FP
    FP -->|OnDataReceivedAsync| IProto
    IProto --> JSON
    IProto --> MOD
    DCC -->|指令下发| SPS
    JSON -->|DeviceTelemetry| MV
    MOD -->|SensorReading| MV
    MV --> ASM
    MV --> DSC
    CHV --> DSC
    ASM --> AHV
    MV --> SQL
    TV --> SQL
    TV --> LTTB
    HC -.->|命名管道| WD
    ESP -->|Modbus RTU / 串口| SPS
    SIM -->|JSON 或 Modbus| SPS
```

### 数据流

```mermaid
sequenceDiagram
    participant HW as 硬件/模拟器
    participant SP as SerialPortService
    participant Parser as 协议解析器 (IProtocolParser)
    participant Coord as DeviceCommunicationCoordinator
    participant VM as MonitorViewModel
    participant State as AlarmStateMachine
    participant DB as SqliteRepository

    loop 每帧到达
        HW->>SP: BaseStream.ReadAsync
        SP->>SP: ReadPortLoop → Channel.TryWrite
        SP->>Parser: await OnDataReceivedAsync
        Parser->>Parser: JSON 反序列化 / Modbus CRC16 校验
        Parser->>VM: SensorReading / DeviceTelemetry
        VM->>DB: SaveTelemetryAsync (Channel 批量)
        VM->>State: Evaluate(payload)
        alt 报警触发
            State->>VM: AlarmRecord
            VM->>DB: SaveAlarmRecordAsync (直写)
            VM->>VM: HasPendingAlarms = true
        end
    end

    loop 上位机指令下发
        Coord->>SP: 下发指令报文 (Modbus FC06 / 其他)
        SP->>HW: SerialPort.WriteAsync
    end
```

---

## 核心功能

### 双协议通信

| 协议           | 数据格式              | 方向                        | 特点                                                   |
| -------------- | --------------------- | --------------------------- | ------------------------------------------------------ |
| **JSON-Lines** | 换行符分隔 JSON       | 设备 → 上位机（主动上报）   | `System.IO.Pipelines` 无锁流式解析，`ArrayPool` 缓冲复用 |
| **Modbus RTU** | 03 读/06 写保持寄存器 | 双向（轮询应答 + 指令下发） | 半字节查表 CRC16，Pipe 滑动窗口粘包处理，1s 定时轮询   |

### 指令下发 (DeviceCommunicationCoordinator)

- 统一封装指令下发逻辑，通过 `IDeviceCommunicationCoordinator` 接口抽象
- 支持设备复位 (Reset)、报警阈值调整 (Configure)、LED 状态控制 (SetLed) 等操作
- 通过 Keyed Service DI 按协议类型自动选择解析器

### 实时监控

- 连接状态指示灯（红/绿）、COM 口/波特率/协议选择
- ScottPlot 实时曲线图（ChartViewModel 驱动，30 FPS DataLogger）
- 温度报警阈值滑块（防抖保存）、设备阈值回读、设备紧急复位按钮、板载 LED 开关（状态回读）

### 报警与日志

- **边缘触发报警状态机**（ISA-18.2）：上升沿记录、恢复迟滞计数（3 帧连续正常才判定恢复），防止阈值边界震荡
- 报警历史支持按设备/时间段/报警码/报警状态多条件组合过滤 (`AlarmHistoryFilter`)
- `AlarmStatesChanged` 事件驱动 UI 更新，支持一键确认 (AcknowledgeAll)
- 系统日志实时展示，ERROR 级别红色高亮

### 图表管理 (ChartViewModel)

- 独立 ViewModel 管理实时/历史数据流，不直接操作 ScottPlot 控件
- `LiveDataPointAdded` 事件驱动实时曲线更新
- `HistoryDataLoaded` 事件加载历史趋势，配合 LTTB 降采样
- `ClearToLiveMode` 从历史模式切回实时模式

### 边缘存储

- SQLite WAL 模式 + 临时内存存储
- **遥测双缓冲批量写入**：Channel 收集遥测数据，50 条或 1s 超时触发异步事务提交（`SqliteTelemetryRepository` 中 `BatchSize=50` / `FlushIntervalMs=1000`）
- **报警直写**：每条报警实时 INSERT，确保不丢失
- Dapper 类型处理器：`Temperature`/`Humidity`/`DataQuality` 自定义类型处理器自动映射 SQLite 列
- 表结构自动迁移
- **查询下推**：报警历史 `WHERE + LIMIT`、报警上下文按报警时间窗口逐条查询、趋势查询 SQL 分桶取每桶温度 min/max 两个真实采样点（保留尖峰），不再把整表读进内存；`(DeviceId, Timestamp)` 复合索引支撑窗口查询
- **保留策略**：后台服务按 `RetentionDays`（默认 30 天）分批清理遥测，报警默认保留不删；库文件达到上界而非无限增长，细节见 [data-retention.md](docs/data-retention.md)
- LTTB 降采样确保海量历史数据可视化性能

### 双进程 Watchdog

| 组件                      | 角色                 | 技术                                    |
| ------------------------- | -------------------- | --------------------------------------- |
| `SmartEdgeHMI.Watchdog`   | 守护进程（独立 exe） | NamedPipeServerStream，10s 心跳超时检测 |
| `WatchdogHeartbeatClient` | HMI 心跳客户端       | 3s 间隔发送 `"hb"`，自动重连            |

```mermaid
sequenceDiagram
    participant HMI as SmartEdgeHMI
    participant WD as Watchdog 进程
    participant OS as 操作系统

    HMI->>WD: 连接命名管道
    loop 每 3s
        HMI->>WD: 发送心跳 "hb"
    end
    Note over HMI,WD: 正常运行
    HMI--xWD: 心跳中断
    WD->>WD: 检测到 10s 无心跳
    WD->>OS: Kill 进程树
    WD->>OS: 重新启动 HMI
    HMI->>WD: 重新连接命名管道
```

### 值对象

- `Temperature`：摄氏度温标，`FromCelsius` / `FromRawModbus` / 隐式运算符重载
- `Humidity`：百分比湿度，`FromPercent` / `FromRawModbus`
- 与 SQLite 之间通过 Dapper `TypeHandler` 自动转换

### 固件 (Firmware)

ESP8266 真实硬件固件 (PlatformIO)，支持双模通信：

| 特性                | 说明                                                                |
| ------------------- | ------------------------------------------------------------------- |
| **WiFi 网页仪表盘** | 内嵌 HTML/CSS/JS 实时看板，1Hz AJAX 异步刷新                        |
| **Modbus RTU 从站** | 6 个保持寄存器（温度/湿度/状态/错误码/LED/阈值回读），支持 FC03 读 + FC06 写 |
| **温湿度仿真引擎**  | 随机波动模型，超阈值自动触发报警状态                                |
| **板载 LED 控制**   | 上位机可远程控制 LED 状态，复位时闪烁 3 次                          |
| **LED 物理反馈**    | 执行设备复位命令时，LED 快速闪烁 3 次提供物理操作确认               |

### 虚拟设备模拟器 (Simulator)

Node.js 双模模拟器，无需硬件即可验证全链路功能：

| 模式        | 命令                  | 说明                                  |
| ----------- | --------------------- | ------------------------------------- |
| JSON 模式   | `pnpm run sim:json`   | 主动上报 JSON-Lines 数据，1 次/秒     |
| Modbus 模式 | `pnpm run sim:modbus` | 一问一答 Modbus RTU，模拟真实设备应答 |
| 链路噪声    | `pnpm run sim:noise`  | Modbus 模式 + 周期注入坏 CRC / 截断 / 长帧 |

**故障注入（报警链路 E2E）**：附加 `--fault-window <开始秒> <持续秒>` 与可选 `--fault-code <错误码>`（默认 302）后，模拟器按时间确定地进入/退出故障态——窗口期内 JSON 报文强制 `"status": 4` 并附加 `err_code`，Modbus 寄存器 2/3 同步返回故障值，进入/退出各打印一行 `[FAULT]` 日志，用于上位机报警触发/确认链路的端到端验证：

```
pnpm run sim:fault    # 等价于 node virtual-device.js json COM2 115200 --fault-window 10 8
```

不传 `--fault-window` 时行为与原来完全一致。

**链路噪声注入（容错验证）**：`--noise` 在 Modbus 模式下每 1.2 s 注入一个非法帧（截断、坏 CRC、错误从站、未知功能码或长帧），用于验证解析器重新对齐与"无脏数据"；2026-11-27 虚拟串口验证结果见 [记录](docs/archive/link-noise-validation-2026-11-27.md)。

---

## 项目结构

```
SmartEdgeHMI/                    # 主应用：入口、DI 容器、全局配置
├── Common/                      # 公共定义：系统常量、设置模型、枚举
├── Core/                        # 核心领域层
│   ├── Domain/
│   │   ├── MachineState/        # 报警状态机 (ISA-18.2) + 设备状态容器
│   │   └── ValueObjects/        # 值对象 (Temperature / Humidity)
│   └── Services/                # 核心服务（设置、国际化、Watchdog 心跳）
├── Protocols/                   # 协议层：串口传输 + 协议解析 (Keyed DI)
│   ├── Parsers/
│   │   ├── Json/                # JSON-Lines 流式解析器
│   │   └── Modbus/              # Modbus RTU 解析器 (CRC16 查表、报文工具)
│   └── Transports/
│       └── Serial/              # 串口服务（双线程 Channel 读写）
├── Data/                        # 数据持久化层
│   ├── Entities/                # 报警记录、遥测数据实体
│   ├── Filters/                 # 报警历史多条件过滤器
│   └── Repositories/            # SQLite 仓储（双缓冲批量写入）
├── Models/                      # 传输模型层
│   ├── Dtos/                    # 通信契约（上行/下行报文）
│   ├── Messages/                # 强类型 Messenger 事件
│   └── Logging/                 # 系统日志模型
├── ViewModels/                  # MVVM 视图模型（连接/监控/报警/趋势/日志/图表）
├── Views/                       # WPF 界面
│   ├── Controls/                # 用户控件（连接栏、监控面板、图表、报警日志选项卡）
│   ├── Converters/              # 值转换器
│   └── Windows/                 # 主窗口定义
├── Utils/                       # 基础设施工具
│   ├── Logging/                 # 自定义 Serilog Sink (输出到 UI)
│   ├── Math/                    # LTTB 三角形面积降采样
│   └── UI/                      # 批量添加 ObservableCollection
├── Extensions/                  # DI 容器扩展注册
├── Resources/                   # WPF 资源字典（颜色、中/英字符串）
├── appsettings.json             # 全局配置
├── App.xaml / App.xaml.cs       # 应用入口（Mutex 防重复启动 + 全局异常处理）
└── SmartEdgeHMI.csproj          # .NET 8 WPF 项目文件

SmartEdgeHMI.Watchdog/           # 独立 Watchdog 守护进程（命名管道、进程监控/重启）
SmartEdgeHMI.Tests/              # 单元测试（144 个：状态机、协议、CRC、串口传输、LTTB、SQLite、设置与重连）
Firmware/                        # ESP8266 真实硬件固件 (PlatformIO)
└── src/                         # 固件源码（WiFi 网页仪表盘 + Modbus RTU 从站）
Simulator/                       # Node.js 虚拟设备模拟器（JSON / Modbus 双模）
```

---

## 快速开始

### 前置条件

- .NET 8 SDK
- Node.js 18+（运行模拟器）
- 虚拟串口软件（如 VSPD、com0com），用于模拟 COM 口对联

### 启动

```bash
# 1. 配置虚拟串口对联（如 COM1 ↔ COM2）

# 2. 启动模拟器（终端 1）
cd Simulator
pnpm install
pnpm run sim:json     # JSON 模式（主动上报，1s/次）
# 或
pnpm run sim:modbus   # Modbus 模式（一问一答）
# 或
pnpm run sim:noise    # Modbus + 链路噪声注入（容错验证）

# 3. 启动 WPF 上位机（终端 2）
dotnet run --project SmartEdgeHMI/SmartEdgeHMI.csproj

# 4. 在 UI 中选择对应 COM 口、波特率 115200，点击连接
```

### 运行单元测试

```bash
dotnet test SmartEdgeHMI.Tests/SmartEdgeHMI.Tests.csproj
# 期望：144 passed，0 failed（2026-11-30 实测口径）
```

### 烧录固件 (可选)

```bash
# 使用 PlatformIO 烧录 ESP8266 固件
cd Firmware
# 编辑 src/secrets.h 填入 WiFi 凭据
pio run --target upload
```

---

## 技术栈

| 层次       | 技术选型                                                      |
| ---------- | ------------------------------------------------------------- |
| UI 框架    | WPF (.NET 8)                                                  |
| 架构模式   | MVVM（CommunityToolkit.Mvvm 源码生成器）                      |
| 物理通信   | System.IO.Ports（串口）                                       |
| 协议解析   | JSON-Lines、Modbus RTU（半字节查表 CRC16）                    |
| 协议解耦   | Keyed Service DI（`IProtocolParser` 按 "JSON"/"Modbus" 注入） |
| 数据通道   | System.Threading.Channels（批量缓冲 + 直接 await）            |
| 实时图表   | ScottPlot.WPF（SkiaSharp 渲染，30 FPS）                       |
| 边缘存储   | SQLite + Dapper（WAL 模式 + TypeHandler）                     |
| 日志       | Serilog（异步文件 + WPF UI Sink + Enrichers.Thread）          |
| 依赖注入   | Microsoft.Extensions.DependencyInjection（KeyedService）      |
| 进程守护   | System.IO.Pipes（NamedPipeServerStream）                      |
| 配置       | Microsoft.Extensions.Configuration（JSON + 强类型绑定）       |
| 数据管道   | System.IO.Pipelines（流式解析 + 缓冲复用）                    |
| 单元测试   | xUnit v3（144 tests，覆盖状态机/协议/CRC/串口传输/LTTB 降采样/SQLite 数据层）|
| 硬件固件   | PlatformIO + ESP8266（Arduino框架）                           |
| 设备模拟器 | Node.js + serialport + modbus-serial                          |

---

## 工程证据

| 证据 | 状态与口径 | 链接 |
| --- | --- | --- |
| 文档索引 | 使用 / 工程 / 验证 / 发布 / 归档分类入口 | [docs/README.md](docs/README.md) |
| CI 门禁 | restore → build(Release) → test → format 四步（windows-latest）；实时结果以徽章为准 | [.github/workflows/ci.yml](.github/workflows/ci.yml) |
| 单元测试 | 144 通过 / 0 失败 / 0 跳过（2026-11-30 `dotnet test -c Release --no-build` 实测） | `dotnet test SmartEdgeHMI.sln -c Release` |
| format 门禁 | `dotnet format --verify-no-changes` 退出码 0（2026-11-22 实测） | 同 CI 第 4 步 |
| 注释规范 | 项目统一标准：注释类型选择、XML 文档门槛、六类必写契约（并发/异步/缓冲/协议/状态机/性能）、格式与禁止事项，附自检命令与正反例 | [docs/comment-guidelines.md](docs/comment-guidelines.md) |
| 性能基准 | BenchmarkDotNet 实测：LTTB 100 万点 → 1000 点单次 13.8 ms / 分配 7.87 KB；SQLite WAL+NORMAL 批量事务（50 条/批）约 14.8 万行/秒；查询下推后报警历史 118 µs、报警上下文 1.1 ms、趋势 20 万行分配 0.75 MB；真实串口 31.0 请求/s、UI 合成帧率 85–87 FPS | [docs/performance-benchmarks.md](docs/performance-benchmarks.md) |
| 故障复盘 | 串口关闭后 CTS 释放竞态（未观察 Task 异常）；Watchdog 心跳管道同名串台：根因 / 修复 / 防复发约定 | [docs/postmortems.md](docs/postmortems.md) |
| 数据保留 | 遥测 30 天分批清理 / 报警默认不删 / 库文件不缩小的边界说明 | [docs/data-retention.md](docs/data-retention.md) |
| 发布包 | `tools/package.ps1` 一键产出 self-contained zip（78.27 MB，511 个文件）+ SHA256；`verify-release.ps1` 四项检查退出码 0；[v1.2.1 Release 页](https://github.com/YiQiuAcc/SmartEdgeHMI/releases/tag/v1.2.1)已建立，回下载 SHA256 复核一致 | [tools/package.ps1](tools/package.ps1) · [v1.2.1 检查表](docs/release-checklist-v1.2.1.md) |
| 真实硬件验收 | **2026-11-22 v1.2.0 两轮六项全过（带备注）**；**2026-11-30 v1.2.1 真机六项全过（带备注）**：F-4 阈值回读/UI 8/8、F-6 LED 回读/UI 4/4 + 物理 LED 目视、HW-01 2h（7193 行 / 0 ERR/WRN）、HW-02 拔插 3 轮、HW-03 注入 98 帧、HW-05 断电 5 s、HW-06 重启、V121-10 互操作通过、V121-12 串口 31.0 req/s + UI 合成 85–87 FPS；发现并修复 F-7（命令帧与轮询帧竞争丢失） | [2026-11-22](docs/archive/hardware-validation-2026-11-22.md) · [2026-11-30](docs/archive/hardware-validation-2026-11-30.md) · [验收模板](docs/hardware-validation.md) |
| 里程碑与发布 | v1.2 目标 / DoD / 任务表；v1.2.0 发布说明与检查表；v1.1.0 标签与发布包追溯；v1.2.1 发布说明与检查表 | [v1.2 计划（归档）](docs/archive/next-steps-v1.2.md) · [v1.2.0 发布说明](docs/release-notes-v1.2.0.md) · [v1.1.0 追溯（归档）](docs/archive/traceability-v1.1.0.md) · [v1.2.1 发布说明](docs/release-notes-v1.2.1.md) |
| 现场操作手册 | 面向现场工程师：安装启动 / 连接 / 阈值 / 报警 / 备份回滚 / 常见问题，每条行为描述附依据出处 | [docs/user-manual.md](docs/user-manual.md) |

---

## 路线图

详见 [ROADMAP.md](ROADMAP.md) — 各阶段完成情况、工程化补全与 v1.2 里程碑记录。
