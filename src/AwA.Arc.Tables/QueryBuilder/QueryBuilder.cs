using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Standalone, DataGrid-independent advanced filter and query builder supporting multi-condition rows,
/// type-aware operators and value editors (Text, Number, Date, Boolean, Enum, Lookup, or custom),
/// nested AND/OR logical groups, row duplication, and NativeAOT-safe JSON serialization/round-trip.
/// </summary>
public sealed partial class QueryBuilder : Component
{
    private readonly State<int> _revision = new(0);
    private QueryGroup? _internalGroup;
    private QueryGroup? _boundDefault;

    /// <summary>Schema of queryable fields displayed in field selectors.</summary>
    public IReadOnlyList<QueryFieldSchema> Fields { get; set; } = Array.Empty<QueryFieldSchema>();

    /// <summary>Optional controlled query group tree.</summary>
    public QueryGroup? Value { get; set; }

    /// <summary>Initial query group tree in uncontrolled mode.</summary>
    public QueryGroup? DefaultValue { get; set; }

    /// <summary>Invoked whenever any condition, combinator, or nested group changes.</summary>
    public Action<QueryGroup>? ValueChanged { get; set; }

    /// <summary>Maximum allowed nesting depth for sub-groups (default 4).</summary>
    public int MaxDepth { get; set; } = 4;

    /// <summary>Disables interactive editing while keeping the query tree readable.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Displays a compact summary expression bar at the bottom when effective conditions exist (default true).</summary>
    public bool ShowSummary { get; set; } = true;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current effective query group tree.</summary>
    public QueryGroup CurrentGroup => ResolveGroup();

    /// <summary>Serializes the current query tree to JSON.</summary>
    public string ExportJson(bool indented = false) => ResolveGroup().ToJson(indented);

    /// <summary>Replaces the current query tree from JSON produced by <see cref="ExportJson"/>.</summary>
    public void LoadJson(string json)
    {
        var loaded = QueryGroup.FromJson(json);
        Commit(loaded);
    }

    /// <summary>Adds a new default condition row to <paramref name="groupId"/> (or the root group when null).</summary>
    public QueryCondition AddCondition(string? groupId = null)
    {
        var next = ResolveGroup().Clone();
        var target = string.IsNullOrEmpty(groupId) ? next : FindGroupById(next, groupId) ?? next;
        var cond = CreateDefaultCondition();
        target.Conditions.Add(cond);
        Commit(next);
        return cond;
    }

    /// <summary>Duplicates the condition identified by <paramref name="conditionId"/> right after the original.</summary>
    public QueryCondition? DuplicateCondition(string conditionId)
    {
        var next = ResolveGroup().Clone();
        if (!TryFindConditionParent(next, conditionId, out var parent, out int idx)) return null;
        var dup = parent!.Conditions[idx].Clone(newId: true);
        parent.Conditions.Insert(idx + 1, dup);
        Commit(next);
        return dup;
    }

    /// <summary>Removes the condition identified by <paramref name="conditionId"/>.</summary>
    public bool RemoveCondition(string conditionId)
    {
        var next = ResolveGroup().Clone();
        if (!TryFindConditionParent(next, conditionId, out var parent, out int idx)) return false;
        parent!.Conditions.RemoveAt(idx);
        Commit(next);
        return true;
    }

    /// <summary>Adds a nested AND/OR sub-group under <paramref name="parentGroupId"/> (or root when null).</summary>
    public QueryGroup AddSubGroup(string? parentGroupId = null, QueryCombinator? combinator = null)
    {
        var next = ResolveGroup().Clone();
        var target = string.IsNullOrEmpty(parentGroupId) ? next : FindGroupById(next, parentGroupId) ?? next;
        var child = new QueryGroup
        {
            Combinator = combinator ?? (target.Combinator == QueryCombinator.And ? QueryCombinator.Or : QueryCombinator.And),
            Conditions = [CreateDefaultCondition()],
        };
        target.Groups.Add(child);
        Commit(next);
        return child;
    }

    /// <summary>Removes a nested sub-group by <paramref name="groupId"/>.</summary>
    public bool RemoveSubGroup(string groupId)
    {
        var next = ResolveGroup().Clone();
        if (!RemoveGroupRecursive(next, groupId)) return false;
        Commit(next);
        return true;
    }

