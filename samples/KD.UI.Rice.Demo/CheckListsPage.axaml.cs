using System.Collections.ObjectModel;
using Avalonia.Controls;
using KD.UI.Rice.Controls;
using Material.Icons;

namespace KD.UI.Rice.Demo;

public partial class CheckListsPage : UserControl
{
    // The checked languages, as a view model would keep them.
    private readonly ObservableCollection<object> _chosen = ["C#", "Rust"];

    public CheckListsPage()
    {
        InitializeComponent();

        Languages.ItemsSource = new[] { "C", "C#", "C++", "F#", "Go", "Java", "JavaScript", "Kotlin", "Python", "Rust", "Swift", "TypeScript", "Zig" };
        Languages.CheckedItems = _chosen;
        _chosen.CollectionChanged += (_, _) => ShowLanguages();
        ShowLanguages();

        Features.ItemsSource = new[]
        {
            new RiceCheckTreeNode("Desktop app",
                new RiceCheckTreeNode("Windows") { Icon = MaterialIconKind.MicrosoftWindows, IsChecked = true },
                new RiceCheckTreeNode("macOS") { Icon = MaterialIconKind.Apple },
                new RiceCheckTreeNode("Linux") { Icon = MaterialIconKind.Linux, IsChecked = true })
            { Icon = MaterialIconKind.Monitor, IsExpanded = true, IsChecked = null },
            new RiceCheckTreeNode("Tools",
                new RiceCheckTreeNode("Command line", new RiceCheckTreeNode("Bash completion"), new RiceCheckTreeNode("PowerShell module")),
                new RiceCheckTreeNode("Documentation"),
                new RiceCheckTreeNode("Samples"))
            { Icon = MaterialIconKind.Toolbox, IsExpanded = true },
            new RiceCheckTreeNode("Language packs",
                new RiceCheckTreeNode("English"), new RiceCheckTreeNode("Deutsch"), new RiceCheckTreeNode("Magyar"))
            { Icon = MaterialIconKind.Translate },
        };
        Features.ItemCheckChanged += (_, _) => ShowFeatures();
        ShowFeatures();
    }

    private void ShowLanguages() =>
        LanguagesResult.Text = _chosen.Count == 0 ? "Nothing chosen." : "Chosen: " + string.Join(", ", _chosen);

    private void ShowFeatures()
    {
        var leaves = Features.GetCheckedItems(leavesOnly: true);
        FeaturesResult.Text = leaves.Count == 0 ? "Nothing to install." : "To install: " + string.Join(", ", leaves);
    }
}
