using AwA.Arc;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Issue24Primitives;

[Collection("ArcTheme")]
public sealed class RecordEditorTests
{
    private sealed class InvoiceHeader
    {
        public string Number { get; set; } = "INV-001";
        public string Customer { get; set; } = "Acme Corp";
        public decimal Subtotal { get; set; }
        public decimal GrandTotal { get; set; }
    }

    private sealed class InvoiceLine
    {
        public string Sku { get; set; } = "";
        public decimal Qty { get; set; } = 1m;
        public decimal UnitPrice { get; set; }
        public decimal Amount { get; set; }
    }

    [Fact]
    public async Task RecordEditor_ObjectBinding_CalculatesTotals_TracksDirty_GuardsUnsaved_And_SavesAsync()
    {
        using var host = new ArcTestHost(width: 1024f, height: 760f);

        var headerSchema = new RecordSchemaBuilder<InvoiceHeader>()
            .Field("number", h => h.Number, (h, v) => h.Number = v)
            .Field("customer", h => h.Customer, (h, v) => h.Customer = v)
            .Field("subtotal", h => h.Subtotal, (h, v) => h.Subtotal = v)
            .Field("grandTotal", h => h.GrandTotal, (h, v) => h.GrandTotal = v)
            .Build();

        var lineSchema = new RecordSchemaBuilder<InvoiceLine>()
            .Field("sku", l => l.Sku, (l, v) => l.Sku = v)
            .Field("qty", l => l.Qty, (l, v) => l.Qty = v)
            .Field("unitPrice", l => l.UnitPrice, (l, v) => l.UnitPrice = v)
            .Field("amount", l => l.Amount, (l, v) => l.Amount = v)
            .Build();

        var headerObj = new InvoiceHeader();
        var lineObj = new InvoiceLine { Sku = "P-100", Qty = 2m, UnitPrice = 50m, Amount = 100m };
        var doc = RecordDocument.ForObject(headerObj, headerSchema, [lineObj], lineSchema, id: "inv-1");

        var lineCalc = new CalculatedFieldsEngine()
            .AddRule(CalculatedFieldRule.Decimal("amount", ["qty", "unitPrice"], d => RecordValueConvert.ReadDecimal(d, "qty") * RecordValueConvert.ReadDecimal(d, "unitPrice"), precision: 2));

        bool dirtyNotified = false;
        int prevCalled = 0;
        int insertedCount = 0;
        int duplicatedCount = 0;
        int deletedCount = 0;
        int savedCalls = 0;
        bool failSave = false;
        RecordEditor? editor = null;

        host.Mount(new RecordEditor
        {
            Title = "Invoice",
            Subtitle = "INV-001",
            Document = doc,
            CanNavigatePrev = true,
            LineFactory = () => new ObjectRecordData<InvoiceLine>(new InvoiceLine { Sku = "NEW", Qty = 1m, UnitPrice = 25m }, lineSchema),
            LineCloner = src =>
            {
                var copy = new ObjectRecordData<InvoiceLine>(new InvoiceLine(), lineSchema);
                copy.RestoreSnapshot(src.CreateSnapshot());
                return copy;
            },
            LineCalculations = lineCalc,
            OnRecalculate = d =>
            {
                decimal sub = 0m;
                foreach (var l in d.Lines) sub += RecordValueConvert.ReadDecimal(l, "amount");
                d.Header.SetValue("subtotal", sub);
                d.Header.SetValue("grandTotal", Math.Round(sub * 1.1m, 2, MidpointRounding.AwayFromZero));
            },
            HeaderFields =
            [
                new("number", "Number") { Required = true },
                new("customer", "Customer") { Required = true },
            ],
            DetailColumns =
            [
                new("sku", "SKU") { Required = true, Width = "120px" },
                new("qty", "Qty", RecordFieldType.Number) { Min = 0.01, Width = "90px" },
                new("unitPrice", "Price", RecordFieldType.Money) { Width = "120px" },
                new("amount", "Amount", RecordFieldType.Number) { ReadOnly = true, Width = "100px" },
            ],
            Totals =
            [
                new("subtotal", "Subtotal", d => RecordValueConvert.ReadDecimal(d.Header, "subtotal"), Currency: "CNY"),
                new("grand", "Grand Total", d => RecordValueConvert.ReadDecimal(d.Header, "grandTotal"), Currency: "CNY", IsGrandTotal: true, ShowChineseUppercase: true),
            ],
            OnDirtyChanged = dirty => dirtyNotified = dirty,
            OnLineInserted = (_, _) => insertedCount++,
            OnLineDuplicated = (_, _) => duplicatedCount++,
            OnLineDeleted = (_, _) => deletedCount++,
            OnNavigatePrev = () => prevCalled++,
            OnSaveAsync = async (_, _) =>
            {
                savedCalls++;
                await Task.Yield();
                return failSave
                    ? new RecordSaveResult(false, "Server rejected invoice.")
                    : new RecordSaveResult(true, SavedTimestamp: "12:00:00");
            },
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
        Assert.False(editor!.IsDirty);

        // Insert, duplicate, delete lines
        editor.InsertLine();
        host.Frame();
        Assert.Equal(1, insertedCount);
        Assert.Equal(2, doc.Lines.Count);
        Assert.Equal(25m, RecordValueConvert.ReadDecimal(doc.Lines[1], "amount"));
        Assert.Equal(125m, headerObj.Subtotal);
        Assert.True(editor.IsDirty);
        Assert.True(dirtyNotified);

        editor.DuplicateLine(0);
        host.Frame();
        Assert.Equal(1, duplicatedCount);
        Assert.Equal(3, doc.Lines.Count);
        Assert.Equal(225m, headerObj.Subtotal);

        editor.DeleteLine(2);
        host.Frame();
        Assert.Equal(1, deletedCount);
        Assert.Equal(2, doc.Lines.Count);

        // Unsaved-changes confirmation guard blocks Prev navigation
        host.Click(host.FindBySlot("arc-record-editor-prev")!);
        Assert.True(editor.IsUnsavedPromptOpen);
        Assert.Equal(0, prevCalled);
        Assert.NotNull(host.FindBySlot("arc-record-editor-unsaved-dialog"));

        // Keep editing cancels navigation
        host.Click(host.FindBySlot("arc-record-editor-unsaved-cancel")!);
        Assert.False(editor.IsUnsavedPromptOpen);
        Assert.Equal(0, prevCalled);

        // Async save failure keeps dirty state and surfaces error
        failSave = true;
        Assert.False(await editor.SaveAsync());
        host.Frame();
        Assert.Equal(RecordSaveState.Error, editor.SaveState);
        Assert.True(editor.IsDirty);

        // Save & continue succeeds and fires guarded Prev navigation
        failSave = false;
        editor.RequestNavigatePrev();
        host.Frame();
        Assert.True(await editor.ConfirmSaveAndContinueAsync());
        host.Frame();
        Assert.Equal(RecordSaveState.Saved, editor.SaveState);
        Assert.False(editor.IsDirty);
        Assert.Equal(1, prevCalled);
        Assert.Equal(2, savedCalls);
    }

    [Fact]
    public void RecordEditor_DictionaryBinding_ValidationErrorSummary_And_ModeToggle()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        var doc = RecordDocument.ForDictionary(
            header: new Dictionary<string, object?> { ["title"] = "", ["notes"] = "Draft" },
            lines: [new Dictionary<string, object?> { ["item"] = "Widget", ["qty"] = -2 }]);

        RecordEditor? editor = null;
        host.Mount(new RecordEditor
        {
            Title = "Order",
            Document = doc,
            DefaultMode = RecordEditorMode.Create,
            HeaderFields = [new("title", "Title") { Required = true }],
            DetailColumns =
            [
                new("item", "Item") { Required = true },
                new("qty", "Qty", RecordFieldType.Number) { Min = 1 },
            ],
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var errors = editor!.Validate();
        host.Frame();
        Assert.Equal(2, errors.Count);
        Assert.NotNull(host.FindBySlot("arc-record-editor-error-summary"));
        Assert.True(editor.FocusError(errors[0]));

        // Toggle Create -> View mode
        host.Click(host.FindBySlot("arc-record-editor-mode-toggle")!);
        Assert.Equal("view", host.FindBySlot("arc-record-editor")!.GetAttribute("data-mode"));
    }

    [Fact]
    public async Task RecordEditor_HeaderAndDetailRowContextRules_ClearWhenHidden_DisabledVsReadOnly_StaleErrors_And_FocusOnSave()
    {
        using var host = new ArcTestHost(width: 1120f, height: 780f);
        var doc = RecordDocument.ForDictionary(
            header: new Dictionary<string, object?>
            {
                ["orderType"] = "standard",
                ["poNumber"] = "",
                ["rushFeeCode"] = "RUSH-9",
                ["approvalNote"] = "Locked note",
                ["taxRegion"] = "US",
            },
            lines:
            [
                new Dictionary<string, object?> { ["kind"] = "product", ["sku"] = "SKU-1", ["discountReason"] = "Promo", ["warehouse"] = "W1" },
                new Dictionary<string, object?> { ["kind"] = "service", ["sku"] = "SRV-1", ["discountReason"] = "VIP", ["warehouse"] = "W2" },
            ]);

        RecordEditor? editor = null;
        RecordFieldContext? capturedHeaderTemplateCtx = null;
        RecordDetailCellContext? capturedDetailTemplateCtx = null;
        IReadOnlyList<FieldRuleDiagnostic>? capturedDiagnostics = null;

        host.Mount(new RecordEditor
        {
            Title = "Conditional Sales Order",
            Document = doc,
            HeaderFields =
            [
                new("orderType", "Order Type", RecordFieldType.Select)
                {
                    Options = [new("standard", "Standard"), new("enterprise", "Enterprise"), new("locked", "Locked")],
                },
                new("poNumber", "PO Number")
                {
                    Rules =
                    [
                        FieldConditionalRule.RequiredWhen(FieldCondition.EqualTo("orderType", "enterprise")),
                    ],
                },
                new("rushFeeCode", "Rush Fee Code")
                {
                    ClearWhenHidden = true,
                    Rules =
                    [
                        FieldConditionalRule.VisibleWhen(FieldCondition.EqualTo("orderType", "enterprise"), clearWhenHidden: true),
                    ],
                },
                new("approvalNote", "Approval Note")
                {
                    Rules =
                    [
                        FieldConditionalRule.ReadOnlyWhen(FieldCondition.EqualTo("orderType", "locked")),
                    ],
                    CustomTemplate = ctx =>
                    {
                        capturedHeaderTemplateCtx = ctx;
                        return new AwAUI.UI.Input
                        {
                            Value = RecordValueConvert.ToDisplayString(ctx.Header.GetValue("approvalNote")),
                            ReadOnly = ctx.IsReadOnly,
                            Disabled = ctx.IsDisabled,
                        };
                    },
                },
                new("taxRegion", "Tax Region")
                {
                    Rules =
                    [
                        FieldConditionalRule.DisabledWhen(FieldCondition.EqualTo("orderType", "locked")),
                    ],
                },
            ],
            DetailColumns =
            [
                new("kind", "Kind", RecordFieldType.Select)
                {
                    Options = [new("product", "Product"), new("service", "Service")],
                    Width = "120px",
                },
                new("sku", "SKU") { Required = true, Width = "110px" },
                // Row-context rule referencing BOTH current row (row.kind) AND header (header.orderType) AND $lineIndex
                new("discountReason", "Discount Reason")
                {
                    ClearWhenHidden = true,
                    Rules =
                    [
                        FieldConditionalRule.VisibleWhen(
                            FieldConditionGroup.All(
                                FieldCondition.EqualTo("row.kind", "product"),
                                FieldCondition.NotEqualTo("header.orderType", "locked")),
                            clearWhenHidden: true),
                        FieldConditionalRule.RequiredWhen(
                            FieldConditionGroup.All(
                                FieldCondition.EqualTo("header.orderType", "enterprise"),
                                FieldCondition.EqualTo("$lineIndex", "0"))),
                    ],
                },
                new("warehouse", "Warehouse")
                {
                    Rules =
                    [
                        FieldConditionalRule.DisabledWhen(FieldCondition.EqualTo("row.kind", "service")),
                        FieldConditionalRule.ReadOnlyWhen(FieldCondition.GreaterThan("$lineIndex", "0")),
                    ],
                    CustomTemplate = ctx =>
                    {
                        if (ctx.LineIndex == 1) capturedDetailTemplateCtx = ctx;
                        return new AwAUI.UI.Input
                        {
                            Value = RecordValueConvert.ToDisplayString(ctx.Line.GetValue("warehouse")),
                            ReadOnly = ctx.IsReadOnly,
                            Disabled = ctx.IsDisabled,
                        };
                    },
                },
            ],
            OnRuleDiagnosticsChanged = d => capturedDiagnostics = d,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.Empty(editor!.RuleDiagnostics);
        Assert.NotNull(capturedHeaderTemplateCtx);
        Assert.NotNull(capturedDetailTemplateCtx);

        // Initial row-context evaluation:
        // Row 0 (product, index 0): discountReason visible & optional; warehouse enabled & editable
        // Row 1 (service, index 1): discountReason hidden (row.kind != product); warehouse disabled & readonly ($lineIndex > 0)
        Assert.True(editor.GetDetailFieldState(0, "discountReason").Visible);
        Assert.False(editor.GetDetailFieldState(0, "discountReason").Required);
        Assert.True(editor.GetDetailFieldState(0, "warehouse").IsEditable);

        Assert.False(editor.GetDetailFieldState(1, "discountReason").Visible);
        Assert.False(editor.GetDetailFieldState(1, "warehouse").Enabled);
        Assert.True(editor.GetDetailFieldState(1, "warehouse").ReadOnly);
        Assert.True(capturedDetailTemplateCtx!.IsDisabled);
        Assert.True(capturedDetailTemplateCtx.IsReadOnly);

        // Switch header orderType -> enterprise:
        // - poNumber becomes required
        // - rushFeeCode becomes visible
        // - row 0 discountReason becomes required ($lineIndex == 0 && header.orderType == enterprise)
        editor.SetHeaderValue("orderType", "enterprise");
        editor.SetLineValue(0, "discountReason", "");
        host.Frame();

        Assert.True(editor.GetHeaderFieldState("poNumber").Required);
        Assert.True(editor.GetHeaderFieldState("rushFeeCode").Visible);
        Assert.True(editor.GetDetailFieldState(0, "discountReason").Required);

        // SaveAsync fails validation -> reports errors on poNumber & row 0 discountReason, and focuses first error (poNumber)
        Assert.False(await editor.SaveAsync());
        host.Frame();
        Assert.Contains(editor.Errors, e => e.FieldKey == "poNumber");
        Assert.Contains(editor.Errors, e => e.LineIndex == 0 && e.ColumnKey == "discountReason");
        Assert.NotNull(host.Focused);
        Assert.Equal("header:poNumber", host.Focused!.GetAttribute("data-focus-key"));

        // Switch header orderType back to standard -> poNumber stops being required, rushFeeCode hides & clears (ClearWhenHidden),
        // row 0 discountReason stops being required -> stale validation errors clear automatically!
        editor.SetHeaderValue("rushFeeCode", "TEMP-123");
        editor.SetHeaderValue("orderType", "standard");
        host.Frame();

        Assert.False(editor.GetHeaderFieldState("poNumber").Required);
        Assert.False(editor.GetHeaderFieldState("rushFeeCode").Visible);
        Assert.Null(doc.Header.GetValue("rushFeeCode"));
        Assert.Empty(editor.Errors);

        // Switch row 0 kind -> service: row 0 discountReason becomes hidden & cleared via ClearWhenHidden
        editor.SetLineValue(0, "discountReason", "Seasonal");
        editor.SetLineValue(0, "kind", "service");
        host.Frame();
        Assert.False(editor.GetDetailFieldState(0, "discountReason").Visible);
        Assert.Null(doc.Lines[0].GetValue("discountReason"));

        // Switch header orderType -> locked: approvalNote is ReadOnly (template sees IsReadOnly=true), taxRegion is Disabled; neither editable
        editor.SetHeaderValue("orderType", "locked");
        host.Frame();
        Assert.True(editor.GetHeaderFieldState("approvalNote").ReadOnly);
        Assert.True(editor.GetHeaderFieldState("approvalNote").Enabled);
        Assert.False(editor.GetHeaderFieldState("taxRegion").Enabled);
        Assert.True(capturedHeaderTemplateCtx!.IsReadOnly);
        Assert.False(capturedHeaderTemplateCtx.IsDisabled);

        editor.SetHeaderValue("approvalNote", "Should not change");
        editor.SetHeaderValue("taxRegion", "XX");
        Assert.Equal("Locked note", doc.Header.GetValue("approvalNote"));
        Assert.Equal("US", doc.Header.GetValue("taxRegion"));
        Assert.True(capturedDiagnostics is null || capturedDiagnostics.Count == 0);
    }

    [Fact]
    public void RecordEditor_ReportsCycleAndInvalidReferenceDiagnostics_And_ExposesToCustomTemplates()
    {
        using var host = new ArcTestHost(width: 960f, height: 600f);
        var doc = RecordDocument.ForDictionary(
            header: new Dictionary<string, object?> { ["x"] = "1", ["y"] = "2" },
            lines: [new Dictionary<string, object?> { ["colA"] = "ok" }]);

        RecordEditor? editor = null;
        RecordEditorHeaderContext? headerCtx = null;
        RecordEditorDetailContext? detailCtx = null;

        host.Mount(new RecordEditor
        {
            Title = "Diagnostic Record",
            Document = doc,
            HeaderFields =
            [
                new("x", "X") { Rules = [FieldConditionalRule.RequiredWhen(FieldCondition.EqualTo("y", "2"))] },
                new("y", "Y") { Rules = [FieldConditionalRule.RequiredWhen(FieldCondition.EqualTo("x", "1"))] },
            ],
            DetailColumns =
            [
                new("colA", "Col A") { Rules = [FieldConditionalRule.VisibleWhen(FieldCondition.EqualTo("header.missingHeader", "1"))] },
            ],
            HeaderSectionTemplate = ctx =>
            {
                headerCtx = ctx;
                return new AwAUI.UI.Text($"Header states: {ctx.FieldStates.Count}, diags: {ctx.RuleDiagnostics.Count}");
            },
            DetailTemplate = ctx =>
            {
                detailCtx = ctx;
                return new AwAUI.UI.Text($"Detail rows: {ctx.DetailFieldStates.Count}, diags: {ctx.RuleDiagnostics.Count}");
            },
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.Contains(editor!.RuleDiagnostics, d => d.Code == FieldRuleDiagnosticCode.CyclicDependency);
        Assert.Contains(editor.RuleDiagnostics, d => d.Code == FieldRuleDiagnosticCode.InvalidFieldReference && d.ReferencedField == "header.missingHeader");
        Assert.NotNull(headerCtx);
        Assert.Equal(editor.RuleDiagnostics.Count, headerCtx!.RuleDiagnostics.Count);
        Assert.NotNull(detailCtx);
        Assert.Single(detailCtx!.DetailFieldStates);
        Assert.Equal(editor.RuleDiagnostics.Count, detailCtx.RuleDiagnostics.Count);
    }

    [Fact]
    public void RecordEditor_LineCountRule_And_UnaffectedFieldReuseOnEdit()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        var doc = RecordDocument.ForDictionary(
            header: new Dictionary<string, object?> { ["customer"] = "Acme", ["summaryNote"] = "", ["staticCode"] = "ST-1" },
            lines:
            [
                new Dictionary<string, object?> { ["sku"] = "A1", ["note"] = "First" },
                new Dictionary<string, object?> { ["sku"] = "B2", ["note"] = "Second" },
            ]);

        RecordEditor? editor = null;
        host.Mount(new RecordEditor
        {
            Title = "LineCount & Memoization",
            Document = doc,
            HeaderFields =
            [
                new("customer", "Customer"),
                new("summaryNote", "Summary Note")
                {
                    Rules = [FieldConditionalRule.RequiredWhen(FieldCondition.GreaterThanOrEqual("$lineCount", "2"))],
                },
                new("staticCode", "Static Code"),
            ],
            DetailColumns =
            [
                new("sku", "SKU"),
                new("note", "Note"),
            ],
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.True(editor!.GetHeaderFieldState("summaryNote").Required);

        // Capture DOM elements for unaffected header field & unaffected row 1 cell
        Element staticHeaderBefore = host.FindAllBySlot("arc-record-editor-header-field")
            .Single(e => e.GetAttribute("data-field-key") == "staticCode");
        Element row1NoteBefore = host.FindAllBySlot("arc-record-editor-detail-cell")
            .Single(e => e.GetAttribute("data-line-index") == "1" && e.GetAttribute("data-field-key") == "note");

        // Edit row 0 sku -> unaffected header field and unaffected row 1 cell keep exact DOM element instances
        editor.SetLineValue(0, "sku", "A1-UPDATED");
        host.Frame();

        Element staticHeaderAfter = host.FindAllBySlot("arc-record-editor-header-field")
            .Single(e => e.GetAttribute("data-field-key") == "staticCode");
        Element row1NoteAfter = host.FindAllBySlot("arc-record-editor-detail-cell")
            .Single(e => e.GetAttribute("data-line-index") == "1" && e.GetAttribute("data-field-key") == "note");
        Assert.Same(staticHeaderBefore, staticHeaderAfter);
        Assert.Same(row1NoteBefore, row1NoteAfter);

        // Delete one line -> $lineCount drops to 1 -> summaryNote stops being required
        editor.DeleteLine(1);
        host.Frame();
        Assert.False(editor.GetHeaderFieldState("summaryNote").Required);
        Assert.Empty(editor.Validate());
    }
}
