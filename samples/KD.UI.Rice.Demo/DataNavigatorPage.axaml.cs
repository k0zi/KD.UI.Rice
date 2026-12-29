using System.Collections.ObjectModel;
using Avalonia.Controls;
using KD.UI.Rice.Controls;

namespace KD.UI.Rice.Demo;

public partial class DataNavigatorPage : UserControl
{
    private sealed class Person
    {
        public string Name { get; set; } = "";
        public string Size { get; set; } = "M";
        public string? Team { get; set; }
        public DateTime? Birthday { get; set; }

        public override string ToString() => Name.Length > 0 ? Name : "(no name)";
    }

    private readonly ObservableCollection<Person> _people =
    [
        new() { Name = "Anna Kovács", Size = "S", Team = "Design", Birthday = new DateTime(1990, 3, 14) },
        new() { Name = "Béla Nagy", Size = "XL", Team = "Backend", Birthday = new DateTime(1985, 11, 2) },
        new() { Name = "Cecília Tóth", Size = "M", Team = "Frontend" },
        new() { Name = "Dénes Szabó", Size = "L", Team = "Backend", Birthday = new DateTime(1993, 7, 30) },
        new() { Name = "Edit Horváth", Size = "XS", Team = "Support", Birthday = new DateTime(1998, 1, 9) },
    ];

    private Person? _shown;
    private bool _filling;

    public DataNavigatorPage()
    {
        InitializeComponent();

        TeamBox.ItemsSource = new[] { "Backend", "Design", "Frontend", "Support", "Sales" };
        People.ItemsSource = _people;
        Navigator.Source = _people;
        Navigator.NewItemFactory = () => new Person { Name = "New person" };
        Navigator.Deleting += (_, e) => e.Cancel = _people.Count <= 1; // keep one

        // the navigator, the list and the form follow each other
        Navigator.PropertyChanged += (_, e) =>
        {
            if (e.Property == RiceDataNavigator.CurrentItemProperty)
            {
                People.SelectedItem = Navigator.CurrentItem;
                Fill(Navigator.CurrentItem as Person);
            }
        };
        People.SelectionChanged += (_, _) =>
        {
            if (People.SelectedItem is not null)
                Navigator.CurrentItem = People.SelectedItem;
        };
        ShuffleButton.Click += (_, _) => Navigator.Position = Random.Shared.Next(_people.Count);

        NameBox.TextChanged += (_, _) => Edit(p => p.Name = NameBox.Text ?? "");
        SizeBox.SelectedItemChanged += (_, _) => Edit(p => p.Size = SizeBox.Text ?? "M");
        TeamBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == RiceDomainUpDown.TextProperty)
                Edit(p => p.Team = TeamBox.Text);
        };
        BirthdayBox.ValueChanged += (_, _) => Edit(p => p.Birthday = BirthdayBox.Value);

        Fill(Navigator.CurrentItem as Person);
        People.SelectedItem = Navigator.CurrentItem;
    }

    private void Fill(Person? person)
    {
        _shown = person;
        _filling = true;
        NameBox.Text = person?.Name;
        SizeBox.Text = person?.Size;
        TeamBox.Text = person?.Team;
        BirthdayBox.Value = person?.Birthday;
        _filling = false;
    }

    private void Edit(Action<Person> change)
    {
        if (_filling || _shown is null)
            return;
        var nameChanged = _shown.Name != NameBox.Text;
        change(_shown);
        if (nameChanged)
        {
            // the list shows ToString(): replace the item to refresh it
            var index = _people.IndexOf(_shown);
            var person = _shown;
            _filling = true;
            _people[index] = person;
            _filling = false;
        }
    }
}
