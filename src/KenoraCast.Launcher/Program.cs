using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KenoraCast.Launcher;

/// <summary>Starts the bundled UxPlay receiver and presents available local telemetry.</summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new ReceiverForm());
    }
}

internal sealed class ReceiverForm : Form
{
    private readonly ComboBox _resolution = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _frameRate = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _connectionMode = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _videoLayout = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Button _start = new() { Text = "Start Kenora Cast", AutoSize = true };
    private readonly Dictionary<string, Label> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };
    private Process? _receiver;
    private DateTimeOffset? _connectedAt;
    private TimeSpan _lastCpu;
    private DateTime _lastCpuAt;
    private long _lastNetworkBytes;
    private DateTime _lastNetworkAt;
    private string _requestedResolution = "Not started";
    private int _requestedFps;
    private readonly ConnectionManager _connectionManager = new();
    private UsbConnectionSnapshot _usb = new(false, false, null, null, "Checking USB status...");
    private int _healthTick;
    private int _lastAppliedVideoLayout = -1;

    private const uint SetWindowPosNoMove = 0x0002;
    private const uint SetWindowPosNoZOrder = 0x0004;
    private const uint SetWindowPosNoActivate = 0x0010;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);

    public ReceiverForm()
    {
        Text = "Kenora Cast";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        MinimumSize = new Size(760, 620);
        Size = new Size(820, 690);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 24, 27);
        ForeColor = Color.White;

        _resolution.Items.AddRange(["720p (1280 x 720)", "1080p (1920 x 1080)", "2K (2560 x 1440)", "4K (3840 x 2160)"]);
        _frameRate.Items.AddRange(["30 FPS", "60 FPS", "90 FPS"]);
        _connectionMode.Items.AddRange(["Auto (prefer USB)", "Wireless AirPlay", "USB Mirroring"]);
        _videoLayout.Items.AddRange(["Landscape (16:9)", "Portrait (9:16)", "Auto"]);
        _resolution.SelectedIndex = 1;
        _frameRate.SelectedIndex = 1;
        _connectionMode.SelectedIndex = 0;
        _videoLayout.SelectedIndex = 0;
        _start.Click += async (_, _) => await StartConnectionAsync();
        _timer.Tick += async (_, _) => await RefreshTelemetryAsync();

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(28), BackColor = BackColor, ColumnCount = 1, RowCount = 6 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var branding = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        var logoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "KC logo.png");
        if (File.Exists(logoPath)) branding.Controls.Add(new PictureBox { Image = Image.FromFile(logoPath), Size = new Size(48, 48), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 0, 12, 0) });
        branding.Controls.Add(new Label { Text = "KENORA CAST", Font = new Font(Font.FontFamily, 20, FontStyle.Bold), AutoSize = true, ForeColor = Color.DeepSkyBlue, Padding = new Padding(0, 10, 0, 0) });
        root.Controls.Add(branding, 0, 0);

        var settings = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, FlowDirection = FlowDirection.LeftToRight, WrapContents = true, Padding = new Padding(0, 14, 0, 14) };
        settings.Controls.Add(Field("Requested resolution", _resolution, 230));
        settings.Controls.Add(Field("Maximum frame rate", _frameRate, 180));
        settings.Controls.Add(Field("Connection mode", _connectionMode, 180));
        settings.Controls.Add(Field("Video window layout", _videoLayout, 180));
        settings.Controls.Add(_start);
        root.Controls.Add(settings, 0, 1);

        var dashboard = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true, Padding = new Padding(0, 6, 0, 0) };
        dashboard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        dashboard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        AddMetric(dashboard, "Connection status", "Waiting to start", 0, 0);
        AddMetric(dashboard, "Connection mode", "Auto (prefer USB)", 1, 0);
        AddMetric(dashboard, "USB device", "Checking...", 0, 1);
        AddMetric(dashboard, "Ping / quality", "Not measured", 1, 1);
        AddMetric(dashboard, "FPS", "Not started", 0, 2);
        AddMetric(dashboard, "Bitrate", "Not reported by AirPlay backend", 1, 2);
        AddMetric(dashboard, "Resolution", "Not started", 0, 3);
        AddMetric(dashboard, "Network speed", "Not measured", 1, 3);
        AddMetric(dashboard, "Decoder", "Auto (UxPlay / GStreamer)", 0, 4);
        AddMetric(dashboard, "CPU usage", "Not measured", 1, 4);
        AddMetric(dashboard, "GPU usage", "Not available from the bundled backend", 0, 5);
        AddMetric(dashboard, "Latency", "See Ping / quality", 1, 5);
        AddMetric(dashboard, "Connected device", "Not reported yet", 0, 6);
        AddMetric(dashboard, "Device model", "Not exposed by AirPlay", 1, 6);
        AddMetric(dashboard, "iOS version", "Not exposed by AirPlay", 0, 7);
        AddMetric(dashboard, "Battery", "Not exposed by AirPlay", 1, 7);
        AddMetric(dashboard, "Wi-Fi signal", "Not exposed by AirPlay", 0, 8);
        AddMetric(dashboard, "Connection duration", "Not connected", 1, 8);
        root.Controls.Add(dashboard, 0, 2);
        root.Controls.Add(new Label { Text = "FPS, resolution and frame-rate are requests to the iPhone. The backend may report lower values. Device details are intentionally shown as unavailable when AirPlay does not provide them.", AutoSize = true, ForeColor = Color.Silver, MaximumSize = new Size(720, 0), Margin = new Padding(0, 12, 0, 0) }, 0, 3);
        root.Controls.Add(new Label { Text = "Choose Landscape for a wide OBS source or Portrait for a tall phone view. Auto keeps the receiver window size unchanged.", AutoSize = true, ForeColor = Color.Silver, MaximumSize = new Size(720, 0), Margin = new Padding(0, 4, 0, 0) }, 0, 4);
        root.Controls.Add(new Label { Text = "made with \U0001F497 by Kenora Tech", AutoSize = true, ForeColor = Color.FromArgb(130, 180, 255), Anchor = AnchorStyles.Right, Margin = new Padding(0, 14, 0, 0) }, 0, 5);
        Controls.Add(root);
        Shown += async (_, _) => await RefreshUsbAsync();
        FormClosed += (_, _) => { _timer.Stop(); if (_receiver is { HasExited: false }) _receiver.Kill(true); };
    }

    private static Control Field(string label, Control control, int width)
    {
        control.Width = width;
        var panel = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Margin = new Padding(0, 0, 16, 0) };
        panel.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(0, 0, 0, 4) }, 0, 0);
        panel.Controls.Add(control, 0, 1);
        return panel;
    }

    private void AddMetric(TableLayoutPanel dashboard, string title, string value, int column, int row)
    {
        dashboard.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var panel = new Panel { Dock = DockStyle.Fill, Height = 70, Margin = new Padding(0, 0, column == 0 ? 12 : 0, 12), BackColor = Color.FromArgb(38, 38, 43) };
        var titleLabel = new Label { Text = title.ToUpperInvariant(), ForeColor = Color.Silver, AutoSize = true, Location = new Point(14, 12), Font = new Font(Font.FontFamily, 8, FontStyle.Bold) };
        var valueLabel = new Label { Text = value, ForeColor = Color.White, AutoSize = true, MaximumSize = new Size(340, 0), Location = new Point(14, 32), Font = new Font(Font.FontFamily, 10, FontStyle.Regular) };
        panel.Controls.Add(titleLabel);
        panel.Controls.Add(valueLabel);
        dashboard.Controls.Add(panel, column, row);
        _values[title] = valueLabel;
    }

    private async Task StartConnectionAsync()
    {
        await RefreshUsbAsync();
        var preference = (ConnectionPreference)_connectionMode.SelectedIndex;
        var transport = _connectionManager.Choose(preference, _usb, _connectionManager.UsbVideoBackendAvailable);
        if (transport == ActiveTransport.None)
        {
            MessageBox.Show(_usb.IsDetected ? "Your iPhone is detected by USB, but no compatible USB video backend is installed. AirPlay remains available." : "Connect and trust an iPhone by USB, then install a compatible USB video backend.", "Kenora Cast USB", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (transport == ActiveTransport.AirPlayOverUsb)
        {
            Set("Connection mode", "USB cable (AirPlay over USB Ethernet)");
            StartAirPlayReceiver(_usb.TetherAddress);
            return;
        }
        Set("Connection mode", "Wireless AirPlay");
        StartAirPlayReceiver(null);
    }

    private void StartAirPlayReceiver(string? ipv4Address)
    {
        var backend = Path.Combine(AppContext.BaseDirectory, "ThirdParty", "AirPlayBackend", "uxplay-windows.exe");
        if (!File.Exists(backend)) { MessageBox.Show("The AirPlay backend is missing. Keep the ThirdParty folder beside KenoraCast.exe.", "Kenora Cast", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
        var sizes = new[] { "1280x720", "1920x1080", "2560x1440", "3840x2160" };
        var fps = new[] { 30, 60, 90 };
        _requestedResolution = sizes[_resolution.SelectedIndex];
        _requestedFps = fps[_frameRate.SelectedIndex];
        var highResolution = _resolution.SelectedIndex >= 2 ? " -h265" : string.Empty;
        var usbBinding = ipv4Address is null ? string.Empty : $" --ipv4 {ipv4Address}";
        _receiver = Process.Start(new ProcessStartInfo { FileName = backend, Arguments = $"-n \"Kenora Cast\" -nh -s {_requestedResolution}@{_requestedFps} -fps {_requestedFps}{highResolution} -FPSdata{usbBinding}", WorkingDirectory = Path.GetDirectoryName(backend)!, UseShellExecute = true });
        if (_receiver is null) { MessageBox.Show("Kenora Cast could not start the AirPlay receiver.", "Kenora Cast", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
        _connectedAt = DateTimeOffset.Now;
        _lastCpu = _receiver.TotalProcessorTime;
        _lastCpuAt = DateTime.UtcNow;
        _lastNetworkBytes = TotalNetworkBytes();
        _lastNetworkAt = DateTime.UtcNow;
        Set("Connection status", "Receiver active - waiting for iPhone");
        Set("FPS", $"Requested maximum: {_requestedFps} FPS");
        Set("Resolution", $"Requested maximum: {_requestedResolution}");
        _start.Text = "Kenora Cast is running";
        _start.Enabled = false;
        _resolution.Enabled = false;
        _frameRate.Enabled = false;
        _connectionMode.Enabled = false;
        _timer.Start();
    }

    private async Task RefreshTelemetryAsync()
    {
        if (_receiver is null || _receiver.HasExited) { Set("Connection status", "Receiver stopped"); _timer.Stop(); return; }
        ApplyVideoWindowLayout();
        if (++_healthTick % 5 == 0) await RefreshUsbAsync();
        var now = DateTime.UtcNow;
        var cpuSpan = _receiver.TotalProcessorTime - _lastCpu;
        var elapsed = now - _lastCpuAt;
        if (elapsed.TotalMilliseconds > 0) Set("CPU usage", $"{cpuSpan.TotalMilliseconds / elapsed.TotalMilliseconds / Environment.ProcessorCount * 100:F1}% (receiver process)");
        _lastCpu = _receiver.TotalProcessorTime;
        _lastCpuAt = now;
        var bytes = TotalNetworkBytes();
        var networkElapsed = now - _lastNetworkAt;
        if (networkElapsed.TotalSeconds > 0) Set("Network speed", $"{(bytes - _lastNetworkBytes) * 8d / networkElapsed.TotalSeconds / 1_000_000d:F2} Mbps (PC total)");
        _lastNetworkBytes = bytes;
        _lastNetworkAt = now;
        if (_connectedAt is { } started) Set("Connection duration", $"{DateTimeOffset.Now - started:hh\\:mm\\:ss}");
        await UpdatePingAsync();
    }

    private async Task RefreshUsbAsync()
    {
        _usb = await _connectionManager.DiscoverUsbAsync();
        Set("USB device", _usb.Detail);
    }

    private async Task UpdatePingAsync()
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync("1.1.1.1", 800);
            if (reply.Status != IPStatus.Success) { Set("Ping / quality", "Bad - no response"); return; }
            var quality = reply.RoundtripTime <= 40 ? "Good" : reply.RoundtripTime <= 100 ? "Normal" : "Bad";
            Set("Ping / quality", $"{quality} - {reply.RoundtripTime} ms");
            Set("Latency", $"{reply.RoundtripTime} ms to network test host");
        }
        catch { Set("Ping / quality", "Unavailable - no network response"); }
    }

    private static long TotalNetworkBytes() => NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).Sum(n => { var stats = n.GetIPv4Statistics(); return stats.BytesReceived + stats.BytesSent; });

    private void ApplyVideoWindowLayout()
    {
        var layout = _videoLayout.SelectedIndex;
        if (layout == _lastAppliedVideoLayout) return;

        _receiver?.Refresh();
        var window = _receiver?.MainWindowHandle ?? nint.Zero;
        if (window == nint.Zero) return;

        if (layout == 2)
        {
            _lastAppliedVideoLayout = layout;
            return;
        }

        var (width, height) = layout == 1 ? (540, 960) : (960, 540);
        if (SetWindowPos(window, nint.Zero, 0, 0, width, height,
                SetWindowPosNoMove | SetWindowPosNoZOrder | SetWindowPosNoActivate))
        {
            _lastAppliedVideoLayout = layout;
        }
    }

    private void Set(string metric, string value) { if (_values.TryGetValue(metric, out var label)) label.Text = value; }
}
