#nullable enable

namespace ModbusTcpBridge.App;

partial class FormMain
{
    private System.ComponentModel.IContainer? components;
    private Panel headerPanel = null!;
    private Label lblTitle = null!;
    private Label lblSubtitle = null!;
    private Label lblHeaderState = null!;
    private TabControl tabSettings = null!;
    private TabPage tabConnections = null!;
    private TabPage tabMapping = null!;
    private TabPage tabDiagnostics = null!;
    private GroupBox gbSource = null!;
    private GroupBox gbTarget = null!;
    private TextBox txtSourceHost = null!;
    private TextBox txtTargetHost = null!;
    private NumericUpDown nudSourcePort = null!;
    private NumericUpDown nudTargetPort = null!;
    private NumericUpDown nudSourceUnitId = null!;
    private NumericUpDown nudTargetUnitId = null!;
    private Button btnTestSource = null!;
    private Button btnTestTarget = null!;
    private NumericUpDown nudSourceStart = null!;
    private NumericUpDown nudOffset = null!;
    private NumericUpDown nudRegisterCount = null!;
    private NumericUpDown nudWriteBatchSize = null!;
    private NumericUpDown nudPollInterval = null!;
    private NumericUpDown nudConnectTimeout = null!;
    private NumericUpDown nudRequestTimeout = null!;
    private NumericUpDown nudRetryCount = null!;
    private NumericUpDown nudRetryBackoff = null!;
    private NumericUpDown nudLogRetention = null!;
    private NumericUpDown nudFullResync = null!;
    private CheckBox chkWriteOnChange = null!;
    private Label lblTargetPreview = null!;
    private Label lblConfigPath = null!;
    private Label lblSuccessfulPolls = null!;
    private Label lblFailedPolls = null!;
    private Label lblBatches = null!;
    private Label lblSkipped = null!;
    private Label lblLatency = null!;
    private Label lblLastSuccess = null!;
    private Label lblLastError = null!;
    private TextBox txtLog = null!;
    private Button btnSave = null!;
    private Button btnStart = null!;
    private Button btnStop = null!;
    private Button btnOpenFolder = null!;
    private Button btnClearLog = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
            _fileLogger?.Dispose();
            _runner?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        headerPanel = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        lblHeaderState = new Label();
        tabSettings = new TabControl();
        tabConnections = new TabPage();
        tabMapping = new TabPage();
        tabDiagnostics = new TabPage();
        gbSource = new GroupBox();
        gbTarget = new GroupBox();
        txtSourceHost = new TextBox();
        txtTargetHost = new TextBox();
        nudSourcePort = CreateNumeric(1, 65_535, 502);
        nudTargetPort = CreateNumeric(1, 65_535, 502);
        nudSourceUnitId = CreateNumeric(0, 255, 1);
        nudTargetUnitId = CreateNumeric(0, 255, 2);
        btnTestSource = new Button();
        btnTestTarget = new Button();
        nudSourceStart = CreateNumeric(0, 65_535, 0);
        nudOffset = CreateNumeric(0, 65_535, 0);
        nudRegisterCount = CreateNumeric(1, 125, 100);
        nudWriteBatchSize = CreateNumeric(1, 123, 123);
        nudPollInterval = CreateNumeric(50, 3_600_000, 500, 50);
        nudConnectTimeout = CreateNumeric(100, 120_000, 2_000, 100);
        nudRequestTimeout = CreateNumeric(100, 120_000, 3_000, 100);
        nudRetryCount = CreateNumeric(0, 10, 2);
        nudRetryBackoff = CreateNumeric(0, 60_000, 500, 100);
        nudLogRetention = CreateNumeric(1, 365, 14);
        nudFullResync = CreateNumeric(1_000, 3_600_000, 30_000, 1_000);
        chkWriteOnChange = new CheckBox();
        lblTargetPreview = new Label();
        lblConfigPath = new Label();
        lblSuccessfulPolls = new Label();
        lblFailedPolls = new Label();
        lblBatches = new Label();
        lblSkipped = new Label();
        lblLatency = new Label();
        lblLastSuccess = new Label();
        lblLastError = new Label();
        txtLog = new TextBox();
        btnSave = new Button();
        btnStart = new Button();
        btnStop = new Button();
        btnOpenFolder = new Button();
        btnClearLog = new Button();
        var footerPanel = new Panel();
        var connectionsLayout = new TableLayoutPanel();
        var mappingLayout = new TableLayoutPanel();
        var diagnosticsLayout = new TableLayoutPanel();
        var statsPanel = new FlowLayoutPanel();

