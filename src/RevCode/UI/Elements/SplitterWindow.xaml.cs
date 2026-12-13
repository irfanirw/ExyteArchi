using RevCode.Elements;
using System.Windows;

namespace RevCode.UI.Elements;

/// <summary>A level the elements can be split at, shown as a tick box.</summary>
public sealed class LevelChoice
{
    public LevelChoice(long id, string name, string detail)
    {
        Id = id;
        Name = name;
        Detail = detail;
    }

    public long Id { get; }
    public string Name { get; }
    public string Detail { get; }
    public bool IsChecked { get; set; }
}

/// <summary>
/// Columns and Walls Splitter options: split by levels, points or reference
/// planes, and the gaps left above and below each cut.
/// </summary>
public partial class SplitterWindow : Window
{
    private readonly IReadOnlyList<LevelChoice> _levels;
    private readonly Func<string, double?> _parseLength;
    private readonly string _plural;

    internal SplitterWindow(
        ISplitKind kind,
        SplitterSettings settings,
        string selectionSummary,
        IReadOnlyList<LevelChoice> levels,
        bool pointsAllowed,
        Func<double, string> formatLength,
        Func<string, double?> parseLength)
    {
        InitializeComponent();

        Settings = settings;
        _levels = levels;
        _parseLength = parseLength;

        _plural = kind.Plural;
        Title = kind.Title;
        TitleText.Text = kind.Title;
        SelectionText.Text = selectionSummary;
        LevelsHint.Text = $"Tick the levels below. Each one cuts every selected {kind.Singular} it passes through.";
        PointsHint.Text = $"Next, click points on the {kind.Plural}, then Finish. Each point cuts the {kind.Singular} it's on, at that height.";
        PlanesHint.Text = "Next, pick horizontal or sloped reference planes (in an elevation or section), then Finish. " +
                          $"Each one cuts every selected {kind.Singular} it passes through.";
        LevelsHeader.Text = $"Levels through the selected {kind.Plural}";
        NoLevelsText.Text = $"No level passes through the selected {kind.Plural}. Choose Points or Reference planes instead.";
        LevelsList.ItemsSource = levels;
        NoLevelsText.Visibility = levels.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        LevelsList.Visibility = levels.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

        PointsRadio.IsEnabled = pointsAllowed;
        if (!pointsAllowed)
            PointsHint.Text = "Open an elevation, section or 3D view to pick points: a plan doesn't show heights.";

        var method = settings.Method;
        if (method == SplitMethod.Points && !pointsAllowed) method = SplitMethod.Levels;
        (method switch
        {
            SplitMethod.Points => PointsRadio,
            SplitMethod.ReferencePlanes => PlanesRadio,
            _ => LevelsRadio,
        }).IsChecked = true;

        UpperGapBox.Text = formatLength(settings.UpperGapFeet);
        LowerGapBox.Text = formatLength(settings.LowerGapFeet);
    }

    internal SplitterSettings Settings { get; }

    /// <summary>Ids of the ticked levels, when splitting by levels.</summary>
    public IReadOnlyList<long> CheckedLevelIds => _levels.Where(l => l.IsChecked).Select(l => l.Id).ToList();

    private SplitMethod SelectedMethod
        => PointsRadio.IsChecked == true ? SplitMethod.Points
         : PlanesRadio.IsChecked == true ? SplitMethod.ReferencePlanes
         : SplitMethod.Levels;

    private void Method_Changed(object sender, RoutedEventArgs e)
    {
        if (LevelsPanel is null || AcceptButton is null) return;  // during InitializeComponent
        var method = SelectedMethod;
        LevelsPanel.Visibility = method == SplitMethod.Levels ? Visibility.Visible : Visibility.Collapsed;
        AcceptButton.Content = method switch
        {
            SplitMethod.Points => "Pick Points",
            SplitMethod.ReferencePlanes => "Pick Planes",
            _ => "Split",
        };
        ErrorText.Visibility = Visibility.Collapsed;
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e) => SetAll(true);

    private void SelectNone_Click(object sender, RoutedEventArgs e) => SetAll(false);

    private void SetAll(bool value)
    {
        foreach (var level in _levels) level.IsChecked = value;
        LevelsList.Items.Refresh();
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        var method = SelectedMethod;
        if (method == SplitMethod.Levels && !_levels.Any(l => l.IsChecked))
        {
            ShowError(_levels.Count == 0
                ? $"No level passes through the selected {_plural}. Choose Points or Reference planes."
                : "Tick at least one level.");
            return;
        }

        var upper = _parseLength(UpperGapBox.Text);
        if (upper is null || upper < 0)
        {
            ShowError("Enter a gap of zero or more above the cut, for example 20 mm.");
            UpperGapBox.Focus();
            UpperGapBox.SelectAll();
            return;
        }

        var lower = _parseLength(LowerGapBox.Text);
        if (lower is null || lower < 0)
        {
            ShowError("Enter a gap of zero or more below the cut, for example 20 mm.");
            LowerGapBox.Focus();
            LowerGapBox.SelectAll();
            return;
        }

        Settings.Method = method;
        Settings.UpperGapFeet = upper.Value;
        Settings.LowerGapFeet = lower.Value;
        DialogResult = true;
    }

    private void ShowError(string text)
    {
        ErrorText.Text = text;
        ErrorText.Visibility = Visibility.Visible;
    }
}
