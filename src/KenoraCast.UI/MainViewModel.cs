using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KenoraCast.Core;
using KenoraCast.Services;

namespace KenoraCast.UI;

/// <summary>Home-screen state. Backend events are dispatched to the WinUI thread before binding.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly IReceiverService _receiver;
    private readonly Microsoft.UI.Dispatching.DispatcherQueue _dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
    [ObservableProperty] private string _status = "Starting receiver...";
    [ObservableProperty] private string _device = "Waiting for device...";
    [ObservableProperty] private string _resolution = "-";
    [ObservableProperty] private string _fps = "-";
    [ObservableProperty] private string _latency = "-";
    [ObservableProperty] private string _bitrate = "-";
    public string ReceiverName => Environment.MachineName + " KenoraCast";
    public string CurrentIp => NetworkInfo.GetIpv4Address();
    public MainViewModel(IReceiverService receiver)
    {
        _receiver = receiver;
        receiver.Changed += (_, _) => _dispatcher.TryEnqueue(Update);
        _ = StartAsync();
    }
    private async Task StartAsync() { try { await _receiver.StartAsync(); Update(); } catch (Exception e) { Status = e.Message; } }
    private void Update() { var t = _receiver.Telemetry; Status = _receiver.State switch { ReceiverState.Waiting => "Waiting for device...", ReceiverState.Connected => "Connected", ReceiverState.Reconnecting => "Connection lost - reconnecting...", ReceiverState.Failed => "Receiver needs attention", _ => _receiver.State.ToString() }; Device = t.DeviceName ?? "Waiting for device..."; Resolution = t.Resolution; Fps = t.FramesPerSecond > 0 ? $"{t.FramesPerSecond:F0} FPS" : "-"; Latency = t.LatencyMs > 0 ? $"{t.LatencyMs:F0} ms" : "-"; Bitrate = t.BitrateMbps > 0 ? $"{t.BitrateMbps:F1} Mbps" : "-"; }
    [RelayCommand] private async Task StopAsync() { await _receiver.StopAsync(); Update(); }
}

internal static class NetworkInfo
{
    public static string GetIpv4Address() => System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up).SelectMany(n => n.GetIPProperties().UnicastAddresses).Select(a => a.Address).FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(a))?.ToString() ?? "Network unavailable";
}
