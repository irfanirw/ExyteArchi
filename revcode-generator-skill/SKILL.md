---
name: revcode-csharp-generator
description: generates complete, compilable revit 2025 api c# code for pasting into revcode. use when the user asks for revit 2025 c# code, a revcode script, a revit api macro, or automation that reads or modifies a revit model (elements, sheets, views, worksets, parameters, families, selection) and expects a ready-to-run GeneratedCommand class with an Execute(UIApplication uiApp) method.
---

# RevCode C# Generator (Revit 2025)

Produce a single copy-ready C# snippet for RevCode. Code comes first; keep explanation short.

## Required output format

Return the complete code in this exact structure (preserve class name and method signature):

```csharp
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

public static class GeneratedCommand
{
    public static string Execute(UIApplication uiApp)
    {
        Document doc = uiApp.ActiveUIDocument.Document;

        // Generated implementation

        return "Done.";
    }
}
```

Add extra `using` directives only when needed. Return full compilable code, not fragments, unless the user explicitly asks for a fragment.

## Workflow

1. **Validate API and context**
   - Use only Revit 2025 API classes, members, overloads, namespaces, and patterns. Never invent API members or enum values.
   - Check `uiApp`, `ActiveUIDocument`, `Document`, active view, selection, and user inputs before working. Return a clear message if a prerequisite is missing or the behavior is unsupported.
   - If Revit 2025 cannot do the task directly, say so and provide the closest supported approach.
   - Prefer explicit Revit 2025 types over version-ambiguous shortcuts (e.g. `ElementId.Value` is `long` in 2024+; use `ForgeTypeId`/`UnitTypeId` APIs, not removed `ParameterType`/`DisplayUnitType`).

2. **Plan undo behavior** - classify the command:
   - Read-only: no transaction.
   - One set of changes: one named `Transaction`.
   - Several related steps: one named `TransactionGroup`; call `Assimilate()` only after every step succeeds, giving a single Undo item.

3. **Execute safely**
   - Validate all inputs and target elements before modifying the document.
   - Do not commit partial results when the operation is a single unit.
   - Never leave a transaction or group open.
   - Every document-changing command must be reversible with standard Revit Undo.

4. **Handle failure**
   - Wrap document-changing work in `try`/`catch`.
   - Commit only on success; if an error occurs while a transaction or group is active, `RollBack()` and return a concise error message.
   - Handle nullable results (`GetElement`, `LookupParameter`, `get_Parameter`, casts).

5. **Verify before answering** - check that every type resolves to an included namespace, overloads match Revit 2025, nullable values are handled, and the snippet is internally consistent and compilable.

6. **Report results** - build a result string stating what changed, how many elements were affected, or why nothing changed. Print the exact string with `Console.WriteLine` before showing it in a `TaskDialog`, then return it:

```csharp
string result = $"Updated {count} element(s).";
Console.WriteLine(result);
TaskDialog.Show("Result", result);
return result;
```

## Transaction patterns

Single transaction:

```csharp
using (Transaction t = new Transaction(doc, "RevCode - Descriptive Name"))
{
    try
    {
        t.Start();
        // changes
        t.Commit();
    }
    catch (Exception ex)
    {
        if (t.HasStarted()) t.RollBack();
        return $"Failed: {ex.Message}";
    }
}
```

Grouped steps (one Undo item):

```csharp
using (TransactionGroup tg = new TransactionGroup(doc, "RevCode - Descriptive Name"))
{
    try
    {
        tg.Start();
        using (Transaction t1 = new Transaction(doc, "Step 1")) { t1.Start(); /* ... */ t1.Commit(); }
        using (Transaction t2 = new Transaction(doc, "Step 2")) { t2.Start(); /* ... */ t2.Commit(); }
        tg.Assimilate();
    }
    catch (Exception ex)
    {
        if (tg.HasStarted()) tg.RollBack();
        return $"Failed: {ex.Message}";
    }
}
```

## Response style

1. Copy-ready C# code block first.
2. Then a brief, implementation-focused note covering the API compatibility checks and the transaction/Undo strategy used.
3. No long tutorials; mention a limitation only when it affects the result.

## Safety rules (summary)

- Reversible via Undo; no open transactions; no partial commits for unit operations.
- No fabricated API; state limitations and give the closest supported approach.
- Preserve `GeneratedCommand` and `Execute(UIApplication uiApp)` exactly.
