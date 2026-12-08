using RevCode.Sheets;
using System.Data;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace RevCode.UI.Sheets;

/// <summary>
/// Grid of sheets (rows) by instance parameters (columns). Supports copying
/// and pasting rectangular ranges to and from Excel.
/// </summary>
public partial class ParameterGridWindow : Window
{
    private const string SheetColumn = "Sheet";
    private readonly DataTable _table = new("Parameters");
    private readonly int _parameterCount;

    public ParameterGridWindow(IReadOnlyList<string> sheetLabels, IReadOnlyList<TitleblockParameter> parameters)
    {
        InitializeComponent();
        _parameterCount = parameters.Count;

        _table.Columns.Add(SheetColumn, typeof(string));
        AddColumn(SheetColumn, "Sheet", readOnly: true);
        for (int i = 0; i < parameters.Count; i++)
        {
            string column = ColumnName(i);
            _table.Columns.Add(column, typeof(string));
            AddColumn(column, parameters[i].Header, readOnly: false);
        }

        foreach (var label in sheetLabels)
        {
            var row = _table.NewRow();
            row[SheetColumn] = label;
            for (int i = 0; i < parameters.Count; i++)
                row[ColumnName(i)] = string.Empty;
            _table.Rows.Add(row);
        }

        ParameterGrid.ItemsSource = _table.DefaultView;
        SummaryText.Text = $"{sheetLabels.Count} sheet(s), {parameters.Count} parameter(s)";
    }

    /// <summary>Entered values: one array per sheet (input order), one entry per parameter.</summary>
    public IReadOnlyList<string[]> Values { get; private set; } = Array.Empty<string[]>();

    private static string ColumnName(int index) => "P" + index;

    private void AddColumn(string name, string header, bool readOnly)
    {
        var column = new DataGridTextColumn
        {
            Header = header,
            Binding = new Binding("[" + name + "]") { UpdateSourceTrigger = UpdateSourceTrigger.LostFocus },
            IsReadOnly = readOnly,
            SortMemberPath = name,  // remembers which table column this grid column shows
            EditingElementStyle = (Style)FindResource("CellEditor"),
            MinWidth = readOnly ? 180 : 110,
        };
        ParameterGrid.Columns.Add(column);
    }

    private static string TableColumn(DataGridColumn column) => column.SortMemberPath;

    // ── Keyboard: Ctrl+C / Ctrl+V ─────────────────────────────────────────────

