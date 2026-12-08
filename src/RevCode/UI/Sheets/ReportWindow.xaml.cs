using System.Runtime.InteropServices;
using System.Windows;

namespace RevCode.UI.Sheets;

/// <summary>Lists which sheets were updated and why the others were not.</summary>
public partial class ReportWindow : Window
{
    public ReportWindow(string titleblockName, IReadOnlyList<string> updated, IReadOnlyList<string> failed)
    {
        InitializeComponent();

        HeadingText.Text = failed.Count == 0
            ? $"Updated {updated.Count} sheet(s)"
            : $"Updated {updated.Count} sheet(s), {failed.Count} not updated";
        SubText.Text = "Title block: " + titleblockName;

        var lines = new List<string> { $"UPDATED ({updated.Count})" };
        lines.AddRange(updated.Count > 0 ? updated : new[] { "None" });
        lines.Add(string.Empty);
        lines.Add($"NOT UPDATED ({failed.Count})");
        lines.AddRange(failed.Count > 0 ? failed : new[] { "None" });
        ReportText.Text = string.Join(Environment.NewLine, lines);
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(ReportText.Text);
        }
        catch (ExternalException ex)
        {
            MessageBox.Show(this, "Could not write to the clipboard:\n" + ex.Message, Title,
                            MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
