namespace ModbusTcpBridge
{
    partial class FormMain
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，则为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.SuspendLayout();

            // === Server1 GroupBox ===
            this.gbServer1 = new System.Windows.Forms.GroupBox();
            this.lblServer1Ip = new System.Windows.Forms.Label();
            this.txtServer1Ip = new System.Windows.Forms.TextBox();
            this.lblServer1Port = new System.Windows.Forms.Label();
            this.txtServer1Port = new System.Windows.Forms.TextBox();
            this.lblServer1Station = new System.Windows.Forms.Label();
            this.txtServer1Station = new System.Windows.Forms.TextBox();
            this.btnConnectServer1 = new System.Windows.Forms.Button();
            this.btnDisconnectServer1 = new System.Windows.Forms.Button();

            // === Server2 GroupBox ===
            this.gbServer2 = new System.Windows.Forms.GroupBox();
            this.lblServer2Ip = new System.Windows.Forms.Label();
            this.txtServer2Ip = new System.Windows.Forms.TextBox();
            this.lblServer2Port = new System.Windows.Forms.Label();
            this.txtServer2Port = new System.Windows.Forms.TextBox();
            this.lblServer2Station = new System.Windows.Forms.Label();
            this.txtServer2Station = new System.Windows.Forms.TextBox();
            this.btnConnectServer2 = new System.Windows.Forms.Button();
            this.btnDisconnectServer2 = new System.Windows.Forms.Button();

            // === 地址映射参数 GroupBox ===
            this.gbMapping = new System.Windows.Forms.GroupBox();
            this.lblServer1StartAddress = new System.Windows.Forms.Label();
            this.txtServer1StartAddress = new System.Windows.Forms.TextBox();
            this.lblOffsetAddress = new System.Windows.Forms.Label();
            this.txtOffsetAddress = new System.Windows.Forms.TextBox();
            this.lblRegisterCount = new System.Windows.Forms.Label();
            this.txtRegisterCount = new System.Windows.Forms.TextBox();
            this.lblPollInterval = new System.Windows.Forms.Label();
            this.txtPollInterval = new System.Windows.Forms.TextBox();

            // === 桥接控制 GroupBox ===
            this.gbControl = new System.Windows.Forms.GroupBox();
            this.btnStartBridge = new System.Windows.Forms.Button();
            this.btnStopBridge = new System.Windows.Forms.Button();
            this.btnStartAll = new System.Windows.Forms.Button();
            this.btnStopAll = new System.Windows.Forms.Button();

            // === 状态 GroupBox ===
            this.gbStatus = new System.Windows.Forms.GroupBox();
            this.lblServer1Status = new System.Windows.Forms.Label();
            this.lblServer2Status = new System.Windows.Forms.Label();
            this.lblPollCount = new System.Windows.Forms.Label();
            this.lblErrorCount = new System.Windows.Forms.Label();
            this.lblLastPoll = new System.Windows.Forms.Label();
            this.lblStatus = new System.Windows.Forms.Label();

            // === 日志 ===
            this.txtLog = new System.Windows.Forms.TextBox();

            //
            // gbServer1
            //
            this.gbServer1.Controls.Add(this.lblServer1Ip);
            this.gbServer1.Controls.Add(this.txtServer1Ip);
            this.gbServer1.Controls.Add(this.lblServer1Port);
            this.gbServer1.Controls.Add(this.txtServer1Port);
            this.gbServer1.Controls.Add(this.lblServer1Station);
            this.gbServer1.Controls.Add(this.txtServer1Station);
            this.gbServer1.Controls.Add(this.btnConnectServer1);
            this.gbServer1.Controls.Add(this.btnDisconnectServer1);
            this.gbServer1.Location = new System.Drawing.Point(12, 12);
            this.gbServer1.Name = "gbServer1";
            this.gbServer1.Size = new System.Drawing.Size(560, 55);
            this.gbServer1.TabIndex = 0;
            this.gbServer1.TabStop = false;
            this.gbServer1.Text = "Server1（读取源 - 主站连接）";

