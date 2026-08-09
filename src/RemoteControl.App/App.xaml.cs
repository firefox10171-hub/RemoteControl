using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using RemoteControl.App.ViewModels;
using RemoteControl.Core.Interfaces;
using RemoteControl.Core.Services;
using RemoteControl.Windows.Capture;
using RemoteControl.Windows.Input;
using RemoteControl.Windows.Services;

namespace RemoteControl.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var serviceCollection = new ServiceCollection();
        ConfigureServices(serviceCollection);
        Services = serviceCollection.BuildServiceProvider();

        var mainWindow = Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Core and Windows Services
        services.AddSingleton<IScreenCapture, WindowsGraphicsCaptureService>();
        services.AddSingleton<IInputController, WindowsInputController>();
        services.AddSingleton<ISignalingService, SignalRSignalingService>();
        services.AddSingleton<WebRtcConnectionService>();
        services.AddSingleton<IConnectionService>(sp => sp.GetRequiredService<WebRtcConnectionService>());

        // ViewModels
        services.AddTransient<MainViewModel>();

        // Views
        services.AddTransient<MainWindow>();
    }
}
