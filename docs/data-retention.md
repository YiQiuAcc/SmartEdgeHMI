# 数据保留策略

> 引入版本：v1.2.0 ｜ 实现位置：`SmartEdgeHMI/Data/Retention/`
> 相关文档：[performance-benchmarks.md](performance-benchmarks.md)

## 1. 设计目标

遥测表按 1 Hz 采样，单设备每天约 86,400 行、一年约 3,150 万行；报警表则只增不减。边缘设备磁盘空间有限，若无清理机制，长期运行终将耗尽磁盘并导致 SQLite 写入及 WAL checkpoint 失败。

保留策略的目标是：**让数据库体积存在明确上界，同时保留审计所需的报警历史。**

## 2. 配置项（`appsettings.json` → `DatabaseSettings`）

| 配置项 | 默认值 | 语义 |
| --- | --- | --- |
| `RetentionDays` | `30` | 遥测保留天数；`<= 0` 关闭遥测清理 |
| `AlarmRetentionDays` | `0` | 报警保留天数；`<= 0` 关闭报警清理（默认关闭） |
| `RetentionCheckIntervalHours` | `24` | 后台清理周期（小时） |

设计取舍：

- **报警默认不清理**：报警在 ISA-18.2 语境下属于审计记录，需要归档时可由运维先导出备份再显式配置 `AlarmRetentionDays`。
- **防御式配置解析**：配置项均采用 `int.TryParse` 解析，缺失或非法值自动回退默认值，避免误配置清空数据。

## 3. 执行行为

1. 主程序启动并完成数据库初始化后调用 `IDataRetentionService.Start()`，立即执行一轮清理，之后按 `RetentionCheckIntervalHours` 周期重复。
2. 每轮以 `utcNow - RetentionDays` 计算截止时间，仅删除严格早于截止时间的记录。
3. **分批限流删除**：每批 `5000` 行，批间间隔 `50 ms`，单轮上限 `200` 批（最多 100 万行）。触顶时停止本轮并记录 `BatchLimitReached=true`，剩余积压留待下一轮，防止长时间锁库饿死实时写入。
4. **双表隔离**：遥测与报警清理互不影响，单表异常仅记日志并在下一轮重试。
5. **低噪日志**：删除 0 行时不写日志；有删除时输出一条包含保留天数、删除行数与是否触顶的摘要日志。
6. **优雅退出**：退出时 `DisposeAsync` 取消后台任务并最多等待 5 秒。

## 4. 已知边界

- **主库文件不会自动缩小**：SQLite 删除行仅将页标记为空闲，文件体积不会自动回缩。本策略旨在让文件大小收敛不再增长；如需回收磁盘空间，应在停机维护窗口执行 `VACUUM`。
- **单轮 100 万行上限**：若离线积压远超单轮上限，需经过多轮周期逐步清理，可通过日志中的 `BatchLimitReached` 观察。
- **WAL 与长期收敛**：清理在 WAL 模式下执行，checkpoint 由 SQLite 自行调度（24 小时模拟连续运行中 WAL 体积保持稳定，未出现无界增长；30 天级真机长跑尚未执行）。

## 5. 常用运维操作

| 场景 | 操作方式 |
| --- | --- |
| 调整保留天数 | 修改 `appsettings.json` 中 `DatabaseSettings:RetentionDays` 并重启 |
| 临时关闭清理 | 将 `RetentionDays` 设为 `0` 并重启 |
| 清理历史报警 | 先执行冷备份，再配置 `AlarmRetentionDays`（如 `365`） |
| 核查清理生效 | 检索日志 `数据保留清理完成`，或查询 `SELECT MIN(Timestamp) FROM TelemetryHistory` |
| 回收磁盘空间 | 停止主程序与 Watchdog → 对库执行 `VACUUM` → 重启 |