            // lblServer1Ip
            this.lblServer1Ip.AutoSize = true;
            this.lblServer1Ip.Location = new System.Drawing.Point(6, 25);
            this.lblServer1Ip.Text = "IP:";
            // txtServer1Ip
            this.txtServer1Ip.Location = new System.Drawing.Point(25, 22);
            this.txtServer1Ip.Size = new System.Drawing.Size(110, 20);
            // lblServer1Port
            this.lblServer1Port.AutoSize = true;
            this.lblServer1Port.Location = new System.Drawing.Point(145, 25);
            this.lblServer1Port.Text = "端口:";
            // txtServer1Port
            this.txtServer1Port.Location = new System.Drawing.Point(178, 22);
            this.txtServer1Port.Size = new System.Drawing.Size(50, 20);
            // lblServer1Station
            this.lblServer1Station.AutoSize = true;
            this.lblServer1Station.Location = new System.Drawing.Point(238, 25);
            this.lblServer1Station.Text = "站号:";
            // txtServer1Station
            this.txtServer1Station.Location = new System.Drawing.Point(270, 22);
            this.txtServer1Station.Size = new System.Drawing.Size(40, 20);
            // btnConnectServer1
            this.btnConnectServer1.Location = new System.Drawing.Point(330, 20);
            this.btnConnectServer1.Size = new System.Drawing.Size(60, 25);
            this.btnConnectServer1.Text = "连接";
            this.btnConnectServer1.UseVisualStyleBackColor = true;
            this.btnConnectServer1.Click += new System.EventHandler(this.btnConnectServer1_Click);
            // btnDisconnectServer1
            this.btnDisconnectServer1.Location = new System.Drawing.Point(395, 20);
            this.btnDisconnectServer1.Size = new System.Drawing.Size(60, 25);
            this.btnDisconnectServer1.Text = "断开";
            this.btnDisconnectServer1.UseVisualStyleBackColor = true;
            this.btnDisconnectServer1.Click += new System.EventHandler(this.btnDisconnectServer1_Click);

            //
            // gbServer2
            //
            this.gbServer2.Controls.Add(this.lblServer2Ip);
            this.gbServer2.Controls.Add(this.txtServer2Ip);
            this.gbServer2.Controls.Add(this.lblServer2Port);
            this.gbServer2.Controls.Add(this.txtServer2Port);
            this.gbServer2.Controls.Add(this.lblServer2Station);
            this.gbServer2.Controls.Add(this.txtServer2Station);
            this.gbServer2.Controls.Add(this.btnConnectServer2);
            this.gbServer2.Controls.Add(this.btnDisconnectServer2);
            this.gbServer2.Location = new System.Drawing.Point(12, 73);
            this.gbServer2.Name = "gbServer2";
            this.gbServer2.Size = new System.Drawing.Size(560, 55);
            this.gbServer2.TabIndex = 1;
            this.gbServer2.TabStop = false;
            this.gbServer2.Text = "Server2（写入目标 - 主站连接）";

