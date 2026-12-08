using RevCode.ViewTools;
using System.Windows;
using System.Windows.Controls;

namespace RevCode.UI.ViewTools;

/// <summary>
/// Section Box options: which 3D view gets the box, the buffer around the
/// selection, alignment and window tiling. The choices are saved for Quick
/// Section Box.
/// </summary>
public partial class SectionBoxWindow : Window
{
    private readonly HashSet<string> _existingViews;
    private readonly Func<string, double?> _parseLength;

    internal SectionBoxWindow(
        SectionBoxSettings settings,
        string defaultViewName,
        IReadOnlyList<string> existingViewNames,
        string? activeViewName,
        string selectionSummary,
        Func<double, string> formatLength,
        Func<string, double?> parseLength)
    {
        InitializeComponent();

        Settings = settings;
        _parseLength = parseLength;
        _existingViews = new HashSet<string>(existingViewNames, StringComparer.Ordinal);

        SelectionText.Text = selectionSummary;

        UseActiveRadio.Content = activeViewName is null
            ? "Use the active 3D view (the active view isn't a 3D view)"
            : $"Use the active 3D view: {activeViewName}";
        UseActiveRadio.IsEnabled = activeViewName is not null;

        var names = existingViewNames.ToList();
        if (!names.Contains(defaultViewName)) names.Insert(0, defaultViewName);
        ViewCombo.ItemsSource = names;
        ViewCombo.Text = string.IsNullOrWhiteSpace(settings.ViewName) ? defaultViewName : settings.ViewName;

        if (settings.UseActiveView && activeViewName is not null) UseActiveRadio.IsChecked = true;
        else UseNamedRadio.IsChecked = true;

        BufferBox.Text = formatLength(settings.BufferFeet);
        AlignCheck.IsChecked = settings.AlignToSingleItem;
        TileCheck.IsChecked = settings.TileWindows;
        UpdateViewNote();

        Loaded += (_, _) => (UseNamedRadio.IsChecked == true ? (Control)ViewCombo : BufferBox).Focus();
    }

    internal SectionBoxSettings Settings { get; }

    private void Target_Changed(object sender, RoutedEventArgs e)
    {
        if (ViewCombo is null) return;  // during InitializeComponent
        ViewCombo.IsEnabled = UseNamedRadio.IsChecked == true;
        UpdateViewNote();
    }

    private void ViewCombo_TextChanged(object sender, TextChangedEventArgs e) => UpdateViewNote();

    private void ViewCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => Dispatcher.BeginInvoke(new Action(UpdateViewNote));

    private void UpdateViewNote()
    {
        if (ViewNote is null) return;
        if (UseNamedRadio.IsChecked != true)
        {
            ViewNote.Text = "The section box is set on the 3D view you're in.";
            return;
        }

        var name = (ViewCombo.Text ?? string.Empty).Trim();
        if (name.Length == 0)
            ViewNote.Text = "Type a view name.";
        else if (name.IndexOfAny(SectionBoxSettings.ForbiddenNameCharacters.ToCharArray()) >= 0)
            ViewNote.Text = $"View names can't contain any of these characters: {SectionBoxSettings.ForbiddenNameCharacters}";
        else if (_existingViews.Contains(name))
            ViewNote.Text = "Uses this existing 3D view; its visibility settings are kept.";
        else
            ViewNote.Text = "A new 3D view with this name will be created.";
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        bool useActive = UseActiveRadio.IsChecked == true;
        var name = (ViewCombo.Text ?? string.Empty).Trim();
        if (!useActive)
        {
            if (name.Length == 0 || name.IndexOfAny(SectionBoxSettings.ForbiddenNameCharacters.ToCharArray()) >= 0)
            {
                UpdateViewNote();
                ViewCombo.Focus();
                return;
            }
        }

        var buffer = _parseLength(BufferBox.Text);
        if (buffer is null || buffer < 0)
        {
            BufferError.Text = "Enter a length of zero or more, for example 300 mm or 1'.";
            BufferError.Visibility = Visibility.Visible;
            BufferBox.Focus();
            BufferBox.SelectAll();
            return;
        }

        Settings.UseActiveView = useActive;
        if (name.Length > 0) Settings.ViewName = name;
        Settings.BufferFeet = buffer.Value;
        Settings.AlignToSingleItem = AlignCheck.IsChecked == true;
        Settings.TileWindows = TileCheck.IsChecked == true;
        DialogResult = true;
    }
}