    private void ParameterGrid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control)
            return;

        if (e.Key == Key.C)
        {
            if (e.OriginalSource is TextBox)
                return;  // copying text inside a cell being edited
            e.Handled = true;
            CopyCells();
            return;
        }

        if (e.Key != Key.V)
            return;

        string text;
        try
        {
            if (!Clipboard.ContainsText())
            {
                e.Handled = true;
                Alert("The clipboard does not contain text to paste.");
                return;
            }
            text = Clipboard.GetText();
        }
        catch (ExternalException ex)
        {
            e.Handled = true;
            Alert("Could not read the clipboard:\n" + ex.Message);
            return;
        }

        var selected = ParameterGrid.SelectedCells.ToList();
        bool singleLine = text.IndexOfAny(new[] { '\t', '\r', '\n' }) < 0;
        if (e.OriginalSource is TextBox && selected.Count <= 1 && singleLine)
            return;  // plain paste into the cell being edited

        e.Handled = true;

        List<List<string>> rows;
        try
        {
            rows = ClipboardTable.Parse(text);
        }
        catch (FormatException ex)
        {
            Alert("Could not paste clipboard data:\n" + ex.Message);
            return;
        }

        var targets = new List<(DataRowView Row, DataGridColumn Column, string Value)>();
        if (rows.Count == 1 && rows[0].Count == 1 && selected.Count > 1)
        {
            // One copied value fills every selected cell.
            foreach (var cell in selected)
                if (cell.Item is DataRowView row)
                    targets.Add((row, cell.Column, rows[0][0]));
        }
        else
        {
            var current = ParameterGrid.CurrentCell;
            if (!current.IsValid)
            {
                Alert("Select a destination cell before pasting.");
                return;
            }

            int startRow = ParameterGrid.Items.IndexOf(current.Item);
            var columns = ParameterGrid.Columns.OrderBy(c => c.DisplayIndex).ToList();
            int startColumn = current.Column.DisplayIndex;
            if (startRow < 0
                || startRow + rows.Count > ParameterGrid.Items.Count
                || rows.Any(r => startColumn + r.Count > columns.Count))
            {
                Alert("The copied range does not fit in the grid.");
                return;
            }

            for (int r = 0; r < rows.Count; r++)
            {
                var row = (DataRowView)ParameterGrid.Items[startRow + r];
                for (int c = 0; c < rows[r].Count; c++)
                    targets.Add((row, columns[startColumn + c], rows[r][c]));
            }
        }

        if (targets.Any(t => t.Column.IsReadOnly))
        {
            Alert("Cannot paste into the read-only Sheet column.");
            return;
        }

        if (!CommitEdits())
            return;

        foreach (var (row, column, value) in targets)
            row[TableColumn(column)] = value;
    }

    private void CopyCells()
    {
        var selected = ParameterGrid.SelectedCells.ToList();
        if (selected.Count == 0)
        {
            Alert("Select cells to copy.");
            return;
        }

        var values = new Dictionary<(int Row, int Column), string>();
        foreach (var cell in selected)
        {
            if (cell.Item is not DataRowView row) continue;
            int rowIndex = ParameterGrid.Items.IndexOf(row);
            values[(rowIndex, cell.Column.DisplayIndex)] = row[TableColumn(cell.Column)]?.ToString() ?? string.Empty;
        }
        if (values.Count == 0) return;

        int firstRow = values.Keys.Min(k => k.Row), lastRow = values.Keys.Max(k => k.Row);
        int firstCol = values.Keys.Min(k => k.Column), lastCol = values.Keys.Max(k => k.Column);

        var sb = new StringBuilder();
        for (int r = firstRow; r <= lastRow; r++)
        {
            for (int c = firstCol; c <= lastCol; c++)
            {
                if (c > firstCol) sb.Append('\t');
                sb.Append(ClipboardTable.FormatCell(values.TryGetValue((r, c), out var v) ? v : string.Empty));
            }
            sb.Append("\r\n");
        }

        try
        {
            var data = new DataObject();
            data.SetData(DataFormats.UnicodeText, sb.ToString());
            Clipboard.SetDataObject(data, true);
        }
        catch (ExternalException ex)
        {
            Alert("Could not write to the clipboard:\n" + ex.Message);
        }
    }

    private bool CommitEdits()
        => ParameterGrid.CommitEdit(DataGridEditingUnit.Cell, true)
           && ParameterGrid.CommitEdit(DataGridEditingUnit.Row, true);

    private void Alert(string message)
        => MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Information);

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        if (!CommitEdits())
            return;

        Values = _table.Rows.Cast<DataRow>()
            .Select(row => Enumerable.Range(0, _parameterCount)
                .Select(i => row[ColumnName(i)]?.ToString() ?? string.Empty)
                .ToArray())
            .ToList();
        DialogResult = true;
    }
}

/// <summary>Reads and writes Excel's tab-separated clipboard text.</summary>
internal static class ClipboardTable
{
    /// <summary>Parses tab-separated text, including quoted cells with tabs, newlines or quotes.</summary>
    public static List<List<string>> Parse(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var value = new StringBuilder();
        bool quoted = false;
        bool atStart = true;

        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (quoted)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        value.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else
                {
                    value.Append(ch);
                }
            }
            else if (ch == '"' && atStart)
            {
                quoted = true;
            }
            else if (ch is '\t' or '\r' or '\n')
            {
                row.Add(value.ToString());
                value.Clear();
                atStart = true;
                if (ch != '\t')
                {
                    rows.Add(row);
                    row = new List<string>();
                    if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                        i++;
                }
            }
            else
            {
                value.Append(ch);
                atStart = false;
            }
        }

        if (quoted)
            throw new FormatException("The clipboard contains an unterminated quoted cell.");

        // Excel ends a copied range with a line break; anything after the last one is a final row.
        if (row.Count > 0 || value.Length > 0 || rows.Count == 0 || text[^1] == '\t')
        {
            row.Add(value.ToString());
            rows.Add(row);
        }
        return rows;
    }

    /// <summary>Quotes a cell the way Excel does when it holds a quote, tab or line break.</summary>
    public static string FormatCell(string value)
        => value.IndexOfAny(new[] { '"', '\t', '\r', '\n' }) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
}