            // lblServer2Ip
            this.lblServer2Ip.AutoSize = true;
            this.lblServer2Ip.Location = new System.Drawing.Point(6, 25);
            this.lblServer2Ip.Text = "IP:";
            // txtServer2Ip
            this.txtServer2Ip.Location = new System.Drawing.Point(25, 22);
            this.txtServer2Ip.Size = new System.Drawing.Size(110, 20);
            // lblServer2Port
            this.lblServer2Port.AutoSize = true;
            this.lblServer2Port.Location = new System.Drawing.Point(145, 25);
            this.lblServer2Port.Text = "端口:";
            // txtServer2Port
            this.txtServer2Port.Location = new System.Drawing.Point(178, 22);
            this.txtServer2Port.Size = new System.Drawing.Size(50, 20);
            // lblServer2Station
            this.lblServer2Station.AutoSize = true;
            this.lblServer2Station.Location = new System.Drawing.Point(238, 25);
            this.lblServer2Station.Text = "站号:";
            // txtServer2Station
            this.txtServer2Station.Location = new System.Drawing.Point(270, 22);
            this.txtServer2Station.Size = new System.Drawing.Size(40, 20);
            // btnConnectServer2
            this.btnConnectServer2.Location = new System.Drawing.Point(330, 20);
            this.btnConnectServer2.Size = new System.Drawing.Size(60, 25);
            this.btnConnectServer2.Text = "连接";
            this.btnConnectServer2.UseVisualStyleBackColor = true;
            this.btnConnectServer2.Click += new System.EventHandler(this.btnConnectServer2_Click);
            // btnDisconnectServer2
            this.btnDisconnectServer2.Location = new System.Drawing.Point(395, 20);
            this.btnDisconnectServer2.Size = new System.Drawing.Size(60, 25);
            this.btnDisconnectServer2.Text = "断开";
            this.btnDisconnectServer2.UseVisualStyleBackColor = true;
            this.btnDisconnectServer2.Click += new System.EventHandler(this.btnDisconnectServer2_Click);

            //
            // gbMapping
            //
            this.gbMapping.Controls.Add(this.lblServer1StartAddress);
            this.gbMapping.Controls.Add(this.txtServer1StartAddress);
            this.gbMapping.Controls.Add(this.lblOffsetAddress);
            this.gbMapping.Controls.Add(this.txtOffsetAddress);
            this.gbMapping.Controls.Add(this.lblRegisterCount);
            this.gbMapping.Controls.Add(this.txtRegisterCount);
            this.gbMapping.Controls.Add(this.lblPollInterval);
            this.gbMapping.Controls.Add(this.txtPollInterval);
            this.gbMapping.Location = new System.Drawing.Point(12, 134);
            this.gbMapping.Name = "gbMapping";
            this.gbMapping.Size = new System.Drawing.Size(560, 55);
            this.gbMapping.TabIndex = 2;
            this.gbMapping.TabStop = false;
            this.gbMapping.Text = "地址映射参数（保持寄存器 Holding Register）  Server2地址 = Server1地址 + 偏移";

            // lblServer1StartAddress
            this.lblServer1StartAddress.AutoSize = true;
            this.lblServer1StartAddress.Location = new System.Drawing.Point(6, 25);
            this.lblServer1StartAddress.Text = "Server1起始:";
            // txtServer1StartAddress
            this.txtServer1StartAddress.Location = new System.Drawing.Point(80, 22);
            this.txtServer1StartAddress.Size = new System.Drawing.Size(50, 20);
            // lblOffsetAddress
            this.lblOffsetAddress.AutoSize = true;
            this.lblOffsetAddress.Location = new System.Drawing.Point(140, 25);
            this.lblOffsetAddress.Text = "偏移:";
            // txtOffsetAddress
            this.txtOffsetAddress.Location = new System.Drawing.Point(175, 22);
            this.txtOffsetAddress.Size = new System.Drawing.Size(50, 20);
            // lblRegisterCount
            this.lblRegisterCount.AutoSize = true;
            this.lblRegisterCount.Location = new System.Drawing.Point(235, 25);
            this.lblRegisterCount.Text = "数量:";
            // txtRegisterCount
            this.txtRegisterCount.Location = new System.Drawing.Point(270, 22);
            this.txtRegisterCount.Size = new System.Drawing.Size(40, 20);
            // lblPollInterval
            this.lblPollInterval.AutoSize = true;
            this.lblPollInterval.Location = new System.Drawing.Point(320, 25);
            this.lblPollInterval.Text = "轮询(ms):";
            // txtPollInterval
            this.txtPollInterval.Location = new System.Drawing.Point(380, 22);
            this.txtPollInterval.Size = new System.Drawing.Size(50, 20);

