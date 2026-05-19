using Avalonia;

namespace AIWriter.Desktop;

public static class Program
{
    [STAThread]
    public static void Main(string[] arguments) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(arguments);

    private static AppBuilder BuildAvaloniaApp()
    {
        AppBuilder appBuilder = AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace();

        return appBuilder;
    }
}
