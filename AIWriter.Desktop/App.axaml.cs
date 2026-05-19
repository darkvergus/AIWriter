using AIWriter.Application;
using AIWriter.Desktop.ViewModels;
using AIWriter.Desktop.Views;
using AIWriter.Infrastructure;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;

namespace AIWriter.Desktop;

public sealed partial class App : Avalonia.Application
{
    private ServiceProvider? serviceProvider;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        ServiceCollection services = new();
        services.AddApplicationServices();
        services.AddInfrastructureServices();
        services.AddTransient<MainViewModel>();

        serviceProvider = services.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime)
        {
            MainWindow mainWindow = new()
            {
                DataContext = serviceProvider.GetRequiredService<MainViewModel>()
            };

            desktopLifetime.MainWindow = mainWindow;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
