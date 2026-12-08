using Autodesk.Revit.DB;
using System.Globalization;

namespace RevCode.Sheets;

/// <summary>A writable title block instance parameter chosen for editing.</summary>
public sealed record TitleblockParameter(string Name, ElementId Id, StorageType Storage)
{
    /// <summary>Column header in the value grid.</summary>
    public string Header => $"{Name} ({Storage})";

    /// <summary>Label in the parameter picker; the ID keeps same-named parameters apart.</summary>
    public string ChoiceLabel => $"{Name} [{Storage}; ID {Id.Value}]";
}

/// <summary>
/// Sets a title block type, and optionally instance parameter values, on sheets.
/// Each sheet is changed in its own transaction so one failure doesn't stop the rest.
/// </summary>
internal static class TitleblockAssigner
{
    private static readonly StorageType[] SupportedStorage =
    {
        StorageType.String, StorageType.Integer, StorageType.Double, StorageType.ElementId,
    };

    public static string SheetLabel(ViewSheet sheet) => $"{sheet.SheetNumber} - {sheet.Name}";

    public static string SymbolLabel(FamilySymbol symbol) => $"{symbol.FamilyName} : {symbol.Name}";

    public static IList<FamilyInstance> SheetTitleblocks(Document doc, ViewSheet sheet)
        => new FilteredElementCollector(doc)
            .OfCategory(BuiltInCategory.OST_TitleBlocks)
            .WhereElementIsNotElementType()
            .OwnedByView(sheet.Id)
            .OfType<FamilyInstance>()
            .ToList();

    /// <summary>
    /// Places the title block on a temporary sheet to read its writable instance
    /// parameters, then rolls everything back so the model is unchanged.
    /// </summary>
    public static List<TitleblockParameter> GetInstanceParameters(Document doc, FamilySymbol symbol)
    {
        using var transaction = new Transaction(doc, "Inspect title block parameters");
        try
        {
            if (transaction.Start() != TransactionStatus.Started)
                throw new InvalidOperationException("Could not start the parameter inspection transaction.");

            var sheet = ViewSheet.Create(doc, symbol.Id);
            doc.Regenerate();
            var blocks = SheetTitleblocks(doc, sheet);
            if (blocks.Count != 1)
                throw new InvalidOperationException("Could not inspect the selected title block instance.");

            var parameters = new List<TitleblockParameter>();
            foreach (Parameter param in blocks[0].Parameters)
            {
                if (!param.IsReadOnly && SupportedStorage.Contains(param.StorageType))
                    parameters.Add(new TitleblockParameter(param.Definition.Name, param.Id, param.StorageType));
            }
            return parameters;
        }
        finally
        {
            if (transaction.GetStatus() == TransactionStatus.Started)
                transaction.RollBack();
        }
    }

    /// <summary>
    /// Changes (or places) the sheet's title block and sets the non-empty values.
    /// Throws with a readable message if the sheet could not be updated.
    /// </summary>
    public static void UpdateSheet(Document doc, ViewSheet sheet, FamilySymbol symbol,
                                   IReadOnlyList<TitleblockParameter> parameters, IReadOnlyList<string> values)
    {
        if (sheet.IsPlaceholder)
            throw new InvalidOperationException("Placeholder sheets cannot contain title blocks.");

        var blocks = SheetTitleblocks(doc, sheet);
        if (blocks.Count > 1)
            throw new InvalidOperationException("Sheet has multiple title blocks.");

        using var transaction = new Transaction(doc, "Set sheet title block");
        var failures = new FailureCollector();
        var options = transaction.GetFailureHandlingOptions();
        options.SetFailuresPreprocessor(failures);
        options.SetClearAfterRollback(true);
        transaction.SetFailureHandlingOptions(options);

        try
        {
            if (transaction.Start() != TransactionStatus.Started)
                throw new InvalidOperationException("Could not start the transaction.");

            if (!symbol.IsActive)
            {
                symbol.Activate();
                doc.Regenerate();
            }

            FamilyInstance block;
            if (blocks.Count == 1)
            {
                block = blocks[0];
                if (!block.GetTypeId().Equals(symbol.Id))
                {
                    var newId = block.ChangeTypeId(symbol.Id);
                    if (newId != ElementId.InvalidElementId && doc.GetElement(newId) is FamilyInstance replaced)
                        block = replaced;
                }
            }
            else
            {
                block = doc.Create.NewFamilyInstance(XYZ.Zero, symbol, sheet);
            }
            doc.Regenerate();

            for (int i = 0; i < parameters.Count && i < values.Count; i++)
            {
                if (!string.IsNullOrEmpty(values[i]))
                    SetParameter(block, parameters[i], values[i]);
            }

            if (transaction.Commit() != TransactionStatus.Committed)
            {
                throw new InvalidOperationException(failures.Errors.Count > 0
                    ? "Revit rejected the change: " + string.Join(" ", failures.Errors)
                    : "Revit did not commit the transaction.");
            }
        }
        finally
        {
            if (transaction.GetStatus() == TransactionStatus.Started)
                transaction.RollBack();
        }
    }

    private static void SetParameter(Element block, TitleblockParameter spec, string text)
    {
        var param = FindParameter(block, spec);
        if (param is null || param.IsReadOnly || param.StorageType != spec.Storage)
            throw new InvalidOperationException($"Parameter '{spec.Name}' is unavailable or read-only.");

        try
        {
            bool result = spec.Storage switch
            {
                StorageType.String => param.Set(text == "<clear>" ? string.Empty : text),
                StorageType.Integer => param.Set(ParseInteger(text)),
                StorageType.Double => param.SetValueString(text),
                StorageType.ElementId => param.Set(new ElementId(long.Parse(text.Trim(), CultureInfo.InvariantCulture))),
                _ => false,
            };
            if (!result)
                throw new InvalidOperationException("Revit rejected the value.");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Parameter '{spec.Name}': {ex.Message}", ex);
        }
    }

    private static Parameter? FindParameter(Element block, TitleblockParameter spec)
    {
        Parameter? byName = null;
        foreach (Parameter param in block.Parameters)
        {
            if (param.Id.Equals(spec.Id))
                return param;
            if (byName is null && param.StorageType == spec.Storage && param.Definition.Name == spec.Name)
                byName = param;
        }
        return byName;
    }

    /// <summary>Integer values; Yes/No parameters also accept yes/no and true/false.</summary>
    private static int ParseInteger(string text)
    {
        var trimmed = text.Trim();
        if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.CurrentCulture, out int value)
            || int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            return value;

        switch (trimmed.ToLowerInvariant())
        {
            case "yes": case "true": return 1;
            case "no": case "false": return 0;
        }
        throw new FormatException($"'{text}' is not a whole number.");
    }

    /// <summary>
    /// Removes warnings so each sheet doesn't pop up a dialog, and rolls back on
    /// errors while keeping their text for the report.
    /// </summary>
    private sealed class FailureCollector : IFailuresPreprocessor
    {
        public List<string> Errors { get; } = new();

        public FailureProcessingResult PreprocessFailures(FailuresAccessor accessor)
        {
            bool hasErrors = false;
            foreach (var failure in accessor.GetFailureMessages())
            {
                if (failure.GetSeverity() == FailureSeverity.Warning)
                {
                    accessor.DeleteWarning(failure);
                }
                else
                {
                    hasErrors = true;
                    Errors.Add(failure.GetDescriptionText());
                }
            }
            return hasErrors ? FailureProcessingResult.ProceedWithRollBack : FailureProcessingResult.Continue;
        }
    }
}
