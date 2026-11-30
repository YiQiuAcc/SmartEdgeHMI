# SmartEdgeHMI 文档索引

> 当前版本：**v1.2.1**。归档目录保留历史版本与实测记录，不再随当前版本更新。

## 使用与运维

- [现场操作手册](user-manual.md) — 安装、串口连接、报警处理、备份 / 升级 / 回滚与常见问题
- [数据保留策略](data-retention.md) — SQLite 遥测自动清理、WAL 行为与容量边界
- [性能基准报告](performance-benchmarks.md) — LTTB 降采样、SQLite 批量写入与查询下推、串口吞吐与 UI 合成帧率

## 工程标准与设计

- [注释规范](comment-guidelines.md) — 注释类型选择、XML 文档门槛、六类必写契约与禁止事项
- [可诊断性需求清单](diagnostics-requirements.md) — 帧 / 串口 / 写库 / UI 诊断信号定义与验收口径（规划中）

## 测试与复盘

- [硬件验收模板](hardware-validation.md) — ESP8266 真机六项验收矩阵、接线规范与判定标准
- [故障复盘合集](postmortems.md) — 串口 CTS 释放竞态、Watchdog 心跳管道串台的根因与防复发

## 当前版本发布 (v1.2.1)

- [v1.2.1 发布说明](release-notes-v1.2.1.md) — 变更摘要、真机验证结果、已知限制、升级/回滚与校验和
- [v1.2.1 发布检查表](release-checklist.md) — 构建门禁、打包校验与发布验证记录

## 历史归档

- [v1.2.1 维护与收尾清单](archive/v1.2.1-backlog.md)
- [v1.2.1 真机验收记录](archive/hardware-validation-2026-11-30.md)
- [v1.2.0 发布说明](archive/release-notes-v1.2.0.md)
- [v1.2.0 发布检查表](archive/release-checklist-v1.2.0.md)
- [v1.2.0 真机验收记录](archive/hardware-validation-2026-11-22.md)
- [v1.2.0 迭代计划](archive/next-steps-v1.2.md)
- [v1.2.0 发布走查记录](archive/release-walkthrough-2026-11.md)
- [虚拟链路噪声注入验证](archive/link-noise-validation-2026-11-27.md)
- [v1.1.0 发布追溯报告](archive/traceability-v1.1.0.md)
