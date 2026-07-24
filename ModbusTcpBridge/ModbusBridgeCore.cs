using System;
using HslCommunication.ModBus;
using HslCommunication;

namespace ModbusTcpBridge
{
    /// <summary>
    /// Modbus TCP 地址映射桥接核心
    /// 软件作为主站同时连接 Server1 和 Server2
    /// 从 Server1 读取保持寄存器 → 写入 Server2（带地址偏移）
    /// Server2地址 = Server1地址 + 偏移地址
    /// </summary>
    public class ModbusBridgeCore : IDisposable
    {
        #region 字段

        private ModbusTcpNet server1Client;    // 主站，连接 Server1（读取）
        private ModbusTcpNet server2Client;    // 主站，连接 Server2（写入）
        private readonly object bufferLock = new object();
        private ushort[] dataBuffer;           // 数据缓冲区
        private bool isRunning = false;
        private int pollCount = 0;
        private int errorCount = 0;

        // Server1 参数（读取源）
        private string server1Ip = "127.0.0.1";
        private int server1Port = 502;
        private byte server1Station = 1;

        // Server2 参数（写入目标）
        private string server2Ip = "127.0.0.1";
        private int server2Port = 503;
        private byte server2Station = 1;

        // 地址映射参数
        private ushort server1StartAddress = 0;
        private ushort offsetAddress = 0;
        private ushort registerCount = 100;
        private int pollIntervalMs = 500;

        #endregion

        #region 属性

        public bool IsRunning => isRunning;
        public bool IsServer1Connected => server1Client != null;
        public bool IsServer2Connected => server2Client != null;
        public int PollCount => pollCount;
        public int ErrorCount => errorCount;

        // Server1
        public string Server1Ip { get => server1Ip; set => server1Ip = value; }
        public int Server1Port { get => server1Port; set => server1Port = value; }
        public byte Server1Station { get => server1Station; set => server1Station = value; }

        // Server2
        public string Server2Ip { get => server2Ip; set => server2Ip = value; }
        public int Server2Port { get => server2Port; set => server2Port = value; }
        public byte Server2Station { get => server2Station; set => server2Station = value; }

        // 地址映射
        public ushort Server1StartAddress { get => server1StartAddress; set => server1StartAddress = value; }
        public ushort OffsetAddress { get => offsetAddress; set => offsetAddress = value; }
        public ushort RegisterCount { get => registerCount; set => registerCount = value; }
        public int PollIntervalMs { get => pollIntervalMs; set => pollIntervalMs = value; }

        /// <summary>
        /// Server2 起始地址（派生值）= Server1起始地址 + 偏移地址
        /// </summary>
        public ushort Server2StartAddress => (ushort)(server1StartAddress + offsetAddress);

        #endregion

        #region 事件

        public event Action<string> OnLog;
        public event Action<string> OnStatusChanged;
        public event Action<Exception> OnError;

        #endregion

        #region Server1 操作（读取源）

        public OperateResult ConnectServer1()
        {
            try
            {
                server1Client?.ConnectClose();
                server1Client = new ModbusTcpNet(server1Ip, server1Port, server1Station);
                server1Client.AddressStartWithZero = true;
                server1Client.DataFormat = HslCommunication.Core.DataFormat.ABCD;

                OperateResult result = server1Client.ConnectServer();
                if (result.IsSuccess)
                {
                    OnLog?.Invoke($"Server1 连接成功: {server1Ip}:{server1Port} (站号:{server1Station})");
                    OnStatusChanged?.Invoke("Server1 已连接");
                }
                else
                {
                    OnLog?.Invoke($"Server1 连接失败: {result.Message}");
                    OnStatusChanged?.Invoke("Server1 连接失败");
                }
                return result;
            }
            catch (Exception ex)
            {
                OnLog?.Invoke($"Server1 连接异常: {ex.Message}");
                OnError?.Invoke(ex);
                return new OperateResult(ex.Message);
            }
        }

