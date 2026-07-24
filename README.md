# ModbusTcpBridge

一个轻量级的 Modbus TCP 地址映射桥接工具（Windows 桌面应用）。

## 功能

软件作为 **Modbus TCP 主站**，同时连接两台设备（Server1 / Server2），将 Server1 的保持寄存器数据自动转发到 Server2，并支持**地址偏移映射**：

```
Server2 起始地址 = Server1 起始地址 + 偏移地址
```

典型应用场景：

- 在不修改下游设备配置的前提下，将上游 PLC 的寄存器段映射到不同的地址区间
- 两台 Modbus TCP 从站设备之间的数据中继与地址转换
- 工业现场快速搭建数据桥接，无需编写代码

## 技术栈

- .NET Framework 4.6.1 / WinForms
- [HslCommunication](https://github.com/dathlin/HslCommunication) — 工业通信组件库

## 使用方式

1. 配置 **Server1**（读取源）的 IP、端口、站号、起始地址、寄存器数量
2. 配置 **Server2**（写入目标）的 IP、端口、站号
3. 设置**偏移地址**（Server2 相对 Server1 的地址偏移）
4. 设置**轮询间隔**（默认 500ms）
5. 点击【一键启动】，软件自动循环读取 Server1 并写入 Server2

## 项目结构

```
ModbusTcpBridge/
├── ModbusTcpBridge.sln           # Visual Studio 解决方案
└── ModbusTcpBridge/
    ├── ModbusBridgeCore.cs       # 桥接核心逻辑（连接、轮询、地址映射）
    ├── FormMain.cs               # 主界面（参数配置、日志、状态显示）
    ├── FormMain.Designer.cs      # 界面布局
    ├── Program.cs                # 程序入口
    └── packages.config           # NuGet 包配置
```

## 开发环境

- Visual Studio 2017+（或兼容的 MSBuild）
- 通过 NuGet 还原 `HslCommunication` 包后编译

## License

MIT
