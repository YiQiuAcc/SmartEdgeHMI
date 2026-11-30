# SmartEdgeHMI 文档索引

> 当前版本：v1.2.1（2026-11-30 发布）。维护清单见 [v1.2.1-backlog.md](v1.2.1-backlog.md)（已完成）。
> 归档文档保留历史证据，不再随当前版本更新；任务书与执行报告已移至仓库外归档（不入库），不在本索引内。

## 使用与运维

- [现场操作手册](user-manual.md) — 安装、连接、报警、备份 / 升级 / 回滚、常见问题
- [数据保留策略](data-retention.md) — SQLite 遥测清理、WAL、容量边界
- [性能基准](performance-benchmarks.md) — LTTB、SQLite、查询下推、串口吞吐、UI 合成帧率实测

## 工程标准

- [注释规范](comment-guidelines.md) — 注释类型、XML 文档门槛、六类契约、格式与禁止事项
- [可诊断性需求清单](diagnostics-requirements.md) — 帧/串口/写库/UI 信号与验收口径（待单独立项）

## 验证

- [硬件验收模板与当前状态](hardware-validation.md) — 六项矩阵、接线、判定标准；2026-11-22 / 2026-11-30 记录已归档
- [故障复盘合集](postmortems.md) — 串口 CTS 竞态、Watchdog 管道串台

## 发布

- [v1.2.1 发布说明](release-notes-v1.2.1.md) — 本版修复 / 真机验收 / 已知问题 / 升级 / 回滚 / 校验和
- [v1.2.1 发布检查表](release-checklist-v1.2.1.md) — 发布门禁、签字、打包与 smoke
- [v1.2.1 维护与收尾清单](v1.2.1-backlog.md) — 已完成
- [v1.2.0 发布说明](release-notes-v1.2.0.md) — 历史版本
- [v1.2.0 发布检查表](release-checklist.md) — 历史实例；§0 登记 v1.2.1 产物哈希

## 归档

- [v1.2 计划（已归档）](archive/next-steps-v1.2.md)
- [2026-11-22 真机验收记录（已归档）](archive/hardware-validation-2026-11-22.md)
- [2026-11-30 v1.2.1 真机验收记录](archive/hardware-validation-2026-11-30.md)
- [v1.1.0 追溯报告（已归档）](archive/traceability-v1.1.0.md)
- [v1.2.0 发布前历史走查（已归档）](archive/release-walkthrough-2026-11.md)
- [2026-11-27 虚拟链路错误注入验证（已归档）](archive/link-noise-validation-2026-11-27.md)
