using ModbusTcpBridge.Core;

namespace ModbusTcpBridge.App;

public partial class FormMain : Form
{
    private readonly string _settingsPath;
    private readonly string _logDirectory;
    private readonly BridgeOptionsStore _optionsStore;
    private readonly List<string> _pendingLogLines = [];
    private BridgeRunner? _runner;
    private FileBridgeLogger? _fileLogger;
    private bool _closingAfterShutdown;
    private bool _updatingControls;

    public FormMain()
    {
        InitializeComponent();

        var dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ModbusTcpBridge");
        _settingsPath = Path.Combine(dataDirectory, "bridge.settings.json");
        _logDirectory = Path.Combine(dataDirectory, "logs");
        _optionsStore = new BridgeOptionsStore(_settingsPath);

        Load += FormMain_Load;
        FormClosing += FormMain_FormClosing;
        btnSave.Click += BtnSave_Click;
        btnStart.Click += BtnStart_Click;
        btnStop.Click += BtnStop_Click;
        btnTestSource.Click += BtnTestSource_Click;
        btnTestTarget.Click += BtnTestTarget_Click;
        btnOpenFolder.Click += BtnOpenFolder_Click;
        btnClearLog.Click += (_, _) => txtLog.Clear();
        nudSourceStart.ValueChanged += (_, _) => UpdateTargetPreview();
        nudOffset.ValueChanged += (_, _) => UpdateTargetPreview();
    }

    private async void FormMain_Load(object? sender, EventArgs e)
    {
        try
        {
            ApplyOptions(_optionsStore.LoadOrCreate());
            AppendLog($"配置文件: {_settingsPath}");
        }
        catch (Exception exception)
        {
            ApplyOptions(BridgeOptions.CreateDefault());
            AppendLog($"配置加载失败，已使用默认值: {exception.Message}");
        }

        await RefreshConnectionStatusAsync();
    }

    private async void BtnSave_Click(object? sender, EventArgs e)
    {
        try
        {
            var options = BuildOptions();
            _optionsStore.Save(options);
            AppendLog($"配置已保存: {_settingsPath}");
            await RefreshConnectionStatusAsync();
        }
        catch (Exception exception)
        {
            ShowError("配置保存失败", exception);
        }
    }

    private async void BtnStart_Click(object? sender, EventArgs e)
    {
        try
        {
            var options = BuildOptions();
            _optionsStore.Save(options);
            await StartRunnerAsync(options);
        }
        catch (Exception exception)
        {
            ShowError("无法启动桥接", exception);
        }
    }

    private async void BtnStop_Click(object? sender, EventArgs e)
    {
        await StopRunnerAsync();
    }

    private async void BtnTestSource_Click(object? sender, EventArgs e)
    {
        await TestEndpointAsync("Server1", BuildEndpointFromControls(
            nudSourcePort,
            nudSourceUnitId,
            txtSourceHost));
    }

    private async void BtnTestTarget_Click(object? sender, EventArgs e)
    {
        await TestEndpointAsync("Server2", BuildEndpointFromControls(
            nudTargetPort,
            nudTargetUnitId,
            txtTargetHost));
    }

