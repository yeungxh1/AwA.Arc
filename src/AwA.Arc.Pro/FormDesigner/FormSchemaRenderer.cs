using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Pro;

/// <summary>Context passed to <see cref="FormSchemaRenderer.FieldTemplate"/> for custom field rendering.</summary>
public sealed record FormSchemaFieldContext(
    FormFieldSchema Field,
    string Key,
    string? Value,
    string? Error,
    EffectiveFieldState State,
    bool FormReadOnly,
    IReadOnlyDictionary<string, string?> Values,
    IReadOnlyDictionary<string, EffectiveFieldState> FieldStates,
    IReadOnlyList<FieldRuleDiagnostic> RuleDiagnostics,
    Action<string?> SetValue,
    Ref<Element> FocusRef)
{
    /// <summary>True when the field is currently visible.</summary>
    public bool IsVisible => State.Visible;

    /// <summary>True when the field is currently disabled by conditional rules.</summary>
    public bool IsDisabled => !State.Enabled;

    /// <summary>True when the field is currently required.</summary>
    public bool IsRequired => State.Required;

    /// <summary>True when the field is currently read-only (either form-level or rule/schema-level).</summary>
    public bool IsReadOnly => FormReadOnly || State.ReadOnly;
}

/// <summary>
/// Live interactive form renderer consuming a declarative <see cref="FormSchema"/> produced by
/// <see cref="FormDesigner"/>. Supports 12-column responsive grid layout, all built-in field kinds
/// (Text, Number, Date, Select, Checkbox, Switch, TextArea, Lookup, SectionHeader), declarative conditional
/// field rules (Visible, Enabled, Required, ReadOnly, ClearWhenHidden), validation, controlled or uncontrolled
/// values, custom field templates, focus-on-error, and submission callbacks.
/// </summary>
public sealed partial class FormSchemaRenderer : Component
{
    private readonly State<int> _revision = new(0);
    private readonly Dictionary<string, string?> _internalValues = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Ref<Element>> _fieldRefs = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, EffectiveFieldState> _fieldStates = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _errors = new(StringComparer.OrdinalIgnoreCase);
    private FormSchema? _compiledSchema;
    private int _compiledRuleHash;
    private FieldRulePlan? _rulePlan;
    private IReadOnlyList<FieldRuleDiagnostic> _ruleDiagnostics = Array.Empty<FieldRuleDiagnostic>();
    private IReadOnlyList<FieldRuleDiagnostic> _lastNotifiedDiagnostics = Array.Empty<FieldRuleDiagnostic>();
    private string? _lastSchemaId;
    private int _lastSchemaFieldCount = -1;
    private bool _defaultsSeeded;
    private bool _rulesEvaluated;
    private string? _pendingFocusKey;

    /// <summary>Form schema to render.</summary>
    public FormSchema? Schema { get; set; }

    /// <summary>Optional controlled map of field key to string value.</summary>
    public IReadOnlyDictionary<string, string?>? Values { get; set; }

    /// <summary>Initial values used in uncontrolled mode.</summary>
    public IReadOnlyDictionary<string, string?>? DefaultValues { get; set; }

    /// <summary>Invoked whenever any field value changes.</summary>
    public Action<IReadOnlyDictionary<string, string?>>? ValuesChanged { get; set; }

    /// <summary>Invoked when <see cref="Submit"/> succeeds validation.</summary>
    public Action<IReadOnlyDictionary<string, string?>>? OnSubmit { get; set; }

    /// <summary>Invoked when <see cref="Submit"/> fails validation.</summary>
    public Action<IReadOnlyDictionary<string, string>>? OnValidationFailed { get; set; }

    /// <summary>Invoked whenever conditional rule diagnostics change.</summary>
    public Action<IReadOnlyList<FieldRuleDiagnostic>>? OnRuleDiagnosticsChanged { get; set; }

    /// <summary>Optional custom field renderer override. Return null to fall back to the built-in control.</summary>
    public Func<FormSchemaFieldContext, Node?>? FieldTemplate { get; set; }

    /// <summary>Disables/locks all inputs as read-only.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>
    /// When false (default), hidden fields are excluded from the dictionary passed to <see cref="OnSubmit"/>
    /// while preserving their stored value in <see cref="CurrentValues"/> unless <see cref="FormFieldSchema.ClearWhenHidden"/> is enabled.
    /// </summary>
    public bool IncludeHiddenFieldsInSubmit { get; set; }

