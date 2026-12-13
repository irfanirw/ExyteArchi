using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Windows;
using System.Windows.Controls;
using ComboBox = System.Windows.Controls.ComboBox;
using Button = System.Windows.Controls.Button;
using System.Windows.Media;
using RevitColor = Autodesk.Revit.DB.Color;

namespace RevCode.UI.Filters;

/// <summary>
/// Edits the common graphic overrides of a filter: line colours and weights,
/// surface and cut fill colours, transparency and halftone. Settings it
/// doesn't show (line patterns, background patterns) are kept.
/// </summary>
public partial class OverridesEditorWindow : Window
{
    private const string NoOverride = "No override";
    private const string SolidFill = "Solid fill";
    private const string KeepPattern = "Keep current";

    private readonly OverrideGraphicSettings _original;
    private readonly ElementId _solidFillId;
    private RevitColor? _lineColor, _surfaceColor, _cutLineColor, _cutColor;

    internal OverridesEditorWindow(OverrideGraphicSettings current, ElementId solidFillId, string target)
    {
        InitializeComponent();
        _original = current;
        _solidFillId = solidFillId;
        TargetText.Text = "For " + target;

        var weights = new List<string> { NoOverride };
        for (int i = 1; i <= 16; i++) weights.Add(i.ToString());
        LineWeightCombo.ItemsSource = weights;
        CutWeightCombo.ItemsSource = weights;

        Load(current);
    }

    /// <summary>The edited overrides after OK.</summary>
    public OverrideGraphicSettings? Result { get; private set; }

    private void Load(OverrideGraphicSettings o)
    {
        _lineColor = o.ProjectionLineColor.IsValid ? o.ProjectionLineColor : null;
        _surfaceColor = o.SurfaceForegroundPatternColor.IsValid ? o.SurfaceForegroundPatternColor : null;
        _cutLineColor = o.CutLineColor.IsValid ? o.CutLineColor : null;
        _cutColor = o.CutForegroundPatternColor.IsValid ? o.CutForegroundPatternColor : null;

        LineWeightCombo.SelectedIndex = WeightIndex(o.ProjectionLineWeight);
        CutWeightCombo.SelectedIndex = WeightIndex(o.CutLineWeight);
        SetPatternChoices(SurfacePatternCombo, o.SurfaceForegroundPatternId);
        SetPatternChoices(CutPatternCombo, o.CutForegroundPatternId);
        TransparencySlider.Value = o.Transparency;
        HalftoneCheck.IsChecked = o.Halftone;
        ShowSwatches();
    }

    private static int WeightIndex(int weight)
        => weight is >= 1 and <= 16 ? weight : 0;

    private void SetPatternChoices(ComboBox combo, ElementId current)
    {
        var choices = new List<string> { NoOverride, SolidFill };
        string selected = NoOverride;
        if (current != ElementId.InvalidElementId)
        {
            if (current == _solidFillId) selected = SolidFill;
            else
            {
                choices.Add(KeepPattern);
                selected = KeepPattern;
            }
        }
        combo.ItemsSource = choices;
        combo.SelectedItem = selected;
    }

    private void ShowSwatches()
    {
        Show(LineColorButton, _lineColor);
        Show(SurfaceColorButton, _surfaceColor);
        Show(CutLineColorButton, _cutLineColor);
        Show(CutColorButton, _cutColor);
    }

    private static void Show(Button button, RevitColor? color)
    {
        if (color is null)
        {
            button.Content = "No colour override";
            button.Background = (Brush)button.FindResource("SurfaceBrush");
            button.Foreground = (Brush)button.FindResource("TextBrush");
            return;
        }
        var brush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(color.Red, color.Green, color.Blue));
        button.Background = brush;
        bool light = color.Red * 0.299 + color.Green * 0.587 + color.Blue * 0.114 > 150;
        button.Foreground = light ? Brushes.Black : Brushes.White;
        button.Content = $"RGB {color.Red}-{color.Green}-{color.Blue}";
    }

    private RevitColor? Get(string slot) => slot switch
    {
        "line" => _lineColor,
        "surface" => _surfaceColor,
        "cutline" => _cutLineColor,
        _ => _cutColor,
    };

    private void Set(string slot, RevitColor? color)
    {
        switch (slot)
        {
            case "line": _lineColor = color; break;
            case "surface": _surfaceColor = color; break;
            case "cutline": _cutLineColor = color; break;
            default: _cutColor = color; break;
        }
        ShowSwatches();
    }

    private void PickColor_Click(object sender, RoutedEventArgs e)
    {
        var slot = (string)((FrameworkElement)sender).Tag;
        var dialog = new ColorSelectionDialog();
        try
        {
            if (Get(slot) is { } current) dialog.OriginalColor = current;
            if (dialog.Show() == ItemSelectionDialogResult.Confirmed)
            {
                var picked = dialog.SelectedColor;
                Set(slot, new RevitColor(picked.Red, picked.Green, picked.Blue));

                // A fill colour shows only with a pattern: default to solid fill.
                if (slot == "surface" && (string)SurfacePatternCombo.SelectedItem == NoOverride && _solidFillId != ElementId.InvalidElementId)
                    SurfacePatternCombo.SelectedItem = SolidFill;
                if (slot == "cut" && (string)CutPatternCombo.SelectedItem == NoOverride && _solidFillId != ElementId.InvalidElementId)
                    CutPatternCombo.SelectedItem = SolidFill;
            }
        }
        finally
        {
            (dialog as IDisposable)?.Dispose();
        }
    }

    private void ClearColor_Click(object sender, RoutedEventArgs e)
        => Set((string)((FrameworkElement)sender).Tag, null);

    private void Transparency_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (TransparencyText is not null) TransparencyText.Text = $"{(int)TransparencySlider.Value}%";
    }

    private void Reset_Click(object sender, RoutedEventArgs e) => Load(new OverrideGraphicSettings());

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        var o = new OverrideGraphicSettings(_original);
        var none = RevitColor.InvalidColorValue;

        o.SetProjectionLineColor(_lineColor ?? none);
        o.SetProjectionLineWeight(LineWeightCombo.SelectedIndex > 0 ? LineWeightCombo.SelectedIndex : OverrideGraphicSettings.InvalidPenNumber);
        o.SetSurfaceForegroundPatternColor(_surfaceColor ?? none);
        o.SetSurfaceForegroundPatternId(PatternId((string)SurfacePatternCombo.SelectedItem, _original.SurfaceForegroundPatternId));
        o.SetCutLineColor(_cutLineColor ?? none);
        o.SetCutLineWeight(CutWeightCombo.SelectedIndex > 0 ? CutWeightCombo.SelectedIndex : OverrideGraphicSettings.InvalidPenNumber);
        o.SetCutForegroundPatternColor(_cutColor ?? none);
        o.SetCutForegroundPatternId(PatternId((string)CutPatternCombo.SelectedItem, _original.CutForegroundPatternId));
        o.SetSurfaceTransparency((int)TransparencySlider.Value);
        o.SetHalftone(HalftoneCheck.IsChecked == true);

        Result = o;
        DialogResult = true;
    }

    private ElementId PatternId(string choice, ElementId current) => choice switch
    {
        SolidFill => _solidFillId,
        KeepPattern => current,
        _ => ElementId.InvalidElementId,
    };
}