    /// <summary>Sets the AND/OR combinator for <paramref name="groupId"/>.</summary>
    public bool SetCombinator(string groupId, QueryCombinator combinator)
    {
        var next = ResolveGroup().Clone();
        var target = FindGroupById(next, groupId);
        if (target is null) return false;
        target.Combinator = combinator;
        Commit(next);
        return true;
    }

    /// <summary>Mutates a condition identified by <paramref name="conditionId"/> and emits <see cref="ValueChanged"/>.</summary>
    public bool UpdateCondition(string conditionId, Action<QueryCondition> mutate)
    {
        ArgumentNullException.ThrowIfNull(mutate);
        var next = ResolveGroup().Clone();
        if (!TryFindConditionParent(next, conditionId, out var parent, out int idx)) return false;
        mutate(parent!.Conditions[idx]);
        Commit(next);
        return true;
    }

    private QueryGroup ResolveGroup()
    {
        if (Value is not null) return Value;
        if (_internalGroup is null || !ReferenceEquals(_boundDefault, DefaultValue))
        {
            _boundDefault = DefaultValue;
            _internalGroup = DefaultValue is not null ? DefaultValue.Clone() : new QueryGroup();
        }
        return _internalGroup;
    }

    private void Commit(QueryGroup next)
    {
        if (Value is null)
        {
            _internalGroup = next;
        }
        _revision.Value = _revision.Peek() + 1;
        ValueChanged?.Invoke(next);
    }

    private QueryCondition CreateDefaultCondition()
    {
        if (Fields is { Count: > 0 })
        {
            var first = Fields[0];
            var ops = first.GetOperators();
            return new QueryCondition
            {
                FieldKey = first.Key,
                Operator = ops.Count > 0 ? ops[0] : QueryOperator.Equals,
                Value = first.FieldType == QueryFieldType.Boolean ? "true" : "",
            };
        }
        return new QueryCondition();
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var rootGroup = ResolveGroup();
        var fields = Fields ?? Array.Empty<QueryFieldSchema>();

        var children = new NodeList(2)
        {
            BuildGroupNode(rootGroup, fields, depth: 0, isRoot: true),
        };

        if (ShowSummary)
        {
            string summary = rootGroup.Describe(fields);
            if (!string.IsNullOrEmpty(summary))
            {
                var summaryEl = new Div
                {
                    Class = "mt-2 rounded-control border border-border-subtle bg-surface-muted/40 px-2.5 py-1.5 font-mono text-[11px] text-secondary truncate",
                    Children = [new UIText(summary)],
                };
                summaryEl.Attributes["data-slot"] = "arc-query-builder-summary";
                children.Add(summaryEl);
            }
        }

        var root = new Div { Children = children };
        if (ReadOnly) root.Attributes["data-readonly"] = "true";
        return ArcParts.Style(
            root,
            "arc-query-builder",
            "flex w-full flex-col gap-2 rounded-panel border border-border bg-surface p-3 text-foreground",
            Class,
            Rest);
    }

