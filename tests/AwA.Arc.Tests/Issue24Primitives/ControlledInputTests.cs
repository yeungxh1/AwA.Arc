using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Issue24Primitives;

[Collection("ArcTheme")]
public sealed class ControlledInputTests
{
    [Theory]
    [InlineData("select", false)]
    [InlineData("combobox", false)]
    [InlineData("multi-select", true)]
    [InlineData("lookup", false)]
    [InlineData("lookup", true)]
    [InlineData("tree-select", false)]
    [InlineData("tree-select", true)]
    public void Selection_FollowsParentThroughNull(string kind, bool multiple)
    {
        using var host = new ArcTestHost();
        var key = new State<string?>("b");
        SelectOption[] options = [new("b", "Beta"), new("c", "Gamma")];
        LookupItem[] items = [new("b", "B", "Beta"), new("c", "C", "Gamma")];
        TreeSelectNode[] nodes = [new("b", "Beta"), new("c", "Gamma")];
        host.Mount(() =>
        {
            string? value = key.Value;
            string[]? values = value is null ? null : [value];
            return kind switch
            {
                "select" => new Select { Options = options, Value = value, Placeholder = "Empty" },
                "combobox" => new Combobox { Options = options, Value = value, Placeholder = "Empty" },
                "multi-select" => new MultiSelect { Options = options, Values = values, Placeholder = "Empty" },
                "lookup" when multiple => new Lookup { Items = items, SelectionMode = LookupSelectionMode.Multiple, Values = values, Placeholder = "Empty" },
                "lookup" => new Lookup { Items = items, Value = value, Placeholder = "Empty" },
                "tree-select" when multiple => new TreeSelect { Nodes = nodes, SelectionMode = TreeSelectMode.Multiple, Values = values, Placeholder = "Empty" },
                _ => new TreeSelect { Nodes = nodes, Value = value, Placeholder = "Empty" },
            };
        });

        Element Trigger() => host.FindBySlot($"arc-{kind}-trigger")!;
        var trigger = Trigger();
        Assert.Contains("Beta", trigger.TextContent);
        key.Value = null;
        host.Frame();
        Assert.Contains("Empty", Trigger().TextContent);
        Assert.Same(trigger, Trigger());
        key.Value = "c";
        host.Frame();
        Assert.Contains("Gamma", Trigger().TextContent);
    }

    [Theory]
    [InlineData("select")]
    [InlineData("combobox")]
    public void ExplicitNull_DoesNotSelectAnEmptyStringOption(string kind)
    {
        using var host = new ArcTestHost();
        var key = new State<string?>(null);
        var changes = new List<string>();
        SelectOption[] options = [new("", "All"), new("b", "Beta")];
        void Change(string next)
        {
            changes.Add(next);
            key.Value = next;
        }
        host.Mount(() => kind == "select"
            ? new Select { Options = options, Value = key.Value, ValueChanged = Change, Placeholder = "Empty" }
            : new Combobox { Options = options, Value = key.Value, ValueChanged = Change, Placeholder = "Empty" });

        var trigger = host.FindBySlot($"arc-{kind}-trigger")!;
        Assert.Contains("Empty", trigger.TextContent);
        host.Click(trigger);
        var first = host.FindAllBySlot($"arc-{kind}-item")[0];
        Assert.Equal("false", first.GetAttribute("aria-selected"));
        host.Click(first);
        Assert.Equal("", Assert.Single(changes));
        Assert.Contains("All", trigger.TextContent);
    }

    [Fact]
    public void Select_ExplicitNullStaysControlled_WhileOmittedValueKeepsLocalSelection()
    {
        using var host = new ArcTestHost();
        var bound = new State<bool>(false);
        var placeholder = new State<string>("Empty");
        var changes = new List<string>();
        SelectOption[] options = [new("b", "Beta"), new("c", "Gamma")];
        host.Mount(() =>
        {
            var select = new Select { Options = options, DefaultValue = "b", Placeholder = placeholder.Value, ValueChanged = changes.Add };
            if (bound.Value) select.Value = null;
            return select;
        });

        Element Trigger() => host.FindBySlot("arc-select-trigger")!;
        Assert.Contains("Beta", Trigger().TextContent);
        host.Click(Trigger());
        host.Click(host.FindAllBySlot("arc-select-item")[1]);
        placeholder.Value = "Pick";
        host.Frame();
        Assert.Contains("Gamma", Trigger().TextContent);

        bound.Value = true;
        host.Frame();
        Assert.Contains("Pick", Trigger().TextContent);
        host.Click(Trigger());
        host.Click(host.FindAllBySlot("arc-select-item")[0]);
        Assert.Equal(["c", "b"], changes);
        Assert.Contains("Pick", Trigger().TextContent);
    }

