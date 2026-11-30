# SmartEdgeHMI v1.2.1 发布说明

> 版本：`v1.2.1` ｜ 目标框架：`.NET 8 (win-x64, self-contained)` ｜ 构建提交：`6f06a1b`
> GitHub Release：[Releases/tag/v1.2.1](https://github.com/YiQiuAcc/SmartEdgeHMI/releases/tag/v1.2.1)
> 基线版本：[v1.2.0 发布说明（归档）](archive/release-notes-v1.2.0.md)

## 1. 摘要

v1.2.1 为维护版本，聚焦设备控制闭环、串口命令可靠性与稳定性缺陷修复，不改变数据库 schema、不新增外部协议。

主要交付：

- 补齐**设备阈值回读**（Modbus 只读寄存器 5）与**上位机板载 LED 控制**；
- 修复真实硬件验证中暴露的**串口命令帧与轮询帧竞争丢失**问题（写锁内置 30 ms 最小帧间隔，避免被固件 T3.5 合并丢弃）；
- 修复 `WatchdogHeartbeatClient.Dispose()` 重复调用异常与双开被拦截时残留日志文件；
- 完成 v1.2.1 真机六项矩阵验收、第三方 Modbus 主站互操作验证、真实串口吞吐与 WPF 合成帧率实测。

发布包 `SmartEdgeHMI-1.2.1-win-x64.zip`（82,069,125 字节 / 78.27 MB，511 个文件），SHA256：`df0f1a8bcacd9cbf63a68992e88efabe2213753bf5eb9c8e54fbebbaf7d955c4`。门禁：`dotnet build -c Release` 0 错误，`dotnet test` **144 通过 / 0 失败 / 0 跳过**，`dotnet format --verify-no-changes` 退出码 0。

## 2. 新增与变更

| 项 | 用户可见效果 | 说明 / 依据 |
| --- | --- | --- |
| 设备阈值回读 | ESP8266 固件新增只读保持寄存器 5（阈值 ×10）；上位机每 5 次轮询读取一次并在监控面板展示「设备阈值」。连接旧版固件（v1.2.0）时自动降级显示 `--`，不影响采集与报警 | `Firmware/src/main.cpp` · `ModbusProtocolParser` · [真机验收记录](archive/hardware-validation-2026-11-30.md) |
| 上位机 LED 控制 | 监控面板新增「切换 LED」按钮及状态回读（Modbus FC06 写 / FC03 读地址 4；JSON 模式同步支持）。真机验证 UI 4/4 回读交替且与物理 LED 目视一致 | `MonitorPanelView.xaml` · `DeviceCommunicationCoordinator` |
| 模拟器同步 | Node.js 虚拟设备同步支持 LED 控制、阈值回读与链路噪声注入（`pnpm run sim:noise`），无硬件即可完成联调与容错验证 | `Simulator/virtual-device.js`（提交 `453b66d` / `e2b95c2`） |
| 诊断与基准资料 | 新增 30 天满负荷趋势查询基准与可诊断性需求清单（规划项），不改变运行行为 | [performance-benchmarks.md](performance-benchmarks.md) · [diagnostics-requirements.md](diagnostics-requirements.md) |

## 3. 缺陷修复

| 问题 | 修复与效果 | 提交 |
| --- | --- | --- |
| 串口命令帧与轮询帧竞争丢失 | 阈值/复位/LED 的 FC06 命令与 1 s 轮询帧在 ~7 ms 内连续发出时，从站按 5 ms T3.5 窗口合并并按 CRC 丢弃，导致命令静默失效。在 `SerialPortService` 写锁内增加 **30 ms 最小帧间隔**并补充 6 个回归单测；修复后真机 UI 阈值 8/8 生效、LED 4/4 回读、复位正常 | `6f06a1b` |
| `WatchdogHeartbeatClient.Dispose()` 不幂等 | 增加单次释放守卫与回归测试，重复调用不再抛 `ObjectDisposedException` | `393f2ae` |
| 双开被拦截时残留日志文件 | 将单实例 Mutex 检查提前至日志初始化之前，第二个实例退出时不再生成多余的 `log-YYYYMMDD_001.txt` | `393f2ae` |

## 4. 验证与性能摘要

### 4.1 真实串口吞吐

NodeMCU v2（ESP8266 + CH340，115200 8N1，v1.2.1 固件）连续 300 次 FC03 读 6 个保持寄存器（请求间隔 10 ms）：

| 指标 | 实测值 |
| --- | --- |
| 请求速率 | **31.0 请求/s** |
| 往返耗时 (min / mean / p95 / max) | **14.06 / 21.50 / 23.35 / 38.94 ms** |
| 应用层有效载荷吞吐 | **775.1 B/s** |

当前 1 Hz 轮询约占上述能力的 3%，详见 [性能基准 §7](performance-benchmarks.md#7-真实串口应用层吞吐)。

### 4.2 WPF 合成帧率

前台运行进程内统计 WPF `CompositionTarget.Rendering`（按实际采样间隔归一化）：

| 场景 | 样本数 | 归一化平均 FPS | Min | P95 | Max |
| --- | ---: | ---: | ---: | ---: | ---: |
| 实时监控 | 58 | **85.22** | 74.47 | 92.20 | 92.71 |
| 历史模式（1,000 点） | 29 | **87.33** | 77.85 | 97.67 | 98.50 |
| 历史模式（2,654 点） | 29 | **86.81** | 79.77 | 95.75 | 95.82 |

> 此为 WPF 合成帧率，并非 ScottPlot 数据重绘率；图表重绘由 33 ms `DispatcherTimer` 驱动（约 30 FPS）。详见 [性能基准 §8](performance-benchmarks.md#8-wpf-合成帧率)。

### 4.3 真机六项验收矩阵

| 项 | 判定 | 要点 |
| --- | --- | --- |
| HW-01 连续运行 ≥ 2h | 通过 | 7200.2 s，7193 行遥测，0 ERR/WRN，退出码 0（于 `e2b95c2` 实测；见 §5 说明） |
| HW-02 拔插重连 | 通过（带备注） | 3 轮拔插均自动恢复（20 s / 80 s 退避重连），无需人工干预 |
| HW-03 异常报文注入 | 通过 | 真机 + 链路代理注入 98 帧 / 5 类畸形帧，0 脏数据，0 崩溃 |
| HW-04 指令下发 | 通过（带备注） | 阈值回读 8/8、LED 控制 4/4 + 物理目视一致、复位正常 |
| HW-05 断电恢复 | 通过（带备注） | 断电 5 s 后 20 s 自动恢复，读数回到上电默认 25 / 45 起步 |
| HW-06 Watchdog 重启 | 通过 | 强杀后 1.08–1.39 s 拉起、8.74–9.05 s 恢复采集，无端口占用残留 |

同时完成第三方 Modbus 主站（`pymodbus`）互操作验证及 Release 包解压启动 smoke 验证（下载校验 SHA256 一致、连接真机收数/控制/报警闭环/断开重连均通过）。完整记录见 [archive/hardware-validation-2026-11-30.md](archive/hardware-validation-2026-11-30.md)。

## 5. 已知问题与限制

1. **未做代码签名**：两个可执行文件均为 `NotSigned`，首次从下载的压缩包运行可能触发 Windows「无法验证发布者」提示。
2. **FC06 指令未做回显校验与自动重试**：30 ms 最小帧间隔已消除轮询竞争窗口，但 USB 链路瞬时抖动仍可能导致单次下发丢失。
3. **未覆盖真机边界**：多节点并联、真实强电磁干扰（EMI）环境与 30 天连续在线保留长跑尚未验证（24 小时虚拟链路观察与 30 天合成库查询基准已完成）。
4. **30 天满负荷趋势查询较慢**：单设备 1 Hz × 30 天（约 259 万行）查询耗时约 16 s，不适合交互式直接查询，详见 [性能基准 §6](performance-benchmarks.md#6-30-天满负荷趋势查询)。
5. **旧版固件兼容性**：v1.2.0 固件未暴露寄存器 5，连接时界面「设备阈值」显示 `--`，需烧录 v1.2.1 固件以启用回读。
6. **HW-01 2h 浸泡未在帧间隔修复后重跑**：该修复仅作用于写锁帧间隔，未改动读路径，修复后已复验 UI 阈值 8/8、LED 4/4 与 HW-03/HW-06。

## 6. 升级说明

- **升级方式**：便携 zip，无需安装。先完全退出旧版主程序与 Watchdog，再将新 zip 解压覆盖原目录。
- **数据库与配置**：本版无 schema 变更，无需迁移，`settings.json` 沿用 v1.2.0。升级前仍建议对 `SmartEdgeHMI.db`（连同 `-wal` / `-shm`）执行冷备份。
- **固件更新**：如需使用阈值回读与板载 LED 控制，请烧录 v1.2.1 固件：`pio run -d Firmware -t upload --upload-port <COM口>`（烧录前确保无程序占用串口）。

## 7. 回滚步骤

1. 完全退出主程序与 Watchdog。
2. 对当前版本的 `SmartEdgeHMI.db`（连同 `-wal` / `-shm`）执行冷备份（`tools/backup-data.ps1`）。
3. 从 GitHub Releases 获取 v1.2.0 压缩包解压覆盖。
4. 启动程序并验证连接与历史数据；必要时按需要恢复备份库。
5. 如需回滚固件，重新烧录 v1.2.0 固件（回滚后寄存器 5 不可用，界面显示 `--`）。

> 本版未变更数据库 schema，回滚无需降级脚本。

## 8. 校验和与构建信息

| 项 | 值 |
| --- | --- |
| 发布包 | `dist/SmartEdgeHMI-1.2.1-win-x64.zip` |
| 文件大小 | 82,069,125 字节 / 78.27 MB |
| SHA256 | `df0f1a8bcacd9cbf63a68992e88efabe2213753bf5eb9c8e54fbebbaf7d955c4` |
| 复验方式 | 同目录提供 `.sha256`；仓库内可执行 `pwsh tools/verify-release.ps1 -Version 1.2.1` 复核 |
| 构建来源 | `main` @ `6f06a1bebdd9d3d35b52dd056d731f174a81daec`（清洁构建，包内两 EXE `ProductVersion` 为 `1.2.1+6f06a1b…`） |
| 包内容 | 511 个条目（503 `.dll` / 5 `.json` / 3 `.exe`）；不含源码、调试符号与 `secrets.h` |
| 门禁 | `dotnet build -c Release` 0 错误；`dotnet test -c Release --no-build` 144 通过 / 0 失败；`dotnet format --verify-no-changes` 退出码 0 |
| tag 说明 | 注解标签 `v1.2.1` 指向发布文档提交，相对构建提交 `6f06a1b` 在代码与固件目录无差异 |

## 9. 相关文档

- [发布检查表](release-checklist.md)
- [v1.2.1 真机验收记录（归档）](archive/hardware-validation-2026-11-30.md)
- [v1.2.1 维护清单（归档）](archive/v1.2.1-backlog.md)
- [性能基准报告](performance-benchmarks.md)
- [打包与校验脚本说明](../tools/README.md)