    private Node BuildGroupNode(QueryGroup group, IReadOnlyList<QueryFieldSchema> fields, int depth, bool isRoot)
    {
        string gid = group.Id;
        bool canNest = depth < Math.Max(1, MaxDepth);

        var andBtn = new UIButton
        {
            Disabled = ReadOnly,
            Class = ArcParts.Cn(
                "rounded-l-control border px-2.5 py-1 text-[11px] font-semibold cursor-pointer",
                group.Combinator == QueryCombinator.And
                    ? "border-accent bg-accent text-accent-foreground"
                    : "border-border bg-surface text-secondary hover:bg-surface-muted"),
            OnClick = _ => SetCombinator(gid, QueryCombinator.And),
            Children = [new UIText("AND")],
        };
        andBtn.Attributes["type"] = "button";
        andBtn.Attributes["data-slot"] = "arc-qb-combinator-and";
        andBtn.Attributes["aria-pressed"] = group.Combinator == QueryCombinator.And ? "true" : "false";

        var orBtn = new UIButton
        {
            Disabled = ReadOnly,
            Class = ArcParts.Cn(
                "rounded-r-control border border-l-0 px-2.5 py-1 text-[11px] font-semibold cursor-pointer",
                group.Combinator == QueryCombinator.Or
                    ? "border-accent bg-accent text-accent-foreground"
                    : "border-border bg-surface text-secondary hover:bg-surface-muted"),
            OnClick = _ => SetCombinator(gid, QueryCombinator.Or),
            Children = [new UIText("OR")],
        };
        orBtn.Attributes["type"] = "button";
        orBtn.Attributes["data-slot"] = "arc-qb-combinator-or";
        orBtn.Attributes["aria-pressed"] = group.Combinator == QueryCombinator.Or ? "true" : "false";

        var headerActions = new NodeList(4);
        if (!ReadOnly)
        {
            var addCondBtn = SmallActionButton("+ Condition", () => AddCondition(gid), "arc-qb-add-condition");
            headerActions.Add(addCondBtn);
            if (canNest)
            {
                var addGroupBtn = SmallActionButton("+ Group", () => AddSubGroup(gid), "arc-qb-add-group");
                headerActions.Add(addGroupBtn);
            }
            if (!isRoot)
            {
                var delGroupBtn = SmallActionButton("Remove Group", () => RemoveSubGroup(gid), "arc-qb-remove-group", danger: true);
                headerActions.Add(delGroupBtn);
            }
        }

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                new Div { Class = "inline-flex items-center", Children = [andBtn, orBtn] },
                new Div { Class = "flex flex-wrap items-center gap-1.5", Children = headerActions },
            ],
        };

        var bodyChildren = new NodeList(group.Conditions.Count + group.Groups.Count + 1);
        for (int i = 0; i < group.Conditions.Count; i++)
        {
            bodyChildren.Add(BuildConditionRow(group.Conditions[i], fields));
        }
        for (int i = 0; i < group.Groups.Count; i++)
        {
            bodyChildren.Add(BuildGroupNode(group.Groups[i], fields, depth + 1, isRoot: false));
        }

        if (bodyChildren.Count == 0)
        {
            var empty = new Div
            {
                Class = "rounded-control border border-dashed border-border-subtle px-3 py-2 text-xs text-muted",
                Children = [new UIText("No conditions yet.")],
            };
            empty.Attributes["data-slot"] = "arc-qb-empty";
            bodyChildren.Add(empty);
        }

        var groupBox = new Div
        {
            Key = "qb-group-" + gid,
            Class = isRoot
                ? "flex flex-col gap-2"
                : "ml-4 flex flex-col gap-2 rounded-control border border-border bg-surface-muted/25 p-2.5",
            Children = [header, new Div { Class = "flex flex-col gap-1.5", Children = bodyChildren }],
        };
        groupBox.Attributes["data-slot"] = "arc-qb-group";
        groupBox.Attributes["data-group-id"] = gid;
        groupBox.Attributes["data-combinator"] = group.Combinator == QueryCombinator.And ? "and" : "or";
        groupBox.Attributes["data-depth"] = depth.ToString(CultureInfo.InvariantCulture);
        return groupBox;
    }

    private Node BuildConditionRow(QueryCondition cond, IReadOnlyList<QueryFieldSchema> fields)
    {
        string cid = cond.Id;
        QueryFieldSchema? schema = FindField(fields, cond.FieldKey);
        var fieldType = schema?.FieldType ?? QueryFieldType.Text;
        var operators = schema is not null ? schema.GetOperators() : QueryModelHelpers.DefaultOperatorsFor(fieldType);

        var fieldOptions = new List<SelectOption>(fields.Count);
        for (int i = 0; i < fields.Count; i++)
        {
            fieldOptions.Add(new SelectOption(fields[i].Key, fields[i].Label));
        }

        var fieldSelect = new Select
        {
            Options = fieldOptions,
            Value = cond.FieldKey,
            Disabled = ReadOnly,
            Size = ControlSize.Small,
            Class = "min-w-[130px]",
            ValueChanged = nextFieldKey =>
            {
                var nextSchema = FindField(fields, nextFieldKey);
                var nextOps = nextSchema is not null ? nextSchema.GetOperators() : QueryModelHelpers.DefaultOperatorsFor(QueryFieldType.Text);
                UpdateCondition(cid, c =>
                {
                    c.FieldKey = nextFieldKey;
                    if (!ContainsOp(nextOps, c.Operator) && nextOps.Count > 0)
                    {
                        c.Operator = nextOps[0];
                    }
                    c.Value = nextSchema?.FieldType == QueryFieldType.Boolean ? "true" : "";
                    c.ValueTo = null;
                });
            },
        };

        var opOptions = new List<SelectOption>(operators.Count);
        for (int i = 0; i < operators.Count; i++)
        {
            opOptions.Add(new SelectOption(operators[i].ToString(), QueryModelHelpers.OperatorLabel(operators[i])));
        }

        var opSelect = new Select
        {
            Options = opOptions,
            Value = cond.Operator.ToString(),
            Disabled = ReadOnly,
            Size = ControlSize.Small,
            Class = "min-w-[116px]",
            ValueChanged = nextOpStr =>
            {
                if (Enum.TryParse<QueryOperator>(nextOpStr, out var nextOp))
                {
                    UpdateCondition(cid, c =>
                    {
                        c.Operator = nextOp;
                        if (nextOp is QueryOperator.IsEmpty or QueryOperator.IsNotEmpty)
                        {
                            c.Value = null;
                            c.ValueTo = null;
                        }
                        else if (nextOp != QueryOperator.Between)
                        {
                            c.ValueTo = null;
                        }
                    });
                }
            },
        };

        var rowChildren = new NodeList(6) { fieldSelect, opSelect };

        if (cond.Operator is not (QueryOperator.IsEmpty or QueryOperator.IsNotEmpty))
        {
            rowChildren.Add(BuildValueEditor(cond, schema));
        }

        if (!ReadOnly)
        {
            var dupBtn = SmallActionButton("Copy", () => DuplicateCondition(cid), "arc-qb-duplicate");
            var remBtn = SmallActionButton("×", () => RemoveCondition(cid), "arc-qb-remove", danger: true);
            rowChildren.Add(dupBtn);
            rowChildren.Add(remBtn);
        }

        var row = new Div
        {
            Key = "qb-cond-" + cid,
            Class = ArcParts.Cn(
                "flex flex-wrap items-center gap-1.5 rounded-control border border-border-subtle bg-surface px-2 py-1.5",
                cond.Enabled ? null : "opacity-55"),
            Children = rowChildren,
        };
        row.Attributes["data-slot"] = "arc-qb-condition";
        row.Attributes["data-condition-id"] = cid;
        row.Attributes["data-field-key"] = cond.FieldKey;
        return row;
    }

    private Node BuildValueEditor(QueryCondition cond, QueryFieldSchema? schema)
    {
        string cid = cond.Id;
        if (schema?.ValueEditor is { } customEditor)
        {
            return customEditor(new QueryValueEditorContext(
                cond,
                schema,
                v => UpdateCondition(cid, c => c.Value = v),
                v2 => UpdateCondition(cid, c => c.ValueTo = v2)));
        }

        var fieldType = schema?.FieldType ?? QueryFieldType.Text;
        if (fieldType == QueryFieldType.Boolean)
        {
            return new Select
            {
                Options = [new SelectOption("true", "True"), new SelectOption("false", "False")],
                Value = string.IsNullOrEmpty(cond.Value) ? "true" : cond.Value,
                Disabled = ReadOnly,
                Size = ControlSize.Small,
                Class = "min-w-[96px]",
                ValueChanged = v => UpdateCondition(cid, c => c.Value = v),
            };
        }

        if (fieldType is QueryFieldType.Enum or QueryFieldType.Lookup && cond.Operator != QueryOperator.In && schema?.Options is { Count: > 0 } opts)
        {
            var selectOpts = new List<SelectOption>(opts.Count);
            for (int i = 0; i < opts.Count; i++)
            {
                selectOpts.Add(new SelectOption(opts[i].Value, opts[i].Label));
            }
            return new Select
            {
                Options = selectOpts,
                Value = cond.Value ?? "",
                Disabled = ReadOnly,
                Size = ControlSize.Small,
                Class = "min-w-[130px]",
                ValueChanged = v => UpdateCondition(cid, c => c.Value = v),
            };
        }

        string inputType = fieldType switch
        {
            QueryFieldType.Number => "number",
            QueryFieldType.Date => "date",
            _ => "text",
        };
        string placeholder = schema?.Placeholder ?? (cond.Operator == QueryOperator.In ? "a, b, c" : "Value");

        var firstInput = new UIInput
        {
            Value = cond.Value ?? "",
            InputType = inputType,
            Placeholder = placeholder,
            Disabled = ReadOnly,
            Class = "h-7 min-w-[120px] flex-1 rounded-control border border-border bg-surface px-2 text-xs text-foreground outline-none focus:border-accent focus:ring-2 focus:ring-focus-ring",
            OnInput = e => UpdateCondition(cid, c => c.Value = e.Value),
        };
        firstInput.Attributes["data-slot"] = "arc-qb-value";

        if (cond.Operator != QueryOperator.Between)
        {
            return firstInput;
        }

        var secondInput = new UIInput
        {
            Value = cond.ValueTo ?? "",
            InputType = inputType,
            Placeholder = "To",
            Disabled = ReadOnly,
            Class = "h-7 min-w-[110px] flex-1 rounded-control border border-border bg-surface px-2 text-xs text-foreground outline-none focus:border-accent focus:ring-2 focus:ring-focus-ring",
            OnInput = e => UpdateCondition(cid, c => c.ValueTo = e.Value),
        };
        secondInput.Attributes["data-slot"] = "arc-qb-value-to";

        return new Div
        {
            Class = "flex min-w-[240px] flex-1 items-center gap-1.5",
            Children = [firstInput, new Span("–") { Class = "text-xs text-muted" }, secondInput],
        };
    }

    private static UIButton SmallActionButton(string label, Action onClick, string slot, bool danger = false)
    {
        var btn = new UIButton
        {
            Class = ArcParts.Cn(
                "rounded-control border px-2 py-1 text-[11px] font-medium cursor-pointer transition-colors",
                danger
                    ? "border-border bg-surface text-danger hover:bg-danger-subtle"
                    : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static QueryFieldSchema? FindField(IReadOnlyList<QueryFieldSchema> fields, string key)
    {
        for (int i = 0; i < fields.Count; i++)
        {
            if (string.Equals(fields[i].Key, key, StringComparison.Ordinal)) return fields[i];
        }
        return null;
    }

    private static bool ContainsOp(IReadOnlyList<QueryOperator> ops, QueryOperator op)
    {
        for (int i = 0; i < ops.Count; i++)
        {
            if (ops[i] == op) return true;
        }
        return false;
    }

    private static QueryGroup? FindGroupById(QueryGroup root, string id)
    {
        if (string.Equals(root.Id, id, StringComparison.Ordinal)) return root;
        for (int i = 0; i < root.Groups.Count; i++)
        {
            var found = FindGroupById(root.Groups[i], id);
            if (found is not null) return found;
        }
        return null;
    }

    private static bool TryFindConditionParent(QueryGroup group, string conditionId, out QueryGroup? parent, out int index)
    {
        for (int i = 0; i < group.Conditions.Count; i++)
        {
            if (string.Equals(group.Conditions[i].Id, conditionId, StringComparison.Ordinal))
            {
                parent = group;
                index = i;
                return true;
            }
        }
        for (int i = 0; i < group.Groups.Count; i++)
        {
            if (TryFindConditionParent(group.Groups[i], conditionId, out parent, out index))
            {
                return true;
            }
        }
        parent = null;
        index = -1;
        return false;
    }

    private static bool RemoveGroupRecursive(QueryGroup parent, string targetId)
    {
        for (int i = 0; i < parent.Groups.Count; i++)
        {
            if (string.Equals(parent.Groups[i].Id, targetId, StringComparison.Ordinal))
            {
                parent.Groups.RemoveAt(i);
                return true;
            }
            if (RemoveGroupRecursive(parent.Groups[i], targetId)) return true;
        }
        return false;
    }
}
