using HslCommunication;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace ModbusTcpBridge
{
    public partial class FormMain : Form
    {
        private ModbusBridgeCore bridge;
        private System.Windows.Forms.Timer pollTimer;
        private DateTime lastPollTime = DateTime.MinValue;

        public FormMain()
        {
            InitializeComponent();
            InitializeBridge();
        }

        private void InitializeBridge()
        {
            bridge = new ModbusBridgeCore();
            bridge.OnLog += Bridge_OnLog;
            bridge.OnStatusChanged += Bridge_OnStatusChanged;
            bridge.OnError += Bridge_OnError;

            pollTimer = new System.Windows.Forms.Timer();
            pollTimer.Tick += PollTimer_Tick;

            // 默认值
            txtServer1Ip.Text = "127.0.0.1";
            txtServer1Port.Text = "502";
            txtServer1Station.Text = "1";
            txtServer2Ip.Text = "127.0.0.1";
            txtServer2Port.Text = "503";
            txtServer2Station.Text = "1";
            txtServer1StartAddress.Text = "0";
            txtOffsetAddress.Text = "0";
            txtRegisterCount.Text = "100";
            txtPollInterval.Text = "500";

            UpdateButtonStates();
            AppendLog("软件已启动，请配置参数后点击【一键启动】");
        }

        #region 事件处理

        private void Bridge_OnLog(string message)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(Bridge_OnLog), message);
                return;
            }
            AppendLog(message);
        }

        private void Bridge_OnStatusChanged(string status)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(Bridge_OnStatusChanged), status);
                return;
            }
            lblStatus.Text = status;
        }

        private void Bridge_OnError(Exception ex)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<Exception>(Bridge_OnError), ex);
                return;
            }
            AppendLog($"[错误] {ex.Message}");
        }

        private void PollTimer_Tick(object sender, EventArgs e)
        {
            bridge.PollOnce();
            lastPollTime = DateTime.Now;
            UpdateStats();
        }

        #endregion

        #region 按钮事件

        /// <summary>
        /// 连接 Server1
        /// </summary>
        private void btnConnectServer1_Click(object sender, EventArgs e)
        {
            if (!ValidateServer1Params()) return;

            bridge.Server1Ip = txtServer1Ip.Text.Trim();
            bridge.Server1Port = int.Parse(txtServer1Port.Text.Trim());
            bridge.Server1Station = byte.Parse(txtServer1Station.Text.Trim());

            OperateResult result = bridge.ConnectServer1();
            if (result.IsSuccess)
            {
                UpdateButtonStates();
            }
        }

        /// <summary>
        /// 断开 Server1
        /// </summary>
        private void btnDisconnectServer1_Click(object sender, EventArgs e)
        {
            bridge.DisconnectServer1();
            UpdateButtonStates();
        }

        /// <summary>
        /// 连接 Server2
        /// </summary>
        private void btnConnectServer2_Click(object sender, EventArgs e)
        {
            if (!ValidateServer2Params()) return;

            bridge.Server2Ip = txtServer2Ip.Text.Trim();
            bridge.Server2Port = int.Parse(txtServer2Port.Text.Trim());
            bridge.Server2Station = byte.Parse(txtServer2Station.Text.Trim());

            OperateResult result = bridge.ConnectServer2();
            if (result.IsSuccess)
            {
                UpdateButtonStates();
            }
        }

        /// <summary>
        /// 断开 Server2
        /// </summary>
        private void btnDisconnectServer2_Click(object sender, EventArgs e)
        {
            bridge.DisconnectServer2();
            UpdateButtonStates();
        }

        /// <summary>
        /// 启动桥接（开始轮询转发）
        /// </summary>
        private void btnStartBridge_Click(object sender, EventArgs e)
        {
            if (!ValidateMappingParams()) return;

            bridge.Server1StartAddress = ushort.Parse(txtServer1StartAddress.Text.Trim());
            bridge.OffsetAddress = ushort.Parse(txtOffsetAddress.Text.Trim());
            bridge.RegisterCount = ushort.Parse(txtRegisterCount.Text.Trim());
            bridge.PollIntervalMs = int.Parse(txtPollInterval.Text.Trim());

            bridge.StartBridge();
            pollTimer.Interval = bridge.PollIntervalMs;
            pollTimer.Start();

            UpdateButtonStates();
            AppendLog($"桥接已启动: Server1[{bridge.Server1StartAddress}]+偏移[{bridge.OffsetAddress}] → Server2[{bridge.Server2StartAddress}], 寄存器数:{bridge.RegisterCount}, 周期:{bridge.PollIntervalMs}ms");
        }

        /// <summary>
        /// 停止桥接
        /// </summary>
        private void btnStopBridge_Click(object sender, EventArgs e)
        {
            StopBridge();
            UpdateButtonStates();
        }

        /// <summary>
        /// 一键启动（连接 Server1 + 连接 Server2 + 开始桥接）
        /// </summary>
        private void btnStartAll_Click(object sender, EventArgs e)
        {
            if (!ValidateServer1Params() || !ValidateServer2Params() || !ValidateMappingParams()) return;

            // 设置所有参数
            bridge.Server1Ip = txtServer1Ip.Text.Trim();
            bridge.Server1Port = int.Parse(txtServer1Port.Text.Trim());
            bridge.Server1Station = byte.Parse(txtServer1Station.Text.Trim());
            bridge.Server2Ip = txtServer2Ip.Text.Trim();
            bridge.Server2Port = int.Parse(txtServer2Port.Text.Trim());
            bridge.Server2Station = byte.Parse(txtServer2Station.Text.Trim());
            bridge.Server1StartAddress = ushort.Parse(txtServer1StartAddress.Text.Trim());
            bridge.OffsetAddress = ushort.Parse(txtOffsetAddress.Text.Trim());
            bridge.RegisterCount = ushort.Parse(txtRegisterCount.Text.Trim());
            bridge.PollIntervalMs = int.Parse(txtPollInterval.Text.Trim());

            // 1. 连接 Server1
            OperateResult server1Result = bridge.ConnectServer1();
            if (!server1Result.IsSuccess)
            {
                AppendLog($"Server1 连接失败: {server1Result.Message}");
                return;
            }

            // 2. 连接 Server2
            OperateResult server2Result = bridge.ConnectServer2();
            if (!server2Result.IsSuccess)
            {
                AppendLog($"Server2 连接失败: {server2Result.Message}");
                return;
            }

            // 3. 开始桥接
            bridge.StartBridge();
            pollTimer.Interval = bridge.PollIntervalMs;
            pollTimer.Start();

            UpdateButtonStates();
            AppendLog($"一键启动成功: Server1[{bridge.Server1StartAddress}]+偏移[{bridge.OffsetAddress}] → Server2[{bridge.Server2StartAddress}], 寄存器数:{bridge.RegisterCount}, 周期:{bridge.PollIntervalMs}ms");
        }

        /// <summary>
        /// 一键停止
        /// </summary>
        private void btnStopAll_Click(object sender, EventArgs e)
        {
            StopBridge();
            bridge.DisconnectServer1();
            bridge.DisconnectServer2();
            UpdateButtonStates();
            AppendLog("已全部停止");
        }

        #endregion

        #region 参数验证

        private bool ValidateServer1Params()
        {
            if (string.IsNullOrWhiteSpace(txtServer1Ip.Text))
            {
                MessageBox.Show("请输入 Server1 IP 地址", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtServer1Ip.Focus();
                return false;
            }
            if (!int.TryParse(txtServer1Port.Text.Trim(), out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("请输入有效的 Server1 端口号 (1-65535)", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtServer1Port.Focus();
                return false;
            }
            if (!byte.TryParse(txtServer1Station.Text.Trim(), out _))
            {
                MessageBox.Show("请输入有效的 Server1 站号 (0-255)", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtServer1Station.Focus();
                return false;
            }
            return true;
        }

        private bool ValidateServer2Params()
        {
            if (string.IsNullOrWhiteSpace(txtServer2Ip.Text))
            {
                MessageBox.Show("请输入 Server2 IP 地址", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtServer2Ip.Focus();
                return false;
            }
            if (!int.TryParse(txtServer2Port.Text.Trim(), out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("请输入有效的 Server2 端口号 (1-65535)", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtServer2Port.Focus();
                return false;
            }
            if (!byte.TryParse(txtServer2Station.Text.Trim(), out _))
            {
                MessageBox.Show("请输入有效的 Server2 站号 (0-255)", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtServer2Station.Focus();
                return false;
            }
            return true;
        }

        private bool ValidateMappingParams()
        {
            if (!ushort.TryParse(txtServer1StartAddress.Text.Trim(), out _))
            {
                MessageBox.Show("请输入有效的 Server1 起始地址 (0-65535)", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtServer1StartAddress.Focus();
                return false;
            }
            if (!ushort.TryParse(txtOffsetAddress.Text.Trim(), out _))
            {
                MessageBox.Show("请输入有效的偏移地址 (0-65535)", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtOffsetAddress.Focus();
                return false;
            }
            if (!ushort.TryParse(txtRegisterCount.Text.Trim(), out ushort count) || count < 1 || count > 125)
            {
                MessageBox.Show("请输入有效的寄存器数量 (1-125，Modbus 单次读取上限)", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtRegisterCount.Focus();
                return false;
            }
            if (!int.TryParse(txtPollInterval.Text.Trim(), out int interval) || interval < 50)
            {
                MessageBox.Show("请输入有效的轮询周期 (最小 50ms)", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPollInterval.Focus();
                return false;
            }

            // 地址溢出检查
            ushort server1Start = ushort.Parse(txtServer1StartAddress.Text.Trim());
            ushort offset = ushort.Parse(txtOffsetAddress.Text.Trim());
            ushort regCount = ushort.Parse(txtRegisterCount.Text.Trim());

            if ((int)server1Start + offset > 65535)
            {
                MessageBox.Show("Server1 起始地址 + 偏移地址 超出 65535 范围", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            ushort server2Start = (ushort)(server1Start + offset);
            if ((int)server2Start + regCount > 65536)
            {
                MessageBox.Show("Server2 起始地址 + 寄存器数量 超出 65535 范围", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if ((int)server1Start + regCount > 65536)
            {
                MessageBox.Show("Server1 起始地址 + 寄存器数量 超出 65535 范围", "参数错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        #endregion

        #region UI 辅助方法

        private void StopBridge()
        {
            if (bridge.IsRunning)
            {
                bridge.StopBridge();
                pollTimer.Stop();
            }
        }

        private void UpdateButtonStates()
        {
            bool server1Connected = bridge.IsServer1Connected;
            bool server2Connected = bridge.IsServer2Connected;
            bool running = bridge.IsRunning;

            btnConnectServer1.Enabled = !server1Connected;
            btnDisconnectServer1.Enabled = server1Connected;
            btnConnectServer2.Enabled = !server2Connected;
            btnDisconnectServer2.Enabled = server2Connected;
            btnStartBridge.Enabled = server1Connected && server2Connected && !running;
            btnStopBridge.Enabled = running;
            btnStartAll.Enabled = !running;
            btnStopAll.Enabled = running || server1Connected || server2Connected;

            // 参数编辑：桥接运行时禁止修改
            bool editing = !running;
            txtServer1Ip.Enabled = editing && !server1Connected;
            txtServer1Port.Enabled = editing && !server1Connected;
            txtServer1Station.Enabled = editing && !server1Connected;
            txtServer2Ip.Enabled = editing && !server2Connected;
            txtServer2Port.Enabled = editing && !server2Connected;
            txtServer2Station.Enabled = editing && !server2Connected;
            txtServer1StartAddress.Enabled = editing;
            txtOffsetAddress.Enabled = editing;
            txtRegisterCount.Enabled = editing;
            txtPollInterval.Enabled = editing;

            // 状态显示
            lblServer1Status.Text = server1Connected ? "已连接" : "未连接";
            lblServer1Status.ForeColor = server1Connected ? Color.Green : Color.Red;
            lblServer2Status.Text = server2Connected ? "已连接" : "未连接";
            lblServer2Status.ForeColor = server2Connected ? Color.Green : Color.Red;
        }

        private void UpdateStats()
        {
            lblPollCount.Text = $"成功: {bridge.PollCount}";
            lblErrorCount.Text = $"失败: {bridge.ErrorCount}";
            lblLastPoll.Text = $"最后轮询: {lastPollTime:HH:mm:ss}";
        }

        private void AppendLog(string message)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AppendLog), message);
                return;
            }

            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            txtLog.AppendText($"[{timestamp}] {message}{Environment.NewLine}");

            // 限制日志行数，防止内存溢出
            if (txtLog.Lines.Length > 1000)
            {
                txtLog.Text = string.Join(Environment.NewLine, txtLog.Lines, txtLog.Lines.Length - 500, 500) + Environment.NewLine;
            }
        }

        #endregion

        #region 窗体关闭

        private void FormMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopBridge();
            bridge.Dispose();
        }

        #endregion
    }
}
