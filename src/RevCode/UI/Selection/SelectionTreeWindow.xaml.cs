using System.Windows;

namespace RevCode.UI.Selection;

/// <summary>
/// A tree of the elements to choose from, grouped by the command (category ▸
/// family ▸ type, parameter ▸ value, or warning). The ticked elements become
/// the selection. An element can sit in more than one group (parameters,
/// warnings); it is selected when it is ticked in any of them.
/// </summary>
public partial class SelectionTreeWindow : Window
{
    private readonly List<SelectionNode> _roots;

    public SelectionTreeWindow(string title, string heading, string hint, IList<SelectionNode> roots,
                               bool startUnticked = false, bool zoom = false)
    {
        InitializeComponent();
        Title = title;
        HeadingText.Text = heading;
        HintText.Text = hint;
        _roots = roots.ToList();
        ZoomBox.IsChecked = zoom;

        if (startUnticked)
            foreach (var root in _roots) root.IsChecked = false;
        if (_roots.Count == 1) _roots[0].IsExpanded = true;

        Tree.ItemsSource = _roots;
        UpdateCount();
        Loaded += (_, _) => SearchBox.Focus();
    }

    /// <summary>The ticked elements, once the window closes with Select.</summary>
    public IReadOnlyList<long> CheckedIds { get; private set; } = Array.Empty<long>();

    public bool ZoomToResult => ZoomBox.IsChecked == true;

    private IEnumerable<SelectionNode> AllNodes => _roots.SelectMany(r => r.Descendants());

    private List<long> Ticked() => AllNodes
        .Where(n => n.IsLeaf && n.IsChecked == true)
        .SelectMany(n => n.ElementIds)
        .Distinct()
        .ToList();

    private void UpdateCount()
    {
        var total = _roots.SelectMany(r => r.ElementIds).Distinct().Count();
        var ticked = Ticked().Count;
        CountText.Text = $"{ticked} of {total} element(s) ticked";
        AcceptButton.IsEnabled = ticked > 0;
    }

    private void Node_Click(object sender, RoutedEventArgs e) => UpdateCount();

    private void SearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        var text = SearchBox.Text.Trim();
        foreach (var root in _roots) ApplySearch(root, text, ancestorMatches: false);
    }

    /// <summary>A row stays visible if it, a row above it or a row below it matches.</summary>
    private static bool ApplySearch(SelectionNode node, string text, bool ancestorMatches)
    {
        var matches = text.Length == 0 || node.Label.Contains(text, StringComparison.OrdinalIgnoreCase);
        var anyChild = false;
        foreach (var child in node.Children)
            anyChild |= ApplySearch(child, text, ancestorMatches || matches);

        var visible = ancestorMatches || matches || anyChild;
        node.IsVisible = visible;
        if (text.Length > 0 && anyChild) node.IsExpanded = true;
        return matches || anyChild;
    }

    private void ExpandAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var node in AllNodes.Where(n => !n.IsLeaf)) node.IsExpanded = true;
    }

    private void CollapseAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var node in AllNodes.Where(n => !n.IsLeaf)) node.IsExpanded = false;
    }

    private void CheckAll_Click(object sender, RoutedEventArgs e) => SetShown(true);

    private void CheckNone_Click(object sender, RoutedEventArgs e) => SetShown(false);

    /// <summary>Ticks or unticks the rows the search leaves visible.</summary>
    private void SetShown(bool value)
    {
        foreach (var leaf in AllNodes.Where(n => n.IsLeaf && n.IsVisible && AncestorsVisible(n)))
            leaf.IsChecked = value;
        UpdateCount();
    }

    private static bool AncestorsVisible(SelectionNode node)
    {
        for (var p = node.Parent; p is not null; p = p.Parent)
            if (!p.IsVisible) return false;
        return true;
    }

    private void Invert_Click(object sender, RoutedEventArgs e)
    {
        foreach (var leaf in AllNodes.Where(n => n.IsLeaf).ToList())
            leaf.IsChecked = leaf.IsChecked != true;
        UpdateCount();
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        CheckedIds = Ticked();
        if (CheckedIds.Count == 0) return;
        DialogResult = true;
    }
}
