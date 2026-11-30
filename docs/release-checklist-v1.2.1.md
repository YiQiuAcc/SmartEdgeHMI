# v1.2.1 发布检查表

> 适用范围：SmartEdgeHMI v1.2.1 Windows 便携 zip（主程序 + Watchdog）。
> 本表为 v1.2.1 维护版实例；v1.2.0 历史实例保留在 [release-checklist.md](release-checklist.md)。
> 发布负责人逐项勾选；存在未通过项时不得打 tag。§10 首项属发布后动作，不得提前勾选。
> 本版产物哈希同时登记在 [release-checklist.md §0](release-checklist.md#0-v121-发布登记2026-11-30)，供 `tools/verify-release.ps1` 校验。

## 1. 版本与分支

- [x] 版本号确定：**1.2.1**，与 Release Notes / tag 名一致
- [x] 发布分支为 `main`，工作区干净（发布文档提交后复核）
- [x] 包构建提交 `6f06a1b`；tag `v1.2.1` 指向发布文档提交。源码与二进制目录零差异用 `git diff 6f06a1b v1.2.1 -- SmartEdgeHMI/ SmartEdgeHMI.Watchdog/ Firmware/ Simulator/ .github/` 验证（输出为空）；`tools/README.md` 有文档更新，包内不含 `tools/`。
- [x] CI 在 tag 提交 `71c9e59` 上全绿：run [46452869491](https://github.com/YiQiuAcc/SmartEdgeHMI/actions/runs/46452869491)，workflow_dispatch @ `v1.2.1`，2m20s，Restore / Build / Test / Format 全部通过（2026-11-30）。注：首次 push 触发的 tag run 被后续 main 文档 push 取消（concurrency），非失败；已用 workflow_dispatch 在 tag 上补跑。

## 2. 构建与测试

- [x] 清洁构建：移除全部 `bin` / `obj` / `dist` 后 `dotnet build SmartEdgeHMI.sln -c Release`，0 错误（2 条既有 NU1701）
- [x] `dotnet test SmartEdgeHMI.sln -c Release --no-build`：**144 通过 / 0 失败 / 0 跳过**（2026-11-30）
- [x] `dotnet format SmartEdgeHMI.sln --verify-no-changes --no-restore`：退出码 **0**
- [x] `pwsh tools/package.ps1 -Version 1.2.1` 完成 test / publish / zip / SHA256（未使用 `-SkipTests`）

## 3. 基准与性能

- [x] 自 v1.2.0 以来未改动 LTTB 与 SQLite 写入热路径，无需重跑 BenchmarkDotNet
- [x] V121-12 真实串口吞吐与 UI 合成帧率已写入 [performance-benchmarks.md](performance-benchmarks.md) §11 / §12 与 Release Notes §4
- [x] README 不再使用未实测的「60FPS 极速渲染」表述；UI 帧率口径明确为 WPF 合成帧率

## 4. 数据库 schema / 迁移与 WAL

- [x] 本版未变更数据库 schema；v1.2.0 生成的数据库可直接打开，无迁移步骤
- [x] `journal_mode=wal` 行为不变；备份仍须连同 `-wal` / `-shm`
- [x] 回滚不需要降级脚本；回滚前备份新版本已写入的数据

## 5. appsettings 配置检查

- [x] 本版未新增必填配置键；`settings.json` 沿用 v1.2.0
- [x] 包内 `appsettings.json` 存在；包内容审计无 `.cs/.csproj/.sln/.pdb/.js/.map/.h` 与 `secrets.h`
- [x] 日志路径与级别行为未变（默认 Information，`%LOCALAPPDATA%\SmartEdgeHMI\logs`，不可写时回退）

## 6. Watchdog 联调

- [x] `SmartEdgeHMI.Watchdog.exe` 与主程序同目录成对打包
- [x] 2026-11-30 真机 HW-06：强杀主程序后 1.08–1.39 s 重启、8.74–9.05 s 恢复轮询，无端口占用残留
- [x] 双开拦截不再残留日志（V121-04，2026-11-27 验证）；首启日志正常

## 7. 打包与校验和

- [x] 打包执行：`pwsh tools/package.ps1 -Version 1.2.1`（2026-11-30，清洁构建）
- [x] 产物命名：`SmartEdgeHMI-1.2.1-win-x64.zip`，**82,069,125 字节 / 78.27 MB**，**511 条目**（503 `.dll` / 5 `.json` / 3 `.exe`）
- [x] 包内容：`SmartEdgeHMI.exe` / `SmartEdgeHMI.Watchdog.exe` / `appsettings.json` + 依赖；0 个禁止扩展名
- [x] SHA256：`df0f1a8bcacd9cbf63a68992e88efabe2213753bf5eb9c8e54fbebbaf7d955c4`（`SmartEdgeHMI-1.2.1-win-x64.zip`；脚本同时写入同名 `.sha256`）
- [x] `pwsh tools/verify-release.ps1 -Version 1.2.1` 四项检查退出码 0（2026-11-30 实测：产物存在 / .sha256 一致 / 两份文档含当前哈希 / 非当前哈希已标注作废；摘要四项全通过）

## 8. Release Notes

- [x] 三段齐全：新增 / 修复 / 已知问题（[release-notes-v1.2.1.md](release-notes-v1.2.1.md) §2 / §3 / §5）
- [x] 覆盖 F-4 / F-6 / F-7、V121-03 / V121-04、真机六项、V121-10、V121-12
- [x] 已知问题如实列出：V121-05 无证书、V121-07 无第二节点、V121-08 真实 EMI 不执行、V121-11 30 天不可行、F-7 残余风险、HW-01 修复后 2h 未复跑
- [x] 升级 / 回滚说明包含数据库备份与固件烧录提示

## 9. 回滚方案（含数据库备份）

- [x] 上一版本 v1.2.0 发布包与校验和仍可从 GitHub Releases 获取
- [x] 回滚步骤成文：退出主程序与 Watchdog → 备份新版本数据 → 恢复 v1.2.0 zip → 启动验证
- [x] 本版无 schema 变更，回滚不需要降级脚本；固件可回滚到 v1.2.0（回滚后寄存器 5 不可用）

## 10. 发布后 smoke 测试

- [x] 本地发布包 SHA256 校验 + 解压 + 启动（2026-11-30）：`dist/SmartEdgeHMI-1.2.1-win-x64.zip` SHA256 `df0f…d955c4` 与 `.sha256` 一致；解压到全新空目录 511 文件；启动后 1 s 内出现主窗口，退出码 0。**Release 页下载复核已完成（2026-12-01）**：从 v1.2.1 Release 下载 zip，SHA256 与资产 `.sha256` 一致，解压 511 文件，启动后连接 COM4，退出码 0。
- [x] 连接真机 COM4：679 条遥测入库（23:43:17–23:54:43），图表渲染正常；阈值 60→30→60 °C，界面「设备阈值」回读 30.0 / 60.0；LED 亮/灭回读一致。
- [x] 报警：阈值降到 10 °C 触发 `ThresholdExceeded` UNACK；恢复到 90 °C 后 RTN_UNACK；点「确认」→ NORMAL；`AlarmHistory` 记录 State=3、`ClearedAt` / `AcknowledgedAt` 均落库。
- [x] 断开 → 重连 1 次：状态 `未连接` → `已连接 COM4`，轮询恢复；日志无未观察异常（唯一 WRN 为预期的「报警触发」）。
- [x] 从 Release 页下载 `SmartEdgeHMI-1.2.1-win-x64.zip` → SHA256 `df0f…d955c4` 一致 → 解压 511 文件 → 启动成功（2026-12-01，`gh release download v1.2.1`）。

## 11. 责任人与签字

| 角色 | 责任人 | 日期 | 结论 |
| --- | --- | --- | --- |
| 发布负责人（lead） | lead | 2026-11-30 | ☑ 通过　☐ 阻塞（本地门禁全绿；CI run 46452869491 通过；§10 本地包 smoke 完成，Release 页下载复核待发布后补做） |
| 质量复核（ZCode） | ZCode | 2026-11-30 | ☑ 通过（文档口径、真机证据、包内容与哈希逐项核对）　☐ 阻塞 |

## 12. 历史检查表

- v1.2.0：[release-checklist.md](release-checklist.md)（保留原实例与历史走查链接）
