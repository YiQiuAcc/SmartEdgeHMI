# SmartEdgeHMI v1.2.1 发布检查表

> 适用范围：SmartEdgeHMI Windows 便携 zip 发布（主程序 + Watchdog）。
> 历史版本检查表已归档至 [archive/release-checklist-v1.2.0.md](archive/release-checklist-v1.2.0.md)。

## 1. 版本与分支

- [x] 版本号确定为 **1.2.1**，与 Release Notes 与 tag 名一致
- [x] 发布分支为 `main`，工作区干净
- [x] 构建提交 `6f06a1b`，tag `v1.2.1` 相对构建提交仅含文档变更（代码与固件目录零差异）
- [x] GitHub Actions CI 在 tag 提交 `71c9e59` 全绿（Restore / Build / Test / Format 全部通过，[run 46452869491](https://github.com/YiQiuAcc/SmartEdgeHMI/actions/runs/46452869491)）

## 2. 构建与测试

- [x] 清洁构建（移除 `bin` / `obj` / `dist` 后）`dotnet build SmartEdgeHMI.sln -c Release` 0 错误
- [x] `dotnet test SmartEdgeHMI.sln -c Release --no-build`：**144 通过 / 0 失败 / 0 跳过**
- [x] `dotnet format SmartEdgeHMI.sln --verify-no-changes --no-restore`：退出码 **0**
- [x] `pwsh tools/package.ps1 -Version 1.2.1` 全流程完成（未跳过测试）

## 3. 基准与性能

- [x] 自 v1.2.0 以来未改动 LTTB 与 SQLite 写入热路径，微基准持续有效
- [x] 真实串口吞吐与 WPF 合成帧率实测已写入 [performance-benchmarks.md](performance-benchmarks.md) 与 Release Notes
- [x] 文档性能口径保持实测边界（WPF 合成帧率与图表 30 FPS 重绘明确区分）

## 4. 数据库 schema / WAL 兼容

- [x] 本版无 schema 变更，v1.2.0 数据库可直接打开
- [x] `journal_mode=wal` 行为不变，备份/回滚文档均强调连同 `-wal` / `-shm`
- [x] 回滚无需降级脚本

## 5. 配置与包内容检查

- [x] 无新增必填配置键，`settings.json` 兼容 v1.2.0
- [x] 包内包含 `appsettings.json`，无源码、`.pdb`、测试工具或 `secrets.h` 残留
- [x] 日志默认 `Information` 级别及三级目录回退逻辑正常

## 6. Watchdog 与单实例

- [x] `SmartEdgeHMI.Watchdog.exe` 与 `SmartEdgeHMI.exe` 同目录成对打包
- [x] 真机 HW-06：强杀主程序后 1.08–1.39 s 拉起、8.74–9.05 s 自动恢复轮询，无端口占用残留
- [x] 双开被 Mutex 拦截时不再生成残留日志文件，首启日志正常

## 7. 打包与校验和

- [x] 清洁构建打包：`pwsh tools/package.ps1 -Version 1.2.1`
- [x] 产物：`SmartEdgeHMI-1.2.1-win-x64.zip`（**82,069,125 字节 / 78.27 MB**，**511 条目**：503 `.dll` / 5 `.json` / 3 `.exe`）
- [x] SHA256：`df0f1a8bcacd9cbf63a68992e88efabe2213753bf5eb9c8e54fbebbaf7d955c4`（同步写入 `.sha256`）
- [x] `pwsh tools/verify-release.ps1 -Version 1.2.1` 四项校验退出码 **0**

## 8. Release Notes

- [x] 新增 / 修复 / 已知问题三段齐全（[release-notes-v1.2.1.md](release-notes-v1.2.1.md)）
- [x] 如实披露已知限制（无代码签名、无多节点/真实 EMI/30 天长跑、FC06 未做回显重试等）
- [x] 升级与回滚说明包含冷备份及固件烧录指引

## 9. 回滚预案

- [x] 上一版本 v1.2.0 资产与校验和保留于 GitHub Releases
- [x] 回滚路径清晰（退出双进程 → 备份当前数据 → 覆盖恢复 v1.2.0 → 启动验证）

## 10. 发布后 Smoke 验证

- [x] 从 GitHub Release 页下载 `SmartEdgeHMI-1.2.1-win-x64.zip`，核对 SHA256 与 `.sha256` 一致，解压 511 文件至空目录启动成功（退出码 0）
- [x] 连接真机采集 679 条遥测入库，实时曲线正常；阈值 60→30→60 °C 回读一致，LED 开关回读一致
- [x] 报警触发与闭环验证：`UNACK → RTN_UNACK → 确认 → NORMAL`，`ClearedAt` 与 `AcknowledgedAt` 正常落库
- [x] 断开 → 重连恢复正常轮询，日志无未观察异常

## 11. 归档参考

- v1.2.0 发布检查表：[archive/release-checklist-v1.2.0.md](archive/release-checklist-v1.2.0.md)
- v1.2.1 真机验收记录：[archive/hardware-validation-2026-11-30.md](archive/hardware-validation-2026-11-30.md)
