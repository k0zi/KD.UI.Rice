using Avalonia.Controls;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Demo;

public partial class SplitContainerPage : UserControl
{
    public SplitContainerPage()
    {
        InitializeComponent();

        Folders.ItemsSource = new[] { "Desktop", "Documents", "Downloads", "Music", "Pictures", "Projects", "Videos" };
        Folders.SelectedItem = "Documents";
        Files.ItemsSource = new[] { "Budget 2027.xlsx", "Contract.pdf", "Meeting notes.md", "Roadmap.pptx", "Team photo.jpg" };
        Files.SelectionChanged += (_, _) => Preview.Text = Files.SelectedItem is string name
            ? $"{name}\n\nThe preview pane is the second panel of the inner, vertical split container; the button on its splitter collapses it."
            : "Choose a file.";
        Files.SelectedIndex = 2;

        PreviewHidden.IsCheckedChanged += (_, _) => Inner.IsPanel2Collapsed = PreviewHidden.IsChecked == true;
        Inner.PropertyChanged += (_, e) =>
        {
            if (e.Property == RiceSplitContainer.IsPanel2CollapsedProperty)
                PreviewHidden.IsChecked = Inner.IsPanel2Collapsed;
        };
        Locked.IsCheckedChanged += (_, _) => Outer.IsSplitterFixed = Inner.IsSplitterFixed = Locked.IsChecked == true;

        Outer.PropertyChanged += (_, e) =>
        {
            if (e.Property == RiceSplitContainer.SplitterDistanceProperty)
                ShowSizes();
        };
        Inner.PropertyChanged += (_, e) =>
        {
            if (e.Property == RiceSplitContainer.SplitterRatioProperty)
                ShowSizes();
        };
        ShowSizes();
    }

    private void ShowSizes() =>
        Sizes.Text = $"Folders: {Outer.SplitterDistance:0} px · Files: {Inner.SplitterRatio:P0} of the height";
}
