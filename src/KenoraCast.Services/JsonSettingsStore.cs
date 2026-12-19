using System.Text.Json;
using KenoraCast.Core;

namespace KenoraCast.Services;

/// <summary>Atomically persists non-secret settings beneath the user's local app-data folder.</summary>
public sealed class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KenoraCast", "settings.json");
    public async Task<AppSettings> LoadAsync(CancellationToken ct)
    {
        if (!File.Exists(_path)) return new AppSettings();
        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<AppSettings>(stream, Options, ct) ?? new AppSettings();
    }
    public async Task SaveAsync(AppSettings settings, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temp = _path + ".tmp";
        await using (var stream = File.Create(temp)) await JsonSerializer.SerializeAsync(stream, settings, Options, ct);
        File.Move(temp, _path, true);
    }
}
