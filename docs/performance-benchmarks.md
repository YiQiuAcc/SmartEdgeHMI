# 性能基准实测报告 (BenchmarkDotNet)

> 生成日期: 2026-11-17 · 任务来源: 本机归档 `workbuddy-2026-11-23/inbox/TASK-003.md`（不入库）
> 本文所有数字均直接取自 `BenchmarkDotNet.Artifacts/results/` 下的原始产物，未做任何手工修改；
> 标注"换算"的列由原始数字除法计算得出（公式随列注明）。

## 1. 目的与结论摘要

把 README 中的性能表述变成可复现的实测数据。本报告覆盖两组基准：**LTTB 降采样**（`LttbDownsampler.Downsample`）与 **SQLite 遥测写入**（单条提交 vs 批量事务）。

1. **LTTB 降采样耗时与输入规模近似线性**：1 万点约 0.18 ms，100 万点约 13.8 ms（约 14–18 ns/点），100 万点压缩到 1000 点的单次耗时在此机器上为 **13.8 ms**。它适合"加载历史趋势时执行一次"，不适合逐帧执行——60 FPS 的单帧预算（16.7 ms）会被百万点降采样本身占满。
2. **LTTB 每次调用仅分配 7.87 KB，且与输入规模无关**（即输出列表自身）。"近零分配"成立，但不是字面意义的"零分配"。
3. **SQLite 批量事务收益显著**：WAL + synchronous=NORMAL 下，逐条提交约 **1.8 万行/秒**；每事务 50 行提升至约 **19.6 万行/秒（10.9×）**；每事务 500 行约 **33.0 万行/秒（18.3×）**。50 → 500 仍有提升但边际递减（1.7×）。
4. **按应用当前批量参数（50 条/批），写入吞吐余量巨大**：约 19.6 万行/秒 的实测吞吐，相对单设备 1 Hz 遥测（1 行/秒）有约 5 个数量级的余量。
5. **`--job short` 仅 3 次测量迭代，置信区间偏宽**（如 batch=500 的 Error ±166 ms 已大于 Mean），因此结论以数量级和倍数关系为准；追加的 15 次迭代复测与 3 次迭代结果趋势一致（见 §5.3）。

## 2. 测试环境

| 项目 | 值 |
| --- | --- |
| 机型 | TIMI Redmi G 2022（笔记本） |
| CPU | 12th Gen Intel(R) Core(TM) i7-12650H，10 核 / 16 逻辑处理器（基频 2.3 GHz，BDN 报告运行频率 2.69 GHz） |
| 内存 | 16 GB（BDN 报告 15.78 GB Total） |
| 操作系统 | Windows 11 Pro 23H2，Build 22631（BDN 报告 10.0.22631.6199） |
| 电源方案 | 高性能（GUID 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c） |
| .NET SDK | 11.0.100 |
| 执行运行时 | **.NET 11.0.0**（X64 RyuJIT x86-64-v3，GC = Concurrent Workstation）¹ |
| BenchmarkDotNet | v0.16.0-preview.2² |
| 测试日期 | 2026-11-17 |