            //
            // gbControl
            //
            this.gbControl.Controls.Add(this.btnStartBridge);
            this.gbControl.Controls.Add(this.btnStopBridge);
            this.gbControl.Controls.Add(this.btnStartAll);
            this.gbControl.Controls.Add(this.btnStopAll);
            this.gbControl.Location = new System.Drawing.Point(12, 195);
            this.gbControl.Name = "gbControl";
            this.gbControl.Size = new System.Drawing.Size(560, 55);
            this.gbControl.TabIndex = 3;
            this.gbControl.TabStop = false;
            this.gbControl.Text = "桥接控制";

            // btnStartBridge
            this.btnStartBridge.Location = new System.Drawing.Point(10, 20);
            this.btnStartBridge.Size = new System.Drawing.Size(100, 25);
            this.btnStartBridge.Text = "启动桥接";
            this.btnStartBridge.UseVisualStyleBackColor = true;
            this.btnStartBridge.Click += new System.EventHandler(this.btnStartBridge_Click);
            // btnStopBridge
            this.btnStopBridge.Location = new System.Drawing.Point(120, 20);
            this.btnStopBridge.Size = new System.Drawing.Size(100, 25);
            this.btnStopBridge.Text = "停止桥接";
            this.btnStopBridge.UseVisualStyleBackColor = true;
            this.btnStopBridge.Click += new System.EventHandler(this.btnStopBridge_Click);
            // btnStartAll
            this.btnStartAll.Location = new System.Drawing.Point(260, 20);
            this.btnStartAll.Size = new System.Drawing.Size(120, 25);
            this.btnStartAll.Text = "一键启动";
            this.btnStartAll.UseVisualStyleBackColor = true;
            this.btnStartAll.BackColor = System.Drawing.Color.LightGreen;
            this.btnStartAll.Click += new System.EventHandler(this.btnStartAll_Click);
            // btnStopAll
            this.btnStopAll.Location = new System.Drawing.Point(390, 20);
            this.btnStopAll.Size = new System.Drawing.Size(120, 25);
            this.btnStopAll.Text = "一键停止";
            this.btnStopAll.UseVisualStyleBackColor = true;
            this.btnStopAll.BackColor = System.Drawing.Color.LightCoral;
            this.btnStopAll.Click += new System.EventHandler(this.btnStopAll_Click);

            //
            // gbStatus
            //
            this.gbStatus.Controls.Add(this.lblServer1Status);
            this.gbStatus.Controls.Add(this.lblServer2Status);
            this.gbStatus.Controls.Add(this.lblPollCount);
            this.gbStatus.Controls.Add(this.lblErrorCount);
            this.gbStatus.Controls.Add(this.lblLastPoll);
            this.gbStatus.Controls.Add(this.lblStatus);
            this.gbStatus.Location = new System.Drawing.Point(12, 256);
            this.gbStatus.Name = "gbStatus";
            this.gbStatus.Size = new System.Drawing.Size(560, 80);
            this.gbStatus.TabIndex = 4;
            this.gbStatus.TabStop = false;
            this.gbStatus.Text = "状态";

            // lblStatus
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new System.Drawing.Point(6, 20);
            this.lblStatus.Size = new System.Drawing.Size(560, 15);
            this.lblStatus.Text = "就绪";
            this.lblStatus.Font = new System.Drawing.Font("Microsoft YaHei", 9F, System.Drawing.FontStyle.Bold);
            // lblServer1Status
            this.lblServer1Status.AutoSize = true;
            this.lblServer1Status.Location = new System.Drawing.Point(6, 40);
            this.lblServer1Status.Text = "Server1: 未连接";
            // lblServer2Status
            this.lblServer2Status.AutoSize = true;
            this.lblServer2Status.Location = new System.Drawing.Point(6, 58);
            this.lblServer2Status.Text = "Server2: 未连接";
            // lblPollCount
            this.lblPollCount.AutoSize = true;
            this.lblPollCount.Location = new System.Drawing.Point(200, 40);
            this.lblPollCount.Text = "成功: 0";
            // lblErrorCount
            this.lblErrorCount.AutoSize = true;
            this.lblErrorCount.Location = new System.Drawing.Point(200, 58);
            this.lblErrorCount.Text = "失败: 0";
            // lblLastPoll
            this.lblLastPoll.AutoSize = true;
            this.lblLastPoll.Location = new System.Drawing.Point(350, 40);
            this.lblLastPoll.Text = "最后轮询: --:--:--";

