using Avalonia;
using KD.UI.Rice;
using KD.UI.Rice.Options;
using KD.UI.Rice.Theming;

namespace KD.UI.Rice.Demo;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args) =>
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace()
            .UseRice(options =>
            {
                options.AppInfo = new RiceAppInfo
                {
                    AppId = "kd-rice-demo",
                    Name = "Rice Demo",
                    Author = "k0zi",
                    Description = "Frameless Avalonia window with distro themes.",
                    IconUri = "avares://KD.UI.Rice.Demo/Assets/icon.png",
                };
                options.SupportedThemes = BuiltInThemes.All;
                options.DefaultThemeId = BuiltInThemes.Ubuntu.Id;
                // The UI font: a system font name or one the app ships (AvaloniaResource), e.g.
                // options.FontFamily = "avares://KD.UI.Rice.Demo/Assets/Fonts#Nunito";
                // and, to keep users from replacing it:
                // options.AllowFontChoice = false;
            });
}
