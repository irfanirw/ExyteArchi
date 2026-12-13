using RevCode.Selection;
using System.Windows;
using System.Windows.Controls;

namespace RevCode.UI.Selection;

/// <summary>The options for Expand Selection; it edits a copy of the saved settings.</summary>
public partial class ExpandSelectionWindow : Window
{
    private readonly (CheckBox Box, ExpandOption Option)[] _boxes;

    internal ExpandSelectionWindow(ExpandSettings settings, bool workshared)
    {
        InitializeComponent();

        _boxes =
        [
            (SameCategoryBox, ExpandOption.SameCategory),
            (SameFamilyBox, ExpandOption.SameFamily),
            (SameTypeBox, ExpandOption.SameType),
            (SameWorksetBox, ExpandOption.SameWorkset),
            (HostBox, ExpandOption.Host),
            (HostedBox, ExpandOption.Hosted),
            (NestedBox, ExpandOption.Nested),
            (SupercomponentBox, ExpandOption.Supercomponent),
            (JoinedBox, ExpandOption.Joined),
            (DependentBox, ExpandOption.Dependent),
            (IntersectsBox, ExpandOption.Intersects),
        ];

        foreach (var (box, option) in _boxes) box.IsChecked = settings.Options.Contains(option);
        if (!workshared)
        {
            SameWorksetBox.IsChecked = false;
            SameWorksetBox.IsEnabled = false;
        }

        (settings.WholeModel ? ModelScope : ViewScope).IsChecked = true;
        (settings.Replace ? ReplaceMode : AddMode).IsChecked = true;
        Result = settings;
    }

    internal ExpandSettings Result { get; private set; }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        var options = _boxes.Where(b => b.Box.IsChecked == true).Select(b => b.Option).ToList();
        if (options.Count == 0)
        {
            MessageBox.Show(this, "Tick at least one way to expand the selection.", Title,
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        Result = new ExpandSettings
        {
            Options = options,
            WholeModel = ModelScope.IsChecked == true,
            Replace = ReplaceMode.IsChecked == true,
        };
        DialogResult = true;
    }
}