        SuspendLayout();
        headerPanel.SuspendLayout();
        tabSettings.SuspendLayout();
        tabConnections.SuspendLayout();
        tabMapping.SuspendLayout();
        tabDiagnostics.SuspendLayout();
        gbSource.SuspendLayout();
        gbTarget.SuspendLayout();
        connectionsLayout.SuspendLayout();
        mappingLayout.SuspendLayout();
        diagnosticsLayout.SuspendLayout();
        statsPanel.SuspendLayout();
        footerPanel.SuspendLayout();

        headerPanel.BackColor = Color.FromArgb(24, 45, 52);
        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSubtitle);
        headerPanel.Controls.Add(lblHeaderState);
        headerPanel.Dock = DockStyle.Top;
        headerPanel.Height = 82;
        headerPanel.Padding = new Padding(22, 12, 22, 10);

        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold);
        lblTitle.ForeColor = Color.White;
        lblTitle.Location = new Point(20, 12);
        lblTitle.Text = "Modbus TCP Bridge";

        lblSubtitle.AutoSize = true;
        lblSubtitle.ForeColor = Color.FromArgb(182, 205, 210);
        lblSubtitle.Location = new Point(23, 51);
        lblSubtitle.Text = "单向保持寄存器映射 · FC16 批量写入 · 变化检测 · 自动重连";

        lblHeaderState.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblHeaderState.AutoSize = true;
        lblHeaderState.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        lblHeaderState.ForeColor = Color.Gainsboro;
        lblHeaderState.Location = new Point(860, 30);
        lblHeaderState.Text = "已停止";

        tabSettings.Controls.Add(tabConnections);
        tabSettings.Controls.Add(tabMapping);
        tabSettings.Controls.Add(tabDiagnostics);
        tabSettings.Dock = DockStyle.Fill;
        tabSettings.Padding = new Point(16, 6);

        tabConnections.Controls.Add(connectionsLayout);
        tabConnections.Padding = new Padding(12);
        tabConnections.Text = "连接";

        connectionsLayout.ColumnCount = 2;
        connectionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        connectionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        connectionsLayout.Controls.Add(gbSource, 0, 0);
        connectionsLayout.Controls.Add(gbTarget, 1, 0);
        connectionsLayout.Dock = DockStyle.Fill;
        connectionsLayout.Padding = new Padding(8);

        ConfigureEndpointGroup(
            gbSource,
            "Server1 · 读取源",
            txtSourceHost,
            nudSourcePort,
            nudSourceUnitId,
            btnTestSource);
        ConfigureEndpointGroup(
            gbTarget,
            "Server2 · 写入目标",
            txtTargetHost,
            nudTargetPort,
            nudTargetUnitId,
            btnTestTarget);
        gbSource.Dock = DockStyle.Fill;
        gbTarget.Dock = DockStyle.Fill;

        tabMapping.Controls.Add(mappingLayout);
        tabMapping.Padding = new Padding(20);
        tabMapping.Text = "映射与容错";

        mappingLayout.ColumnCount = 4;
        mappingLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170F));
        mappingLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        mappingLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170F));
        mappingLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        mappingLayout.Dock = DockStyle.Fill;
        mappingLayout.Padding = new Padding(16);
        AddMappingRow(mappingLayout, 0, "Server1 起始地址", nudSourceStart, "地址偏移", nudOffset);
        AddMappingRow(mappingLayout, 1, "寄存器数量", nudRegisterCount, "单批写入上限", nudWriteBatchSize);
        AddMappingRow(mappingLayout, 2, "轮询周期 (ms)", nudPollInterval, "连接超时 (ms)", nudConnectTimeout);
        AddMappingRow(mappingLayout, 3, "请求超时 (ms)", nudRequestTimeout, "失败重试次数", nudRetryCount);
        AddMappingRow(mappingLayout, 4, "重试退避 (ms)", nudRetryBackoff, "日志保留 (天)", nudLogRetention);
        AddMappingRow(mappingLayout, 5, "全量重同步 (ms)", nudFullResync, string.Empty, null);
        mappingLayout.Controls.Add(chkWriteOnChange, 2, 5);
        mappingLayout.SetColumnSpan(chkWriteOnChange, 2);
        mappingLayout.Controls.Add(lblTargetPreview, 0, 6);
        mappingLayout.SetColumnSpan(lblTargetPreview, 4);

        chkWriteOnChange.AutoSize = true;
        chkWriteOnChange.Checked = true;
        chkWriteOnChange.Text = "仅当寄存器内容变化时写入";

        lblTargetPreview.AutoSize = true;
        lblTargetPreview.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        lblTargetPreview.Margin = new Padding(3, 18, 3, 3);
        lblTargetPreview.Text = "目标起始地址: 0";

        tabDiagnostics.Controls.Add(diagnosticsLayout);
        tabDiagnostics.Padding = new Padding(12);
        tabDiagnostics.Text = "诊断";

        diagnosticsLayout.ColumnCount = 2;
        diagnosticsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260F));
        diagnosticsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        diagnosticsLayout.Dock = DockStyle.Fill;
        diagnosticsLayout.Padding = new Padding(8);

        statsPanel.AutoScroll = true;
        statsPanel.Dock = DockStyle.Fill;
        statsPanel.FlowDirection = FlowDirection.TopDown;
        statsPanel.Padding = new Padding(8);
        statsPanel.WrapContents = false;
        statsPanel.Controls.AddRange(
        [
            lblSuccessfulPolls,
            lblFailedPolls,
            lblBatches,
            lblSkipped,
            lblLatency,
            lblLastSuccess,
            lblLastError
        ]);
        foreach (var label in new[]
                 {
                     lblSuccessfulPolls, lblFailedPolls, lblBatches, lblSkipped,
                     lblLatency, lblLastSuccess, lblLastError
                 })
        {
            label.AutoSize = true;
            label.Margin = new Padding(4, 8, 4, 4);
        }

        lblLastError.MaximumSize = new Size(230, 0);
        lblLastError.Text = "最后错误: 无";

        var logGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = "运行日志",
            Padding = new Padding(8)
        };
        txtLog.Dock = DockStyle.Fill;
        txtLog.Font = new Font("Consolas", 9F);
        txtLog.Multiline = true;
        txtLog.ReadOnly = true;
        txtLog.ScrollBars = ScrollBars.Vertical;
        btnClearLog.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnClearLog.Text = "清空";
        btnClearLog.Size = new Size(70, 25);
        btnClearLog.Location = new Point(560, 5);
        logGroup.Controls.Add(txtLog);
        logGroup.Controls.Add(btnClearLog);
        diagnosticsLayout.Controls.Add(statsPanel, 0, 0);
        diagnosticsLayout.Controls.Add(logGroup, 1, 0);

        footerPanel.BackColor = Color.FromArgb(247, 248, 250);
        footerPanel.Controls.Add(lblConfigPath);
        footerPanel.Controls.Add(btnOpenFolder);
        footerPanel.Controls.Add(btnSave);
        footerPanel.Controls.Add(btnStart);
        footerPanel.Controls.Add(btnStop);
        footerPanel.Dock = DockStyle.Bottom;
        footerPanel.Height = 68;
        footerPanel.Padding = new Padding(16, 12, 16, 10);

        lblConfigPath.AutoEllipsis = true;
        lblConfigPath.ForeColor = Color.DimGray;
        lblConfigPath.Location = new Point(18, 25);
        lblConfigPath.Size = new Size(430, 22);
        lblConfigPath.Text = "配置文件";

        btnOpenFolder.Text = "打开配置目录";
        btnOpenFolder.Size = new Size(120, 34);
        btnOpenFolder.Location = new Point(465, 18);

        btnSave.Text = "保存配置";
        btnSave.Size = new Size(100, 34);
        btnSave.Location = new Point(605, 18);

        btnStart.BackColor = Color.FromArgb(47, 125, 90);
        btnStart.ForeColor = Color.White;
        btnStart.FlatStyle = FlatStyle.Flat;
        btnStart.FlatAppearance.BorderSize = 0;
        btnStart.Text = "启动桥接";
        btnStart.Size = new Size(110, 34);
        btnStart.Location = new Point(715, 18);

        btnStop.BackColor = Color.FromArgb(176, 70, 62);
        btnStop.Enabled = false;
        btnStop.ForeColor = Color.White;
        btnStop.FlatStyle = FlatStyle.Flat;
        btnStop.FlatAppearance.BorderSize = 0;
        btnStop.Text = "停止桥接";
        btnStop.Size = new Size(110, 34);
        btnStop.Location = new Point(835, 18);

        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1_000, 760);
        MinimumSize = new Size(920, 680);
        Controls.Add(tabSettings);
        Controls.Add(footerPanel);
        Controls.Add(headerPanel);
        Font = new Font("Microsoft YaHei UI", 9F);
        Name = "FormMain";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Modbus TCP Bridge";

        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        gbSource.ResumeLayout(false);
        gbSource.PerformLayout();
        gbTarget.ResumeLayout(false);
        gbTarget.PerformLayout();
        connectionsLayout.ResumeLayout(false);
        mappingLayout.ResumeLayout(false);
        mappingLayout.PerformLayout();
        diagnosticsLayout.ResumeLayout(false);
        statsPanel.ResumeLayout(false);
        statsPanel.PerformLayout();
        footerPanel.ResumeLayout(false);
        tabConnections.ResumeLayout(false);
        tabMapping.ResumeLayout(false);
        tabDiagnostics.ResumeLayout(false);
        tabSettings.ResumeLayout(false);
        ResumeLayout(false);
    }

    private static NumericUpDown CreateNumeric(
        decimal minimum,
        decimal maximum,
        decimal value,
        decimal increment = 1)
    {
        return new NumericUpDown
        {
            Minimum = minimum,
            Maximum = maximum,
            Value = value,
            Increment = increment,
            Width = 160,
            ThousandsSeparator = true
        };
    }

    private static void ConfigureEndpointGroup(
        GroupBox group,
        string title,
        TextBox host,
        NumericUpDown port,
        NumericUpDown unitId,
        Button testButton)
    {
        var layout = new TableLayoutPanel
        {
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));

        AddEndpointField(layout, 0, "IP / 主机名", host);
        AddEndpointField(layout, 1, "TCP 端口", port);
        AddEndpointField(layout, 2, "Unit ID", unitId);

        testButton.Text = "测试连接";
        testButton.Dock = DockStyle.Left;
        testButton.Width = 120;
        testButton.Height = 34;
        layout.Controls.Add(testButton, 0, 3);
        layout.SetColumnSpan(testButton, 2);

        group.Text = title;
        group.Controls.Add(layout);
    }

    private static void AddEndpointField(
        TableLayoutPanel layout,
        int row,
        string label,
        Control control)
    {
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Text = label
        }, 0, row);
        control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        layout.Controls.Add(control, 1, row);
    }

    private static void AddMappingRow(
        TableLayoutPanel layout,
        int row,
        string leftLabel,
        Control leftControl,
        string rightLabel,
        Control? rightControl)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Text = leftLabel
        }, 0, row);
        leftControl.Anchor = AnchorStyles.Left;
        layout.Controls.Add(leftControl, 1, row);

        if (rightControl is null)
        {
            return;
        }

        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Text = rightLabel
        }, 2, row);
        rightControl.Anchor = AnchorStyles.Left;
        layout.Controls.Add(rightControl, 3, row);
    }
}
