using RevitColor = Autodesk.Revit.DB.Color;

namespace RevCode.Filters;

/// <summary>How a parameter's value is entered and compared.</summary>
public enum QuickParamKind
{
    /// <summary>No rule: whole categories.</summary>
    None,
    Text,
    Number,
    Integer,
    YesNo,
    ElementRef,
}

/// <summary>A parameter offered by Quick Filters.</summary>
public sealed record QuickParam(long Id, string Name, QuickParamKind Kind)
{
    public static QuickParam NoRule { get; } = new(0, "(No rule: all elements of these categories)", QuickParamKind.None);

    public override string ToString() => Name;
}

/// <summary>Rule conditions.</summary>
public enum QuickOp
{
    Equals,
    NotEquals,
    Greater,
    GreaterOrEqual,
    Less,
    LessOrEqual,
    Contains,
    NotContains,
    BeginsWith,
    NotBeginsWith,
    EndsWith,
    NotEndsWith,
    HasValue,
    HasNoValue,
}

/// <summary>A condition in the Condition list.</summary>
public sealed record QuickOperator(QuickOp Op, string Label);

/// <summary>What the user asked Quick Filters to do.</summary>
public enum QuickAction
{
    Select,
    Isolate,
    Colour,
    Save,
    RemoveTemporary,
}

/// <summary>The categories, rule and action chosen in Quick Filters.</summary>
public sealed record QuickRequest(
    QuickAction Action,
    IReadOnlyList<long> CategoryIds,
    QuickParam Parameter,
    QuickOp Op,
    string Value,
    RevitColor Color,
    string SaveName,
    bool ApplyToView);

/// <summary>What Quick Filters needs from the model while its window is open.</summary>
public interface IQuickFilterSource
{
    /// <summary>Parameters that can be filtered on for all of these categories.</summary>
    IReadOnlyList<QuickParam> Parameters(IReadOnlyList<long> categoryIds);

    /// <summary>Values the parameter has on elements of these categories in the active view.</summary>
    IReadOnlyList<string> Values(IReadOnlyList<long> categoryIds, QuickParam parameter);

    /// <summary>Why the request can't be carried out, or null when it can.</summary>
    string? Validate(QuickRequest request);
}

/// <summary>The conditions offered for each kind of parameter.</summary>
public static class QuickOps
{
    private static readonly QuickOperator[] TextOps =
    [
        new(QuickOp.Equals, "equals"),
        new(QuickOp.NotEquals, "does not equal"),
        new(QuickOp.Contains, "contains"),
        new(QuickOp.NotContains, "does not contain"),
        new(QuickOp.BeginsWith, "begins with"),
        new(QuickOp.NotBeginsWith, "does not begin with"),
        new(QuickOp.EndsWith, "ends with"),
        new(QuickOp.NotEndsWith, "does not end with"),
        new(QuickOp.HasValue, "has a value"),
        new(QuickOp.HasNoValue, "has no value"),
    ];

    private static readonly QuickOperator[] NumberOps =
    [
        new(QuickOp.Equals, "equals"),
        new(QuickOp.NotEquals, "does not equal"),
        new(QuickOp.Greater, "is greater than"),
        new(QuickOp.GreaterOrEqual, "is greater than or equal to"),
        new(QuickOp.Less, "is less than"),
        new(QuickOp.LessOrEqual, "is less than or equal to"),
        new(QuickOp.HasValue, "has a value"),
        new(QuickOp.HasNoValue, "has no value"),
    ];

    private static readonly QuickOperator[] YesNoOps =
    [
        new(QuickOp.Equals, "equals"),
        new(QuickOp.NotEquals, "does not equal"),
    ];

    private static readonly QuickOperator[] RefOps =
    [
        new(QuickOp.Equals, "equals"),
        new(QuickOp.NotEquals, "does not equal"),
        new(QuickOp.HasValue, "has a value"),
        new(QuickOp.HasNoValue, "has no value"),
    ];

    public static IReadOnlyList<QuickOperator> For(QuickParamKind kind) => kind switch
    {
        QuickParamKind.None => [],
        QuickParamKind.Text => TextOps,
        QuickParamKind.Number or QuickParamKind.Integer => NumberOps,
        QuickParamKind.YesNo => YesNoOps,
        _ => RefOps,
    };
}
