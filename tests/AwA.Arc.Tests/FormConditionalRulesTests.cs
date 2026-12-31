using AwA.Arc;
using AwA.Arc.Pro;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class FormConditionalRulesTests
{
    [Fact]
    public void RuleEngine_EvaluatesAllOperatorsAndNestedAndOrGroups()
    {
        var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["status"] = "Pending",
            ["notes"] = "Urgent VIP shipment",
            ["emptyNote"] = "   ",
            ["region"] = "EU",
            ["amount"] = 250m,
            ["isVip"] = true,
            ["isBlocked"] = false,
            ["shipDate"] = new DateOnly(2026, 5, 10),
        };

        var ctx = new FieldRuleEvaluationContext(
            "target",
            FieldRuleScope.Form,
            k => values.TryGetValue(k, out var v) ? v : null,
            new Dictionary<string, EffectiveFieldState>());

        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.EqualTo("status", "pending"), ctx));
        Assert.False(FieldRuleEngine.EvaluateCondition(FieldCondition.EqualTo("status", "pending", caseSensitive: true), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.NotEqualTo("status", "Approved"), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.Empty("emptyNote"), ctx));
        Assert.False(FieldRuleEngine.EvaluateCondition(FieldCondition.Empty("notes"), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.NotEmpty("notes"), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.Containing("notes", "vip"), ctx));
        Assert.False(FieldRuleEngine.EvaluateCondition(FieldCondition.Containing("notes", "vip", caseSensitive: true), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.InSet("region", "US", "EU", "APAC"), ctx));
        Assert.False(FieldRuleEngine.EvaluateCondition(FieldCondition.InSet("region", "US", "APAC"), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.GreaterThan("amount", "200"), ctx));
        Assert.False(FieldRuleEngine.EvaluateCondition(FieldCondition.GreaterThan("amount", "250"), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.GreaterThanOrEqual("amount", "250"), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.LessThan("amount", "300"), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.LessThanOrEqual("amount", "250"), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.GreaterThan("shipDate", "2026-05-01"), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.True("isVip"), ctx));
        Assert.False(FieldRuleEngine.EvaluateCondition(FieldCondition.True("isBlocked"), ctx));
        Assert.True(FieldRuleEngine.EvaluateCondition(FieldCondition.False("isBlocked"), ctx));

        // Nested (status == "Pending" AND (region IN [US, EU] OR amount > 500)) AND isVip == true
        var nested = new FieldConditionGroup
        {
            Logic = FieldConditionLogic.And,
            Conditions = [FieldCondition.EqualTo("status", "Pending"), FieldCondition.True("isVip")],
            Groups =
            [
                FieldConditionGroup.Any(
                    FieldCondition.InSet("region", "US", "EU"),
                    FieldCondition.GreaterThan("amount", "500")),
            ],
        };
        Assert.True(FieldRuleEngine.EvaluateGroup(nested, ctx));

        values["region"] = "LATAM";
        Assert.False(FieldRuleEngine.EvaluateGroup(nested, ctx));

        values["amount"] = 600m;
        Assert.True(FieldRuleEngine.EvaluateGroup(nested, ctx));
    }

    [Fact]
    public void RuleEngine_ReportsCycles_SelfDependencies_And_InvalidReferences_DeterministicallyWithoutCrashing()
    {
        var schema = new FormSchema
        {
            Title = "Diagnostic Test",
            Fields =
            [
                new FormFieldSchema
                {
                    Key = "a",
                    Label = "A",
                    Rules = [FieldConditionalRule.VisibleWhen(FieldCondition.EqualTo("b", "1"), id: "rule-ab")],
                },
                new FormFieldSchema
                {
                    Key = "b",
                    Label = "B",
                    Rules = [FieldConditionalRule.VisibleWhen(FieldCondition.EqualTo("a", "1"), id: "rule-ba")],
                },
                new FormFieldSchema
                {
                    Key = "selfField",
                    Label = "Self",
                    Rules = [FieldConditionalRule.RequiredWhen(FieldCondition.NotEmpty("selfField"), id: "rule-self")],
                },
                new FormFieldSchema
                {
                    Key = "badRef",
                    Label = "Bad Ref",
                    Rules =
                    [
                        FieldConditionalRule.RequiredWhen(FieldCondition.EqualTo("doesNotExist", "x"), id: "rule-missing"),
                        FieldConditionalRule.ReadOnlyWhen(FieldCondition.EqualTo("row.qty", "1"), id: "rule-bad-scope"),
                        FieldConditionalRule.DisabledWhen(FieldCondition.EqualTo("", "1"), id: "rule-empty"),
                    ],
                },
                new FormFieldSchema
                {
                    Key = "downstream",
                    Label = "Downstream",
                    Rules = [FieldConditionalRule.RequiredWhen(FieldCondition.NotEmpty("root"), id: "rule-order")],
                },
                new FormFieldSchema
                {
                    Key = "root",
                    Label = "Root",
                },
            ],
        };

        var eval = schema.EvaluateFieldStates(new Dictionary<string, string?> { ["root"] = "ok" });

        // Deterministic evaluation order puts "root" before "downstream" even though "downstream" was declared first
        int rootIdx = -1;
        int downIdx = -1;
        for (int i = 0; i < eval.EvaluationOrder.Count; i++)
        {
            if (eval.EvaluationOrder[i] == "root") rootIdx = i;
            if (eval.EvaluationOrder[i] == "downstream") downIdx = i;
        }
        Assert.True(rootIdx >= 0 && downIdx > rootIdx);
        Assert.True(eval.GetState("downstream").Required);

        // Structured diagnostics reported cleanly with no crash or infinite loop
        Assert.Contains(eval.Diagnostics, d => d.Code == FieldRuleDiagnosticCode.CyclicDependency && d.CyclePath is { Count: >= 3 });
        Assert.Contains(eval.Diagnostics, d => d.Code == FieldRuleDiagnosticCode.SelfDependency && d.FieldKey == "selfField" && d.RuleId == "rule-self");
        Assert.Contains(eval.Diagnostics, d => d.Code == FieldRuleDiagnosticCode.InvalidFieldReference && d.FieldKey == "badRef" && d.ReferencedField == "doesNotExist");
        Assert.Contains(eval.Diagnostics, d => d.Code == FieldRuleDiagnosticCode.InvalidScopeReference && d.FieldKey == "badRef" && d.ReferencedField == "row.qty");
        Assert.Contains(eval.Diagnostics, d => d.Code == FieldRuleDiagnosticCode.EmptyFieldReference && d.FieldKey == "badRef" && d.RuleId == "rule-empty");
    }

    [Fact]
    public void FormSchema_JsonRoundTrip_And_ToRecordFieldDefinitions_PreservesRules_And_IgnoresHostPredicate()
    {
        var schema = new FormSchema
        {
            Id = "schema-cond-1",
            Title = "Shipping Form",
            Columns = 12,
            Fields =
            [
                new FormFieldSchema
                {
                    Key = "method",
                    Label = "Method",
                    Kind = FormDesignerFieldKind.Select,
                    Row = 0,
                    Column = 0,
                    ColumnSpan = 6,
                    DefaultValue = "standard",
                    Options = [new("standard", "Standard"), new("express", "Express"), new("pickup", "Pickup")],
                },
                new FormFieldSchema
                {
                    Key = "orderTotal",
                    Label = "Order Total",
                    Kind = FormDesignerFieldKind.Number,
                    Row = 0,
                    Column = 6,
                    ColumnSpan = 6,
                    DefaultValue = "50",
                },
                new FormFieldSchema
                {
                    Key = "trackingCode",
                    Label = "Tracking Code",
                    Kind = FormDesignerFieldKind.Text,
                    Row = 1,
                    Column = 0,
                    ColumnSpan = 6,
                    ClearWhenHidden = true,
                    Rules =
                    [
                        new FieldConditionalRule
                        {
                            Id = "show-express",
                            When = new FieldConditionGroup
                            {
                                Logic = FieldConditionLogic.And,
                                Conditions = [FieldCondition.InSet("method", "express")],
                                Groups =
                                [
                                    FieldConditionGroup.Any(
                                        FieldCondition.GreaterThanOrEqual("orderTotal", "100"),
                                        FieldCondition.EqualTo("method", "express")),
                                ],
                            },
                            Then = new FieldRuleEffect { Visible = true, Required = true },
                            Else = new FieldRuleEffect { Visible = false, Required = false },
                            ClearWhenHidden = true,
                            Dependencies = ["method", "orderTotal"],
                            Predicate = _ => true, // non-serializable host predicate
                        },
                    ],
                },
            ],
        };

        string json = schema.ToJson(indented: true);
        Assert.Contains("\"clearWhenHidden\": true", json, StringComparison.Ordinal);
        Assert.Contains("\"show-express\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("predicate", json, StringComparison.OrdinalIgnoreCase);

        FormSchema? reloaded = FormSchema.FromJson(json);
        Assert.NotNull(reloaded);
        var tracking = reloaded!.Fields.Single(f => f.Key == "trackingCode");
        Assert.True(tracking.ClearWhenHidden);
        Assert.NotNull(tracking.Rules);
        Assert.Single(tracking.Rules!);
        Assert.Equal("show-express", tracking.Rules![0].Id);
        Assert.Null(tracking.Rules[0].Predicate);
        Assert.True(tracking.Rules[0].ClearWhenHidden);
        Assert.True(tracking.Rules[0].Then.Visible);
        Assert.True(tracking.Rules[0].Then.Required);
        Assert.False(tracking.Rules[0].Else!.Visible);
        Assert.Equal(FieldConditionLogic.And, tracking.Rules[0].When!.Logic);
        Assert.Single(tracking.Rules[0].When!.Groups!);

        // Rules and ClearWhenHidden forward through ToRecordFieldDefinitions()
        var recordFields = reloaded.ToRecordFieldDefinitions();
        var recordTracking = recordFields.Single(f => f.Key == "trackingCode");
        Assert.True(recordTracking.ClearWhenHidden);
        Assert.NotNull(recordTracking.Rules);
        Assert.Single(recordTracking.Rules!);
        Assert.Equal("show-express", recordTracking.Rules![0].Id);
    }

    [Fact]
    public void FormSchema_WithoutRules_SerializesRendersAndValidatesIdentically()
    {
        var schema = FormSchema.CreateDefault("Plain Order");
        string json = schema.ToJson(indented: false);
        Assert.DoesNotContain("\"rules\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"clearWhenHidden\"", json, StringComparison.Ordinal);

        Assert.Empty(schema.ValidateRules());

        using var host = new ArcTestHost(width: 900f, height: 600f);
        IReadOnlyDictionary<string, string?>? submitted = null;
        var renderer = new FormSchemaRenderer
        {
            Schema = schema,
            OnSubmit = v => submitted = v,
        };
        host.Mount(renderer);

        Assert.False(renderer.Submit());
        Assert.Contains("customerName", renderer.ValidationErrors.Keys);
        Assert.Contains("orderAmount", renderer.ValidationErrors.Keys);

        renderer.SetValue("customerName", "Contoso");
        renderer.SetValue("orderAmount", "150");
        Assert.True(renderer.Submit());
        Assert.NotNull(submitted);
        Assert.Equal("Contoso", submitted!["customerName"]);
        Assert.Equal("150", submitted["orderAmount"]);
        Assert.Empty(renderer.RuleDiagnostics);
    }

    [Fact]
    public void FormSchemaRenderer_Visible_ClearWhenHidden_DisabledVsReadOnly_StaleErrors_And_RequiredWhenFocus()
    {
        var schema = new FormSchema
        {
            Title = "Approval Request",
            Columns = 12,
            Fields =
            [
                new FormFieldSchema
                {
                    Key = "category",
                    Label = "Category",
                    Kind = FormDesignerFieldKind.Select,
                    Row = 0,
                    Column = 0,
                    ColumnSpan = 6,
                    DefaultValue = "standard",
                    Options = [new("standard", "Standard"), new("urgent", "Urgent"), new("locked", "Locked")],
                },
                new FormFieldSchema
                {
                    Key = "approver",
                    Label = "Approver",
                    Kind = FormDesignerFieldKind.Text,
                    Row = 0,
                    Column = 6,
                    ColumnSpan = 6,
                    Rules =
                    [
                        FieldConditionalRule.VisibleWhen(FieldCondition.EqualTo("category", "urgent"), clearWhenHidden: false),
                        FieldConditionalRule.RequiredWhen(FieldCondition.EqualTo("category", "urgent")),
                    ],
                },
                new FormFieldSchema
                {
                    Key = "ephemeralReason",
                    Label = "Urgent Reason",
                    Kind = FormDesignerFieldKind.Text,
                    Row = 1,
                    Column = 0,
                    ColumnSpan = 6,
                    ClearWhenHidden = true,
                    Rules =
                    [
                        FieldConditionalRule.VisibleWhen(FieldCondition.EqualTo("category", "urgent"), clearWhenHidden: true),
                    ],
                },
                new FormFieldSchema
                {
                    Key = "budgetCode",
                    Label = "Budget Code",
                    Kind = FormDesignerFieldKind.Text,
                    Row = 1,
                    Column = 6,
                    ColumnSpan = 6,
                    DefaultValue = "BG-100",
                    Rules =
                    [
                        FieldConditionalRule.DisabledWhen(FieldCondition.EqualTo("category", "locked")),
                    ],
                },
                new FormFieldSchema
                {
                    Key = "auditNote",
                    Label = "Audit Note",
                    Kind = FormDesignerFieldKind.Text,
                    Row = 2,
                    Column = 0,
                    ColumnSpan = 6,
                    DefaultValue = "Initial note",
                    Rules =
                    [
                        FieldConditionalRule.ReadOnlyWhen(FieldCondition.EqualTo("category", "locked")),
                    ],
                },
                new FormFieldSchema
                {
                    Key = "independent",
                    Label = "Independent Field",
                    Kind = FormDesignerFieldKind.Text,
                    Row = 2,
                    Column = 6,
                    ColumnSpan = 6,
                    DefaultValue = "Keep me",
                },
            ],
        };

        IReadOnlyDictionary<string, string?>? submitted = null;
        using var host = new ArcTestHost(width: 960f, height: 680f);
        var renderer = new FormSchemaRenderer
        {
            Schema = schema,
            OnSubmit = v => submitted = v,
        };
        host.Mount(renderer);

        // Initially category == standard -> approver and ephemeralReason are hidden
        Assert.False(renderer.GetFieldState("approver").Visible);
        Assert.False(renderer.GetFieldState("ephemeralReason").Visible);
        Assert.DoesNotContain(host.FindAllBySlot("arc-form-renderer-field"), e => e.GetAttribute("data-field-key") == "approver");

        // Capture unaffected independent field element reference to verify incremental rebuild avoidance
        Element independentFieldEl = host.FindAllBySlot("arc-form-renderer-field").Single(e => e.GetAttribute("data-field-key") == "independent");

        // Hidden required field does NOT block submit and is excluded from OnSubmit payload
        Assert.True(renderer.Submit());
        Assert.NotNull(submitted);
        Assert.False(submitted!.ContainsKey("approver"));
        Assert.False(submitted.ContainsKey("ephemeralReason"));

        // Switch category -> urgent: approver becomes visible & required, ephemeralReason becomes visible
        renderer.SetValue("category", "urgent");
        host.Frame();

        Assert.True(renderer.GetFieldState("approver").Visible);
        Assert.True(renderer.GetFieldState("approver").Required);
        Assert.True(renderer.GetFieldState("ephemeralReason").Visible);

        // Unaffected field kept exact same DOM element instance (not rebuilt unnecessarily!)
        Element independentAfter = host.FindAllBySlot("arc-form-renderer-field").Single(e => e.GetAttribute("data-field-key") == "independent");
        Assert.Same(independentFieldEl, independentAfter);

        // Submit fails because approver is now required; reports error AND focuses approver input
        submitted = null;
        Assert.False(renderer.Submit());
        host.Frame();
        Assert.Null(submitted);
        Assert.True(renderer.ValidationErrors.ContainsKey("approver"));
        Assert.NotNull(host.Focused);
        Assert.Equal("approver", host.Focused!.GetAttribute("data-field-control"));

        // Populate approver (ClearWhenHidden = false) and ephemeralReason (ClearWhenHidden = true)
        renderer.SetValue("approver", "Alice");
        renderer.SetValue("ephemeralReason", "Fire drill");
        host.Frame();

        // Hide both by switching back to standard
        renderer.SetValue("category", "standard");
        host.Frame();

        // approver preserves stored value; ephemeralReason is cleared because ClearWhenHidden = true
        Assert.Equal("Alice", renderer.GetValue("approver"));
        Assert.Null(renderer.GetValue("ephemeralReason"));

        // Trigger validation error on approver while urgent, then stop requiring/showing it -> stale error clears automatically
        renderer.SetValue("category", "urgent");
        host.Frame();
        renderer.SetValue("approver", "");
        Assert.False(renderer.Validate());
        host.Frame();
        Assert.True(renderer.ValidationErrors.ContainsKey("approver"));

        renderer.SetValue("category", "standard");
        host.Frame();
        Assert.False(renderer.ValidationErrors.ContainsKey("approver"));
        Assert.Empty(host.FindAllBySlot("arc-form-renderer-error"));

        // Switch to locked -> budgetCode is Disabled, auditNote is ReadOnly; neither can be edited
        renderer.SetValue("category", "locked");
        host.Frame();

        Assert.False(renderer.GetFieldState("budgetCode").Enabled);
        Assert.False(renderer.GetFieldState("budgetCode").ReadOnly);
        Assert.True(renderer.GetFieldState("auditNote").Enabled);
        Assert.True(renderer.GetFieldState("auditNote").ReadOnly);

        var budgetCell = host.FindAllBySlot("arc-form-renderer-field").Single(e => e.GetAttribute("data-field-key") == "budgetCode");
        var auditCell = host.FindAllBySlot("arc-form-renderer-field").Single(e => e.GetAttribute("data-field-key") == "auditNote");
        Assert.Equal("true", budgetCell.GetAttribute("data-field-disabled"));
        Assert.Null(budgetCell.GetAttribute("data-field-readonly"));
        Assert.Equal("true", auditCell.GetAttribute("data-field-readonly"));
        Assert.Null(auditCell.GetAttribute("data-field-disabled"));

        // Attempting to edit disabled or read-only fields is blocked
        renderer.SetValue("budgetCode", "HACKED");
        renderer.SetValue("auditNote", "HACKED");
        Assert.Equal("BG-100", renderer.GetValue("budgetCode"));
        Assert.Equal("Initial note", renderer.GetValue("auditNote"));
    }

    [Fact]
    public void FormSchemaRenderer_HostPredicate_And_CustomFieldTemplate_ReceiveEffectiveStateAndDiagnostics()
    {
        bool externalFlag = false;
        var schema = new FormSchema
        {
            Title = "Predicate & Template Form",
            Columns = 12,
            Fields =
            [
                new FormFieldSchema
                {
                    Key = "code",
                    Label = "Code",
                    Row = 0,
                    Column = 0,
                    ColumnSpan = 6,
                },
                new FormFieldSchema
                {
                    Key = "secret",
                    Label = "Secret",
                    Row = 0,
                    Column = 6,
                    ColumnSpan = 6,
                    Rules =
                    [
                        FieldConditionalRule.FromPredicate(
                            ctx => externalFlag && string.Equals(ctx.GetValue("code")?.ToString(), "OPEN", StringComparison.OrdinalIgnoreCase),
                            then: new FieldRuleEffect { Required = true, ReadOnly = false },
                            @else: new FieldRuleEffect { Required = false, ReadOnly = true },
                            dependencies: ["code"],
                            id: "host-pred"),
                        FieldConditionalRule.RequiredWhen(FieldCondition.EqualTo("nonExistent", "1"), id: "diag-check"),
                    ],
                },
            ],
        };

        FormSchemaFieldContext? capturedSecretCtx = null;
        IReadOnlyList<FieldRuleDiagnostic>? notifiedDiagnostics = null;

        using var host = new ArcTestHost(width: 900f, height: 500f);
        var renderer = new FormSchemaRenderer
        {
            Schema = schema,
            OnRuleDiagnosticsChanged = d => notifiedDiagnostics = d,
            FieldTemplate = ctx =>
            {
                if (ctx.Key == "secret")
                {
                    capturedSecretCtx = ctx;
                }
                return null; // fall back to default control
            },
        };
        host.Mount(renderer);

        Assert.NotNull(capturedSecretCtx);
        Assert.True(capturedSecretCtx!.IsReadOnly);
        Assert.False(capturedSecretCtx.IsRequired);
        Assert.Contains(capturedSecretCtx.RuleDiagnostics, d => d.Code == FieldRuleDiagnosticCode.InvalidFieldReference && d.RuleId == "diag-check");
        Assert.NotNull(notifiedDiagnostics);
        Assert.Contains(notifiedDiagnostics!, d => d.Code == FieldRuleDiagnosticCode.InvalidFieldReference);

        // Enable external host flag and set code -> OPEN
        externalFlag = true;
        renderer.SetValue("code", "OPEN");
        host.Frame();

        Assert.False(capturedSecretCtx!.IsReadOnly);
        Assert.True(capturedSecretCtx.IsRequired);
        Assert.False(renderer.Submit());
        Assert.True(renderer.ValidationErrors.ContainsKey("secret"));
    }

    [Fact]
    public void FormSchemaRenderer_StaleErrorClears_WhenRuleStopsRequiringWithoutHiding()
    {
        var schema = new FormSchema
        {
            Title = "Stale Error Test",
            Columns = 12,
            Fields =
            [
                new FormFieldSchema
                {
                    Key = "requireNotes",
                    Label = "Require Notes",
                    Kind = FormDesignerFieldKind.Checkbox,
                    Row = 0,
                    Column = 0,
                    ColumnSpan = 6,
                    DefaultValue = "true",
                },
                new FormFieldSchema
                {
                    Key = "notes",
                    Label = "Notes",
                    Kind = FormDesignerFieldKind.Text,
                    Row = 0,
                    Column = 6,
                    ColumnSpan = 6,
                    Rules = [FieldConditionalRule.RequiredWhen(FieldCondition.True("requireNotes"))],
                },
            ],
        };

        using var host = new ArcTestHost(width: 800f, height: 480f);
        var renderer = new FormSchemaRenderer { Schema = schema };
        host.Mount(renderer);

        Assert.False(renderer.Submit());
        host.Frame();
        Assert.True(renderer.ValidationErrors.ContainsKey("notes"));
        Assert.NotEmpty(host.FindAllBySlot("arc-form-renderer-error"));

        // Uncheck requireNotes -> notes stays visible, stops being required, stale error clears immediately
        renderer.SetValue("requireNotes", "false");
        host.Frame();

        Assert.True(renderer.GetFieldState("notes").Visible);
        Assert.False(renderer.GetFieldState("notes").Required);
        Assert.Empty(renderer.ValidationErrors);
        Assert.Empty(host.FindAllBySlot("arc-form-renderer-error"));
    }

    [Fact]
    public void HostPredicateException_ReportsDiagnosticInsteadOfCrashing_And_FormSchemaBridgeWorksInRecordEditor()
    {
        var schema = new FormSchema
        {
            Title = "Bridge Schema",
            Columns = 12,
            Fields =
            [
                new FormFieldSchema
                {
                    Key = "type",
                    Label = "Type",
                    Kind = FormDesignerFieldKind.Select,
                    Row = 0,
                    Column = 0,
                    ColumnSpan = 6,
                    Options = [new("normal", "Normal"), new("vip", "VIP")],
                },
                new FormFieldSchema
                {
                    Key = "vipCode",
                    Label = "VIP Code",
                    Kind = FormDesignerFieldKind.Text,
                    Row = 0,
                    Column = 6,
                    ColumnSpan = 6,
                    ClearWhenHidden = true,
                    Rules =
                    [
                        FieldConditionalRule.VisibleWhen(FieldCondition.EqualTo("type", "vip"), clearWhenHidden: true),
                        FieldConditionalRule.RequiredWhen(FieldCondition.EqualTo("type", "vip")),
                    ],
                },
                new FormFieldSchema
                {
                    Key = "throwingField",
                    Label = "Throwing",
                    Kind = FormDesignerFieldKind.Text,
                    Row = 1,
                    Column = 0,
                    ColumnSpan = 6,
                    Rules =
                    [
                        FieldConditionalRule.FromPredicate(
                            _ => throw new InvalidOperationException("Simulated predicate failure"),
                            then: new FieldRuleEffect { Required = true },
                            id: "boom"),
                    ],
                },
            ],
        };

        // Throwing predicate produces structured diagnostic instead of crashing
        var eval = schema.EvaluateFieldStates(new Dictionary<string, string?> { ["type"] = "normal" });
        Assert.Contains(eval.Diagnostics, d => d.Code == FieldRuleDiagnosticCode.PredicateEvaluationError && d.RuleId == "boom");

        // Round-trip through JSON (drops throwing predicate cleanly) and bridge into RecordEditor
        var reloaded = FormSchema.FromJson(schema.ToJson())!;
        var recordFields = reloaded.ToRecordFieldDefinitions();

        using var host = new ArcTestHost(width: 960f, height: 600f);
        var doc = RecordDocument.ForDictionary(header: new Dictionary<string, object?> { ["type"] = "normal", ["vipCode"] = "VIP-1" });
        RecordEditor? editor = null;
        host.Mount(new RecordEditor
        {
            Title = "Bridged Record",
            Document = doc,
            HeaderFields = recordFields,
            ShowDetailSection = false,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.False(editor!.GetHeaderFieldState("vipCode").Visible);
        Assert.Empty(editor.Validate());

        editor.SetHeaderValue("type", "vip");
        editor.SetHeaderValue("vipCode", "");
        host.Frame();
        Assert.True(editor.GetHeaderFieldState("vipCode").Visible);
        Assert.True(editor.GetHeaderFieldState("vipCode").Required);
        Assert.Single(editor.Validate());

        editor.SetHeaderValue("vipCode", "VIP-999");
        editor.SetHeaderValue("type", "normal");
        host.Frame();
        Assert.False(editor.GetHeaderFieldState("vipCode").Visible);
        Assert.Null(doc.Header.GetValue("vipCode"));
    }
}
