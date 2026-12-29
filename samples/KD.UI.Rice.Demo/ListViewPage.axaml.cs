using Avalonia.Controls;
using KD.UI.Rice.Controls;
using Material.Icons;

namespace KD.UI.Rice.Demo;

public partial class ListViewPage : UserControl
{
    private static readonly (string Name, long Size, string Type, int DaysAgo)[] Samples =
    [
        ("Quarterly report.docx", 48_213, "Document", 2),
        ("Budget 2027.xlsx", 120_870, "Spreadsheet", 5),
        ("Team photo.jpg", 3_480_112, "Picture", 12),
        ("Logo.svg", 8_402, "Picture", 40),
        ("Meeting notes 2.md", 2_310, "Document", 1),
        ("Meeting notes 10.md", 4_180, "Document", 0),
        ("Holiday.mp4", 248_000_512, "Video", 90),
        ("Screenshot 1.png", 412_009, "Picture", 3),
        ("Installer.exe", 72_400_100, "Program", 30),
        ("Archive.zip", 9_120_441, "Archive", 60),
        ("Readme.txt", 1_024, "Document", 200),
        ("Theme song.ogg", 5_212_000, "Audio", 15),
        ("Podcast 12.mp3", 61_004_000, "Audio", 7),
        ("Slides.pptx", 2_840_330, "Presentation", 4),
    ];

    public ListViewPage()
    {
        InitializeComponent();
        foreach (var (name, size, type, daysAgo) in Samples)
        {
            Files.Items.Add(new RiceListViewItem(name, FormatSize(size), type, DateTime.Today.AddDays(-daysAgo).ToString("yyyy-MM-dd"))
            {
                Icon = IconOf(type),
                Group = type switch
                {
                    "Document" or "Spreadsheet" or "Presentation" => "Documents",
                    "Picture" or "Video" or "Audio" => "Media",
                    _ => null,
                },
                Tag = size,
            });
        }
        // The size column sorts by the bytes, not by the text.
        Files.Columns[1].SortValueSelector = item => (item as RiceListViewItem)?.Tag;

        ViewSwitch.SelectionChanged += (_, _) => Files.View = (RiceListViewMode)ViewSwitch.SelectedIndex;
        GroupsCheck.IsCheckedChanged += (_, _) => Files.ShowGroups = GroupsCheck.IsChecked == true;
        ChecksCheck.IsCheckedChanged += (_, _) => Files.ShowCheckBoxes = ChecksCheck.IsChecked == true;
        GridCheck.IsCheckedChanged += (_, _) => Files.ShowGridLines = GridCheck.IsChecked == true;
        Files.SelectionChanged += (_, _) => UpdateStatus();
        Files.ItemCheckChanged += (_, _) => UpdateStatus();
        Files.ItemActivated += (_, e) => Status.Text = $"Opened {((RiceListViewItem)e.Item).Text}";
        Files.Sort(Files.Columns[0]);
        UpdateStatus();
    }

    private void UpdateStatus() =>
        Status.Text = $"{Files.ItemCount} items, {Files.SelectedItems?.Count ?? 0} selected, {Files.CheckedItems.Count} checked";

    private static MaterialIconKind IconOf(string type) => type switch
    {
        "Document" => MaterialIconKind.FileDocumentOutline,
        "Spreadsheet" => MaterialIconKind.FileExcelOutline,
        "Presentation" => MaterialIconKind.FilePowerpointOutline,
        "Picture" => MaterialIconKind.FileImageOutline,
        "Video" => MaterialIconKind.FileVideoOutline,
        "Audio" => MaterialIconKind.FileMusicOutline,
        "Archive" => MaterialIconKind.FolderZipOutline,
        _ => MaterialIconKind.FileCogOutline,
    };

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        < 1024L * 1024 * 1024 => $"{bytes / 1024.0 / 1024:0.#} MB",
        _ => $"{bytes / 1024.0 / 1024 / 1024:0.#} GB",
    };
}
