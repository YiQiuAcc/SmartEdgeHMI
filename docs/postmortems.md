# 故障复盘合集

本文件记录 SmartEdgeHMI 开发与验证过程中暴露的两起典型稳定性缺陷：串口 CTS 释放竞态与 Watchdog 心跳管道同名串台。

---

## 1. 串口断开连接后的未观察 Task 异常（CTS 释放竞态）

- **关联提交**：`8d89037`（修复断开连接未观察到的 Task 异常）
- **影响范围**：`SerialPortService`、`WatchdogHeartbeatClient`、协议解析后台循环

### 摘要

关闭串口（`ClosePort`、服务 `Dispose`、重开同端口）时，`CleanupContext` 会取消并释放 `PortContext` 持有的 `CancellationTokenSource`。修复前，仍在退出的后台读取循环（fire-and-forget）继续实时访问 `ctx.Cts.Token`，在 CTS 已释放后抛出 `ObjectDisposedException`；由于任务无人等待，异常成为未观察任务异常，无日志输出且静默丢失。

修复措施包括两项：构造 `PortContext` 时快照并缓存 `Token`，所有异步路径改用缓存值；新增 `ObserveAndLogAsync` 扩展方法统一挂载至所有后台 fire-and-forget 任务并记录异常。

### 触发路径与根因

1. **生命周期错配**：`CleanupContext` 执行 `Cts.Cancel()` → 关闭串口 → `Cts.Dispose()`，早于后台读取任务完全退出。此时读取循环条件、重连延迟、稳定等待或写锁等待处再次求值 `ctx.Cts.Token`，触发 .NET 已文档化的 `ObjectDisposedException`。
2. **后台任务无异常观察**：修复前以 `_ = Task.Run(...)` 启动后台循环，任务结果被丢弃，异常落入 `TaskScheduler.UnobservedTaskException` 且不写日志。
3. **两因叠加**：本应由 `OperationCanceledException` 安静结束的正常关闭流程，因竞态演变为不可见的未观察异常。

### 修复方案

1. **缓存 CancellationToken**：`PortContext` 构造时快照 `CancellationToken Token { get; } = cts.Token`，所有异步路径统一使用 `ctx.Token`，`Cts` 仅由清理路径调用 `Cancel` / `Dispose`。
2. **统一异常观察器**：新增 `TaskExtensions.ObserveAndLogAsync`，忽略预期的 `OperationCanceledException`，将其余异常统一通过 Serilog 记录。
3. **全量接入**：覆盖串口读取循环、Watchdog 心跳循环、JSON/Modbus 协议管道与轮询、报警处理等全部后台任务。
4. **验证**：补充单元测试 `TaskExtensionsTests.ObserveAndLogAsync_FaultedTask_CompletesWithoutRethrowing`。

### 防复发约定与残余注意点

- **约定一**：持有 `CancellationTokenSource` 的上下文对象必须在构造时缓存 `Token`，运行路径禁止直接访问 `.Cts.Token`。
- **约定二**：禁止裸写 `_ = Task.Run(...)`，后台长驻任务一律挂载 `ObserveAndLogAsync`。
- **残余注意点**：`PortContext.Cts` 应保持只读语义以避免重建 CTS 后缓存 Token 脱节；`ObserveAndLogAsync` 仅写日志不上报告警，仍依赖日志监控。

---

## 2. Watchdog 心跳管道同名串台导致反复重启

- **严重度**：高（触发后主程序被循环强杀，无法自愈）｜ **触发条件**：同机其他进程占用相同命名管道
- **影响版本**：`v1.0.0` 起至修复前（`v1.2.0` 已修复）

### 摘要

Watchdog 与主程序原使用固定全局管道名 `SmartEdgeHMI_Watchdog_Pipe`。若该名称在主程序启动前已被其他进程占用，Watchdog 服务端绑定失败但不会退出，仍按「10 秒无心跳」判定主程序卡死，从而周期性（约每 11 秒）强杀并重启健康的子进程。与此同时，主程序心跳客户端只按名字连接而不校验对端，连上占位进程后继续发送 `hb`，全程无告警。

### 发现与复现过程

1. 在 24 小时稳定性观察期间，主程序出现 10 条 `[WRN] 心跳发送异常, 3000ms 后重试`。最初误判为“同机运行单元测试占用全局管道名导致的环境噪音”，未深入追查——因当时主程序未配对启动 Watchdog，缺陷未当场爆发。
2. 随后针对“管道被占用时的生产后果”进行复现实验：让占位进程以 `maxInstances=1` 绑定 `SmartEdgeHMI_Watchdog_Pipe` 并等待连接，再启动 Watchdog 与主程序，观察 75 秒。
3. 实测 75 秒内主程序被连续强杀重启 **6 次**（共 7 个 PID，周期约 11 秒）；Watchdog 持续记录 `IOException: 所有的管道范例都在使用中` 及心跳超时强杀日志，主程序则 0 条心跳告警，占位进程累计收到 36 字节心跳。

### 根因

- **`SmartEdgeHMI.Watchdog/Program.cs`**：
  1. 管道服务端绑定失败后仅记录错误并每 2 秒重试，通道始终未建立；
  2. `_lastHeartbeat` 在拉起主程序时被重置为当前时间，导致超时判定逻辑生效，10 秒后必然触发 `KillHmiProcess()` → `StartHmiProcess()` 的死循环；
  3. 原先用于保护的 `_lastHeartbeat != DateTime.MinValue` 守卫被启动时的赋值覆盖，形同虚设。
- **`WatchdogHeartbeatClient.cs`**：连接命名管道时未区分部署实例，且不校验对端身份。

### 修复方案

1. **按安装目录派生管道名**：新增 `Shared/WatchdogPipeName.cs`（主程序与 Watchdog 共享源文件），管道名改为 `SmartEdgeHMI_Watchdog_Pipe_` + `SHA256(小写安装目录全路径)` 前 16 位十六进制。不同安装目录、开发构建、测试进程与发布包互不串台。
2. **失效安全（Fail-Safe）**：Watchdog 仅在管道服务端**已成功绑定**的前提下，才允许按心跳超时强杀进程；通道不可用时降级告警而不误杀健康主程序（进程已退出的拉起路径不受影响）。
3. **日志降噪**：管道绑定失败的带堆栈错误日志限频为每 60 秒记录一次。

### 经验教训与防复发

- **排查教训**：测试活动触发的告警不应简单归因为“测试噪音”并忽略，必须追问“若生产环境出现相同前置条件会产生什么后果”。
- **单点实现 + 锁死单测**：管道名派生逻辑集中在 `Shared/WatchdogPipeName.cs`，并在单元测试中锁定已知输入输出（`C:\Program Files\SmartEdgeHMI` → `SmartEdgeHMI_Watchdog_Pipe_30686708c530bb19`），防止两端算法漂移；测试用假服务端改用测试目录派生名，不再污染生产管道。
- **已知残余风险**：心跳协议本身未做身份鉴权，与安装目录同路径且知晓派生规则的进程仍可能占位；因攻击面限于同目录本地进程，当前判定为可接受。
