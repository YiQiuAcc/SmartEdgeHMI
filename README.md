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

**基于 .NET 8 WPF 构建的工业边缘上位机，具备 ArrayPool 缓冲复用的流式协议解析、LTTB 百万级降采样与双进程 Watchdog 守护。配套 ESP8266 固件与 Node.js 虚拟设备模拟器，覆盖完整开发-仿真-部署链路。**

<br/>

<img src="docs/assets/modbus-connection.gif" alt="SmartEdge-HMI 主界面演示" width="850" />

<br/><br/>

**[下载 Release (v1.2.1)](https://github.com/YiQiuAcc/SmartEdgeHMI/releases/download/v1.2.1/SmartEdgeHMI-1.2.1-win-x64.zip) | [发布说明](docs/release-notes-v1.2.1.md) | [操作手册](docs/user-manual.md) | [技术栈](#技术栈) | [路线图](#路线图)**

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
    <td><b>海量趋势降采样</b>：底层采用 LTTB 算法，将百万级采样点压缩至千点级（100 万点 → 1000 点在 .NET 8 上实测约 14.7 ms / 恒定分配 7.87 KB，见<a href="docs/performance-benchmarks.md">性能基准</a>）；实测 WPF 合成帧率 85–87 FPS，图表数据重绘按 33 ms（约 30 FPS）定时驱动。</td>
    <td><b>工业级报警模型</b>：遵循 ISA-18.2 标准，实现“未确认 / 已确认 / 恢复”完整闭环与恢复迟滞防抖，线程安全分发至 UI。</td>
  </tr>
  <tr>
    <th align="center">运行时多语言无缝切换 (i18n)</th>
    <th align="center">Watchdog 守护进程防护</th>
  </tr>
  <tr>
    <td align="center"><img src="docs/assets/i18n-switching.gif" width="400" alt="国际化切换"/><br/><i>中 / 英实时切换</i></td>
    <td align="center"><img src="https://img.shields.io/badge/Daemon-Active-success?style=for-the-badge&logo=dependabot" width="150" style="margin:80px 0;"/><br/><i>(守护进程纯后台运行)</i></td>
  </tr>
  <tr>
    <td><b>零闪烁动态切换</b>：基于 <code>MarkupExtension</code> 与 <code>ResourceDictionary</code> 实现中/英文即时切换，无需重启。</td>
    <td><b>高可用进程守护</b>：主程序与守护进程通过按安装目录派生的命名管道维持心跳，支持崩溃秒级自愈与 Mutex 单实例防呆。</td>
  </tr>
  <tr>
    <td colspan="2" align="center">
      <b>设备控制（阈值回读 / 板载 LED）</b><br/>
      <img src="docs/assets/v121-device-control.gif" width="850" alt="阈值回读与 LED 控制"/>
      <br/><i>真机实测：阈值 60→30→60 °C 界面「设备阈值」回读，板载 LED 远程亮/灭。</i>
    </td>
  </tr>
</table>

<p align="center"><i>以上界面演示基于 v1.2.1 录制；LTTB 场景使用 10 万条演示遥测。</i></p>

<br/>

## TL;DR · 核心能力

| 特性 | 说明 |
| --- | --- |
| **双协议实时通信** | JSON-Lines（Pipe 流式解析）+ Modbus RTU（半字节查表 CRC16），通过 `IProtocolParser` + Keyed DI 解耦切换 |
| **指令下发通道** | `DeviceCommunicationCoordinator` 统一管理设备复位、阈值调整与 LED 控制，串口写锁内置最小帧间隔防 T3.5 粘连 |
| **缓冲复用数据通道** | `Channel<T>` 解耦串口读/写 + `ArrayPool` 缓冲复用处理粘包/断包；LTTB 降采样实测每次恒定分配 7.87 KB |
| **百万级趋势渲染** | LTTB（Largest Triangle Three Buckets）降采样，100 万点压缩至 1000 点约 14.7 ms（.NET 8 实测），保留首尾与视觉峰值 |
| **边缘触发报警** | ISA-18.2 四态状态机（`UNACK → ACK → RTN_UNACK → NORMAL`），恢复迟滞计数防边界抖动 |
| **SQLite WAL 双缓冲** | Channel 批量入队（50 条 / 1 s 窗口）→ 异步事务刷盘，WAL+NORMAL 批量写入约 14.3 万行/秒（.NET 8 实测），读写分离 |
| **查询下推到 SQL** | 报警历史 118 µs（原 8.5 ms）、报警上下文 1.16 ms（原 488 ms / 86.7 MB）、趋势 20 万行内存分配 80 MB → 0.75 MB |
| **数据保留策略** | 遥测默认保留 30 天、5000 行/批分批清理；报警默认不删（审计保留），见 [data-retention.md](docs/data-retention.md) |
| **Watchdog 双进程守护** | 目录派生命名管道心跳检测，主进程异常或无响应时自动重启并恢复连接 |
| **全链路异步** | 从串口读取 → `Pipe.Writer` → `ValueTask` 协议解析，避免 sync-over-async |
| **ESP8266 真实固件** | WiFi 网页仪表盘 + Modbus RTU 串口从站，温湿度仿真引擎 + 板载 LED 控制 |
| **虚拟设备模拟器** | Node.js 双模模拟器，支持故障窗口与链路噪声注入，无硬件即可验证全链路 |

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
        HW->>SP: 串口读取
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
        Coord->>SP: 下发指令报文 (Modbus FC06 / JSON)
        SP->>HW: SerialPort.WriteAsync
    end
```

---

## 核心功能

### 双协议通信

| 协议 | 数据格式 | 方向 | 特点 |
| --- | --- | --- | --- |
| **JSON-Lines** | 换行符分隔 JSON | 设备 → 上位机（主动上报） | `System.IO.Pipelines` 流式解析，`ArrayPool` 缓冲复用 |
| **Modbus RTU** | FC03 读 / FC06 写保持寄存器 | 双向（轮询应答 + 指令下发） | 半字节查表 CRC16，Pipe 滑动窗口粘包处理，1 s 定时轮询 |

### 指令下发 (`DeviceCommunicationCoordinator`)

- 通过 `IDeviceCommunicationCoordinator` 统一封装设备复位 (`Reset`)、报警阈值调整 (`Configure`) 与 LED 状态控制 (`SetLed`)
- 通过 Keyed Service DI 按协议类型自动路由至对应实现

### 实时监控与图表 (`ChartViewModel`)

- 连接状态指示灯（红/绿）、COM 口 / 波特率 / 协议选择与启动自动重连
- ScottPlot 实时曲线（30 FPS DataLogger），支持切换历史趋势回看并配合 LTTB 降采样
- 温度报警阈值滑块（3 s 防抖保存并下发）、设备阈值回读、设备紧急复位、板载 LED 开关与状态回读

### 报警与日志

- **ISA-18.2 边缘触发状态机**：上升沿记录，连续 3 帧（可配）正常才判定恢复，防止阈值边界震荡
- 报警历史支持按设备 / 时间段 / 报警码 / 状态组合过滤 (`AlarmHistoryFilter`)，支持单条与一键确认
- 系统日志实时展示，ERROR 级别红色高亮，按上限批量裁剪内存队列

### 边缘存储

- SQLite WAL 模式 + 临时内存存储，启动自动建表与迁移索引
- **遥测双缓冲批量写入**：Channel 收集遥测，每 50 条或 1 s 触发异步事务提交
- **报警直写**：每条报警实时 INSERT，确保审计记录不丢失
- **查询下推**：报警历史 `WHERE + LIMIT`、报警上下文按窗口逐条查询、趋势查询 SQL 分桶保留尖峰；`(DeviceId, Timestamp)` 复合索引支撑窗口查询
- **保留策略**：后台服务按 `RetentionDays`（默认 30 天）分批清理遥测，报警默认保留，详见 [data-retention.md](docs/data-retention.md)

### 双进程 Watchdog

| 组件 | 角色 | 机制 |
| --- | --- | --- |
| `SmartEdgeHMI.Watchdog` | 守护进程（独立 exe） | 目录派生 `NamedPipeServerStream`，10 s 心跳超时重启（通道未绑定时失效安全降级） |
| `WatchdogHeartbeatClient` | HMI 心跳客户端 | 3 s 间隔发送 `"hb"`，自动重连 |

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

### 固件 (`Firmware`)

ESP8266 真实硬件固件（PlatformIO），支持双模通信：

| 特性 | 说明 |
| --- | --- |
| **WiFi 网页仪表盘** | 内嵌 HTML/CSS/JS 实时看板，1 Hz AJAX 刷新 |
| **Modbus RTU 从站** | 6 个保持寄存器（温度 / 湿度 / 状态 / 错误码 / LED / 阈值回读），支持 FC03 读 + FC06 写 |
| **温湿度仿真引擎** | 随机波动模型，超阈值自动触发报警状态 |
| **板载 LED 控制与反馈** | 支持远程开关控制；执行设备复位时 LED 快速闪烁 3 次提供物理确认 |

### 虚拟设备模拟器 (`Simulator`)

Node.js 双模模拟器，无需硬件即可验证全链路功能：

| 模式 | 命令 | 说明 |
| --- | --- | --- |
| JSON 模式 | `pnpm run sim:json` | 主动上报 JSON-Lines 数据，1 次/秒 |
| Modbus 模式 | `pnpm run sim:modbus` | 一问一答 Modbus RTU，模拟真实设备应答 |
| 故障注入 | `pnpm run sim:fault` | 按时间窗口确定性进入/退出故障态，验证报警链路 E2E |
| 链路噪声 | `pnpm run sim:noise` | Modbus 模式 + 周期注入坏 CRC / 截断 / 错从站 / 未知功能码 / 长帧 |

---

## 项目结构

```
SmartEdgeHMI/                    # 主应用：入口、DI 容器、全局配置
├── Common/                      # 公共定义：系统常量、配置模型、启动校验、枚举
├── Core/                        # 核心领域层
│   ├── Domain/
│   │   ├── MachineState/        # 报警状态机 (ISA-18.2) + 设备状态容器
│   │   └── ValueObjects/        # 值对象 (Temperature / Humidity)
│   └── Services/                # 设置持久化、国际化、Watchdog 心跳
├── Protocols/                   # 协议层：串口传输 + 协议解析 (Keyed DI)
│   ├── Parsers/
│   │   ├── Json/                # JSON-Lines 流式解析器
│   │   └── Modbus/              # Modbus RTU 解析器 (CRC16 查表、报文工具)
│   └── Transports/
│       └── Serial/              # 串口服务（Channel 读写与自动重连）
├── Data/                        # 数据持久化层
│   ├── Entities/                # 报警记录、遥测数据实体
│   ├── Filters/                 # 报警历史多条件过滤器
│   ├── Repositories/            # SQLite 仓储（双缓冲批量写 + 查询下推）
│   └── Retention/               # 数据保留后台清理服务
├── Models/                      # 传输模型（DTO、Messenger 消息、日志模型）
├── ViewModels/                  # MVVM 视图模型（连接/监控/报警/趋势/日志/图表）
├── Views/                       # WPF 视图、自定义控件与值转换器
├── Utils/                       # 基础设施工具（UI 日志 Sink、LTTB 降采样、批量集合）
├── Extensions/                  # DI 容器注册扩展
├── Resources/                   # 颜色主题与中/英字符串资源字典
├── appsettings.json             # 默认配置与数据库/保留策略参数
├── App.xaml / App.xaml.cs       # 入口（Mutex 单实例、全局异常处理、配置校验）
└── SmartEdgeHMI.csproj          # .NET 8 WPF 项目文件

Shared/                          # 主程序与 Watchdog 共享的管道名派生逻辑
SmartEdgeHMI.Watchdog/           # 独立 Watchdog 守护进程
SmartEdgeHMI.Tests/              # 单元测试（144 个，覆盖状态机/协议/串口/LTTB/SQLite/配置）
SmartEdgeHMI.Benchmarks/         # BenchmarkDotNet 性能基准工程
Firmware/                        # ESP8266 真实硬件固件 (PlatformIO)
Simulator/                       # Node.js 虚拟设备模拟器（JSON / Modbus / 噪声注入）
tools/                           # 打包、发布校验、数据备份恢复与 soak 分析脚本
docs/                            # 操作手册、基准报告、验收模板、规范与发布文档
```

---

## 快速开始

### 前置条件

- .NET 8 SDK
- Node.js 18+（运行模拟器）
- 虚拟串口软件（如 com0com、VSPD），用于本地 COM 口对联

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

# 4. 在界面中选择对应 COM 口、波特率 115200，点击连接
```

### 运行单元测试

```bash
dotnet test SmartEdgeHMI.sln -c Release
```

### 烧录固件（可选）

```bash
cd Firmware
# 复制 src/secrets.h.template 为 src/secrets.h 并填入 WiFi 凭据
pio run --target upload
```

---

## 技术栈

| 层次 | 技术选型 |
| --- | --- |
| UI 框架 | WPF (.NET 8) |
| 架构模式 | MVVM（CommunityToolkit.Mvvm 源码生成器） |
| 物理通信 | System.IO.Ports（串口） |
| 协议解析 | JSON-Lines、Modbus RTU（半字节查表 CRC16） |
| 协议解耦 | Keyed Service DI（`IProtocolParser` 按 `"JSON"` / `"Modbus"` 注入） |
| 数据通道 | System.Threading.Channels + System.IO.Pipelines（缓冲复用） |
| 实时图表 | ScottPlot.WPF（SkiaSharp 渲染，30 FPS） |
| 边缘存储 | SQLite + Dapper（WAL 模式 + TypeHandler） |
| 日志 | Serilog（异步文件 + WPF UI Sink） |
| 进程守护 | System.IO.Pipes（NamedPipeServerStream） |
| 单元测试 | xUnit v3（144 个单元测试） |
| 性能基准 | BenchmarkDotNet |
| 硬件固件 | PlatformIO + ESP8266（Arduino 框架） |
| 设备模拟器 | Node.js + serialport + modbus-serial |

---

## 工程文档与验证

| 主题 | 概要 | 链接 |
| --- | --- | --- |
| 文档索引 | 使用、工程、验证、发布与历史归档总入口 | [docs/README.md](docs/README.md) |
| 现场操作手册 | 安装启动、串口连接、阈值与报警处理、备份回滚与常见问题 | [docs/user-manual.md](docs/user-manual.md) |
| CI 门禁 | `restore → build (Release) → test → format` 四步门禁（实时状态见顶部徽章） | [.github/workflows/ci.yml](.github/workflows/ci.yml) |
| 性能基准 | LTTB 降采样、SQLite 批量写与写放大、查询下推、30 天查询、真实串口吞吐与 WPF 合成帧率 | [docs/performance-benchmarks.md](docs/performance-benchmarks.md) |
| 数据保留策略 | 遥测 30 天分批清理、报警默认不删与 WAL 容量边界 | [docs/data-retention.md](docs/data-retention.md) |
| 故障复盘 | 串口 CTS 释放竞态与 Watchdog 管道同名串台的根因、修复与防复发 | [docs/postmortems.md](docs/postmortems.md) |
| 注释规范 | 注释类型选择、XML 契约门槛与六类必写契约 | [docs/comment-guidelines.md](docs/comment-guidelines.md) |
| 真实硬件验收 | ESP8266 真机六项验收模板（连续运行、拔插重连、畸形帧、指令下发、断电恢复、Watchdog 重启）与历史实测归档 | [验收模板](docs/hardware-validation.md) · [v1.2.1 实测记录](docs/archive/hardware-validation-2026-11-30.md) |
| 发布与工具 | 一键自包含打包（zip + SHA256）、发布校验与冷备份恢复脚本 | [v1.2.1 发布说明](docs/release-notes-v1.2.1.md) · [发布检查表](docs/release-checklist.md) · [tools/README.md](tools/README.md) |

---

## 路线图

详见 [ROADMAP.md](ROADMAP.md) — 各阶段里程碑与后续规划。