    private void BtnOpenFolder_Click(object? sender, EventArgs e)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
        using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = Path.GetDirectoryName(_settingsPath)!,
            UseShellExecute = true
        });
    }

    private async Task StartRunnerAsync(BridgeOptions options)
    {
        await StopRunnerAsync();
        StartBridgeLogging(options);
        _runner = new BridgeRunner(
            options,
            endpoint => new FluentModbusBridgeClient(
                endpoint,
                options.Runtime.ConnectTimeoutMs,
                options.Runtime.RequestTimeoutMs),
            new UiBridgeLogger(this));
        _runner.StatusChanged += Runner_StatusChanged;

        await _runner.StartAsync();
        AppendLog(
            $"桥接启动: Server1[{options.Mapping.SourceStartAddress}] -> " +
            $"Server2[{options.Mapping.TargetStartAddress}], {options.Mapping.RegisterCount} 寄存器");
        SetRunningState(true);
    }

    private async Task StopRunnerAsync()
    {
        if (_runner is null)
        {
            SetRunningState(false);
            return;
        }

        await _runner.StopAsync();
        _runner.StatusChanged -= Runner_StatusChanged;
        await _runner.DisposeAsync();
        _runner = null;
        SetRunningState(false);
        AppendLog("桥接已停止");
    }

    private async Task TestEndpointAsync(string name, EndpointOptions endpoint)
    {
        try
        {
            var options = BuildOptions();
            await using var client = new FluentModbusBridgeClient(
                endpoint,
                options.Runtime.ConnectTimeoutMs,
                options.Runtime.RequestTimeoutMs);
            using var timeout = new CancellationTokenSource(
                TimeSpan.FromMilliseconds(options.Runtime.ConnectTimeoutMs));
            await client.ConnectAsync(timeout.Token);
            AppendLog($"{name} 连接测试成功: {endpoint.Host}:{endpoint.Port}, Unit {endpoint.UnitId}");
            MessageBox.Show(
                this,
                $"{name} 连接成功。",
                "连接测试",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            ShowError($"{name} 连接测试失败", exception);
        }
    }

    private BridgeOptions BuildOptions()
    {
        var options = new BridgeOptions
        {
            Source = BuildEndpointFromControls(nudSourcePort, nudSourceUnitId, txtSourceHost),
            Target = BuildEndpointFromControls(nudTargetPort, nudTargetUnitId, txtTargetHost),
            Mapping = new MappingOptions
            {
                SourceStartAddress = (ushort)nudSourceStart.Value,
                OffsetAddress = (ushort)nudOffset.Value,
                RegisterCount = (int)nudRegisterCount.Value,
                WriteBatchSize = (int)nudWriteBatchSize.Value,
                WriteOnChange = chkWriteOnChange.Checked
            },
            Runtime = new RuntimeOptions
            {
                PollIntervalMs = (int)nudPollInterval.Value,
                ConnectTimeoutMs = (int)nudConnectTimeout.Value,
                RequestTimeoutMs = (int)nudRequestTimeout.Value,
                RetryCount = (int)nudRetryCount.Value,
                RetryBackoffMs = (int)nudRetryBackoff.Value,
                LogRetentionDays = (int)nudLogRetention.Value,
                FullResyncIntervalMs = (int)nudFullResync.Value
            }
        };

        var validation = BridgeOptionsValidator.Validate(options);
        if (!validation.IsValid)
        {
            throw new BridgeConfigurationException(string.Join(Environment.NewLine, validation.Errors));
        }

        return options;
    }

    private void ApplyOptions(BridgeOptions options)
    {
        _updatingControls = true;
        try
        {
            txtSourceHost.Text = options.Source.Host;
            nudSourcePort.Value = options.Source.Port;
            nudSourceUnitId.Value = options.Source.UnitId;
            txtTargetHost.Text = options.Target.Host;
            nudTargetPort.Value = options.Target.Port;
            nudTargetUnitId.Value = options.Target.UnitId;
            nudSourceStart.Value = options.Mapping.SourceStartAddress;
            nudOffset.Value = options.Mapping.OffsetAddress;
            nudRegisterCount.Value = options.Mapping.RegisterCount;
            nudWriteBatchSize.Value = options.Mapping.WriteBatchSize;
            chkWriteOnChange.Checked = options.Mapping.WriteOnChange;
            nudPollInterval.Value = options.Runtime.PollIntervalMs;
            nudConnectTimeout.Value = options.Runtime.ConnectTimeoutMs;
            nudRequestTimeout.Value = options.Runtime.RequestTimeoutMs;
            nudRetryCount.Value = options.Runtime.RetryCount;
            nudRetryBackoff.Value = options.Runtime.RetryBackoffMs;
            nudLogRetention.Value = options.Runtime.LogRetentionDays;
            nudFullResync.Value = options.Runtime.FullResyncIntervalMs;
            UpdateTargetPreview();
        }
        finally
        {
            _updatingControls = false;
        }
    }

    private void UpdateTargetPreview()
    {
        if (_updatingControls)
        {
            return;
        }

        var target = (int)nudSourceStart.Value + (int)nudOffset.Value;
        lblTargetPreview.Text = target <= ushort.MaxValue
            ? $"目标起始地址: {target}"
            : "目标起始地址: 超出 65535";
        lblTargetPreview.ForeColor = target <= ushort.MaxValue
            ? SystemColors.ControlText
            : Color.Firebrick;
    }

    private void Runner_StatusChanged(object? sender, BridgeStatus status)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(new Action(() => UpdateStatus(status)));
            return;
        }

        UpdateStatus(status);
    }

    private void UpdateStatus(BridgeStatus status)
    {
        lblHeaderState.Text = status.State switch
        {
            BridgeRunState.Running => "运行中",
            BridgeRunState.Degraded => "通信降级",
            BridgeRunState.Starting => "正在连接",
            BridgeRunState.Stopping => "正在停止",
            _ => "已停止"
        };
        lblHeaderState.ForeColor = status.State switch
        {
            BridgeRunState.Running => Color.SeaGreen,
            BridgeRunState.Degraded => Color.DarkOrange,
            _ => Color.DimGray
        };

        lblSuccessfulPolls.Text = $"成功轮询: {status.SuccessfulPolls:N0}";
        lblFailedPolls.Text = $"失败轮询: {status.FailedPolls:N0}";
        lblBatches.Text = $"FC16 批次: {status.TotalBatchesWritten:N0}";
        lblSkipped.Text = $"跳过写入: {status.TotalWritesSkipped:N0}";
        lblLatency.Text = $"最近耗时: {status.LastLatencyMs:N1} ms";
        lblLastSuccess.Text = $"最后成功: {FormatTime(status.LastSuccessUtc)}";
        lblLastError.Text = $"最后错误: {status.LastError ?? "无"}";
        lblLastError.ForeColor = status.LastError is null ? SystemColors.ControlText : Color.Firebrick;
    }

    private async Task RefreshConnectionStatusAsync()
    {
        lblTargetPreview.Text = $"目标起始地址: {(int)nudSourceStart.Value + (int)nudOffset.Value}";
        lblConfigPath.Text = _settingsPath;
        await Task.CompletedTask;
    }

    private void SetRunningState(bool running)
    {
        btnStart.Enabled = !running;
        btnStop.Enabled = running;
        btnSave.Enabled = !running;
        btnTestSource.Enabled = !running;
        btnTestTarget.Enabled = !running;
        tabSettings.Enabled = !running;
        lblHeaderState.Text = running ? "运行中" : "已停止";
    }

    private void StartBridgeLogging(BridgeOptions options)
    {
        _fileLogger?.Dispose();
        _fileLogger = new FileBridgeLogger(
            _logDirectory,
            retentionDays: options.Runtime.LogRetentionDays);
    }

    private void AppendLog(string message)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(new Action<string>(AppendLog), message);
            return;
        }

        _pendingLogLines.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
        if (_pendingLogLines.Count > 1_000)
        {
            _pendingLogLines.RemoveRange(0, _pendingLogLines.Count - 500);
        }

        txtLog.Lines = _pendingLogLines.ToArray();
        txtLog.SelectionStart = txtLog.TextLength;
        txtLog.ScrollToCaret();
    }

    private void ShowError(string title, Exception exception)
    {
        AppendLog($"{title}: {exception.Message}");
        _fileLogger?.Error(title, exception);
        MessageBox.Show(
            this,
            exception.Message,
            title,
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    private static EndpointOptions BuildEndpointFromControls(
        NumericUpDown port,
        NumericUpDown unitId,
        TextBox host)
    {
        return new EndpointOptions
        {
            Host = host.Text.Trim(),
            Port = (int)port.Value,
            UnitId = (int)unitId.Value
        };
    }

    private static string FormatTime(DateTimeOffset? value) =>
        value?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "无";

    private async void FormMain_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_closingAfterShutdown)
        {
            return;
        }

        e.Cancel = true;
        try
        {
            await StopRunnerAsync();
            if (btnSave.Enabled)
            {
                _optionsStore.Save(BuildOptions());
            }
        }
        catch (Exception exception)
        {
            _fileLogger?.Error("Shutdown persistence failed.", exception);
        }
        finally
        {
            _closingAfterShutdown = true;
            _fileLogger?.Dispose();
            Close();
        }
    }

    private sealed class UiBridgeLogger(FormMain owner) : IBridgeLogger
    {
        public void Info(string message)
        {
            owner.AppendLog(message);
            owner._fileLogger?.Info(message);
        }

        public void Warning(string message)
        {
            owner.AppendLog($"警告: {message}");
            owner._fileLogger?.Warning(message);
        }

        public void Error(string message, Exception? exception = null)
        {
            owner.AppendLog($"错误: {message}");
            owner._fileLogger?.Error(message, exception);
        }
    }
}
