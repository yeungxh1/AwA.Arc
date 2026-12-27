using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Track3.Tests.Issue24TablesBarcode;

[Collection("Track3Theme")]
public sealed class QueryBuilderTests
{
    private static QueryFieldSchema[] CreateErpFields(Func<QueryValueEditorContext, Node>? customLookupEditor = null) =>
    [
        new("customer", "Customer", QueryFieldType.Text, Placeholder: "Customer name"),
        new("amount", "Amount", QueryFieldType.Number, Placeholder: "0.00"),
        new("orderDate", "Order Date", QueryFieldType.Date),
        new("approved", "Approved", QueryFieldType.Boolean),
        new("status", "Status", QueryFieldType.Enum, Options:
        [
            new("draft", "Draft"),
            new("approved", "Approved"),
            new("posted", "Posted"),
        ]),
        new("warehouse", "Warehouse", QueryFieldType.Lookup, Options:
        [
            new("WH-NA", "North America"),
            new("WH-EU", "Europe"),
            new("WH-AP", "Asia Pacific"),
        ], ValueEditor: customLookupEditor),
    ];

    [Fact]
    public void Issue42_QueryBuilder_StandaloneCrud_NestedAndOr_CustomEditor_Evaluate_AndJsonRoundTrip()
    {
        using var host = new Track3Host(width: 980f, height: 640f);
        int customEditorCalls = 0;
        QueryGroup? latestFromCallback = null;

        var fields = CreateErpFields(ctx =>
        {
            customEditorCalls++;
            var badge = new UIButton($"Lookup:{ctx.Condition.Value ?? "none"}")
            {
                OnClick = _ => ctx.SetValue("WH-EU"),
            };
            badge.Attributes["data-slot"] = "custom-lookup-btn";
            return badge;
        });

        var builder = new QueryBuilder
        {
            Fields = fields,
            DefaultValue = new QueryGroup
            {
                Combinator = QueryCombinator.And,
                Conditions =
                [
                    new QueryCondition { Id = "c1", FieldKey = "status", Operator = QueryOperator.Equals, Value = "approved" },
                    new QueryCondition { Id = "c2", FieldKey = "warehouse", Operator = QueryOperator.Equals, Value = "WH-NA" },
                ],
            },
            ValueChanged = g => latestFromCallback = g,
        };

        host.Mount(builder);

        // Standalone component mounts with zero DataGrid dependency and renders custom Lookup editor
        Assert.NotNull(host.FindBySlot("arc-query-builder"));
        Assert.True(customEditorCalls > 0);
        var customBtn = host.FindBySlot("custom-lookup-btn");
        Assert.NotNull(customBtn);

        // Clicking custom editor updates condition value cleanly
        host.Click(customBtn!);
        Assert.Equal("WH-EU", builder.CurrentGroup.Conditions[1].Value);
        Assert.NotNull(latestFromCallback);

        // Add condition + duplicate + remove
        var added = builder.AddCondition();
        host.Frame();
        Assert.Equal(3, builder.CurrentGroup.Conditions.Count);

        var duplicated = builder.DuplicateCondition(added.Id);
        host.Frame();
        Assert.NotNull(duplicated);
        Assert.NotEqual(added.Id, duplicated!.Id);
        Assert.Equal(4, builder.CurrentGroup.Conditions.Count);

        Assert.True(builder.RemoveCondition(duplicated.Id));
        Assert.True(builder.RemoveCondition(added.Id));
        host.Frame();
        Assert.Equal(2, builder.CurrentGroup.Conditions.Count);

        // Add nested OR sub-group
        var subGroup = builder.AddSubGroup(combinator: QueryCombinator.Or);
        Assert.Single(builder.CurrentGroup.Groups);
        Assert.Equal(QueryCombinator.Or, subGroup.Combinator);

        // Load rich nested query tree and verify JSON round-trip
        var tree = new QueryGroup
        {
            Combinator = QueryCombinator.And,
            Conditions =
            [
                new QueryCondition { FieldKey = "status", Operator = QueryOperator.Equals, Value = "approved" },
                new QueryCondition { FieldKey = "orderDate", Operator = QueryOperator.GreaterThanOrEqual, Value = "2026-01-01" },
            ],
            Groups =
            [
                new QueryGroup
                {
                    Combinator = QueryCombinator.Or,
                    Conditions =
                    [
                        new QueryCondition { FieldKey = "amount", Operator = QueryOperator.Between, Value = "100", ValueTo = "500" },
                        new QueryCondition { FieldKey = "warehouse", Operator = QueryOperator.In, Value = "WH-EU, WH-AP" },
                        new QueryCondition { FieldKey = "approved", Operator = QueryOperator.Equals, Value = "true" },
                    ],
                },
            ],
        };

        builder.LoadJson(tree.ToJson(indented: true));
        host.Frame();

        Assert.NotNull(host.FindBySlot("arc-query-builder-summary"));
        string exportedJson = builder.ExportJson(indented: true);
        var roundTripped = QueryGroup.FromJson(exportedJson);

        Assert.Equal(QueryCombinator.And, roundTripped.Combinator);
        Assert.Equal(2, roundTripped.Conditions.Count);
        Assert.Single(roundTripped.Groups);
        Assert.Equal(QueryCombinator.Or, roundTripped.Groups[0].Combinator);
        Assert.Equal(3, roundTripped.Groups[0].Conditions.Count);
        Assert.Equal("500", roundTripped.Groups[0].Conditions[0].ValueTo);

        // Toggle combinator on nested group
        Assert.True(builder.SetCombinator(builder.CurrentGroup.Groups[0].Id, QueryCombinator.And));
        Assert.Equal(QueryCombinator.And, builder.CurrentGroup.Groups[0].Combinator);

        // Evaluate round-tripped nested predicate against ERP records
        var fieldTypes = fields.ToDictionary(static f => f.Key, static f => f.FieldType, StringComparer.OrdinalIgnoreCase);
        var matchRecord = new Dictionary<string, object?>
        {
            ["status"] = "approved",
            ["orderDate"] = new DateTime(2026, 3, 15),
            ["amount"] = 250m,
            ["warehouse"] = "WH-NA",
            ["approved"] = false,
        };
        var matchByWarehouse = new Dictionary<string, object?>
        {
            ["status"] = "approved",
            ["orderDate"] = new DateTime(2026, 6, 1),
            ["amount"] = 999m,
            ["warehouse"] = "WH-EU",
            ["approved"] = false,
        };
        var nonMatchByDate = new Dictionary<string, object?>
        {
            ["status"] = "approved",
            ["orderDate"] = new DateTime(2025, 12, 31),
            ["amount"] = 250m,
            ["warehouse"] = "WH-EU",
            ["approved"] = true,
        };
        var nonMatchByOrGroup = new Dictionary<string, object?>
        {
            ["status"] = "approved",
            ["orderDate"] = new DateTime(2026, 2, 1),
            ["amount"] = 900m,
            ["warehouse"] = "WH-NA",
            ["approved"] = false,
        };

        Assert.True(roundTripped.Evaluate(k => matchRecord.TryGetValue(k, out var v) ? v : null, fieldTypes));
        Assert.True(roundTripped.Evaluate(k => matchByWarehouse.TryGetValue(k, out var v) ? v : null, fieldTypes));
        Assert.False(roundTripped.Evaluate(k => nonMatchByDate.TryGetValue(k, out var v) ? v : null, fieldTypes));
        Assert.False(roundTripped.Evaluate(k => nonMatchByOrGroup.TryGetValue(k, out var v) ? v : null, fieldTypes));

        // Remove sub-group
        Assert.True(builder.RemoveSubGroup(builder.CurrentGroup.Groups[0].Id));
        Assert.Empty(builder.CurrentGroup.Groups);
    }
}