        public void DisconnectServer1()
        {
            try
            {
                server1Client?.ConnectClose();
                server1Client = null;
                OnLog?.Invoke("Server1 已断开");
                OnStatusChanged?.Invoke("Server1 已断开");
            }
            catch (Exception ex)
            {
                OnLog?.Invoke($"Server1 断开异常: {ex.Message}");
            }
        }

        #endregion

        #region Server2 操作（写入目标）

        public OperateResult ConnectServer2()
        {
            try
            {
                server2Client?.ConnectClose();
                server2Client = new ModbusTcpNet(server2Ip, server2Port, server2Station);
                server2Client.AddressStartWithZero = true;
                server2Client.DataFormat = HslCommunication.Core.DataFormat.ABCD;

                OperateResult result = server2Client.ConnectServer();
                if (result.IsSuccess)
                {
                    OnLog?.Invoke($"Server2 连接成功: {server2Ip}:{server2Port} (站号:{server2Station})");
                    OnStatusChanged?.Invoke("Server2 已连接");
                }
                else
                {
                    OnLog?.Invoke($"Server2 连接失败: {result.Message}");
                    OnStatusChanged?.Invoke("Server2 连接失败");
                }
                return result;
            }
            catch (Exception ex)
            {
                OnLog?.Invoke($"Server2 连接异常: {ex.Message}");
                OnError?.Invoke(ex);
                return new OperateResult(ex.Message);
            }
        }

        public void DisconnectServer2()
        {
            try
            {
                server2Client?.ConnectClose();
                server2Client = null;
                OnLog?.Invoke("Server2 已断开");
                OnStatusChanged?.Invoke("Server2 已断开");
            }
            catch (Exception ex)
            {
                OnLog?.Invoke($"Server2 断开异常: {ex.Message}");
            }
        }

        #endregion

        #region 轮询与数据转发

        public void StartBridge()
        {
            if (isRunning) return;
            isRunning = true;
            OnLog?.Invoke("桥接已启动");
        }

        public void StopBridge()
        {
            isRunning = false;
            OnLog?.Invoke("桥接已停止");
        }

        /// <summary>
        /// 执行一次轮询：从 Server1 读取 → 写入 Server2
        /// </summary>
        public void PollOnce()
        {
            if (!isRunning) return;
            if (server1Client == null || server2Client == null) return;

            try
            {
                // 1. 从 Server1 读取保持寄存器
                OperateResult<ushort[]> readResult = server1Client.ReadUInt16(server1StartAddress.ToString(), registerCount);

                if (!readResult.IsSuccess)
                {
                    errorCount++;
                    OnLog?.Invoke($"读取 Server1 失败: {readResult.Message}");
                    return;
                }

                ushort[] values = readResult.Content;

                // 2. 写入 Server2（地址 = Server1地址 + 偏移）
                ushort server2Start = Server2StartAddress;
                for (int i = 0; i < values.Length; i++)
                {
                    ushort address = (ushort)(server2Start + i);
                    OperateResult writeResult = server2Client.Write(address.ToString(), values[i]);
                    if (!writeResult.IsSuccess)
                    {
                        errorCount++;
                        OnLog?.Invoke($"写入 Server2 地址 {address} 失败: {writeResult.Message}");
                        return;
                    }
                }

                // 3. 更新缓冲区
                lock (bufferLock)
                {
                    dataBuffer = new ushort[values.Length];
                    Array.Copy(values, dataBuffer, values.Length);
                }

                pollCount++;
                OnStatusChanged?.Invoke($"轮询 #{pollCount}: Server1[{server1StartAddress}] → Server2[{server2Start}], {values.Length} 个寄存器");
            }
            catch (Exception ex)
            {
                errorCount++;
                OnLog?.Invoke($"轮询异常: {ex.Message}");
                OnError?.Invoke(ex);
            }
        }

        #endregion

        #region 资源释放

        public void Dispose()
        {
            isRunning = false;
            DisconnectServer1();
            DisconnectServer2();
        }

        #endregion
    }
}
