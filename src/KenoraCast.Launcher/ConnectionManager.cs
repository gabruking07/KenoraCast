using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace KenoraCast.Launcher;

/// <summary>Chooses the preferred transport and monitors optional iPhone USB tooling.</summary>
internal sealed class ConnectionManager
{
    private readonly string _usbBackendDirectory = Path.Combine(AppContext.BaseDirectory, "ThirdParty", "UsbBackend");

    public async Task<UsbConnectionSnapshot> DiscoverUsbAsync(CancellationToken cancellationToken = default)
    {
        var tetherAddress = FindIphoneTetherAddress();
        var deviceTool = FindTool("idevice_id.exe");
        var pairingTool = FindTool("idevicepair.exe");
        if (deviceTool is null)
            return tetherAddress is null
                ? new UsbConnectionSnapshot(false, false, null, null, "No iPhone USB connection detected.")
                : new UsbConnectionSnapshot(true, false, null, tetherAddress, $"iPhone USB Ethernet ready ({tetherAddress}). Trust tools are optional.");

        var devices = await RunAsync(deviceTool, "-l", cancellationToken);
        var udid = devices.Output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
        if (udid is null) return new UsbConnectionSnapshot(tetherAddress is not null, false, null, tetherAddress, tetherAddress is null ? "No iPhone detected by USB." : $"iPhone USB Ethernet ready ({tetherAddress}).");
        if (pairingTool is null) return new UsbConnectionSnapshot(true, false, udid, tetherAddress, "iPhone detected. Trust validation tool is missing.");
        var pairing = await RunAsync(pairingTool, $"-u {udid} validate", cancellationToken);
        return new UsbConnectionSnapshot(true, pairing.ExitCode == 0, udid, tetherAddress, pairing.ExitCode == 0 ? "Trusted iPhone connected by USB." : "iPhone detected - unlock it and tap Trust.");
    }

    public ActiveTransport Choose(ConnectionPreference preference, UsbConnectionSnapshot usb, bool usbVideoBackendAvailable) => preference switch
    {
        ConnectionPreference.AirPlay => ActiveTransport.AirPlay,
        ConnectionPreference.Usb => usb.TetherAddress is not null ? ActiveTransport.AirPlayOverUsb : ActiveTransport.None,
        _ => usb.TetherAddress is not null ? ActiveTransport.AirPlayOverUsb : ActiveTransport.AirPlay
    };

    public bool UsbVideoBackendAvailable => File.Exists(Path.Combine(_usbBackendDirectory, "ios-usb-mirror.exe"));

    private string? FindTool(string tool)
    {
        var local = Path.Combine(_usbBackendDirectory, tool);
        if (File.Exists(local)) return local;
        return null;
    }

    private static string? FindIphoneTetherAddress() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(network => network.OperationalStatus == OperationalStatus.Up)
        .Where(network => network.Description.Contains("Apple", StringComparison.OrdinalIgnoreCase) || network.Description.Contains("iPhone", StringComparison.OrdinalIgnoreCase) || network.Description.Contains("Remote NDIS", StringComparison.OrdinalIgnoreCase))
        .SelectMany(network => network.GetIPProperties().UnicastAddresses)
        .Select(address => address.Address)
        .FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(address))?.ToString();

    private static async Task<ProcessResult> RunAsync(string fileName, string arguments, CancellationToken ct)
    {
        using var process = new Process { StartInfo = new ProcessStartInfo(fileName, arguments) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true } };
        process.Start();
        var outputTask = process.StandardOutput.ReadToEndAsync(ct);
        var errorTask = process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);
        return new ProcessResult(process.ExitCode, await outputTask + await errorTask);
    }

    private sealed record ProcessResult(int ExitCode, string Output);
}

internal enum ConnectionPreference { AutoPreferUsb, AirPlay, Usb }
internal enum ActiveTransport { None, AirPlay, AirPlayOverUsb }
internal sealed record UsbConnectionSnapshot(bool IsDetected, bool IsTrusted, string? DeviceId, string? TetherAddress, string Detail);
