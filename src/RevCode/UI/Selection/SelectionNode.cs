using System.ComponentModel;

namespace RevCode.UI.Selection;

/// <summary>
/// One row of the selection tree: a group (category, family, type, parameter,
/// value or warning) or a single element. A group's tick box is ticked when all
/// of its elements are, empty when none are, and partly filled otherwise.
/// </summary>
public sealed class SelectionNode : INotifyPropertyChanged
{
    private bool? _isChecked = true;
    private bool _isExpanded;
    private bool _isVisible = true;

    /// <summary>A group of other rows.</summary>
    public SelectionNode(string label, IEnumerable<SelectionNode> children, string? detail = null)
    {
        Label = label;
        Detail = detail;
        Children = children.ToList();
        foreach (var child in Children) child.Parent = this;
        ElementIds = Children.SelectMany(c => c.ElementIds).Distinct().ToList();
    }

    /// <summary>A single element.</summary>
    public SelectionNode(string label, long elementId, string? detail = null)
    {
        Label = label;
        Detail = detail;
        Children = new List<SelectionNode>();
        ElementIds = new List<long> { elementId };
    }

    public string Label { get; }
    public string? Detail { get; }
    public List<SelectionNode> Children { get; }
    public SelectionNode? Parent { get; private set; }

    /// <summary>The elements under this row (one for an element row).</summary>
    public List<long> ElementIds { get; }

    public bool IsLeaf => Children.Count == 0;

    public string CountText => IsLeaf
        ? (string.IsNullOrEmpty(Detail) ? "" : "  " + Detail)
        : $"  ({ElementIds.Count}){(string.IsNullOrEmpty(Detail) ? "" : "  " + Detail)}";

    public bool? IsChecked
    {
        get => _isChecked;
        set => SetChecked(value ?? false, updateChildren: true, updateParent: true);
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set { _isExpanded = value; Notify(nameof(IsExpanded)); }
    }

    /// <summary>False when the search text hides this row.</summary>
    public bool IsVisible
    {
        get => _isVisible;
        set { _isVisible = value; Notify(nameof(IsVisible)); }
    }

    private void SetChecked(bool? value, bool updateChildren, bool updateParent)
    {
        if (value == _isChecked) return;
        _isChecked = value;

        if (updateChildren && value.HasValue)
            foreach (var child in Children) child.SetChecked(value, true, false);

        if (updateParent) Parent?.Recompute();
        Notify(nameof(IsChecked));
    }

    private void Recompute()
    {
        bool? state = null;
        for (var i = 0; i < Children.Count; i++)
        {
            var childState = Children[i].IsChecked;
            if (i == 0) state = childState;
            else if (state != childState) { state = null; break; }
        }
        SetChecked(state, false, true);
    }

    /// <summary>Every row in this branch, this one first.</summary>
    public IEnumerable<SelectionNode> Descendants()
    {
        yield return this;
        foreach (var child in Children)
            foreach (var node in child.Descendants())
                yield return node;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