¹ 目标框架为 `net8.0-windows`，但本机环境变量 `DOTNET_ROLL_FORWARD=LatestMajor` 使进程前滚到 .NET 11.0.0。复现时若移除该变量，进程将运行在 .NET 8 上，数字可能有差异。
² 选择 preview 版的原因：稳定版 0.15.8 在装有 .NET 11 SDK 的机器上触发 `GetRuntimeVersion not implemented for NotRecognized` 崩溃（上游问题 [dotnet/BenchmarkDotNet#3172](https://github.com/dotnet/BenchmarkDotNet/issues/3172)），0.16.0-preview.1 起修复。

## 3. 方法

### 3.1 BDN 配置

- 全部基准类标注 `[MemoryDiagnoser]`；不带 Job attribute，运行时通过 CLI 传入 `--job short`。
- `--job short` 实际生效配置（BDN 输出原文）：`ShortRun(InvocationCount=1, IterationCount=3, LaunchCount=1, UnrollFactor=1, WarmupCount=3)`，RunStrategy=Throughput。
- **IterationCount = 3**（short job 的固有设置，这是误差偏大的直接原因）。

### 3.2 LTTB 降采样基准

- 输入点数 `[Params(10_000, 100_000, 1_000_000)]`，目标点数固定 1000。
- 数据在 `[GlobalSetup]` 中生成，**不计入被测耗时**：时间戳每点 +100 ms 递增；温度为固定种子（42）的确定性伪随机游走（15–35 °C）；湿度同理（20–80 %）。
- 被测方法：`LttbDownsampler.Downsample(data, 1000)`。
- 正确性校验：`--verify` 模式实测三种规模均**精确返回 1000 条**，且首尾点保留（输出：`PASSED`）。

### 3.3 SQLite 写入基准

- 每轮（每个 operation）写入固定 **10,000 行**；`[Params(1, 50, 500)]` 为每事务批量行数（1 = 逐条提交）。
- 临时库：`%TEMP%\SmartEdgeHMI_Benchmarks\telemetry_bench.db`；`PRAGMA journal_mode=WAL`、`PRAGMA synchronous=NORMAL`、`PRAGMA temp_store=MEMORY`（每次打开新连接后重新声明——`synchronous` 是连接级设置，不随库文件持久化）。
- 表结构与索引（`TelemetryHistory` + `idx_telemetry_timestamp` + `idx_telemetry_device`）与 `SqliteConnectionFactory.InitializeDatabaseAsync` 保持一致。
- `[IterationSetup]` 在每轮前执行 `DELETE FROM TelemetryHistory` 清表，保证三种批量参数可比（short job 下每轮只含 1 次调用，`UnrollFactor=1`，故每万行写入面对的都是空表）。
- **被测范围** = 打开连接 → PRAGMA → 按批次开启事务 → 参数化插入 → 提交。时间戳字符串化、行数据准备均在 `[GlobalSetup]` 预完成，不计入被测耗时。

### 3.4 执行时间

- 全量 short job（6 个基准）：**54.26 s**。
- SQLite 15 次迭代复测（3 个基准，见 §5.3）：36.3 s。

## 4. 原始数据

### 4.1 LTTB 降采样（原文复制自 `results/SmartEdgeHMI.Benchmarks.LttbDownsampleBenchmarks-report-github.md`）

| Method           | N       | Mean        | Error       | StdDev    | Gen0   | Allocated |
|----------------- |-------- |------------:|------------:|---------:|-------:|----------:|
| **DownsampleTo1000** | **10000**   |    **179.2 μs** |    **34.48 μs** |   **1.89 μs** | **0.4883** |   **7.87 KB** |
| **DownsampleTo1000** | **100000**  |  **1,615.9 μs** |   **153.68 μs** |   **8.42 μs** |      **-** |   **7.87 KB** |
| **DownsampleTo1000** | **1000000** | **13,814.6 μs** | **2,482.01 μs** | **136.05 μs** |      **-** |   **7.87 KB** |

换算（Mean ÷ 输入点数）：

| N | 平均每点耗时 |
| --- | --- |
| 10,000 | 17.9 ns/点 |
| 100,000 | 16.2 ns/点 |
| 1,000,000 | 13.8 ns/点 |

### 4.2 SQLite 写入 10,000 行（原文复制自 `results/SmartEdgeHMI.Benchmarks.SqliteInsertBenchmarks-report-github.md`）

| Method                          | BatchSize | Mean      | Error     | StdDev    | Gen0      | Allocated |
|-------------------------------- |---------- |----------:|----------:|----------:|----------:|----------:|
| **WriteTelemetryHistory_10000Rows** | **1**         | **554.97 ms** |  **60.50 ms** | **3.316 ms** | **2000.0000** |  **31.36 MB** |
| **WriteTelemetryHistory_10000Rows** | **50**        |  **51.06 ms** | **117.17 ms** | **6.423 ms** |         **-** |   **9.45 MB** |
| **WriteTelemetryHistory_10000Rows** | **500**       |  **30.30 ms** | **166.09 ms** | **9.104 ms** |         **-** |   **9.05 MB** |

换算行/秒（10,000 ÷ Mean）与加速比（相对 batch=1）：

| 每事务批量行数 | 平均耗时 | 行/秒（换算） | 相对逐条提交 |
| ---: | ---: | ---: | ---: |
| 1 | 554.97 ms | 18,019 | 1× |
| 50 | 51.06 ms | 195,848 | 10.9× |
| 500 | 30.30 ms | 330,033 | 18.3× |

### 4.3 补充：SQLite 15 次迭代复测（非任务要求，用于评估 short job 稳定性）

配置：`--filter "*SqliteInsertBenchmarks*" --iterationCount 15 --warmupCount 3`（其余同上），
原文见 `BenchmarkDotNet.Artifacts/benchmark-run-sqlite-i15.log`：

| BatchSize | Mean | Error | StdDev | 行/秒（换算） |
| ---: | ---: | ---: | ---: | ---: |
| 1 | 552.24 ms | 4.947 ms | 4.131 ms | 18,109 |
| 50 | 50.93 ms | 3.804 ms | 3.558 ms | 196,348 |
| 500 | 28.70 ms | 4.064 ms | 3.801 ms | 348,432 |

与 3 次迭代的 short job 相比趋势一致，且置信区间收窄一个数量级——两组数据互为印证。

## 5. 结论边界（明确未测量的内容）

以下内容本次**均未测量**，任何相关表述都应视为推算或上限，不得写成实测：

- **ScottPlot 实际渲染帧率**：本报告只测了 LTTB 降采样的 CPU 耗时。2026-11-30 已用临时进程内探针补测 WPF 合成帧率（§12）：实时 85.22 / 历史 1000 点 87.33 / 2654 点 86.81 FPS（归一化平均）；该数字是 `CompositionTarget.Rendering` 合成帧率，不是 ScottPlot 数据重绘率，图表定时器仍为 33 ms（设计 30 FPS）。README 不再写"60FPS 极速渲染"的未实测表述。
- **UI 线程调度**：Dispatcher 优先级、ObservableCollection 批量添加（`Utils/UI`）的耗时均未测。
- **真实串口吞吐**：115200 波特率串口（约 11.5 KB/s 物理上限）的实际读写路径未测；2026-11-30 已用真机补测应用层吞吐，见 §11（仍不代表 UI 渲染帧率）。
- **磁盘耐久性**：WAL checkpoint 频率、SSD 写放大与寿命影响未测。
- **`synchronous=FULL` 下的写入吞吐**：见 §6 第 4 条——已由 TASK-005 修复：连接工厂对每个新连接设置 `synchronous=NORMAL`，修复后应用口径与本基准一致；当前代码已是 NORMAL。修复前应用新连接运行在默认 FULL 模式，该模式吞吐未测（保留作为历史口径）。
- **协议解析吞吐**（JSON-Lines / Modbus RTU）、**报警直写路径**、**Watchdog 心跳延迟**均未测。
- **.NET 8 运行时数字**：查询三组已在 .NET 8.0.34 复测（见 §8.5），结论与 .NET 11 口径一致；LTTB 与 SQLite 写入两组也已在 .NET 8 复测（见 §8.6），结论同样与 .NET 11 口径一致。
- **查询基准的规模上界**：§8 的对照数据为 20 万行遥测、5000 行报警。30 天满负荷（1 Hz，约 260 万行）下三种查询的耗时未实测；已知趋势查询耗时随行数线性增长、内存保持 KB 级，报警上下文受"报警条数 × 窗口行数"约束。
- **数据保留策略的长期收敛**：TASK-104 的清理逻辑只做了单轮单元测试（含 1.2 万行分批），"连续运行 24 小时后库文件是否稳定"未实测。

## 6. 与 README 现有表述的差异（建议收敛点）

1. **"保障 ScottPlot 图表 60FPS 极速渲染"（README 核心特性表）**：该表述已收敛。README 现写"UI 合成帧率实测 85–87 FPS；图表数据重绘按 33 ms（约 30 FPS）定时驱动，未单独统计重绘次数"，与 §12 口径一致；不再宣称"60 FPS 极速渲染"。
2. **"零分配数据通道 / 零分配协议解析"**：README 的"零分配"指协议缓冲复用（`ArrayPool`），本次未测；LTTB 降采样实测每次调用分配 7.87 KB（输出列表），**不是零分配**。建议把"零分配"的适用范围明确限定为协议缓冲复用。
3. **"SQLite WAL 双缓冲……50 条 / 1s 窗口"**：TASK-003 撰写本文时代码实际是 `BatchSize = 50`、`FlushIntervalMs = 10_000`（10 秒，见 `SqliteTelemetryRepository.cs` 第 18–19 行），README 当时的 "1s 窗口" 与代码不符。已由 TASK-005 将 `FlushIntervalMs` 修正为 `1_000`，代码与 README/ROADMAP 声明的 "50 条或 1 秒窗口" 一致。
4. **连接级 PRAGMA 偏差（已由 TASK-005 修复）**：`PRAGMA synchronous` 是连接级设置。修复前应用只在 `SqliteConnectionFactory.InitializeDatabaseAsync` 中设置过一次 `NORMAL`，仓储后续经 `CreateConnectionAsync` 新建的连接实际以 SQLite 默认的 `synchronous=FULL` 运行。已由 TASK-005 修复：连接工厂对每个新连接设置 `synchronous=NORMAL`，修复后应用口径与本基准一致；修复前 FULL 模式吞吐未测（历史口径），当前代码已是 NORMAL。`journal_mode=WAL` 随库文件持久化、不受影响。本基准在每次连接打开后重设 `NORMAL`，实测吞吐代表 WAL+NORMAL 口径。
5. **"tests-39 passed" 徽章**（历史口径）：TASK-004 已删除伪造徽章、改为真实 CI workflow badge；当前测试数量以最近一次 `dotnet test` 实测为准，见 README「工程证据」小节。

## 7. 复现命令与产物路径

```bash
# 全量基准（short job）
dotnet run -c Release --project SmartEdgeHMI.Benchmarks -- --job short --filter "*"

# 仅 SQLite 组（提高迭代次数的复测口径）
dotnet run -c Release --project SmartEdgeHMI.Benchmarks -- --filter "*SqliteInsertBenchmarks*" --iterationCount 15 --warmupCount 3

# 查询下推三组对照（§8，约 8~10 分钟）
dotnet run -c Release --project SmartEdgeHMI.Benchmarks -- --filter "*QueryBenchmarks*"

# LTTB 返回条数校验（三种规模均应精确返回 1000 条）
dotnet run -c Release --project SmartEdgeHMI.Benchmarks -- --verify

# 验证三连
dotnet build SmartEdgeHMI.sln -c Release
dotnet test SmartEdgeHMI.sln -c Release --no-build
dotnet format SmartEdgeHMI.sln --verify-no-changes --no-restore
```

## 8. 查询下推基准（TASK-103 / TASK-107 实测）

### 8.1 背景

改动前三个查询接口都是"把表读进内存再处理"：报警历史全表 `SELECT *` + LINQ 过滤；报警上下文把**整张报警表和整张遥测表**读进内存后 `GroupJoin`；趋势查询把时间范围内**全部原始行**读进内存再跑 LTTB。遥测按 1 Hz 采样，30 天约 260 万行，长期运行后这三次调用会直接导致内存与 GC 压力。

TASK-101/102/103 把三者改为 SQL 过滤、按报警窗口逐条查询、SQL 分桶取样；TASK-107 补 `(DeviceId, Timestamp)` 复合索引修掉窗口查询的扫描放大。

### 8.2 基准设计（`SmartEdgeHMI.Benchmarks/QueryBenchmarks.cs`）

| 项 | 值 |
| --- | --- |
| 数据规模 | `TelemetryHistory` 20 万行（最近 30 天均匀分布，2 设备交替）+ `AlarmHistory` 5000 行（2 设备 × 2 编码） |
| 对照方式 | 每组一个 `Legacy_*`（内联改前实现，仅作基线）+ 一个 `New_*`（调用当前仓储方法） |
| 参数 | 报警历史：最近 1 天 / Limit=50；报警上下文：Limit=20 / 窗口 5 分钟；趋势：30 天 / targetPoints=1000 |
| BDN 配置 | `[MemoryDiagnoser]` + `[SimpleJob(warmupCount:1, iterationCount:3)]`，`Job-WWFMMQ` |
| 运行环境 | i7-12650H（10C/16T）、16 GB、Windows 11 23H2、BDN 0.16.0-preview.2；托管运行时 .NET 11.0.0（见 §2 注 1） |

```bash
dotnet run -c Release --project SmartEdgeHMI.Benchmarks -- --filter "*QueryBenchmarks*"
```

### 8.3 结果（TASK-107 复测，含复合索引）

| 组 | 方法 | Mean | Allocated | 相对旧实现 |
| --- | --- | ---: | ---: | --- |
| 报警历史 | `Legacy_AlarmHistory` | 8,589.0 us | 1,930.39 KB | 基线 |
| | `New_AlarmHistory` | **118.3 us** | **25.89 KB** | **约 73× 快，分配 -98.7%** |
| 报警上下文 | `Legacy_AlarmContext` | 411,851.8 us | 86,713.07 KB | 基线 |
| | `New_AlarmContext` | **1,111.7 us** | **270.22 KB** | **约 370× 快，分配 -99.7%** |
| 趋势 | `Legacy_Trend` | 382,656.6 us | 80,672.52 KB | 基线 |
| | `New_Trend` | 443,711.9 us | **765.13 KB** | **时间持平（CI ±190 ms，差异在噪声内），分配 -99.1%** |

GC 侧：两个 Legacy 大组每 1000 次操作触发 6000/2000/1000 次 Gen0/Gen1/Gen2；`New_*` 三组均为 0。

**趋势查询没有可测的时间提升**，这点必须如实说明：它的剩余耗时由 SQLite 对 20 万行做 `julianday` 解析与分桶排序决定，与旧实现同量级；改造收益在内存（80 MB → 0.75 MB）与"数据量再涨十倍也不会一次性对象化全部行"。README 中不得写成"趋势查询提速 N 倍"。

### 8.4 报警上下文：1.48× 变慢 → 370× 变快的修正过程
TASK-103 首次基准暴露出新实现反而慢 1.48×：`EXPLAIN QUERY PLAN` 显示窗口查询走的是单列 `idx_telemetry_device`，库里只有 2 台设备，每条查询最多扫约 10 万行，还要为 `ORDER BY Timestamp` 建临时 B 树。TASK-107 追加复合索引 `idx_telemetry_device_timestamp (DeviceId, Timestamp)` 后，计划变为复合索引直接 `SEARCH`、无临时 B 树，单次调用从 591 ms 降到 1.1 ms。

这条记录保留下来，是因为它说明了一个方法论：**查询下推的收益依赖于索引是否匹配查询形态，不做前后基准就无法发现"优化变慢"**。

### 8.5 .NET 8 运行时复测（目标运行时口径）

§8.3 的数字跑在 .NET 11 上（本机 `DOTNET_ROLL_FORWARD=LatestMajor`）。为确认结论不是运行时特性，按项目目标运行时再跑一遍：

```powershell
$env:DOTNET_ROLL_FORWARD = 'LatestPatch'   # 锁到 .NET 8 补丁版本, 不跨大版本前滚
dotnet run -c Release --project SmartEdgeHMI.Benchmarks -- --filter "*QueryBenchmarks*"
```

Host 与 Job 均为 `.NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v3`：

| 组 | 方法 | Mean（.NET 8） | Allocated（.NET 8） | 相对旧实现 |
| --- | --- | ---: | ---: | --- |
| 报警历史 | `Legacy_AlarmHistory` | 8,483.5 us | 1,933.24 KB | 基线 |
| | `New_AlarmHistory` | **118.4 us** | **25.92 KB** | **约 72× 快，分配 -98.7%** |
| 报警上下文 | `Legacy_AlarmContext` | 487,724.3 us | 86,720.42 KB | 基线 |
| | `New_AlarmContext` | **1,156.2 us** | **270.41 KB** | **约 422× 快，分配 -99.7%** |
| 趋势 | `Legacy_Trend` | 395,922.0 us | 80,673.16 KB | 基线 |
| | `New_Trend` | 426,486.3 us | **765.15 KB** | 时间持平（噪声内），分配 -99.1% |

与 .NET 11 口径（§8.3）逐行比较：绝对耗时差异都在运行间噪声内，收益量级与结论完全一致——**数字可跨运行时复现**，不是某版运行时的偶然结果。

> 注意：`DOTNET_ROLL_FORWARD=Disable` 会因本机只装了 8.0.34（不是 8.0.0）而启动失败，必须用 `LatestPatch`。

### 8.6 LTTB 与 SQLite 写入的 .NET 8 口径（TASK-119 实测）

§2 注 1 与 §5 遗留的缺口——LTTB 降采样与 SQLite 写入两组此前只有 .NET 11 口径——已于 2026-11-21 在目标运行时补测。在同一 shell 里覆盖本机用户级的 `DOTNET_ROLL_FORWARD=LatestMajor`（`Disable` 会启动失败，见 §8.5 末尾注意），实际执行：

```bash
DOTNET_ROLL_FORWARD=LatestPatch dotnet run -c Release --project SmartEdgeHMI.Benchmarks/SmartEdgeHMI.Benchmarks.csproj -- --filter '*LttbDownsample*' '*SqliteInsert*'
```

BDN 汇总头（Host 行原文，控制台日志 `BenchmarkDotNet.Artifacts/bench-TASK119.log` 与 results 报告头部一致）：

```
BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.22631.6199/23H2/2023Update/SunValley3)
12th Gen Intel Core i7-12650H 2.69GHz, 1 CPU, 16 logical and 10 physical cores
Memory: 15.71 GB Total, 3.41 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v3
```

LTTB 组的 job 行为 `DefaultJob : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v3`，SQLite 组为 `Job-CNUJVU : .NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v3`；每个基准子进程还逐次打印 `// Runtime=.NET 8.0.34 (8.0.34, 8.0.3426.52217), X64 RyuJIT x86-64-v3`——两组 [Host]/job 行全部是 8.0.34，没有前滚到 .NET 11。

环境与方法说明（如实记录）：

- 机器与 OS 同 §2（TIMI Redmi G 2022 / i7-12650H 10 核 16 逻辑处理器 / 16 GB / Windows 11 23H2 Build 22631），BDN 0.16.0-preview.2，SDK 11.0.100，托管运行时 **.NET 8.0.34**。
- 本次命令未传 `--job short`：LTTB 组跑 BDN 默认 job（13–15 次实测迭代，CI 很窄）；SQLite 组因单次操作 >100 ms，BDN 自动派生 `InvocationCount=1, UnrollFactor=1` 的 job（N=32/87/100），与 TASK-107 的 .NET 11 写入复测（§9）同一 job 形态，两侧方法一致可比。
- **本次复测期间本机有一个 24 小时连续运行观察进程在跑（空闲，约 1% CPU），未清场**；SQLite batch=1 的 StdDev（±21 ms，.NET 11 口径为 ±6 ms）应在这一背景下解读。

**LTTB 降采样（→1000 点）**，与 §4.1 的 .NET 11 口径逐行对照：

| N | .NET 8.0.34 Mean（CI 99.9%） | .NET 11.0.0 Mean（§4.1，short job） | 差异 | Allocated |
| ---: | ---: | ---: | ---: | ---: |
| 10,000 | 182.4 μs（±2.2） | 179.2 μs（±34.5） | +1.8% | 7.87 KB |
| 100,000 | 1,544.6 μs（±13.9） | 1,615.9 μs（±153.7） | −4.4% | 7.87 KB |
| 1,000,000 | 14,692.0 μs（±201.1） | 13,814.6 μs（±2,482.0） | +6.4% | 7.87 KB |

换算每点耗时：18.2 / 15.4 / 14.7 ns/点（.NET 11 口径为 17.9 / 16.2 / 13.8）。三档 .NET 8 均值全部落在 .NET 11 口径的置信区间内（其 short job CI 本身很宽），"耗时随输入近似线性"与"恒定 7.87 KB 分配"两个结论在两个运行时上一致。

**SQLite 写入 10,000 行（WAL + synchronous=NORMAL，表含 §9 的 4 个索引）**，与 TASK-107 的 .NET 11 口径（§9）逐行对照：

| 每事务批量行数 | .NET 8.0.34 Mean（CI 99.9%） | 行/秒（换算） | .NET 11.0.0 Mean（§9） | 行/秒（换算） | 差异 | Allocated（.NET 8 / .NET 11） |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1（逐条提交） | 697.08 ms（±13.8） | 14,346 | 673.92 ms | 14,838 | +3.4% | 32.65 / 31.36 MB |
| 50 | 70.12 ms（±1.4） | 142,621 | 67.58 ms | 147,973 | +3.8% | 9.48 / 9.45 MB |
| 500 | 38.04 ms（±1.5） | 262,880 | 37.67 ms | 265,462 | +1.0% | 9.05 / 9.05 MB |

相对倍数一致：50 条/批 9.94×（.NET 11：9.97×），500 条/批 18.3×（.NET 11：17.9×）。

结论：两组在两个运行时上的耗时差异为 LTTB −4.4% ~ +6.4%、SQLite +1.0% ~ +3.8%，均远小于 20% 的"明显差异"阈值——其中 SQLite batch=1/50 呈约 +3~4% 的小幅一致偏移（99.9% CI 刚好不重叠，属运行间噪声与机器状态波动量级，见上方环境说明），其余对照的差异均落在对方口径的置信区间内。**README 公开引用的数字属于 .NET 11 口径，且在 .NET 8 目标运行时上同样成立**：50 条/批 .NET 8 口径约 14.3 万行/秒 vs README 的约 14.8 万行/秒（−3.6%），LTTB 1M 档 14.7 ms vs 13.8 ms（+6.4%），无 >20% 冲突。

产物：本次 .NET 8 报告已覆盖写入 `BenchmarkDotNet.Artifacts/results/SmartEdgeHMI.Benchmarks.{LttbDownsampleBenchmarks,SqliteInsertBenchmarks}-report-{github.md,csv,html}`；被覆盖前的 .NET 11 LTTB 报告已备份为同目录 `lttb-TASK119-net11.md` / `lttb-TASK119-net11.csv`（SQLite 的 .NET 11 报告此前已备份为 `insert-TASK107-net11.md`）；完整控制台日志 `BenchmarkDotNet.Artifacts/bench-TASK119.log`。

## 9. 复合索引的写放大（TASK-107 实测）

新增 `idx_telemetry_device_timestamp` 后 `TelemetryHistory` 有 4 个索引（PK + timestamp + device + 复合），写入需要多维护一棵 B 树：

| BatchSize | 加索引前（§4.2 short job） | 加索引后（15 次迭代） | 变化 | 换算吞吐（加索引后） |
| ---: | ---: | ---: | --- | ---: |
| 1 | 554.97 ms | 673.92 ms | +21.4% | ≈ 14,838 行/秒 |
| 50 | 51.06 ms | 67.58 ms | +32.4% | ≈ **147,973 行/秒** |
| 500 | 30.30 ms | 37.67 ms | +24.3% | ≈ 265,462 行/秒 |

托管分配三档均与加索引前完全一致（31.36 / 9.45 / 9.05 MB），写放大纯粹是 SQLite 端维护索引的成本。

结论：按应用当前 50 条/批的批量参数，写入吞吐仍有约 14.8 万行/秒，相对单设备 1 Hz 遥测（86,400 行/天）余量四个数量级以上；代价可接受。若未来出现高频写入场景，应重新评估该索引是否值得。

```bash
dotnet run -c Release --project SmartEdgeHMI.Benchmarks -- --filter "*SqliteInsertBenchmarks*"
```

## 10. 30 天满负荷趋势查询（2026-11-27 实测）

> 口径：单设备 1 Hz × 30 天 = 2,592,000 行合成库；直接调用 `SqliteTelemetryRepository.GetTelemetryHistoryAsync(from, to, 1000)`（含 SQL 分桶、Dapper 映射与 LTTB）。本测补 V121-12 的"30 天满负荷查询"空缺；真实串口吞吐与 UI 合成帧率已分别于 2026-11-30 补测，见 §11 / §12。

| 项 | 值 |
| --- | --- |
| 数据规模 | 2,592,000 行（2026-10-28 ~ 2026-11-26，1 Hz，单设备） |
| 库文件 | 370,409,472 B（约 353 MiB），checkpoint 后 WAL 0 B |
| 索引 | 与生产一致：PK + Timestamp + DeviceId + (DeviceId, Timestamp) |
| 查询区间 / 点数 | 30 天 / targetPoints = 1000 |
| 运行方式 | 本机 Release 探针（.NET 8）三次调用；另用 Python sqlite3 只跑同一 SQL 作对照 |

| 路径 | 第 1 次 | 第 2 次 | 第 3 次 | 返回 | 托管分配 |
| --- | ---: | ---: | ---: | ---: | ---: |
| C# 仓储（含 Dapper + LTTB） | 15,851 ms | 16,482 ms | 15,599 ms | 1000 点 | 767.8 ~ 1,033.0 KB |
| Python sqlite3（仅 SQL） | 15,098 ms | 16,982 ms | 18,364 ms | 2000 行 | 未测 |

探针与 30 天合成库为临时产物，未入库；合成库按生产 schema 与索引生成，查询走真实仓储方法。

`EXPLAIN QUERY PLAN`：命中 `idx_telemetry_timestamp`，但窗口函数仍需 `USE TEMP B-TREE FOR ORDER BY`。

结论：30 天 / 1 Hz 满负荷的趋势查询约 **16 s**，不可作为交互式操作。与 §8.3 的 20 万行约 444 ms 相比，数据量 ×13 后耗时约 ×36（超线性，成本集中在 SQLite 对全范围建桶与排序），C# 映射与 LTTB 的分配仅约 0.8–1.0 MB。容量建议：

- 默认趋势区间应限制在数天量级；30 天回看需异步加载并提示耗时。
- 若 30 天回看是常态需求，应做预聚合 / 按小时或天粒度落库，而不是继续优化当前 SQL。
- 本数字仅代表本机合成库，不替代真实长期运行与 UI 渲染测量。

未测量：多设备并发、机械硬盘 / 网络盘上的表现。真实串口吞吐与 UI 合成帧率已于 2026-11-30 补测，见 §11 / §12。

产物（`BenchmarkDotNet.Artifacts/` 已被 `.gitignore` 忽略，本地留存；关键表格已复制进本文）：

| 产物 | 路径 |
| --- | --- |
| LTTB 结果表 / CSV / HTML | `BenchmarkDotNet.Artifacts/results/SmartEdgeHMI.Benchmarks.LttbDownsampleBenchmarks-report-github.md`（同目录 `-report.csv` / `-report.html`） |
| SQLite 结果表 / CSV / HTML | `BenchmarkDotNet.Artifacts/results/SmartEdgeHMI.Benchmarks.SqliteInsertBenchmarks-report-github.md`（同目录 `-report.csv` / `-report.html`） |
| 查询下推结果表（§8） | `BenchmarkDotNet.Artifacts/results/SmartEdgeHMI.Benchmarks.QueryBenchmarks-report-github.md` |
| 查询/插入基准完整日志（TASK-107） | `BenchmarkDotNet.Artifacts/bench-TASK107.log` |
| 全量运行完整控制台日志 | `BenchmarkDotNet.Artifacts/benchmark-run-short-final.log` |
| SQLite 15 次迭代复测日志 | `BenchmarkDotNet.Artifacts/benchmark-run-sqlite-i15.log` |

基准项目源码：`SmartEdgeHMI.Benchmarks/`（`LttbDownsampleBenchmarks.cs`、`SqliteInsertBenchmarks.cs`、`Program.cs`）。

## 11. 真实串口吞吐（2026-11-30 实测，非 BenchmarkDotNet）

> 口径：真机 NodeMCU v2（ESP8266 + CH340，COM4，115200 8N1，v1.2.1 固件），由 Python/pyserial 直接发送 FC03 读 0–5 共 6 个寄存器，每次请求后间隔 10 ms，连续 300 次。测的是**应用层请求/响应往返**，不是裸串口线速率。

| 指标 | 值 |
| --- | --- |
| 请求数 / 间隔 | 300 次 / 10 ms |
| 总耗时 | 9.677 s |
| 请求速率 | **31.0 请求/s** |
| 往返耗时 min / mean / p95 / max | **14.06 / 21.50 / 23.35 / 38.94 ms** |
| 每事务字节数（请求 8 B + 响应 17 B） | 25 B |
| 有效载荷吞吐 | **775.1 B/s** |

解释与容量边界：

- 115200 8N1 的物理线路上限约 11.5 KB/s；实测应用层吞吐约 0.78 KB/s，限制来自逐请求往返（固件 T3.5 断帧、`LOOP_YIELD_MS` 循环让出、USB 串口芯片与主机调度），不是线路带宽。
- 应用当前轮询为 1 Hz（每 5 次附带一次阈值回读），约占上述能力的 **3%**，余量充足。
- 若未来提高轮询频率，应以本口径做容量评估；本数字只代表本机、本固件、单设备。
- **UI 合成帧率见 §12**：本表是串口应用层吞吐，不得用本表数字推算 UI 帧率；§12 的 85–87 FPS 是 WPF 合成帧率，也不是图表数据重绘率。
- 原始 JSONL：`%TEMP%\SmartEdgeHMI-hwtest\direct_tests_20261130.log`（本机临时目录，未入库）。

## 12. UI 合成帧率（2026-11-30 实测，非 BenchmarkDotNet）

> 口径：应用前台运行，临时进程内探针订阅 WPF `CompositionTarget.Rendering`，每 1 s 读取一次帧计数；每秒计数按实际采样间隔归一化。探针仅在 `SMARTEDGE_UI_FPS_PROBE=1` 时启用，测后回滚，不进入发布包。测的是 **WPF 合成帧率**，不是 ScottPlot 数据重绘率。

### 12.1 环境

| 项目 | 值 |
| --- | --- |
| 机器 | 同 §2（i7-12650H / 16 GB / Windows 11 Pro 23H2） |
| 显示 | 2560×1600；系统报告 Intel UHD Graphics 当前 239 Hz（NVIDIA RTX 3060 同时存在，未区分实际合成 GPU） |
| 应用 | `SmartEdgeHMI` Release，修复后构建（F-7 30 ms 帧间隔）；数据源 COM4 真机，1 Hz 轮询 |
| 场景 | 实时监控 60 s；历史模式 1000 点 30 s；历史模式 5000 点（实际返回 2654 点）30 s |

### 12.2 结果

| 场景 | 样本数 | 归一化平均 FPS | 最小 | P5 | P95 | 最大 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 实时监控 | 58 | **85.22** | 74.47 | 77.33 | 92.20 | 92.71 |
| 历史 1000 点 | 29 | **87.33** | 77.85 | 78.75 | 97.67 | 98.50 |
| 历史 2654 点 | 29 | **86.81** | 79.77 | 80.67 | 95.75 | 95.82 |

原始每秒计数（未按实际采样间隔归一化）的平均值分别为 **86.88 / 88.97 / 88.55 FPS**；上表为归一化后的口径。

### 12.3 解释与边界

- 实测为 WPF `CompositionTarget.Rendering` 的合成帧率；图表重绘由 `ChartView` 的 33 ms `DispatcherTimer` 驱动（设计 30 FPS），本次未单独统计图表重绘次数。
- 显示面板报告 239 Hz，实测 85–87 FPS 未达到面板刷新率，说明瓶颈在 WPF/ScottPlot 渲染路径；但已高于图表 30 FPS 设计目标，且 2654 点相对 1000 点无显著下降。
- RTSS/Afterburner 备选失败：RTSS 7.3.5 启动后 OSD 未出现在 WPF 窗口，`RTSSSharedMemoryV2` 中无 SmartEdgeHMI 条目（只列出部分其他进程），说明 RTSS 未挂到此 WPF 呈现路径；因此改用进程内计数。
- 原始数据：`%TEMP%\SmartEdgeHMI-hwtest\ui_fps_probe.csv`（每秒计数）、`ui_fps_summary_20261130.json`（三场景汇总）、`ui_fps_probe_live.png` / `ui_fps_probe_history.png` / `ui_fps_probe_history5000.png`（场景截图）；方法说明 `ui_fps_probe_method.txt`。均为本机临时证据，未入库。
