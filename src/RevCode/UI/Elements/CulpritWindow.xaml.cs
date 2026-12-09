using RevCode.Elements;
using System.Runtime.InteropServices;
using System.Windows;

namespace RevCode.UI.Elements;

/// <summary>Shows who created, owns and last changed one element.</summary>
public partial class CulpritWindow : Window
{
    private readonly CulpritInfo _info;

    internal CulpritWindow(CulpritInfo info)
    {
        InitializeComponent();
        _info = info;

        ElementText.Text = info.ElementLabel;
        ModelText.Text = info.LinkedFile != null
            ? $"In linked model {info.LinkedFile}"
            : $"In this model ({info.ModelName})";

        CreatedByText.Text = info.CreatedBy;
        OwnerText.Text = info.CurrentOwner;
        ElementIdText.Text = info.ElementId.ToString();
        LastChangedText.Text = info.LastChangedBy;

        if (info.LinkedFile != null)
        {
            LinkedFileText.Text = info.LinkInstance != null && info.LinkInstance != info.LinkedFile
                ? $"{info.LinkedFile}\n(link instance: {info.LinkInstance})"
                : info.LinkedFile;
            NoteText.Text = "The element ID is the ID inside the linked file. Ownership comes from the copy " +
                            "of the link Revit has loaded, so it may be out of date: reload the link to refresh it.";
            NoteText.Visibility = Visibility.Visible;
        }
        else
        {
            LinkedFileLabel.Visibility = Visibility.Collapsed;
            LinkedFileText.Visibility = Visibility.Collapsed;
        }

        if (info.Workset != null)
        {
            WorksetText.Text = info.Workset;
        }
        else
        {
            WorksetLabel.Visibility = Visibility.Collapsed;
            WorksetText.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>True when the user asked to pick another element.</summary>
    public bool PickAnother { get; private set; }

    private void PickAnother_Click(object sender, RoutedEventArgs e)
    {
        PickAnother = true;
        DialogResult = true;
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(_info.ToText());
        }
        catch (ExternalException ex)
        {
            MessageBox.Show(this, "Could not write to the clipboard:\n" + ex.Message, Title,
                            MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
