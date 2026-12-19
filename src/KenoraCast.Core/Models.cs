namespace KenoraCast.Core;

/// <summary>Connection state exposed to the UI and integrations.</summary>
public enum ReceiverState { Stopped, Waiting, Connecting, Connected, Reconnecting, Failed }
public enum VideoScalingMode { Fit, Fill, Crop }

/// <summary>Immutable live telemetry from the AirPlay backend.</summary>
public sealed record StreamTelemetry(string? DeviceName, int Width, int Height, double FramesPerSecond, double LatencyMs, double BitrateMbps)
{
    public static readonly StreamTelemetry Empty = new(null, 0, 0, 0, 0, 0);
    public string Resolution => Width > 0 ? $"{Width} x {Height}" : "-";
}

/// <summary>User-configurable receiver behavior persisted between sessions.</summary>
public sealed record AppSettings
{
    public string ReceiverName { get; init; } = Environment.MachineName + " KenoraCast";
    public string Theme { get; init; } = "System";
    public bool AlwaysOnTop { get; init; }
    public bool AutoConnect { get; init; }
    public bool HardwareAcceleration { get; init; } = true;
    public string Decoder { get; init; } = "Auto (D3D11)";
    public string AudioDevice { get; init; } = "Default";
    public VideoScalingMode Scaling { get; init; } = VideoScalingMode.Fit;
    public bool SaveWindowSize { get; init; } = true;
}

public interface IAirPlayBackend : IAsyncDisposable
{
    event EventHandler<ReceiverState>? StateChanged;
    event EventHandler<StreamTelemetry>? TelemetryChanged;
    Task StartAsync(AppSettings settings, CancellationToken cancellationToken);
    Task StopAsync(CancellationToken cancellationToken);
}

public interface ISettingsStore { Task<AppSettings> LoadAsync(CancellationToken ct); Task SaveAsync(AppSettings settings, CancellationToken ct); }
public interface IReceiverService
{
    event EventHandler? Changed;
    ReceiverState State { get; }
    StreamTelemetry Telemetry { get; }
    Task StartAsync(CancellationToken ct = default);
    Task StopAsync(CancellationToken ct = default);
}