            //
            // txtLog
            //
            this.txtLog.Location = new System.Drawing.Point(12, 342);
            this.txtLog.Multiline = true;
            this.txtLog.Name = "txtLog";
            this.txtLog.ReadOnly = true;
            this.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtLog.Size = new System.Drawing.Size(560, 200);
            this.txtLog.TabIndex = 5;
            this.txtLog.Font = new System.Drawing.Font("Consolas", 9F);

            //
            // FormMain
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(584, 554);
            this.Controls.Add(this.txtLog);
            this.Controls.Add(this.gbStatus);
            this.Controls.Add(this.gbControl);
            this.Controls.Add(this.gbMapping);
            this.Controls.Add(this.gbServer2);
            this.Controls.Add(this.gbServer1);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "FormMain";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Modbus TCP 地址映射中转软件";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.FormMain_FormClosing);

            this.gbServer1.ResumeLayout(false);
            this.gbServer1.PerformLayout();
            this.gbServer2.ResumeLayout(false);
            this.gbServer2.PerformLayout();
            this.gbMapping.ResumeLayout(false);
            this.gbMapping.PerformLayout();
            this.gbControl.ResumeLayout(false);
            this.gbStatus.ResumeLayout(false);
            this.gbStatus.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        // Server1
        private System.Windows.Forms.GroupBox gbServer1;
        private System.Windows.Forms.Label lblServer1Ip;
        private System.Windows.Forms.TextBox txtServer1Ip;
        private System.Windows.Forms.Label lblServer1Port;
        private System.Windows.Forms.TextBox txtServer1Port;
        private System.Windows.Forms.Label lblServer1Station;
        private System.Windows.Forms.TextBox txtServer1Station;
        private System.Windows.Forms.Button btnConnectServer1;
        private System.Windows.Forms.Button btnDisconnectServer1;

        // Server2
        private System.Windows.Forms.GroupBox gbServer2;
        private System.Windows.Forms.Label lblServer2Ip;
        private System.Windows.Forms.TextBox txtServer2Ip;
        private System.Windows.Forms.Label lblServer2Port;
        private System.Windows.Forms.TextBox txtServer2Port;
        private System.Windows.Forms.Label lblServer2Station;
        private System.Windows.Forms.TextBox txtServer2Station;
        private System.Windows.Forms.Button btnConnectServer2;
        private System.Windows.Forms.Button btnDisconnectServer2;

        // 地址映射
        private System.Windows.Forms.GroupBox gbMapping;
        private System.Windows.Forms.Label lblServer1StartAddress;
        private System.Windows.Forms.TextBox txtServer1StartAddress;
        private System.Windows.Forms.Label lblOffsetAddress;
        private System.Windows.Forms.TextBox txtOffsetAddress;
        private System.Windows.Forms.Label lblRegisterCount;
        private System.Windows.Forms.TextBox txtRegisterCount;
        private System.Windows.Forms.Label lblPollInterval;
        private System.Windows.Forms.TextBox txtPollInterval;

        // 桥接控制
        private System.Windows.Forms.GroupBox gbControl;
        private System.Windows.Forms.Button btnStartBridge;
        private System.Windows.Forms.Button btnStopBridge;
        private System.Windows.Forms.Button btnStartAll;
        private System.Windows.Forms.Button btnStopAll;

        // 状态
        private System.Windows.Forms.GroupBox gbStatus;
        private System.Windows.Forms.Label lblServer1Status;
        private System.Windows.Forms.Label lblServer2Status;
        private System.Windows.Forms.Label lblPollCount;
        private System.Windows.Forms.Label lblErrorCount;
        private System.Windows.Forms.Label lblLastPoll;
        private System.Windows.Forms.Label lblStatus;

        // 日志
        private System.Windows.Forms.TextBox txtLog;
    }
}
