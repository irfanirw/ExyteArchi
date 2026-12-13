using Autodesk.Revit.UI;
using RevCode.Filters;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RevitColor = Autodesk.Revit.DB.Color;

namespace RevCode.UI.Filters;

/// <summary>A category present in the active view, with how many elements it has there.</summary>
public sealed class QuickCategory : INotifyPropertyChanged
{
    private bool _isChecked;

    public QuickCategory(long id, string name, int count, bool isChecked)
    {
        Id = id;
        Name = name;
        Count = count;
        _isChecked = isChecked;
    }

    public long Id { get; }
    public string Name { get; }
    public int Count { get; }
    public string CountText => $"  ({Count})";

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            _isChecked = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>
/// Quick Filters: build a one-rule filter for some categories and select,
/// isolate or colour the matching elements in the active view, or save it
/// as a real filter. The window returns the request; the command carries it out.
/// </summary>
public partial class QuickFilterWindow : Window
{
    private readonly List<QuickCategory> _categories;
    private readonly IQuickFilterSource _source;
    private RevitColor _color = new(255, 128, 0);

    internal QuickFilterWindow(IReadOnlyList<QuickCategory> categories, IQuickFilterSource source, string suggestedName)
    {
        InitializeComponent();
        _categories = categories.ToList();
        _source = source;
        SaveNameBox.Text = suggestedName;

        CategoryList.ItemsSource = _categories;
        ShowColor();
        RefreshParameters();
    }

    /// <summary>What to do, after the window closes with OK.</summary>
    public QuickRequest? Request { get; private set; }

    private List<long> CheckedCategoryIds() => _categories.Where(c => c.IsChecked).Select(c => c.Id).ToList();

    private void CategorySearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        var text = CategorySearch.Text.Trim();
        CategoryList.ItemsSource = text.Length == 0
            ? _categories
            : _categories.Where(c => c.Name.Contains(text, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private void Category_Changed(object sender, RoutedEventArgs e) => RefreshParameters();

    private void RefreshParameters()
    {
        var previous = ParameterCombo.SelectedItem as QuickParam;
        var parameters = new List<QuickParam> { QuickParam.NoRule };
        var ids = CheckedCategoryIds();
        if (ids.Count > 0) parameters.AddRange(_source.Parameters(ids));
        ParameterCombo.ItemsSource = parameters;
        ParameterCombo.SelectedItem = parameters.FirstOrDefault(p => previous is not null && p.Id == previous.Id && p.Kind == previous.Kind)
                                      ?? parameters[0];
    }

    private void ParameterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var parameter = ParameterCombo.SelectedItem as QuickParam ?? QuickParam.NoRule;
        var ops = QuickOps.For(parameter.Kind);
        OperatorCombo.ItemsSource = ops;
        OperatorCombo.SelectedIndex = ops.Count > 0 ? 0 : -1;
        OperatorCombo.IsEnabled = ops.Count > 0;

        var ids = CheckedCategoryIds();
        ValueCombo.ItemsSource = parameter.Kind == QuickParamKind.None || ids.Count == 0
            ? Array.Empty<string>()
            : _source.Values(ids, parameter);
        ValueCombo.Text = string.Empty;
        UpdateValueState();
    }

    private void OperatorCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateValueState();

    private void UpdateValueState()
    {
        var parameter = ParameterCombo.SelectedItem as QuickParam ?? QuickParam.NoRule;
        var op = (OperatorCombo.SelectedItem as QuickOperator)?.Op;
        bool needsValue = parameter.Kind != QuickParamKind.None && op is not (QuickOp.HasValue or QuickOp.HasNoValue);
        ValueCombo.IsEnabled = needsValue;
        ValueHint.Text = parameter.Kind switch
        {
            QuickParamKind.None => "No rule: every element of the ticked categories matches.",
            QuickParamKind.Number => needsValue ? "A number in project units, for example 3000 or 3000 mm." : string.Empty,
            QuickParamKind.Integer => needsValue ? "A whole number." : string.Empty,
            QuickParamKind.YesNo => "Yes or No.",
            QuickParamKind.ElementRef => needsValue ? "Pick one of the values in the list." : string.Empty,
            _ => needsValue ? "Text is matched without regard to case." : string.Empty,
        };
    }

    private void ShowColor()
    {
        ColorButton.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(_color.Red, _color.Green, _color.Blue));
        bool light = _color.Red * 0.299 + _color.Green * 0.587 + _color.Blue * 0.114 > 150;
        ColorButton.Foreground = light ? Brushes.Black : Brushes.White;
        ColorButton.Content = $"RGB {_color.Red}-{_color.Green}-{_color.Blue}";
    }

    private void Color_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ColorSelectionDialog();
        try
        {
            dialog.OriginalColor = _color;
            if (dialog.Show() == ItemSelectionDialogResult.Confirmed)
            {
                var c = dialog.SelectedColor;
                _color = new RevitColor(c.Red, c.Green, c.Blue);
                ShowColor();
            }
        }
        finally
        {
            (dialog as IDisposable)?.Dispose();
        }
    }

    private void Action_Click(object sender, RoutedEventArgs e)
    {
        var action = Enum.Parse<QuickAction>((string)((FrameworkElement)sender).Tag);
        var request = new QuickRequest(
            action,
            CheckedCategoryIds(),
            ParameterCombo.SelectedItem as QuickParam ?? QuickParam.NoRule,
            (OperatorCombo.SelectedItem as QuickOperator)?.Op ?? QuickOp.Equals,
            (ValueCombo.Text ?? string.Empty).Trim(),
            _color,
            SaveNameBox.Text.Trim(),
            ApplyCheck.IsChecked == true);

        var problem = action == QuickAction.RemoveTemporary ? null : _source.Validate(request);
        if (problem is not null)
        {
            ErrorText.Text = problem;
            ErrorText.Visibility = Visibility.Visible;
            return;
        }

        Request = request;
        DialogResult = true;
    }
}
