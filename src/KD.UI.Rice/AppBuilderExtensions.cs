using Avalonia;
using KD.UI.Rice.Options;
using KD.UI.Rice.Theming;

namespace KD.UI.Rice;

public static class AppBuilderExtensions
{
    /// <summary>Configures app info and supported themes, and restores the saved theme.</summary>
    public static AppBuilder UseRice(this AppBuilder builder, Action<RiceOptions>? configure = null)
    {
        var options = new RiceOptions();
        configure?.Invoke(options);
        ThemeManager.Instance.Configure(options);
        return builder;
    }
}
