using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KD.UI.Rice.Controls;
using Material.Icons;
using Material.Icons.Avalonia;

namespace KD.UI.Rice.Headless.Tests;

/// <summary>The tree with check boxes: checks go down to the children and up to the parents (three state).</summary>
public class CheckTreeViewViewTests
{
    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private static RiceCheckTreeNode[] Tree() =>
    [
        new("Documents",
            new RiceCheckTreeNode("Reports", new RiceCheckTreeNode("Q1.pdf"), new RiceCheckTreeNode("Q2.pdf")),
            new RiceCheckTreeNode("Letter.docx")) { IsExpanded = true, Icon = MaterialIconKind.Folder },
        new("Pictures", new RiceCheckTreeNode("Cat.jpg")),
    ];

    private static (Window Window, RiceCheckTreeView Tree, RiceCheckTreeNode[] Roots) Show(Action<RiceCheckTreeView>? setup = null)
    {
        var roots = Tree();
        var tree = new RiceCheckTreeView { ItemsSource = roots };
        setup?.Invoke(tree);
        var window = new Window { Width = 400, Height = 500, Content = tree };
        window.Show();
        Layout(window);
        return (window, tree, roots);
    }

    private static RiceCheckTreeViewItem Container(RiceCheckTreeView tree, string header) =>
        tree.GetVisualDescendants().OfType<RiceCheckTreeViewItem>().First(c => c.DataItem is RiceCheckTreeNode n && (string)n.Header! == header);

    private static CheckBox Box(RiceCheckTreeViewItem item) =>
        item.GetVisualDescendants().OfType<CheckBox>().First(c => c.Name == "PART_Check");

    private static void Click(Window window, Visual target)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Layout(window);
    }

    [AvaloniaFact]
    public void Nodes_show_their_headers_icons_and_expanded_children()
    {
        var (_, tree, _) = Show();
        var documents = Container(tree, "Documents");
        Assert.True(documents.IsExpanded);
        Assert.Contains(":has-children", documents.Classes);
        Assert.Equal(MaterialIconKind.Folder, documents.Icon);
        var reports = Container(tree, "Reports");
        Assert.True(reports.TranslatePoint(default, tree)!.Value.Y > documents.TranslatePoint(default, tree)!.Value.Y);
        // indented one level
        Assert.True(Box(reports).TranslatePoint(default, tree)!.Value.X > Box(documents).TranslatePoint(default, tree)!.Value.X);
        Assert.DoesNotContain(":has-children", Container(tree, "Letter.docx").Classes);
        Assert.Equal(MaterialIconKind.ChevronDown, documents.GetVisualDescendants().OfType<MaterialIcon>().First(i => i.Name == "PART_Chevron").Kind);
        Assert.Equal(MaterialIconKind.ChevronRight, Container(tree, "Pictures").GetVisualDescendants().OfType<MaterialIcon>().First(i => i.Name == "PART_Chevron").Kind);
    }

    [AvaloniaFact]
    public void Checking_a_node_checks_its_children_and_makes_the_parent_partly_checked()
    {
        var (window, tree, roots) = Show();
        var changes = new List<RiceTreeCheckEventArgs>();
        tree.ItemCheckChanged += (_, e) => changes.Add(e);
        var reportsNode = roots[0].Children[0];
        Click(window, Box(Container(tree, "Reports")));
        Assert.True(reportsNode.IsChecked);
        Assert.All(reportsNode.Children, c => Assert.True(c.IsChecked));
        Assert.Null(roots[0].IsChecked);
        Assert.Null(Box(Container(tree, "Documents")).IsChecked);
        Assert.False(roots[1].IsChecked);
        Assert.Single(changes);
        Assert.Same(reportsNode, changes[0].Item);
        Assert.Equal(4, changes[0].ChangedItems.Count); // Reports, Q1, Q2, Documents

        // the last child checked: the parent is checked too
        Click(window, Box(Container(tree, "Letter.docx")));
        Assert.True(roots[0].IsChecked);
        Assert.True(Box(Container(tree, "Documents")).IsChecked);

        // one grandchild unchecked: both ancestors are in between
        tree.SetItemChecked(reportsNode.Children[1], false);
        Assert.Null(reportsNode.IsChecked);
        Assert.Null(roots[0].IsChecked);
        Assert.Equal(["Q1.pdf", "Letter.docx"], tree.GetCheckedItems(leavesOnly: true).Select(n => n.ToString()));
    }

    [AvaloniaFact]
    public void A_click_on_a_partly_checked_node_checks_it_all()
    {
        var (window, tree, roots) = Show();
        tree.SetItemChecked(roots[0].Children[1], true);
        Assert.Null(roots[0].IsChecked);
        Click(window, Box(Container(tree, "Documents")));
        Assert.True(roots[0].IsChecked);
        Assert.All(tree.AllItems().Take(5), i => Assert.True(tree.GetItemChecked(i)));
        Click(window, Box(Container(tree, "Documents")));
        Assert.Empty(tree.GetCheckedItems());
    }

    [AvaloniaFact]
    public void Without_cascading_every_node_is_checked_alone()
    {
        var (window, tree, roots) = Show(t => t.IsCascading = false);
        Click(window, Box(Container(tree, "Reports")));
        Assert.True(roots[0].Children[0].IsChecked);
        Assert.False(roots[0].Children[0].Children[0].IsChecked);
        Assert.False(roots[0].IsChecked);
    }

    [AvaloniaFact]
    public void Space_checks_the_selected_node_and_collapsed_children_follow()
    {
        var (window, tree, roots) = Show();
        // Pictures is collapsed: its child has no container, its check follows all the same
        Click(window, Container(tree, "Pictures").GetVisualDescendants().OfType<ContentPresenter>().First(p => p.Name == "PART_HeaderPresenter"));
        Assert.Same(roots[1], tree.SelectedItem);
        window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        Assert.True(roots[1].IsChecked);
        Assert.True(roots[1].Children[0].IsChecked);
        roots[1].IsExpanded = true;
        Layout(window);
        Assert.True(Box(Container(tree, "Cat.jpg")).IsChecked);
    }

    public sealed record Folder(string Name, List<Folder> Subfolders);

    [AvaloniaFact]
    public void Data_items_are_checked_with_a_children_selector()
    {
        var root = new Folder("src", [new Folder("app", []), new Folder("lib", [new Folder("core", [])])]);
        var (window, tree, _) = Show(t =>
        {
            t.ItemsSource = new[] { root };
            t.ChildrenSelector = item => ((Folder)item).Subfolders;
            t.ItemTemplate = new FuncTreeDataTemplate<Folder>((f, _) => new TextBlock { Text = f.Name }, f => f.Subfolders);
        });
        tree.SetItemChecked(root.Subfolders[1], true);
        Assert.Null(tree.GetItemChecked(root));
        Assert.True(tree.GetItemChecked(root.Subfolders[1].Subfolders[0]));
        Assert.Equal(["lib", "core"], tree.GetCheckedItems().Cast<Folder>().Select(f => f.Name));
        tree.SetAllChecked(true);
        Assert.True(tree.GetItemChecked(root));
        Assert.Equal(4, tree.GetCheckedItems().Count);
    }
}
