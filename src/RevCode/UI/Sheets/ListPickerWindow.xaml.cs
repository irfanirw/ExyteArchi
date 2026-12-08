using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RevCode.UI.Sheets;

/// <summary>One row in a <see cref="ListPickerWindow"/>.</summary>
public sealed class PickItem : INotifyPropertyChanged
{
    private bool _isChecked;

    public PickItem(string label, object value)
    {
        Label = label;
        Value = value;
    }

    public string Label { get; }
    public object Value { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set { if (_isChecked != value) { _isChecked = value; OnPropertyChanged(); } }
    }

    // Set by the window: check boxes in multi-select mode, plain text otherwise.
    internal bool MultiSelect { get; set; }
    public Visibility CheckVisibility => MultiSelect ? Visibility.Visible : Visibility.Collapsed;
    public Visibility TextVisibility => MultiSelect ? Visibility.Collapsed : Visibility.Visible;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>
/// A named subset of the items, shown in the dropdown above the list
/// (for sheets: "All Sheets", each print sheet set and each sheet collection).
/// </summary>
public sealed class PickGroup
{
    public PickGroup(string name, IEnumerable<object>? members)
    {
        Name = name;
        Members = members is null ? null : new HashSet<object>(members);
    }

    public string Name { get; }

    /// <summary>Values of the items in the group; null means every item.</summary>
    public HashSet<object>? Members { get; }

    public bool Contains(PickItem item) => Members is null || Members.Contains(item.Value);
}

/// <summary>
/// Searchable list for picking one item, or checking several. In multi-select
/// mode the result is the checked items of the group shown in the dropdown.
/// </summary>
public partial class ListPickerWindow : Window
{
    private readonly List<PickItem> _items;
    private readonly bool _multiSelect;
    private readonly ObservableCollection<PickItem> _visible = new();
    private readonly string _noun;

    public ListPickerWindow(
        string title,
        string heading,
        string hint,
        IEnumerable<PickItem> items,
        bool multiSelect,
        string acceptText,
        string noun = "items",
        IList<PickGroup>? groups = null,
        string groupLabel = "Show:")
    {
        InitializeComponent();

        Title = title;
        HeadingText.Text = heading;
        HintText.Text = hint;
        HintText.Visibility = string.IsNullOrEmpty(hint) ? Visibility.Collapsed : Visibility.Visible;
        AcceptButton.Content = acceptText;
        _noun = noun;

        _multiSelect = multiSelect;
        _items = items.ToList();
        foreach (var item in _items)
        {
            item.MultiSelect = multiSelect;
            item.PropertyChanged += (_, _) => UpdateCount();
        }

        CheckButtons.Visibility = multiSelect ? Visibility.Visible : Visibility.Collapsed;
        ItemsList.SelectionMode = SelectionMode.Single;
        ItemsList.ItemsSource = _visible;

        if (groups is { Count: > 1 })
        {
            GroupRow.Visibility = Visibility.Visible;
            GroupLabel.Text = groupLabel;
            GroupCombo.ItemsSource = groups;
        }
        else
        {
            GroupCombo.ItemsSource = groups ?? new List<PickGroup> { new("All", null) };
        }
        GroupCombo.SelectedIndex = 0;   // triggers Refresh()

        Loaded += (_, _) =>
        {
            if (!_multiSelect && ItemsList.Items.Count > 0 && ItemsList.SelectedIndex < 0)
                ItemsList.SelectedIndex = 0;
            SearchBox.Focus();
        };
    }

    /// <summary>The picked item's value in single-select mode.</summary>
    public object? SelectedValue { get; private set; }

    /// <summary>The checked items' values in multi-select mode, in list order.</summary>
    public IReadOnlyList<object> CheckedValues { get; private set; } = Array.Empty<object>();

    private PickGroup? CurrentGroup => GroupCombo.SelectedItem as PickGroup;

    private IEnumerable<PickItem> GroupItems()
    {
        var group = CurrentGroup;
        return group is null ? _items : _items.Where(group.Contains);
    }

    private void Refresh()
    {
        var filter = SearchBox.Text.Trim();
        var selected = ItemsList.SelectedItem;

        _visible.Clear();
        foreach (var item in GroupItems())
        {
            if (filter.Length == 0 || item.Label.Contains(filter, StringComparison.OrdinalIgnoreCase))
                _visible.Add(item);
        }

        if (!_multiSelect)
        {
            if (selected is PickItem p && _visible.Contains(p))
                ItemsList.SelectedItem = p;
            else if (_visible.Count > 0)
                ItemsList.SelectedIndex = 0;
        }
        UpdateCount();
    }

    private void UpdateCount()
    {
        if (!_multiSelect) return;
        int total = GroupItems().Count();
        int chosen = GroupItems().Count(i => i.IsChecked);
        CountText.Text = $"{chosen} of {total} {_noun} checked";
    }

    private void GroupCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => Refresh();

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => Refresh();

    private void CheckAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _visible) item.IsChecked = true;
    }

    private void CheckNone_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _visible) item.IsChecked = false;
    }

    private void ItemsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!_multiSelect && ItemsList.SelectedItem is PickItem)
            Accept();
    }

    private void ItemsList_KeyDown(object sender, KeyEventArgs e)
    {
        // Space toggles the highlighted row's check box in multi-select mode.
        if (_multiSelect && e.Key == Key.Space && ItemsList.SelectedItem is PickItem item
            && e.OriginalSource is not CheckBox)
        {
            item.IsChecked = !item.IsChecked;
            e.Handled = true;
        }
    }

    private void Accept_Click(object sender, RoutedEventArgs e) => Accept();

    private void Accept()
    {
        if (_multiSelect)
        {
            var values = GroupItems().Where(i => i.IsChecked).Select(i => i.Value).ToList();
            if (values.Count == 0)
            {
                MessageBox.Show(this, $"Check at least one of the {_noun}.", Title,
                                MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            CheckedValues = values;
        }
        else
        {
            if (ItemsList.SelectedItem is not PickItem item)
            {
                MessageBox.Show(this, "Select an item from the list.", Title,
                                MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            SelectedValue = item.Value;
        }

        DialogResult = true;
    }
}
