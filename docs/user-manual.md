# SmartEdgeHMI 现场操作手册

> 适用版本：**v1.2.1**（`SmartEdgeHMI-1.2.1-win-x64.zip`，自包含便携包，无需预装 .NET）。

## 1. 概述

SmartEdgeHMI 是面向 Windows 的工业边缘上位机，集成串口数据采集、实时与历史趋势曲线、ISA-18.2 报警状态机与 SQLite 边缘存储。发布包内成对提供主程序 `SmartEdgeHMI.exe` 与可选守护进程 `SmartEdgeHMI.Watchdog.exe`。

功能演示：[主界面连接](assets/modbus-connection.gif) · [LTTB 历史趋势](assets/lttb-downsampling.gif) · [ISA-18.2 报警状态机](assets/isa18-alarm-state-machine.gif) · [中英动态切换](assets/i18n-switching.gif) · [阈值回读与 LED 控制](assets/v121-device-control.gif)

## 2. 安装与首次启动

1. **解压即用**：将便携 zip 解压至普通用户可写目录后，直接运行 `SmartEdgeHMI.exe`（无需安装 .NET 运行时）。
2. **用户配置初始化**：首次启动自动生成 `%LOCALAPPDATA%\SmartEdgeHMI\settings.json`，默认值取自程序目录下的 `appsettings.json`；默认端口为空（未选择）。
3. **单实例保护**：主界面出现即表示就绪（日志输出「SmartEdgeHMI 应用程序已成功启动。」）。若重复启动，第二个实例会弹出「SmartEdgeHMI 系统已在运行中, 请勿重复启动！」并退出。
4. **Watchdog 守护（可选）**：直接运行同目录的 `SmartEdgeHMI.Watchdog.exe` 即可拉起并监控主程序。主进程异常退出或超过 10 秒无心跳时，Watchdog 自动重启主程序并恢复上次连接。
5. **日志落点**：按顺序探测首个可写目录：`%LOCALAPPDATA%\SmartEdgeHMI\logs` → 程序目录 `logs\` → `%TEMP%\SmartEdgeHMI\logs`。每个日志文件首行会打印 `日志文件目录: …`，可用于确认实际路径。日志按天滚动，单文件上限 10 MB，保留 31 个文件。
6. **启动配置校验**：若 `settings.json` 中 9 项关键参数存在越界（如波特率非法），启动时会弹窗列出全部错误项并提示检查或删除该文件后重启（退出码 1），避免带病运行。

## 3. 连接设备

- **端口枚举**：端口下拉列表在程序启动时枚举一次系统串口；启动后新接入的 USB 串口不会自动刷新，重启程序即可识别。程序不自动猜测串口，但重启后若上次保存的端口仍存在，会自动尝试恢复连接。
- **串口参数**：波特率可选 `4800 / 9600 / 19200 / 38400 / 57600 / 115200`，须与设备一致（ESP8266 固件与模拟器均为 `115200 8N1`）。
- **协议选择**：支持 `JSON` 与 `Modbus`。选择 `Modbus` 时会显示 `Slave ID` 输入框（默认 `1`）。真实 ESP8266 固件串口仅支持 Modbus RTU，JSON-Lines 串口模式仅由虚拟设备模拟器提供。
- **状态提示**：
  - 未选择端口点击「连接」：状态栏提示「请先选择串口」。
  - 连接过程：打开串口后需经过 **5 秒稳定期**，随后状态转为「已连接 `<COM口>`」，状态圆点由红转绿。
  - 异常提示：打开失败时状态栏显示「打开串口失败」（详见日志）；链路中断时显示「链路故障 `[<口>]`」。
- **断开与自动重连**：再次点击「断开」按钮即可主动断开。运行中意外断线时，系统自动退避重连最多 5 次（间隔 `5s / 10s / 20s / 40s / 80s`），全部失败后报链路故障。打开串口时 DTR/RTS 固定关闭。

## 4. 实时监控与设备控制

- **曲线模式切换**：连接栏右侧按钮可在「实时模式」与「历史模式」间切换。历史模式支持选择起止时间与采样点数（`500 / 1000 / 2000 / 5000`，默认 `1000`，默认查询最近 1 小时），点击「加载」绘制降采样曲线。
- **温度报警阈值**：
  - 滑块范围 `0–100 °C`（步进 `1`），配置文件校验允许范围 `-40 ~ 125 °C`。
  - 滑动停止 **3 秒后** 自动防抖保存至 `settings.json` 并下发到设备；每次串口连接成功后也会自动下发当前阈值。
  - **设备阈值回读**：监控面板「设备阈值」显示从设备读回的实际阈值（Modbus 每 5 次轮询读取一次寄存器 5）；连接旧版固件或 JSON 模式不支持该字段时显示 `--`，不影响正常采集与报警。
- **报警触发机制**：报警由设备侧判定并上报错误码（如 `302` 表示超阈值），上位机不以本地阈值直接判警；质量为 `Bad` 的数据帧不参与报警判定。
- **设备紧急复位**：点击「⚠️ 设备紧急复位 (Reset)」向设备下发复位指令（Modbus 写寄存器 1）。ESP8266 固件复位后 LED 快闪 3 次，温湿度回到初始值 `25.0 °C / 45.0 %RH` 起步。
- **板载 LED 控制**：「板载 LED」行展示设备回读状态（点亮 / 熄灭 / 未知），点击「切换 LED」即可远程切换开关状态（Modbus 写寄存器 4）。

## 5. 报警处理

主窗口底部「报警视图」遵循 **ISA-18.2** 四态模型：

| 状态 | 含义 | 推荐操作 |
| --- | --- | --- |
| `UNACK` | 已触发、未确认 | 现场核实后点击该行「确认」（行底色深红加粗） |
| `ACK` | 已确认、尚未恢复 | 持续观察，等待设备连续恢复正常 |
| `RTN_UNACK` | 已恢复、未确认 | 点击「确认」归档闭环（行底色深绿） |
| `NORMAL` | 已确认且已恢复 | 无需操作 |

- **恢复防抖**：错误码消失后，需连续收到 `Alarm.RecoveryDebounceCount` 帧（默认 `3`）正常帧才判定恢复；期间若再次报错，则由 `RTN_UNACK` 回退为 `UNACK`。
- **确认按钮逻辑**：单行「确认」仅对 `UNACK` / `RTN_UNACK` 行显示；「一键确认全部」仅在存在未闭环报警时可用，全部恢复并确认后自动置灰属正常设计。
- **列表上限**：界面报警列表超过 `Logging.MaxLogEntries`（默认 `500`）条时自动裁剪最旧记录；「系统日志」页签中 `ERROR` 级别以红色高亮展示。

## 6. 数据与配置文件位置

| 文件 | 默认位置 | 说明 |
| --- | --- | --- |
| 数据库 | 程序目录 `SmartEdgeHMI.db` | 含 `AlarmHistory` 与 `TelemetryHistory` 表，启动自动迁移与补索引 |
| WAL 文件 | 同目录 `SmartEdgeHMI.db-wal` / `-shm` | SQLite 写前日志，由 SQLite 自动 checkpoint；删除旧行不会缩小主库文件体积 |
| 用户设置 | `%LOCALAPPDATA%\SmartEdgeHMI\settings.json` | 保存串口、波特率、协议、Slave ID、阈值等运行偏好（原子写盘） |
| 应用配置 | 程序目录 `appsettings.json` | 随包发布，定义默认值、日志级别、连接串与数据保留策略 |
| 日志文件 | 见第 2 节第 5 条 | 按天滚动 |

**配置文件分工**：

- `appsettings.json` 管理默认值与进程级配置（日志级别 `Logging:LogLevel:Default`、保留策略 `DatabaseSettings`），修改后需重启生效。遥测默认保留 `30` 天、每 `24` 小时分批清理一次，报警默认不删（`AlarmRetentionDays = 0`）。
- `settings.json` 管理用户偏好，包含 9 项启动校验参数：`Connection.BaudRate`、`Modbus.SlaveAddress`、`Modbus.PollingIntervalMs`、`Watchdog.HeartbeatIntervalMs`、`Watchdog.ConnectTimeoutMs`、`UI.ChartRefreshRateMs`、`Hardware.DefaultThreshold`、`Alarm.RecoveryDebounceCount`、`Logging.MaxLogEntries`。

## 7. 备份、升级与回滚

执行备份、升级或回滚前，**必须先退出主程序与 Watchdog**。若检测到目标目录仍有 `SmartEdgeHMI` 进程运行，脚本会直接拒绝执行（退出码 `2`）。

```powershell
# 1. 冷备份（升级前、回滚前均应执行）
pwsh ./tools/backup-data.ps1 -AppDir <发布目录> -OutDir <备份根目录> [-DryRun]

