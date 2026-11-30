# 开发路线图 (Milestones)

## 阶段一：基础设施与架构搭建 [已完成]

- [x] 创建 .NET 8 WPF 项目，引入 CommunityToolkit.Mvvm、ScottPlot.WPF、Serilog、Dapper 等核心依赖
- [x] 搭建分层目录与 MVVM 骨架（Common / Core / Protocols / Data / Models / ViewModels / Views）
- [x] 全局安全机制：Mutex 单实例进程锁、三级全局异常捕获（UI / 后台 / Task）

## 阶段二：底层通信驱动层 [已完成]

- [x] 定义上行/下行通信契约与强类型值对象（`Temperature` / `Humidity`）
- [x] 实现 `SerialPortService`：COM 口枚举、安全开关、后台读取循环与退避自动重连
- [x] 实现 JSON-Lines 与 Modbus RTU（半字节查表 CRC16、保持寄存器读写）双协议解析
- [x] 基于 `System.IO.Pipelines` 与 `ArrayPool` 的滑动窗口粘包/断包处理

## 阶段三：UI 构建与数据绑定 [已完成]

- [x] 主控面板：连接状态指示灯、COM 口 / 波特率 / 协议选择与连接控制
- [x] 动态曲线图：ScottPlot 实时趋势（30 FPS）与历史趋势模式切换
- [x] 控制下发面板：温度报警阈值滑块（防抖保存）、设备阈值回读、紧急复位与板载 LED 控制
- [x] 报警与日志视图：ISA-18.2 四态管理、多条件过滤、一键确认、系统日志 ERROR 高亮
- [x] LTTB 降采样算法：百万级历史数据压缩至千点级展示

## 阶段四：虚拟设备模拟器联调 [已完成]

- [x] 编写 Node.js 双模虚拟下位机（JSON-Lines 主动上报 / Modbus RTU 轮询应答）
- [x] 支持温湿度随机游走仿真、确定性故障窗口注入与链路噪声注入
- [x] 完成「采集 → 渲染 → 报警 → 指令下发 → 回读响应」全链路闭环验证

## 阶段五：边缘存储落地 [已完成]

- [x] SQLite + Dapper 封装，异步初始化、表结构与索引自动迁移
- [x] WAL 模式 + 内存临时存储，Channel 批量异步写入（50 条或 1 s 窗口）
- [x] 报警直写与边缘触发恢复迟滞防抖

## 阶段六：真实硬件接入与验收 [已完成]

- [x] ESP8266 PlatformIO 固件：Modbus RTU 串口从站（FC03/FC06）+ WiFi 网页看板
- [x] 支持阈值写入/只读寄存器回读、设备复位反馈与板载 LED 远程控制
- [x] 完成真实硬件六项验收矩阵（连续运行、拔插重连、异常报文注入、指令下发、断电恢复、Watchdog 重启）及第三方主站互操作测试；修复串口命令帧与轮询帧竞争丢失问题（记录见 [硬件验收归档](docs/archive/hardware-validation-2026-11-30.md)）

## 阶段七：稳定性与国际化 [已完成]

- [x] Watchdog 独立守护进程：目录派生命名管道心跳检测，异常崩溃时自动重启并恢复连接
- [x] 中/英文动态国际化（`Strings.zh-CN.xaml` / `Strings.en-US.xaml`）与统一颜色资源字典
- [x] 单元测试体系：xUnit v3 覆盖协议解析、CRC16、报警状态机、串口传输、LTTB、SQLite 与配置校验

## 阶段八：工程化与质量验证 [已完成]

- [x] GitHub Actions CI 四步门禁：`restore → build (Release) → test → format`（[.github/workflows/ci.yml](.github/workflows/ci.yml)）
- [x] 补齐 MIT `LICENSE` 与集中包版本管理（[Directory.Build.props](Directory.Build.props) / [Directory.Packages.props](Directory.Packages.props)）
- [x] 引入 BenchmarkDotNet 性能基准并形成实测报告（[docs/performance-benchmarks.md](docs/performance-benchmarks.md)）
- [x] 沉淀关键缺陷复盘文档（[docs/postmortems.md](docs/postmortems.md)）与可复用硬件验收模板（[docs/hardware-validation.md](docs/hardware-validation.md)）

## 阶段九：数据层优化与发布工程化 [已完成]

- [x] 查询下推与复合索引：报警历史、报警上下文、趋势查询全部下推至 SQL，新增 `(DeviceId, Timestamp)` 复合索引
- [x] 数据保留策略：遥测默认 30 天分批清理、报警默认审计保留（[docs/data-retention.md](docs/data-retention.md)）
- [x] 启动配置校验（9 项关键参数越界拒绝带病运行）与日志控制台批量裁剪
- [x] 发布工具链：一键自包含打包（`tools/package.ps1`）、哈希一致性校验（`tools/verify-release.ps1`）、冷备份与恢复脚本（`tools/backup-data.ps1` / `restore-data.ps1`）
- [x] CI 增加测试覆盖率产物上传与 NuGet 漏洞扫描

## 阶段十：注释规范与可维护性 [已完成]

- [x] 建立仓库统一注释规范（[docs/comment-guidelines.md](docs/comment-guidelines.md)），覆盖 C#、固件、模拟器与脚本
- [x] 全仓清理冗余注释，补齐并发、异步生命周期、缓冲区所有权、协议映射与状态迁移契约

## 当前状态与后续方向

阶段一～十已全部完成，当前发布版本为 **v1.2.1**（[发布说明](docs/release-notes-v1.2.1.md)）。历史迭代计划与收尾清单已归档至 [docs/archive/](docs/README.md#历史归档)。

后续候选演进方向（按需独立排期）：

- **可诊断性增强**：帧/串口/写库/UI 运行指标计数器与一键脱敏诊断快照（需求见 [docs/diagnostics-requirements.md](docs/diagnostics-requirements.md)）
- **指令可靠性增强**：Modbus FC06 回显校验与失败自动重试
- **长周期趋势预聚合**：按小时/天粒度预聚合落库，支撑 30 天级交互式回看
- **多设备并行与分发签名**：多节点并发采集验证及正式发布代码签名
