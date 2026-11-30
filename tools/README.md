# tools

本目录包含打包发布、校验、数据冷备份/恢复与长时间运行（soak）分析脚本。

## 发布打包

- `package.ps1`：`pwsh ./tools/package.ps1 -Version <版本> [-Runtime win-x64] [-SkipTests]` —— 一键执行测试、主程序与 Watchdog 自包含发布、压缩为 `dist/SmartEdgeHMI-<Version>-<Runtime>.zip` 并生成同名 `.sha256`。

## 数据备份与恢复

- `backup-data.ps1`：`pwsh ./tools/backup-data.ps1 -AppDir <发布目录> -OutDir <备份根目录> [-DryRun]` —— 冷备份 `SmartEdgeHMI.db` / `-wal` / `-shm` / `settings.json`（存在才纳入）到 `<OutDir>\<yyyyMMdd-HHmmss>\`，生成含 SHA256 与行数统计的 `manifest.json` 并自校验。升级前、回滚前均应先执行备份。
- `restore-data.ps1`：`pwsh ./tools/restore-data.ps1 -BackupDir <某次备份目录> -AppDir <目标发布目录> [-DryRun]` —— 先按 `manifest.json` 重算 SHA256 校验备份（失败退出码 4 且不写入任何数据），再将目标目录现有数据移至 `<AppDir>\data-before-restore-<时间戳>\`（只移动不删除）后恢复，并执行恢复后校验。
- **进程守卫**：目标目录存在运行中的 `SmartEdgeHMI` 进程时一律拒绝执行（含 `-DryRun`，退出码 2）；同一秒重跑自动追加目录序号，不覆盖已有备份。
- **manifest 白名单**：`restore-data.ps1` 仅接受 `SmartEdgeHMI.db` / `SmartEdgeHMI.db-wal` / `SmartEdgeHMI.db-shm` / `settings.json` 四个文件名，其他路径（含路径穿越）一律以退出码 4 拒绝。

| 退出码 | `backup-data.ps1` | `restore-data.ps1` |
| --- | --- | --- |
| 0 | 成功 / DryRun 预演完成 | 同左 |
| 1 | 未预期异常 | 同左 |
| 2 | 目标目录存在运行中的 SmartEdgeHMI 进程 | 同左 |
| 3 | AppDir 下未找到数据库文件（可改用 `-AppDir $env:LOCALAPPDATA\SmartEdgeHMI`） | 目标 AppDir 不存在 |
| 4 | 备份副本自校验失败 | 预校验失败（manifest 缺失/损坏/哈希不一致），未写入数据 |
| 5 | — | 恢复后校验失败（原数据保留在 `data-before-restore-*` 目录） |

## 长时间运行 (Soak) 数据分析

- `analyze-soak.ps1`：`pwsh ./tools/analyze-soak.ps1 -Csv <soak.csv> [-IntervalSec 300] [-Hours 24] [-OutFile <报告.md>] [-Strict]` —— 只读分析采样 CSV，输出带判定的 Markdown 报告（采样概况、存活、内存、句柄/线程、CPU、数据库、数据链路、日志与总判定），不修改原 CSV。
- 总判定规则：全部通过为 `PASS`；存在不通过为 `FAIL`；仅含需人工判断项为 `PASS-WITH-NOTES`；样本数低于期望值 80% 时一律判为 `INCOMPLETE`。
- 判定阈值：缺失 ≤3 且最大间隔 ≤1.35×IntervalSec；存活 0 次中断且 PID 唯一；内存后 1/3 斜率 <10 MB/h 且全程增长 <50%；句柄增量 <50（50–200 人工复核，>200 不通过）；WAL 最大 <50 MB 且末 1/10 极差占比 ≤5%；遥测达成率 ≥98%；日志无新增错误或警告。
- 退出码：`0` 正常输出；`1` 仅在 `-Strict` 且存在不通过项时；`2` 输入/参数错误。

## 发布包哈希校验

- `verify-release.ps1`：`pwsh ./tools/verify-release.ps1 -Version 1.2.1` —— 只读校验 `dist\SmartEdgeHMI-<Version>-<Runtime>.zip` 的实际 SHA256 与 `.sha256` 文件一致，且当前哈希已写入 `docs/release-checklist.md` 与 `docs/release-notes-v<Version>.md`、两份文档中指向同包的旧哈希均已标注「作废 / void」。
- 规则说明：仅对同一行同时包含包文件名与 64 位小写哈希的行执行作废检查，不影响其他独立证据文件的哈希记录。

| 参数 | 必填 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `-Version` | 是 | — | 版本号（如 `1.2.1`），用于定位 zip 与 `release-notes-v<Version>.md` |
| `-DistDir` | 否 | `dist` | 产物目录，相对仓库根解析（支持绝对路径） |
| `-Runtime` | 否 | `win-x64` | 目标运行时标识 |
| `-DocsDir` | 否 | `docs` | 发布文档目录，相对仓库根解析 |

- 退出码：`0` 全部通过；`1` 未预期异常；`2` 参数或文件缺失；`3` zip 与 `.sha256` 不一致；`4` 文档缺少当前哈希；`5` 存在未标注作废的旧包哈希。
- 使用时机：每次打包发布前及修改发布文档后运行复核。
