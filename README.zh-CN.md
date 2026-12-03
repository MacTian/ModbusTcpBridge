# ModbusTcpBridge

[![CI](https://github.com/MacTian/ModbusTcpBridge/actions/workflows/ci.yml/badge.svg)](https://github.com/MacTian/ModbusTcpBridge/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/MacTian/ModbusTcpBridge?label=release)](https://github.com/MacTian/ModbusTcpBridge/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10%20LTS-512BD4.svg)](https://dotnet.microsoft.com/)
[![Modbus TCP](https://img.shields.io/badge/Protocol-Modbus%20TCP-0B6E4F.svg)](https://modbus.org/)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](CONTRIBUTING.md)

**面向真实现场的 Modbus TCP 保持寄存器桥接工具，支持 Windows 管理端与
Linux 无人值守 Worker。**

从一个 Modbus TCP 服务器读取连续寄存器，按地址偏移写入另一个服务器。
支持 FC16 批量写、变化检测、自动重连、状态诊断、配置文件、轮转日志和本地模拟器。

[English](README.md)

## 下载

从 [GitHub Releases](https://github.com/MacTian/ModbusTcpBridge/releases/latest)
获取最新的 Windows 自包含安装包：

- **桌面管理端**：现场调试与状态诊断。
- **Windows Service**：无人值守运行。
- **模拟器**：无需 PLC 即可联调。

## 为什么值得使用

很多 Modbus 示例只适合桌面演示：网络 I/O 阻塞 UI、每个寄存器单独写、
连接失败无法解释，还依赖付费组件。本项目更关注现场真正需要的能力：

- **全链路 MIT 许可**，协议实现使用 FluentModbus。
- **基于 .NET 10 LTS**，适合长期维护和无人值守运行。
- **协议正确**：FC03 批量读取，FC16 批量写入。
- **无变化不写**，降低目标设备负载和多主站争抢。
- **快速恢复**：超时、重试、退避、周期性全量重同步和明确状态机。
- **无需 PLC 开发**：内置双 Unit Modbus TCP 模拟器。

## 功能

| 能力 | 说明 |
| --- | --- |
| 单向映射 | 保持寄存器 `目标地址 = 源地址 + 偏移` |
| 批量写入 | 最多读取 125 个，按单批 123 个 FC16 请求拆分 |
| 变化检测 | 源数据不变时跳过写入 |
| 异步运行 | 网络 I/O 不占用 WinForms UI 线程 |
| 健康状态 | `Stopped`、`Starting`、`Running`、`Degraded`、`Stopping` |
| 自动恢复 | 可配置连接/请求超时、失败重试次数和指数退避 |
| 诊断指标 | 成功/失败轮询、批次、跳过写入、延迟、最后错误 |
| 配置持久化 | 校验后原子保存 JSON |
| 轮转日志 | 按天生成，可配置保留周期 |
| 两种运行方式 | Windows 管理端、无界面 Worker / Windows Service |
| 本地模拟器 | 双 Modbus Unit，源数据自动变化，目标区可写 |

## 架构

```mermaid
flowchart LR
    PLC[源 Modbus TCP 服务器] -->|FC03| Core[桥接核心]
    Core -->|FC16 批次| Target[目标 Modbus TCP 服务器]
    Simulator[本地模拟器] -. 开发调试 .-> Core
    App[WinForms 管理端] --> Core
    Service[Worker / Windows Service] --> Core
    Core --> Config[校验后的 JSON]
    Core --> Logs[轮转日志]
```

核心库不依赖 WinForms 或 Windows Service：

- `BridgePoller` 负责一次读取、变化检测和分批写入。
- `BridgeRunner` 负责连接状态、重试、退避和统计。
- `FluentModbusBridgeClient` 是唯一直接访问 Socket 的适配器。
- `BridgeOptionsStore` 负责配置校验与原子保存。

详细设计见 [Architecture](docs/architecture.md)。

## 快速开始

### 环境

- .NET 10 SDK。
- Windows 管理端需要 Windows 10/11 或 Windows Server。
- Worker 和模拟器可在 Linux 或 Windows 运行。
- 能访问源端和目标端的 Modbus TCP 端口。

### 1. 克隆、测试和构建

```bash
git clone https://github.com/MacTian/ModbusTcpBridge.git
cd ModbusTcpBridge
dotnet restore
dotnet test
dotnet build
```

### 2. 启动模拟器

```bash
dotnet run --project tools/ModbusTcpBridge.Simulator -- \
  --port 1502 --source-unit 1 --target-unit 2 \
  --count 100 --target-start 100
```

模拟器监听 `127.0.0.1:1502`。Unit `1` 是自动变化的源寄存器，Unit `2`
从保持寄存器 `100` 开始接收桥接结果。

### 3. 执行一次桥接

```bash
dotnet run --project src/ModbusTcpBridge.Service -- \
  --config examples/bridge.settings.json --once
```

预期输出：

```text
Cycle complete: read=100, batches=1, wrote=True, skipped=False
```

### 4. 启动 Windows 管理端

```powershell
dotnet run --project src/ModbusTcpBridge.App
```

填写 `127.0.0.1`、端口 `1502`、源 Unit `1`、目标 Unit `2`、偏移 `100`。
默认配置路径：

```text
%LOCALAPPDATA%\ModbusTcpBridge\bridge.settings.json
```

## 配置

完整示例见 [examples/bridge.settings.json](examples/bridge.settings.json)。

| 字段 | 范围 / 含义 |
| --- | --- |
| `source.host` | IP 或主机名 |
| `source.port` | 1-65535，通常为 502 |
| `source.unitId` | 0-255；直连 TCP 设备常用 0 或 255 |
| `mapping.sourceStartAddress` | 0 基协议地址 |
| `mapping.offsetAddress` | 与源地址相加的偏移 |
| `mapping.registerCount` | 1-125 |
| `mapping.writeBatchSize` | 1-123 |
| `mapping.writeOnChange` | 源数据不变时跳过写入 |
| `runtime.pollIntervalMs` | 50-3,600,000 |
| `runtime.connectTimeoutMs` | 100-120,000 |
| `runtime.requestTimeoutMs` | 100-120,000 |
| `runtime.retryCount` | 首次失败后的重试次数，0-10 |
| `runtime.retryBackoffMs` | 0-60,000 |
| `runtime.logRetentionDays` | 1-365 |
| `runtime.fullResyncIntervalMs` | 1000-3,600,000；周期性全量重同步 |

## 无人值守运行

控制台运行：

```bash
dotnet run --project src/ModbusTcpBridge.Service -- \
  --config /path/to/bridge.settings.json
```

只校验配置，不连接设备：

```bash
dotnet run --project src/ModbusTcpBridge.Service -- \
  --config /path/to/bridge.settings.json --validate
```

发布 Windows 自包含服务：

```powershell
dotnet publish src/ModbusTcpBridge.Service `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -o publish/service
```

安装服务：

```powershell
sc.exe create ModbusTcpBridge binPath= "C:\ModbusTcpBridge\ModbusTcpBridge.Service.exe --config C:\ProgramData\ModbusTcpBridge\bridge.settings.json" start= auto
sc.exe failure ModbusTcpBridge reset= 86400 actions= restart/5000/restart/15000/restart/60000
sc.exe start ModbusTcpBridge
```

同一 Worker 也可在 Linux 下由 `systemd` 管理。

## 数据安全语义

- 源读取失败时绝不写入陈旧数据。
- 某个 FC16 批次失败后，本轮剩余批次停止。
- 所有批次成功后，才更新写入缓存。
- 重连后重新写入完整数据块。
- 变化检测只能减少重复写入，不能解决多主站控制权冲突。
- 本项目默认拥有配置的目标地址区间，不应允许其他控制器同时写入同一区间。

## 安全说明

标准 Modbus TCP 502 端口没有认证和加密。应部署在工业网络隔离区，使用防火墙
限制桥接主机，远程访问通过 VPN 或受控网关。不要把 502 端口直接暴露到互联网。

Modbus/TCP Security 是独立的 802 端口 TLS 规范，不能假设旧设备天然支持。
详见 [SECURITY.md](SECURITY.md)。

## 兼容性与边界

- 当前仅处理保持寄存器。
- 数据按原始 16 位字传输。
- 各设备的 32/64 位字节序不影响原始寄存器搬运。
- 部分设备支持的 FC16 批量上限低于协议最大值。
- 地址输入采用 0 基地址；手册中的 `40001` 通常对应协议地址 `0`，需核对设备文档。
- 多块映射、线圈、输入寄存器写入、TLS、OPC UA、MQTT 尚未包含在当前版本。

上线前请阅读 [Compatibility](docs/compatibility.md)。

## 测试

```bash
dotnet test
```

测试覆盖配置边界、地址溢出、变化检测、`123+2` 分批、部分写失败、状态迁移、
配置持久化、轮转日志，以及真实 TCP 回环 FC03/FC16。

## 路线图

- [x] MIT 协议组件和生产级运行模型
- [x] FC16 批量写、变化检测、重试与诊断
- [x] WinForms、Worker、模拟器、CI 和发布打包
- [ ] 多数据块映射表
- [ ] 输入寄存器与线圈
- [ ] 可选 TLS 网关模式
- [ ] OPC UA / MQTT 北向遥测
- [ ] 社区共建设备兼容性矩阵

## 参与贡献

欢迎提交 Issue、设备兼容性报告、模拟器增强和文档修正。请先阅读
[CONTRIBUTING.md](CONTRIBUTING.md)。

如果这个项目帮你省下一次 PLC 联调，请点一个 **Star**，再 **Fork** 一份，
让更多自动化工程师看到它。

## 许可证

MIT。详见 [LICENSE](LICENSE) 与 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
