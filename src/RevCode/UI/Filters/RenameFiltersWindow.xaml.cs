using RevCode.Filters;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace RevCode.UI.Filters;

/// <summary>One filter in Bulk Rename, with its previewed new name.</summary>
public sealed class RenameRow : INotifyPropertyChanged
{
    private bool _isChecked;
    private string _newName;
    private string _status = string.Empty;

    public RenameRow(long id, string oldName)
    {
        Id = id;
        OldName = oldName;
        _newName = oldName;
    }

    public long Id { get; }
    public string OldName { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set { _isChecked = value; Changed(); }
    }

    public string NewName
    {
        get => _newName;
        set { _newName = value; Changed(); }
    }

    public string Status
    {
        get => _status;
        set { _status = value; Changed(); }
    }

    /// <summary>True when the row is ticked and its new name can be used.</summary>
    public bool WillRename { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Changed([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>
/// Bulk Rename: find and replace, prefix and suffix over ticked filter
/// names, with a live preview and checks for duplicate or invalid names.
/// </summary>
public partial class RenameFiltersWindow : Window
{
    private readonly List<RenameRow> _rows;

    internal RenameFiltersWindow(IReadOnlyList<RenameRow> rows)
    {
        InitializeComponent();
        _rows = rows.ToList();
        RowsGrid.ItemsSource = _rows;
        Recompute();
    }

    /// <summary>Filters to rename and their new names, after Rename.</summary>
    public IReadOnlyList<(long Id, string NewName)> Renames { get; private set; } = [];

    private void Input_Changed(object sender, System.Windows.Controls.TextChangedEventArgs e) => Recompute();

    private void Option_Changed(object sender, RoutedEventArgs e) => Recompute();

    private void Search_Changed(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        var text = SearchBox.Text.Trim();
        RowsGrid.ItemsSource = text.Length == 0
            ? _rows
            : _rows.Where(r => r.OldName.Contains(text, StringComparison.OrdinalIgnoreCase)
                               || r.NewName.Contains(text, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private void All_Click(object sender, RoutedEventArgs e) => SetChecked(true);

    private void None_Click(object sender, RoutedEventArgs e) => SetChecked(false);

    private void SetChecked(bool value)
    {
        foreach (var row in RowsGrid.ItemsSource.OfType<RenameRow>()) row.IsChecked = value;
        Recompute();
    }

    private void Recompute()
    {
        if (_rows is null || FindBox is null) return;  // during InitializeComponent

        var find = FindBox.Text;
        var replace = ReplaceBox.Text;
        var prefix = PrefixBox.Text;
        var suffix = SuffixBox.Text;
        var comparison = MatchCaseCheck.IsChecked == true ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

        foreach (var row in _rows)
        {
            if (!row.IsChecked)
            {
                row.NewName = row.OldName;
                continue;
            }
            var name = find.Length > 0 ? row.OldName.Replace(find, replace, comparison) : row.OldName;
            row.NewName = (prefix + name + suffix).Trim();
        }

        // Final names of every filter, to find duplicates (Revit compares names without case).
        var finalNames = _rows.GroupBy(r => r.NewName, StringComparer.OrdinalIgnoreCase)
                              .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

        int ready = 0, problems = 0;
        foreach (var row in _rows)
        {
            row.WillRename = false;
            if (!row.IsChecked)
            {
                row.Status = string.Empty;
                continue;
            }
            if (row.NewName == row.OldName)
            {
                row.Status = "Unchanged";
                continue;
            }
            var problem = FilterTools.NameProblem(row.NewName)
                          ?? (finalNames[row.NewName] > 1 ? "Duplicate name" : null);
            if (problem is not null)
            {
                row.Status = problem;
                problems++;
                continue;
            }
            row.Status = "Will be renamed";
            row.WillRename = true;
            ready++;
        }

        CountText.Text = problems == 0
            ? $"{ready} to rename."
            : $"{ready} to rename, {problems} with a problem (fix them or untick them).";
        RenameButton.IsEnabled = ready > 0 && problems == 0;
    }

    private void Rename_Click(object sender, RoutedEventArgs e)
    {
        Recompute();
        if (!RenameButton.IsEnabled) return;
        Renames = _rows.Where(r => r.WillRename).Select(r => (r.Id, r.NewName)).ToList();
        DialogResult = true;
    }
}