    [Fact]
    public void Lookup_ClearRoundTripsThroughParent()
    {
        using var host = new ArcTestHost();
        var key = new State<string?>("b");
        var changes = new List<LookupItem?>();
        host.Mount(() => new Lookup
        {
            Items = [new("b", "B", "Beta")], Value = key.Value, Placeholder = "Empty",
            ItemSelected = item => { changes.Add(item); key.Value = item?.Key; },
        });

        host.Click(host.FindBySlot("arc-lookup-clear")!);
        Assert.Null(Assert.Single(changes));
        Assert.Contains("Empty", host.FindBySlot("arc-lookup-trigger")!.TextContent);
        Assert.Null(host.FindBySlot("arc-lookup-clear"));
    }

    [Theory]
    [InlineData("arc-scrub-input-control", "arc-scrub-preset")]
    [InlineData("arc-number-input", "arc-number-preset")]
    public void NumericInput_NullIsEmptyAndZeroRemainsSelectable(string inputSlot, string presetSlot)
    {
        using var host = new ArcTestHost();
        var value = new State<double?>(12);
        var changes = new List<double>();
        host.Mount(() => inputSlot == "arc-number-input"
            ? new NumberField { Value = value.Value, DefaultValue = 5, ValueChanged = changes.Add, Presets = [0] }
            : new ScrubInput { Value = value.Value, DefaultValue = 5, ValueChanged = changes.Add, Presets = [0] });

        Element Input() => host.FindBySlot(inputSlot)!;
        Assert.Equal("12", Input().GetAttribute("value"));
        value.Value = null;
        host.Frame();
        Assert.True(string.IsNullOrEmpty(Input().GetAttribute("value")));
        Assert.Null(Input().GetAttribute("aria-valuenow"));
        Assert.Null(host.FindBySlot(presetSlot)!.GetAttribute("data-active"));
        Assert.Empty(changes);
        host.Click(host.FindBySlot(presetSlot)!);
        Assert.Equal(0, Assert.Single(changes));
        Assert.True(string.IsNullOrEmpty(Input().GetAttribute("value")));
        value.Value = 7;
        host.Frame();
        Assert.Equal("7", Input().GetAttribute("value"));
    }

    [Theory]
    [InlineData("arc-scrub-input-control")]
    [InlineData("arc-number-input")]
    public void ParentClear_DiscardsAnUncommittedNumericDraft(string slot)
    {
        using var host = new ArcTestHost();
        var value = new State<double?>(12);
        host.Mount(() => slot == "arc-number-input"
            ? new NumberField { Value = value.Value }
            : new ScrubInput { Value = value.Value });
        var input = host.FindBySlot(slot)!;
        host.Click(input);
        host.TypeText("3");
        Assert.Contains("3", input.GetAttribute("value"));
        value.Value = null;
        host.Frame();
        Assert.True(string.IsNullOrEmpty(input.GetAttribute("value")));
        host.TypeText("4");
        Assert.Equal("4", input.GetAttribute("value"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void NumberField_OmittedValueKeepsLocalState_ExplicitNullStaysEmpty()
    {
        using var host = new ArcTestHost();
        var controlled = new State<bool>(false);
        var changes = new List<double>();
        host.Mount(() =>
        {
            var field = new NumberField { DefaultValue = 5, ValueChanged = changes.Add, Invalid = controlled.Value };
            if (controlled.Value) field.Value = null;
            return field;
        });

        Element Input() => host.FindBySlot("arc-number-input")!;
        host.Click(host.FindBySlot("arc-number-increment")!);
        Assert.Equal("6", Input().GetAttribute("value"));

        controlled.Value = true;
        host.Frame();
        Assert.True(string.IsNullOrEmpty(Input().GetAttribute("value")));
        Assert.Null(Input().GetAttribute("aria-valuenow"));
        Assert.Equal("true", Input().GetAttribute("aria-invalid"));
        host.Click(host.FindBySlot("arc-number-increment")!);
        Assert.Equal([6d, 1d], changes);
        Assert.True(string.IsNullOrEmpty(Input().GetAttribute("value")));
    }

    [Fact]
    public void MoneyInput_ClearResetsValueMinorUnitsAndDraft()
    {
        using var host = new ArcTestHost();
        var value = new State<decimal?>(12.5m);
        MoneyInput? control = null;
        host.Mount(() => new MoneyInput
        {
            Value = value.Value, DefaultValue = 99m, DefaultCurrency = "USD",
            OnReady = input => control = input, ValueChanged = next => value.Value = next,
        });
        Assert.Equal(1250L, control!.MinorUnits);
        control.PasteText("15.25", replaceWhole: true);
        host.Frame();
        Assert.Equal(1525L, control.MinorUnits);
        value.Value = null;
        host.Frame();
        Assert.Null(control.MinorUnits);
        Assert.Empty(control.Draft);
        Assert.True(string.IsNullOrEmpty(host.FindBySlot("arc-money-input-control")!.GetAttribute("value")));
        value.Value = 8.25m;
        host.Frame();
        Assert.Equal(825L, control.MinorUnits);
        Assert.Equal("8.25", host.FindBySlot("arc-money-input-control")!.GetAttribute("value"));
    }
}