# 2. 升级：退出旧版本（含 Watchdog）后，使用新版本 zip 解压覆盖原目录

# 3. 恢复备份（先校验 SHA256，校验失败不写入任何数据）
pwsh ./tools/restore-data.ps1 -BackupDir <某次备份目录> -AppDir <目标发布目录> [-DryRun]
```

- **备份内容**：自动收集存在的 `SmartEdgeHMI.db` / `-wal` / `-shm` / `settings.json` 至 `<OutDir>\<yyyyMMdd-HHmmss>\`，生成带 SHA256 的 `manifest.json` 并自校验。恢复前会将目标目录原数据整体移至 `data-before-restore-<时间戳>\`（只移动不删除）。
- **脚本退出码**：`0` 成功；`1` 未预期异常；`2` 进程仍在运行；`3` 未找到数据库文件（或目标目录不存在）；`4` 校验失败；`5` 恢复后校验失败。
- **回滚流程**：退出主程序与 Watchdog → 备份当前版本数据 → 使用上一版 zip 覆盖恢复 → 启动验证连接与数据（详见 [release-notes-v1.2.1.md §7](release-notes-v1.2.1.md#7-回滚步骤)）。

## 8. 常见问题排查

### 8.1 连不上串口 / 列表看不到目标端口

先查看「端口」下拉列表与日志（检索「打开串口失败」）：

- 端口仅在启动时枚举一次，后插入的 USB 串口需重启软件刷新。
- 确认目标端口未被串口调试工具或其他程序占用。
- 核对波特率（默认 `115200`）与 Modbus `Slave ID`（固件默认 `1`）。

### 8.2 日志或 `settings.json` 写入失败

- 查看日志文件首行 `日志文件目录: …` 确认实际写入位置。若 `%LOCALAPPDATA%` 不可写，日志会自动回退到程序目录 `logs\` 或 `%TEMP%\SmartEdgeHMI\logs`。
- 若日志中出现「创建设置目录失败」「保存通信设置失败」或 `UnauthorizedAccessException`，常见原因是程序位于受限权限（如低完整性）目录。此时改动仅在本次运行内存中生效，不阻断采集；将程序解压到普通用户可写目录运行即可恢复持久化。

### 8.3 报警不消失 / 「一键确认全部」置灰

- 查看「报警视图」状态列与日志（检索 `[ISA-18.2]`）。
- 报警闭环需要设备连续返回 3 帧（默认）正常数据进入 `RTN_UNACK`，再由人工确认进入 `NORMAL`。
- 长期停留在 `UNACK` 说明设备仍在上报错误码，请排查设备状态或阈值设置；全部报警闭环后「一键确认全部」自动变灰属预期行为。

### 8.4 程序异常退出后残留 `-wal` / `-shm` 文件

- WAL 模式下存在 `SmartEdgeHMI.db-wal` 与 `-shm` 属正常现象，**切勿手工删除 `-wal` 文件**，否则可能导致未 checkpoint 的数据丢失。
- 备份与恢复时务必连同 `.db` / `-wal` / `-shm` 一并处理，建议始终通过 `tools/backup-data.ps1` 与 `tools/restore-data.ps1` 操作。

## 9. 已知边界与范围说明

- **协议范围**：当前仅支持串口通信（Modbus RTU / JSON-Lines），不包含 Modbus TCP、MQTT、CAN、OTA 或云平台接入。
- **硬件串口**：真实 ESP8266 固件串口仅支持 Modbus RTU（115200 8N1、从站 1、FC03/FC06）；依赖 DTR/RTS 流控信号的设备未验证。
- **未覆盖边界**：多节点并联采集、真实强电磁干扰（EMI）环境、30 天连续在线长跑及代码签名当前不在已验证范围内，详见 [release-notes-v1.2.1.md §5](release-notes-v1.2.1.md#5-已知问题与限制)。
