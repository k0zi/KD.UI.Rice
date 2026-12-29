using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using KD.UI.Rice.Theming;

namespace KD.UI.Rice.Headless.Tests;

public class ThemeChangeCostViewTests
{
    // Every change a resource dictionary in use reports makes the whole window tree look its resources up again: a
    // theme written brush by brush, some hundred changes, took seconds in a big window.
    [AvaloniaFact]
    public void A_theme_or_font_change_tells_the_windows_a_few_times_not_once_per_brush()
    {
        var window = new Window { Content = new TextBlock { Text = "Theme" } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var app = Application.Current!;
        var manager = ThemeManager.Instance;
        var (theme, font, isAvailable) = (manager.CurrentTheme, manager.SelectedFontName, manager.IsFontAvailable);
        var changes = 0;
        void OnChanged(object? sender, ResourcesChangedEventArgs e) => changes++;
        app.ResourcesChanged += OnChanged;
        try
        {
            manager.SetTheme(manager.SupportedThemes.First(t => t != theme));
            // each variant's old brushes go and its new ones come; Fluent's two palettes tell of their new accents
            Assert.InRange(changes, 1, 6);

            Assert.True(manager.HasFontChoice);
            manager.IsFontAvailable = name => name == "Picked";
            changes = 0;
            manager.SetFont("Picked");
            Assert.Equal(1, changes);
        }
        finally
        {
            app.ResourcesChanged -= OnChanged;
            manager.SetFont(font);
            manager.IsFontAvailable = isAvailable;
            manager.SetTheme(theme);
            window.Close();
        }
    }
}
