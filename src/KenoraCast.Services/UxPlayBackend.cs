using System.Diagnostics;
using KenoraCast.Core;
using Serilog;

namespace KenoraCast.Services;

/// <summary>
/// Supervised adapter for a separately packaged, audited UxPlay executable. It deliberately does
/// not implement AirPlay; UxPlay owns Bonjour, RTSP/RTP and the protocol/security surface.
/// </summary>
public sealed class UxPlayBackend : IAirPlayBackend
{
    private Process? _process;
    public event EventHandler<ReceiverState>? StateChanged;
    public event EventHandler<StreamTelemetry>? TelemetryChanged;
    public async Task StartAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        if (_process is { HasExited: false }) return;
        var exe = Path.Combine(AppContext.BaseDirectory, "ThirdParty", "AirPlayBackend", "uxplay-windows.exe");
        if (!File.Exists(exe)) { StateChanged?.Invoke(this, ReceiverState.Failed); throw new FileNotFoundException("UxPlay was not installed. See ThirdParty/AirPlayBackend/README.md.", exe); }
        StateChanged?.Invoke(this, ReceiverState.Waiting);
        _process = new Process { StartInfo = new ProcessStartInfo(exe, $"-n \"{settings.ReceiverName.Replace("\"", string.Empty)}\"") { UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(exe)! }, EnableRaisingEvents = true };
        _process.Exited += (_, _) => StateChanged?.Invoke(this, ReceiverState.Reconnecting);
        _process.Start();
        _ = PumpAsync(_process.StandardOutput, cancellationToken);
        _ = PumpAsync(_process.StandardError, cancellationToken);
        await Task.CompletedTask;
    }
    private async Task PumpAsync(StreamReader reader, CancellationToken ct)
    {
        while (!reader.EndOfStream && !ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct); if (line is null) break;
            Log.Information("AirPlayBackend: {Line}", line);
            if (line.Contains("Connection established", StringComparison.OrdinalIgnoreCase)) StateChanged?.Invoke(this, ReceiverState.Connected);
            if (line.Contains("disconnect", StringComparison.OrdinalIgnoreCase)) { TelemetryChanged?.Invoke(this, StreamTelemetry.Empty); StateChanged?.Invoke(this, ReceiverState.Waiting); }
        }
    }
    public Task StopAsync(CancellationToken cancellationToken) { if (_process is { HasExited: false }) _process.Kill(true); _process?.Dispose(); _process = null; StateChanged?.Invoke(this, ReceiverState.Stopped); return Task.CompletedTask; }
    public async ValueTask DisposeAsync() => await StopAsync(CancellationToken.None);
}
