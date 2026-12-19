using KenoraCast.Core;
using Serilog;

namespace KenoraCast.Services;

/// <summary>Coordinates settings, backend lifetime, and UI-safe observable state.</summary>
public sealed class ReceiverService(IAirPlayBackend backend, ISettingsStore settings) : IReceiverService
{
    private AppSettings? _settings;
    public ReceiverState State { get; private set; } = ReceiverState.Stopped;
    public StreamTelemetry Telemetry { get; private set; } = StreamTelemetry.Empty;
    public event EventHandler? Changed;
    public async Task StartAsync(CancellationToken ct = default) { _settings ??= await settings.LoadAsync(ct); backend.StateChanged += OnState; backend.TelemetryChanged += OnTelemetry; await backend.StartAsync(_settings, ct); }
    public async Task StopAsync(CancellationToken ct = default) { await backend.StopAsync(ct); }
    private void OnState(object? sender, ReceiverState value) { State = value; Log.Information("Receiver state: {State}", value); Changed?.Invoke(this, EventArgs.Empty); }
    private void OnTelemetry(object? sender, StreamTelemetry value) { Telemetry = value; Changed?.Invoke(this, EventArgs.Empty); }
}
