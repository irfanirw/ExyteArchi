using Autodesk.Revit.DB;
using RevCode.Filters;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace RevCode.UI.Filters;

/// <summary>One filter in one view: its on/off state, visibility and overrides, and any pending change.</summary>
public sealed class FilterRow : INotifyPropertyChanged
{
    private bool _isOn;
    private bool _isVisible;
    private bool _remove;
    private OverrideGraphicSettings _overrides;
    private bool _overridesChanged;

    internal FilterRow(View view, FilterElement filter, string? locked)
    {
        ViewId = view.Id;
        FilterId = filter.Id;
        ViewName = FilterTools.ViewLabel(view);
        FilterName = $"{filter.Name} ({FilterTools.KindLabel(filter)})";
        Locked = locked;
        OriginalOn = _isOn = FilterTools.IsEnabled(view, filter.Id);
        OriginalVisible = _isVisible = view.GetFilterVisibility(filter.Id);
        OriginalOverrides = _overrides = view.GetFilterOverrides(filter.Id);
    }

    public ElementId ViewId { get; }
    public ElementId FilterId { get; }
    public string ViewName { get; }
    public string FilterName { get; }

    /// <summary>Why this row can't be changed, or null.</summary>
    public string? Locked { get; }
    public bool CanEdit => Locked is null;

    public bool OriginalOn { get; }
    public bool OriginalVisible { get; }
    public OverrideGraphicSettings OriginalOverrides { get; }

    public bool IsOn
    {
        get => _isOn;
        set { _isOn = value; Changed(); Changed(nameof(Status)); }
    }

    public bool IsVisible
    {
        get => _isVisible;
        set { _isVisible = value; Changed(); Changed(nameof(Status)); }
    }

    public OverrideGraphicSettings Overrides
    {
        get => _overrides;
        set
        {
            _overrides = value;
            _overridesChanged = true;
            Changed();
            Changed(nameof(OverridesText));
            Changed(nameof(Status));
        }
    }

    public bool OverridesChanged => _overridesChanged;

    public bool Remove
    {
        get => _remove;
        set { _remove = value; Changed(); Changed(nameof(Status)); }
    }

    public string OverridesText => FilterTools.Describe(_overrides);

    public bool HasChanges => _remove || _overridesChanged || _isOn != OriginalOn || _isVisible != OriginalVisible;

    public string Status => Locked is not null ? "Locked: " + Locked
                          : _remove ? "Will be removed"
                          : HasChanges ? "Changed"
                          : string.Empty;

    public void Revert()
    {
        _remove = false;
        _isOn = OriginalOn;
        _isVisible = OriginalVisible;
        _overrides = OriginalOverrides;
        _overridesChanged = false;
        foreach (var name in new[] { nameof(Remove), nameof(IsOn), nameof(IsVisible), nameof(Overrides), nameof(OverridesText), nameof(Status) })
            Changed(name);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Changed([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>
/// A grid of filter-in-view rows for Find Filters (one view, many filters)
/// and Filter Targets (one filter, many views). Changes are only made when
/// the user clicks Apply Changes.
/// </summary>
public partial class FilterRowsWindow : Window
{
    private readonly IReadOnlyList<FilterRow> _rows;
    private readonly Func<Window, OverrideGraphicSettings, string, OverrideGraphicSettings?> _editOverrides;

    internal FilterRowsWindow(
        string title,
        string heading,
        string hint,
        IReadOnlyList<FilterRow> rows,
        bool showViewColumn,
        bool showFilterColumn,
        Func<Window, OverrideGraphicSettings, string, OverrideGraphicSettings?> editOverrides)
    {
        InitializeComponent();

        Title = title;
        HeadingText.Text = heading;
        HintText.Text = hint;
        _rows = rows;
        _editOverrides = editOverrides;

        ViewColumn.Visibility = showViewColumn ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        FilterColumn.Visibility = showFilterColumn ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        RemoveButton.Content = showViewColumn ? "Remove from Views" : "Remove from View";

        RowsGrid.ItemsSource = rows;
        foreach (var row in rows) row.PropertyChanged += (_, _) => UpdateCount();
        UpdateButtons();
        UpdateCount();
    }

    /// <summary>The rows with something to change, after Apply Changes.</summary>
    public IReadOnlyList<FilterRow> ChangedRows => _rows.Where(r => r.CanEdit && r.HasChanges).ToList();

    private List<FilterRow> SelectedEditable()
        => RowsGrid.SelectedItems.OfType<FilterRow>().Where(r => r.CanEdit).ToList();

    private void RowsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private void UpdateButtons()
    {
        bool any = SelectedEditable().Count > 0;
        EditButton.IsEnabled = any;
        ClearButton.IsEnabled = any;
        RemoveButton.IsEnabled = any;
        RevertButton.IsEnabled = RowsGrid.SelectedItems.Count > 0;
    }

    private void UpdateCount()
    {
        int changed = _rows.Count(r => r.CanEdit && r.HasChanges);
        int locked = _rows.Count(r => !r.CanEdit);
        var text = changed == 0 ? "No changes yet." : changed == 1 ? "1 row changed." : $"{changed} rows changed.";
        if (locked > 0) text += locked == 1 ? " 1 row is locked by its view template." : $" {locked} rows are locked by their view templates.";
        CountText.Text = text;
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        var rows = SelectedEditable();
        if (rows.Count == 0) return;
        var target = rows.Count == 1 ? rows[0].FilterName + " in " + rows[0].ViewName : $"{rows.Count} selected rows";
        var result = _editOverrides(this, rows[0].Overrides, target);
        if (result is null) return;
        foreach (var row in rows) row.Overrides = new OverrideGraphicSettings(result);
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        foreach (var row in SelectedEditable()) row.Overrides = new OverrideGraphicSettings();
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        foreach (var row in SelectedEditable()) row.Remove = true;
    }

    private void Revert_Click(object sender, RoutedEventArgs e)
    {
        foreach (var row in RowsGrid.SelectedItems.OfType<FilterRow>()) row.Revert();
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        RowsGrid.CommitEdit(DataGridEditingUnit.Row, true);
        DialogResult = true;
    }
}
