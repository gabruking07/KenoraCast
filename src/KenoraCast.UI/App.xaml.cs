using KenoraCast.Core;
using KenoraCast.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Serilog;

namespace KenoraCast.UI;

public partial class App : Application
{
    private Window? _window;
    public static IServiceProvider Services { get; } = ConfigureServices();
    public App() { InitializeComponent(); UnhandledException += (_, e) => Log.Fatal(e.Exception, "Unhandled UI exception"); }
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow(Services.GetRequiredService<MainViewModel>()); _window.Activate();
    }
    private static IServiceProvider ConfigureServices()
    {
        var logDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KenoraCast", "logs");
        Log.Logger = new LoggerConfiguration().MinimumLevel.Information().WriteTo.File(Path.Combine(logDirectory, "kenoracast-.log"), rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14).CreateLogger();
        return new ServiceCollection().AddSingleton<ISettingsStore, JsonSettingsStore>().AddSingleton<IAirPlayBackend, UxPlayBackend>().AddSingleton<IReceiverService, ReceiverService>().AddSingleton<MainViewModel>().BuildServiceProvider();
    }
}