    /// <summary>Shows the bottom Submit/Reset action bar (default true).</summary>
    public bool ShowActions { get; set; } = true;

    /// <summary>Label for the primary submit button.</summary>
    public string SubmitLabel { get; set; } = "Submit";

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current effective values snapshot (preserves hidden values unless cleared via <see cref="FormFieldSchema.ClearWhenHidden"/>).</summary>
    public IReadOnlyDictionary<string, string?> CurrentValues => BuildSnapshot();

    /// <summary>Current validation errors keyed by field key.</summary>
    public IReadOnlyDictionary<string, string> ValidationErrors => _errors;

    /// <summary>Current effective states keyed by field key after evaluating conditional rules.</summary>
    public IReadOnlyDictionary<string, EffectiveFieldState> FieldStates
    {
        get
        {
            EnsureEvaluated(BuildSnapshot(), pruneStaleErrors: false);
            return new Dictionary<string, EffectiveFieldState>(_fieldStates, StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <summary>Structured diagnostics reported by conditional field rules.</summary>
    public IReadOnlyList<FieldRuleDiagnostic> RuleDiagnostics
    {
        get
        {
            EnsureEvaluated(BuildSnapshot(), pruneStaleErrors: false);
            return _ruleDiagnostics;
        }
    }

    /// <summary>Gets the current effective state for <paramref name="key"/>.</summary>
    public EffectiveFieldState GetFieldState(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return EffectiveFieldState.Default;
        EnsureEvaluated(BuildSnapshot(), pruneStaleErrors: false);
        return _fieldStates.TryGetValue(key, out var state) ? state : EffectiveFieldState.Default;
    }

    /// <summary>Gets the current string value for <paramref name="key"/>.</summary>
    public string? GetValue(string key)
    {
        EnsureDefaults();
        if (Values is not null && Values.TryGetValue(key, out string? v)) return v;
        return _internalValues.TryGetValue(key, out string? iv) ? iv : null;
    }

    /// <summary>Updates a single field value, evaluates affected conditional rules, and triggers <see cref="ValuesChanged"/>.</summary>
    public void SetValue(string key, string? value)
    {
        if (ReadOnly || string.IsNullOrWhiteSpace(key)) return;
        EnsureDefaults();
        var current = BuildSnapshot();
        EnsureEvaluated(current, pruneStaleErrors: false);

        if (_fieldStates.TryGetValue(key, out var targetState) && (!targetState.Enabled || targetState.ReadOnly))
        {
            return;
        }

        var prevStates = new Dictionary<string, EffectiveFieldState>(_fieldStates, StringComparer.OrdinalIgnoreCase);
        var next = current;
        next[key] = value;
        if (Values is null)
        {
            _internalValues[key] = value;
        }

        _errors.Remove(key);

        if (_rulePlan is { HasAnyRules: true })
        {
            _rulePlan.EvaluateIncremental(
                changedFieldKey: key,
                isHeaderFieldChangeInRowScope: false,
                states: _fieldStates,
                currentScopeValueReader: k => next.TryGetValue(k, out string? v) ? v : null,
                headerValueReader: null,
                lineIndex: null,
                header: null,
                row: null,
                document: null,
                onClearHiddenField: clearKey =>
                {
                    next[clearKey] = null;
                    if (Values is null)
                    {
                        _internalValues[clearKey] = null;
                    }
                },
                out var diagnostics,
                out _);

            UpdateRuleDiagnostics(diagnostics);
            PruneStaleErrors(prevStates);
        }

        ValuesChanged?.Invoke(next);
        _revision.Value = _revision.Peek() + 1;
    }

    /// <summary>Focuses the control associated with <paramref name="key"/> when mounted.</summary>
    public bool FocusField(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return false;
        if (_fieldRefs.TryGetValue(key, out var elRef) && elRef.Current is { IsAttached: true } el)
        {
            (FindFocusableElement(el) ?? el).Focus();
            _pendingFocusKey = null;
            return true;
        }
        if (IsMounted)
        {
            _pendingFocusKey = key;
        }
        return false;
    }

    /// <summary>Focuses the first field that currently has a validation error (in schema grid order).</summary>
    public bool FocusFirstError()
    {
        if (_errors.Count == 0) return false;
        FormSchema? schema = Schema;
        if (schema is not null)
        {
            foreach (FormFieldSchema f in schema.Fields
                .Where(static x => x.Kind != FormDesignerFieldKind.SectionHeader)
                .OrderBy(static x => x.Row)
                .ThenBy(static x => x.Column))
            {
                string key = ResolveKey(f);
                if (_errors.ContainsKey(key))
                {
                    return FocusField(key);
                }
            }
        }
        foreach (string key in _errors.Keys)
        {
            return FocusField(key);
        }
        return false;
    }

    /// <summary>Runs schema validation against visible fields, updates inline error messages, and focuses the first invalid field.</summary>
    public bool Validate() => Validate(focusFirstError: true);

    /// <summary>Runs schema validation against visible fields and optionally focuses the first invalid field.</summary>
    public bool Validate(bool focusFirstError)
    {
        EnsureDefaults();
        if (Schema is null)
        {
            _errors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            return true;
        }

        var snapshot = BuildSnapshot();
        _errors = Schema.Validate(snapshot, out var eval);
        SyncStateFromEvaluation(eval, pruneStaleErrors: false);
        _rulesEvaluated = true;

        if (_errors.Count > 0 && focusFirstError)
        {
            FocusFirstError();
        }

        _revision.Value = _revision.Peek() + 1;
        return _errors.Count == 0;
    }

    /// <summary>Validates the form and invokes <see cref="OnSubmit"/> (excluding hidden fields by default) or <see cref="OnValidationFailed"/>.</summary>
    public bool Submit()
    {
        if (!Validate(focusFirstError: true))
        {
            OnValidationFailed?.Invoke(new Dictionary<string, string>(_errors, StringComparer.OrdinalIgnoreCase));
            return false;
        }

        var snapshot = BuildSnapshot();
        if (!IncludeHiddenFieldsInSubmit && _rulePlan is { HasAnyRules: true })
        {
            var filtered = new Dictionary<string, string?>(snapshot.Count, StringComparer.OrdinalIgnoreCase);
            foreach (var kv in snapshot)
            {
                if (!_fieldStates.TryGetValue(kv.Key, out var st) || st.Visible)
                {
                    filtered[kv.Key] = kv.Value;
                }
            }
            OnSubmit?.Invoke(filtered);
            return true;
        }

        OnSubmit?.Invoke(snapshot);
        return true;
    }

    /// <summary>Resets all values back to schema defaults and clears validation errors.</summary>
    public void Reset()
    {
        _internalValues.Clear();
        _errors.Clear();
        _defaultsSeeded = false;
        _rulesEvaluated = false;
        EnsureDefaults();
        var snapshot = BuildSnapshot();
        EvaluateAll(snapshot, pruneStaleErrors: false);
        ValuesChanged?.Invoke(snapshot);
        _revision.Value = _revision.Peek() + 1;
    }

    private void EnsureDefaults()
    {
        FormSchema? schema = Schema;
        bool schemaChanged = schema is not null
            && (!string.Equals(_lastSchemaId, schema.Id, StringComparison.Ordinal)
                || _lastSchemaFieldCount != schema.Fields.Count);

        if (!_defaultsSeeded || schemaChanged)
        {
            _lastSchemaId = schema?.Id;
            _lastSchemaFieldCount = schema?.Fields.Count ?? -1;
            _defaultsSeeded = true;
            _rulesEvaluated = false;

            if (schema is not null)
            {
                foreach (FormFieldSchema f in schema.Fields)
                {
                    if (f.Kind == FormDesignerFieldKind.SectionHeader) continue;
                    string key = ResolveKey(f);
                    if (!_internalValues.ContainsKey(key) && f.DefaultValue is not null)
                    {
                        _internalValues[key] = f.DefaultValue;
                    }
                }
            }
            if (DefaultValues is not null)
            {
                foreach (KeyValuePair<string, string?> kv in DefaultValues)
                {
                    if (!_internalValues.ContainsKey(kv.Key))
                    {
                        _internalValues[kv.Key] = kv.Value;
                    }
                }
            }
        }
    }

    private Dictionary<string, string?> BuildSnapshot()
    {
        EnsureDefaults();
        var map = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (Schema is not null)
        {
            foreach (FormFieldSchema f in Schema.Fields)
            {
                if (f.Kind == FormDesignerFieldKind.SectionHeader) continue;
                string key = ResolveKey(f);
                map[key] = f.DefaultValue;
            }
        }
        foreach (KeyValuePair<string, string?> kv in _internalValues)
        {
            map[kv.Key] = kv.Value;
        }
        if (Values is not null)
        {
            foreach (KeyValuePair<string, string?> kv in Values)
            {
                map[kv.Key] = kv.Value;
            }
        }
        return map;
    }

    private bool EnsurePlanCompiled(FormSchema schema)
    {
        int hash = ComputeRuleHash(schema);
        if (_rulePlan is not null && ReferenceEquals(_compiledSchema, schema) && _compiledRuleHash == hash)
        {
            return false;
        }

        _rulePlan = schema.CompileRulePlan();
        _compiledSchema = schema;
        _compiledRuleHash = hash;
        _rulesEvaluated = false;
        return true;
    }

    private void EnsureEvaluated(IReadOnlyDictionary<string, string?> values, bool pruneStaleErrors)
    {
        FormSchema schema = Schema ?? FormSchema.CreateDefault();
        bool rebuilt = EnsurePlanCompiled(schema);
        if (rebuilt || !_rulesEvaluated || Values is not null)
        {
            EvaluateAll(values, pruneStaleErrors);
        }
    }

    private void EvaluateAll(IReadOnlyDictionary<string, string?> values, bool pruneStaleErrors)
    {
        FormSchema schema = Schema ?? FormSchema.CreateDefault();
        EnsurePlanCompiled(schema);
        var eval = _rulePlan!.EvaluateAll(key => values.TryGetValue(key, out string? v) ? v : null);
        SyncStateFromEvaluation(eval, pruneStaleErrors);
        _rulesEvaluated = true;
    }

    private void SyncStateFromEvaluation(FieldRuleEvaluationResult eval, bool pruneStaleErrors)
    {
        Dictionary<string, EffectiveFieldState>? prevStates = pruneStaleErrors && _errors.Count > 0
            ? new Dictionary<string, EffectiveFieldState>(_fieldStates, StringComparer.OrdinalIgnoreCase)
            : null;

        _fieldStates.Clear();
        foreach (var kv in eval.States)
        {
            _fieldStates[kv.Key] = kv.Value;
        }

        UpdateRuleDiagnostics(eval.Diagnostics);

        if (prevStates is not null)
        {
            PruneStaleErrors(prevStates);
        }
    }

    private void PruneStaleErrors(Dictionary<string, EffectiveFieldState> prevStates)
    {
        if (_errors.Count == 0) return;

        List<string>? toRemove = null;
        foreach (string errKey in _errors.Keys)
        {
            if (!_fieldStates.TryGetValue(errKey, out var next)) continue;
            bool hadPrev = prevStates.TryGetValue(errKey, out var prev);
            if (!next.Visible
                || (hadPrev && ((prev.Required && !next.Required)
                    || prev.Enabled != next.Enabled
                    || prev.ReadOnly != next.ReadOnly)))
            {
                toRemove ??= new List<string>();
                toRemove.Add(errKey);
            }
        }

        if (toRemove is not null)
        {
            for (int i = 0; i < toRemove.Count; i++)
            {
                _errors.Remove(toRemove[i]);
            }
        }
    }

    private void UpdateRuleDiagnostics(IReadOnlyList<FieldRuleDiagnostic> diagnostics)
    {
        _ruleDiagnostics = diagnostics;
        if (!DiagnosticsEqual(_lastNotifiedDiagnostics, diagnostics))
        {
            _lastNotifiedDiagnostics = diagnostics;
            OnRuleDiagnosticsChanged?.Invoke(diagnostics);
        }
    }

    private Ref<Element> GetOrCreateFieldRef(string key)
    {
        if (!_fieldRefs.TryGetValue(key, out var elRef))
        {
            elRef = new Ref<Element>();
            _fieldRefs[key] = elRef;
        }
        return elRef;
    }

    protected override Node Build()
    {
        var themeTokens = ArcThemeManager.Tokens;
        _ = _revision.Value;
        EnsureDefaults();

        FormSchema schema = Schema ?? FormSchema.CreateDefault();
        int cols = Math.Clamp(schema.Columns, 1, 24);
        var values = BuildSnapshot();
        EnsureEvaluated(values, pruneStaleErrors: true);

        UseEffect(() =>
        {
            if (_pendingFocusKey is { } focusKey
                && _fieldRefs.TryGetValue(focusKey, out var elRef)
                && elRef.Current is { IsAttached: true } el)
            {
                _pendingFocusKey = null;
                (FindFocusableElement(el) ?? el).Focus();
            }
            return null;
        });

        var ordered = schema.Fields
            .OrderBy(static f => f.Row)
            .ThenBy(static f => f.Column)
            .ToList();

        var gridItems = new NodeList(ordered.Count);
        IReadOnlyDictionary<string, EffectiveFieldState>? stateSnapshot = FieldTemplate is not null
            ? new Dictionary<string, EffectiveFieldState>(_fieldStates, StringComparer.OrdinalIgnoreCase)
            : null;

        foreach (FormFieldSchema f in ordered)
        {
            string key = ResolveKey(f);
            EffectiveFieldState state = _fieldStates.TryGetValue(key, out var st) ? st : EffectiveFieldState.Default;
            if (!state.Visible)
            {
                _fieldRefs.Remove(key);
                continue;
            }

            int column = Math.Clamp(f.Column, 0, cols - 1);
            int span = Math.Clamp(f.ColumnSpan, 1, cols - column);
            long row = Math.Max(0, f.Row) + 1L;
            values.TryGetValue(key, out string? currentVal);
            _errors.TryGetValue(key, out string? error);
            var elRef = GetOrCreateFieldRef(key);

            gridItems.Add(new FormSchemaFieldHost
            {
                Key = key,
                Owner = this,
                Field = f,
                FieldKey = key,
                Value = currentVal,
                Error = error,
                EffectiveState = state,
                FormReadOnly = ReadOnly,
                Column = column,
                ColumnSpan = span,
                Row = row,
                FocusRef = elRef,
                ThemeTokens = themeTokens,
                FieldTemplate = FieldTemplate,
                AllValues = FieldTemplate is not null ? values : null,
                AllFieldStates = stateSnapshot,
                RuleDiagnostics = _ruleDiagnostics,
            });
        }

        var rootKids = new NodeList(4);
        if (!string.IsNullOrWhiteSpace(schema.Title) || !string.IsNullOrWhiteSpace(schema.Description))
        {
            var headerKids = new NodeList(2);
            if (!string.IsNullOrWhiteSpace(schema.Title))
            {
                headerKids.Add(new UIText(schema.Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrWhiteSpace(schema.Description))
            {
                headerKids.Add(new UIText(schema.Description) { Class = "text-xs text-muted" });
            }
            rootKids.Add(new Div { Class = "flex flex-col gap-0.5 border-b border-border-subtle pb-2", Children = headerKids });
        }

        rootKids.Add(new Div
        {
            Class = "grid gap-3",
            Style = string.Format(CultureInfo.InvariantCulture, "grid-template-columns: repeat({0}, minmax(0, 1fr));", cols),
            Children = gridItems,
        });

        if (ShowActions)
        {
            var submitBtn = new UIButton(SubmitLabel)
            {
                Disabled = ReadOnly,
                Class = "h-8 rounded-control border-0 bg-accent px-3.5 text-xs font-medium text-accent-foreground hover:opacity-90 disabled:opacity-40 cursor-pointer",
                OnClick = _ => Submit(),
            };
            submitBtn.Attributes["type"] = "button";
            submitBtn.Attributes["data-slot"] = "arc-form-renderer-submit";

            var resetBtn = new UIButton("Reset")
            {
                Disabled = ReadOnly,
                Class = "h-8 rounded-control border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
                OnClick = _ => Reset(),
            };
            resetBtn.Attributes["type"] = "button";
            resetBtn.Attributes["data-slot"] = "arc-form-renderer-reset";

            rootKids.Add(new Div
            {
                Class = "flex items-center justify-end gap-2 border-t border-border-subtle pt-3",
                Children = [resetBtn, submitBtn],
            });
        }

        var root = new Div { Children = rootKids };
        return ArcProParts.Style(
            root,
            "arc-form-schema-renderer",
            "flex w-full flex-col gap-3 rounded-panel border border-border bg-surface p-4 text-foreground",
            Class,
            Rest);
    }

    internal static Node BuildFieldControl(
        FormSchemaRenderer owner,
        FormFieldSchema field,
        string key,
        string? currentVal,
        string? error,
        EffectiveFieldState state,
        bool formReadOnly,
        Ref<Element> focusRef)
    {
        if (field.Kind == FormDesignerFieldKind.SectionHeader)
        {
            var hdr = new Div
            {
                Class = "border-b border-border-subtle pb-1 pt-2",
                Children =
                [
                    new UIText(string.IsNullOrWhiteSpace(field.Label) ? "Section" : field.Label)
                    {
                        Class = "text-xs font-semibold uppercase tracking-wide text-secondary",
                    },
                ],
            };
            hdr.Attributes["data-slot"] = "arc-form-renderer-section";
            return hdr;
        }

        string textVal = currentVal ?? string.Empty;
        bool isDisabled = !state.Enabled;
        bool isReadOnly = formReadOnly || state.ReadOnly;
        bool cannotEdit = isDisabled || isReadOnly;

        var kids = new NodeList(4);
        string labelText = state.Required ? $"{field.Label} *" : field.Label;
        if (field.Kind is not FormDesignerFieldKind.Checkbox and not FormDesignerFieldKind.Switch)
        {
            kids.Add(new UIText(labelText)
            {
                Class = ArcProParts.Cn("text-xs font-medium", isDisabled ? "text-muted" : "text-foreground"),
            });
        }

        string borderCls = error is not null ? "border-destructive" : "border-border";

        switch (field.Kind)
        {
            case FormDesignerFieldKind.TextArea:
            {
                var ta = new UITextArea
                {
                    Ref = focusRef,
                    Value = textVal,
                    Placeholder = field.Placeholder ?? string.Empty,
                    Disabled = isDisabled,
                    ReadOnly = isReadOnly,
                    Class = ArcProParts.Cn("min-h-[72px] w-full rounded-control border bg-background p-2 text-xs text-foreground outline-none focus:border-accent disabled:cursor-not-allowed disabled:opacity-60", borderCls),
                    OnInput = e => owner.SetValue(key, e.Value),
                };
                ta.Attributes["aria-label"] = field.Label;
                ta.Attributes["data-field-control"] = key;
                if (state.Required) ta.Attributes["aria-required"] = "true";
                if (error is not null) ta.Attributes["aria-invalid"] = "true";
                if (isReadOnly) ta.Attributes["aria-readonly"] = "true";
                kids.Add(ta);
                break;
            }
            case FormDesignerFieldKind.Checkbox:
            {
                bool isChecked = string.Equals(textVal, "true", StringComparison.OrdinalIgnoreCase);
                kids.Add(new Checkbox
                {
                    Ref = focusRef,
                    Checked = isChecked,
                    Disabled = cannotEdit,
                    Label = labelText,
                    CheckedChanged = v => owner.SetValue(key, v ? "true" : "false"),
                });
                break;
            }
            case FormDesignerFieldKind.Switch:
            {
                bool isOn = string.Equals(textVal, "true", StringComparison.OrdinalIgnoreCase);
                kids.Add(new Switch
                {
                    Ref = focusRef,
                    Checked = isOn,
                    Disabled = cannotEdit,
                    Label = labelText,
                    CheckedChanged = v => owner.SetValue(key, v ? "true" : "false"),
                });
                break;
            }
            case FormDesignerFieldKind.Select:
            case FormDesignerFieldKind.Lookup:
            {
                bool hasInput = field.Kind == FormDesignerFieldKind.Lookup || field.Options.Count == 0;
                var optBtns = new NodeList(Math.Max(1, field.Options.Count));
                if (field.Options.Count > 0)
                {
                    for (int i = 0; i < field.Options.Count; i++)
                    {
                        FormFieldOption opt = field.Options[i];
                        string optVal = opt.Value;
                        bool active = string.Equals(textVal, optVal, StringComparison.OrdinalIgnoreCase);
                        var btn = new UIButton(string.IsNullOrWhiteSpace(opt.Label) ? optVal : opt.Label)
                        {
                            Ref = !hasInput && i == 0 ? focusRef : null,
                            Disabled = cannotEdit,
                            Class = ArcProParts.Cn(
                                "h-7 rounded-control border px-2.5 text-xs font-medium cursor-pointer disabled:cursor-not-allowed disabled:opacity-50",
                                active
                                    ? "border-accent bg-accent-subtle text-accent"
                                    : "border-border bg-background text-secondary hover:bg-surface-muted"),
                            OnClick = _ => owner.SetValue(key, optVal),
                        };
                        btn.Attributes["type"] = "button";
                        btn.Attributes["aria-pressed"] = active ? "true" : "false";
                        if (isReadOnly && !isDisabled) btn.Attributes["aria-readonly"] = "true";
                        optBtns.Add(btn);
                    }
                    kids.Add(new Div { Class = "flex flex-wrap gap-1.5", Children = optBtns });
                }

                if (hasInput)
                {
                    var input = new UIInput
                    {
                        Ref = focusRef,
                        Value = textVal,
                        Placeholder = field.Placeholder ?? (field.Kind == FormDesignerFieldKind.Lookup ? "Search or enter code..." : "Select value..."),
                        Disabled = isDisabled,
                        ReadOnly = isReadOnly,
                        Class = ArcProParts.Cn("h-8 w-full rounded-control border bg-background px-2.5 text-xs text-foreground outline-none focus:border-accent disabled:cursor-not-allowed disabled:opacity-60", borderCls),
                        OnInput = e => owner.SetValue(key, e.Value),
                    };
                    input.Attributes["aria-label"] = field.Label;
                    input.Attributes["data-field-control"] = key;
                    if (state.Required) input.Attributes["aria-required"] = "true";
                    if (error is not null) input.Attributes["aria-invalid"] = "true";
                    if (isReadOnly) input.Attributes["aria-readonly"] = "true";
                    kids.Add(input);
                }
                break;
            }
            default:
            {
                var input = new UIInput
                {
                    Ref = focusRef,
                    Value = textVal,
                    Placeholder = field.Placeholder ?? (field.Kind == FormDesignerFieldKind.Date ? "YYYY-MM-DD" : string.Empty),
                    Disabled = isDisabled,
                    ReadOnly = isReadOnly,
                    Class = ArcProParts.Cn("h-8 w-full rounded-control border bg-background px-2.5 text-xs text-foreground outline-none focus:border-accent disabled:cursor-not-allowed disabled:opacity-60", borderCls),
                    OnInput = e => owner.SetValue(key, e.Value),
                };
                input.Attributes["aria-label"] = field.Label;
                input.Attributes["data-field-control"] = key;
                if (state.Required) input.Attributes["aria-required"] = "true";
                if (error is not null) input.Attributes["aria-invalid"] = "true";
                if (isReadOnly) input.Attributes["aria-readonly"] = "true";
                kids.Add(input);
                break;
            }
        }

        if (!string.IsNullOrWhiteSpace(field.Description) && error is null)
        {
            kids.Add(new UIText(field.Description) { Class = "text-[11px] text-muted" });
        }
        if (error is not null)
        {
            var errEl = new UIText(error) { Class = "text-[11px] font-medium text-destructive" };
            errEl.Attributes["data-slot"] = "arc-form-renderer-error";
            errEl.Attributes["role"] = "alert";
            kids.Add(errEl);
        }

        return new Div { Class = "flex flex-col gap-1", Children = kids };
    }

    private static string ResolveKey(FormFieldSchema f)
        => string.IsNullOrWhiteSpace(f.Key) ? f.Id : f.Key;

    private static int ComputeRuleHash(FormSchema schema)
    {
        var h = new HashCode();
        h.Add(schema.Id, StringComparer.Ordinal);
        h.Add(schema.Fields.Count);
        for (int i = 0; i < schema.Fields.Count; i++)
        {
            var f = schema.Fields[i];
            h.Add(ResolveKey(f), StringComparer.OrdinalIgnoreCase);
            h.Add(f.ReadOnly);
            h.Add(f.ClearWhenHidden);
            h.Add(f.Validation.Required);
            h.Add(f.Rules?.Count ?? 0);
        }
        return h.ToHashCode();
    }

    private static bool DiagnosticsEqual(IReadOnlyList<FieldRuleDiagnostic> a, IReadOnlyList<FieldRuleDiagnostic> b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i]) return false;
        }
        return true;
    }

    private static Element? FindFocusableElement(Element root)
    {
        if (IsDirectlyFocusable(root)) return root;
        foreach (var child in root.Children)
        {
            var found = FindFocusableElement(child);
            if (found is not null) return found;
        }
        return null;
    }

    private static bool IsDirectlyFocusable(Element el)
        => el is InputElement
            || string.Equals(el.Tag, "input", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.Tag, "textarea", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.Tag, "select", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.Tag, "button", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.GetAttribute("role"), "combobox", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.GetAttribute("role"), "checkbox", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.GetAttribute("role"), "switch", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Keyed memoized field cell host avoiding rebuilds of unaffected fields when another field changes.</summary>
internal sealed partial class FormSchemaFieldHost : Component
{
    public FormSchemaRenderer Owner { get; set; } = null!;
    public FormFieldSchema Field { get; set; } = null!;
    public string FieldKey { get; set; } = string.Empty;
    public string? Value { get; set; }
    public string? Error { get; set; }
    public EffectiveFieldState EffectiveState { get; set; }
    public bool FormReadOnly { get; set; }
    public int Column { get; set; }
    public int ColumnSpan { get; set; } = 6;
    public long Row { get; set; } = 1;
    public Ref<Element> FocusRef { get; set; } = null!;
    public object? ThemeTokens { get; set; }
    public Func<FormSchemaFieldContext, Node?>? FieldTemplate { get; set; }
    public IReadOnlyDictionary<string, string?>? AllValues { get; set; }
    public IReadOnlyDictionary<string, EffectiveFieldState>? AllFieldStates { get; set; }
    public IReadOnlyList<FieldRuleDiagnostic> RuleDiagnostics { get; set; } = Array.Empty<FieldRuleDiagnostic>();

    protected override bool PropsEqual(Component other)
    {
        if (other is not FormSchemaFieldHost o) return false;
        if (FieldTemplate is not null || o.FieldTemplate is not null) return false;
        return ReferenceEquals(Owner, o.Owner)
            && ReferenceEquals(Field, o.Field)
            && string.Equals(FieldKey, o.FieldKey, StringComparison.OrdinalIgnoreCase)
            && string.Equals(Value, o.Value, StringComparison.Ordinal)
            && string.Equals(Error, o.Error, StringComparison.Ordinal)
            && EffectiveState == o.EffectiveState
            && FormReadOnly == o.FormReadOnly
            && Column == o.Column
            && ColumnSpan == o.ColumnSpan
            && Row == o.Row
            && ReferenceEquals(FocusRef, o.FocusRef)
            && ReferenceEquals(ThemeTokens, o.ThemeTokens);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (FormSchemaFieldHost)other;
        Owner = o.Owner;
        Field = o.Field;
        FieldKey = o.FieldKey;
        Value = o.Value;
        Error = o.Error;
        EffectiveState = o.EffectiveState;
        FormReadOnly = o.FormReadOnly;
        Column = o.Column;
        ColumnSpan = o.ColumnSpan;
        Row = o.Row;
        FocusRef = o.FocusRef;
        ThemeTokens = o.ThemeTokens;
        FieldTemplate = o.FieldTemplate;
        AllValues = o.AllValues;
        AllFieldStates = o.AllFieldStates;
        RuleDiagnostics = o.RuleDiagnostics;
    }

    protected override Node Build()
    {
        Node? content = null;
        if (FieldTemplate is not null)
        {
            var ctx = new FormSchemaFieldContext(
                Field,
                FieldKey,
                Value,
                Error,
                EffectiveState,
                FormReadOnly,
                AllValues ?? Owner.CurrentValues,
                AllFieldStates ?? Owner.FieldStates,
                RuleDiagnostics,
                next => Owner.SetValue(FieldKey, next),
                FocusRef);
            content = FieldTemplate(ctx);
        }

        content ??= FormSchemaRenderer.BuildFieldControl(
            Owner,
            Field,
            FieldKey,
            Value,
            Error,
            EffectiveState,
            FormReadOnly,
            FocusRef);

        var cell = new Div
        {
            Class = "flex flex-col gap-1",
            Style = FormattableString.Invariant($"grid-column: {Column + 1} / span {ColumnSpan}; grid-row: {Row};"),
            Children = [content],
        };
        cell.Attributes["data-slot"] = "arc-form-renderer-field";
        cell.Attributes["data-field-key"] = FieldKey;
        if (EffectiveState.Required) cell.Attributes["data-field-required"] = "true";
        if (!EffectiveState.Enabled) cell.Attributes["data-field-disabled"] = "true";
        if (FormReadOnly || EffectiveState.ReadOnly) cell.Attributes["data-field-readonly"] = "true";
        return cell;
    }
}
