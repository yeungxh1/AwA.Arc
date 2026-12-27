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

/// <summary>
/// Live interactive form renderer consuming a declarative <see cref="FormSchema"/> produced by
/// <see cref="FormDesigner"/>. Supports 12-column responsive grid layout, all built-in field kinds
/// (Text, Number, Date, Select, Checkbox, Switch, TextArea, Lookup, SectionHeader), validation,
/// controlled or uncontrolled values, and submission callbacks.
/// </summary>
public sealed partial class FormSchemaRenderer : Component
{
    private readonly State<int> _revision = new(0);
    private readonly Dictionary<string, string?> _internalValues = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _errors = new(StringComparer.OrdinalIgnoreCase);
    private string? _lastSchemaId;
    private int _lastSchemaFieldCount = -1;
    private bool _defaultsSeeded;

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

    /// <summary>Disables all inputs.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Shows the bottom Submit/Reset action bar (default true).</summary>
    public bool ShowActions { get; set; } = true;

    /// <summary>Label for the primary submit button.</summary>
    public string SubmitLabel { get; set; } = "Submit";

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current effective values snapshot.</summary>
    public IReadOnlyDictionary<string, string?> CurrentValues => BuildSnapshot();

    /// <summary>Current validation errors keyed by field key.</summary>
    public IReadOnlyDictionary<string, string> ValidationErrors => _errors;

    /// <summary>Gets the current string value for <paramref name="key"/>.</summary>
    public string? GetValue(string key)
    {
        EnsureDefaults();
        if (Values is not null && Values.TryGetValue(key, out string? v)) return v;
        return _internalValues.TryGetValue(key, out string? iv) ? iv : null;
    }

    /// <summary>Updates a single field value and triggers <see cref="ValuesChanged"/>.</summary>
    public void SetValue(string key, string? value)
    {
        if (ReadOnly || string.IsNullOrWhiteSpace(key)) return;
        EnsureDefaults();
        var next = BuildSnapshot();
        next[key] = value;
        if (Values is null)
        {
            _internalValues[key] = value;
        }
        _errors.Remove(key);
        ValuesChanged?.Invoke(next);
        _revision.Value = _revision.Peek() + 1;
    }

    /// <summary>Runs schema validation against current values and updates inline error messages.</summary>
    public bool Validate()
    {
        EnsureDefaults();
        if (Schema is null)
        {
            _errors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            return true;
        }
        _errors = Schema.Validate(BuildSnapshot());
        _revision.Value = _revision.Peek() + 1;
        return _errors.Count == 0;
    }

    /// <summary>Validates the form and invokes <see cref="OnSubmit"/> or <see cref="OnValidationFailed"/>.</summary>
    public bool Submit()
    {
        if (!Validate())
        {
            OnValidationFailed?.Invoke(new Dictionary<string, string>(_errors, StringComparer.OrdinalIgnoreCase));
            return false;
        }
        OnSubmit?.Invoke(BuildSnapshot());
        return true;
    }

    /// <summary>Resets all values back to schema defaults and clears validation errors.</summary>
    public void Reset()
    {
        _internalValues.Clear();
        _errors.Clear();
        _defaultsSeeded = false;
        EnsureDefaults();
        ValuesChanged?.Invoke(BuildSnapshot());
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

            if (schema is not null)
            {
                foreach (FormFieldSchema f in schema.Fields)
                {
                    if (f.Kind == FormDesignerFieldKind.SectionHeader) continue;
                    string key = string.IsNullOrWhiteSpace(f.Key) ? f.Id : f.Key;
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
                string key = string.IsNullOrWhiteSpace(f.Key) ? f.Id : f.Key;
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

    protected override Node Build()
    {
        _ = ArcThemeManager.Tokens;
        _ = _revision.Value;
        EnsureDefaults();

        FormSchema schema = Schema ?? FormSchema.CreateDefault();
        int cols = Math.Clamp(schema.Columns, 1, 24);
        var values = BuildSnapshot();

        var ordered = schema.Fields
            .OrderBy(static f => f.Row)
            .ThenBy(static f => f.Column)
            .ToList();

        var gridItems = new NodeList(ordered.Count);
        foreach (FormFieldSchema f in ordered)
        {
            int span = Math.Clamp(f.ColumnSpan, 1, cols);
            var cell = new Div
            {
                Class = "flex flex-col gap-1",
                Style = string.Format(CultureInfo.InvariantCulture, "grid-column: span {0} / span {0};", span),
                Children = [BuildFieldControl(f, values)],
            };
            cell.Attributes["data-slot"] = "arc-form-renderer-field";
            cell.Attributes["data-field-key"] = string.IsNullOrWhiteSpace(f.Key) ? f.Id : f.Key;
            gridItems.Add(cell);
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

    private Node BuildFieldControl(FormFieldSchema field, IReadOnlyDictionary<string, string?> values)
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

        string key = string.IsNullOrWhiteSpace(field.Key) ? field.Id : field.Key;
        values.TryGetValue(key, out string? currentVal);
        string textVal = currentVal ?? string.Empty;
        bool isDisabled = ReadOnly || field.ReadOnly;
        _errors.TryGetValue(key, out string? error);

        var kids = new NodeList(4);
        string labelText = field.Validation.Required ? $"{field.Label} *" : field.Label;
        if (field.Kind is not FormDesignerFieldKind.Checkbox and not FormDesignerFieldKind.Switch)
        {
            kids.Add(new UIText(labelText) { Class = "text-xs font-medium text-foreground" });
        }

        string borderCls = error is not null ? "border-destructive" : "border-border";

        switch (field.Kind)
        {
            case FormDesignerFieldKind.TextArea:
            {
                var ta = new UITextArea
                {
                    Value = textVal,
                    Placeholder = field.Placeholder ?? string.Empty,
                    Disabled = isDisabled,
                    Class = ArcProParts.Cn("min-h-[72px] w-full rounded-control border bg-background p-2 text-xs text-foreground outline-none focus:border-accent", borderCls),
                    OnInput = e => SetValue(key, e.Value),
                };
                ta.Attributes["aria-label"] = field.Label;
                kids.Add(ta);
                break;
            }
            case FormDesignerFieldKind.Checkbox:
            {
                bool isChecked = string.Equals(textVal, "true", StringComparison.OrdinalIgnoreCase);
                kids.Add(new Checkbox
                {
                    Checked = isChecked,
                    Disabled = isDisabled,
                    Label = labelText,
                    CheckedChanged = v => SetValue(key, v ? "true" : "false"),
                });
                break;
            }
            case FormDesignerFieldKind.Switch:
            {
                bool isOn = string.Equals(textVal, "true", StringComparison.OrdinalIgnoreCase);
                kids.Add(new Switch
                {
                    Checked = isOn,
                    Disabled = isDisabled,
                    Label = labelText,
                    CheckedChanged = v => SetValue(key, v ? "true" : "false"),
                });
                break;
            }
            case FormDesignerFieldKind.Select:
            case FormDesignerFieldKind.Lookup:
            {
                var optBtns = new NodeList(Math.Max(1, field.Options.Count));
                if (field.Options.Count > 0)
                {
                    foreach (FormFieldOption opt in field.Options)
                    {
                        string optVal = opt.Value;
                        bool active = string.Equals(textVal, optVal, StringComparison.OrdinalIgnoreCase);
                        var btn = new UIButton(string.IsNullOrWhiteSpace(opt.Label) ? optVal : opt.Label)
                        {
                            Disabled = isDisabled,
                            Class = ArcProParts.Cn(
                                "h-7 rounded-control border px-2.5 text-xs font-medium cursor-pointer",
                                active
                                    ? "border-accent bg-accent-subtle text-accent"
                                    : "border-border bg-background text-secondary hover:bg-surface-muted"),
                            OnClick = _ => SetValue(key, optVal),
                        };
                        btn.Attributes["type"] = "button";
                        btn.Attributes["aria-pressed"] = active ? "true" : "false";
                        optBtns.Add(btn);
                    }
                    kids.Add(new Div { Class = "flex flex-wrap gap-1.5", Children = optBtns });
                }

                if (field.Kind == FormDesignerFieldKind.Lookup || field.Options.Count == 0)
                {
                    var input = new UIInput
                    {
                        Value = textVal,
                        Placeholder = field.Placeholder ?? (field.Kind == FormDesignerFieldKind.Lookup ? "Search or enter code..." : "Select value..."),
                        Disabled = isDisabled,
                        Class = ArcProParts.Cn("h-8 w-full rounded-control border bg-background px-2.5 text-xs text-foreground outline-none focus:border-accent", borderCls),
                        OnInput = e => SetValue(key, e.Value),
                    };
                    input.Attributes["aria-label"] = field.Label;
                    kids.Add(input);
                }
                break;
            }
            default:
            {
                var input = new UIInput
                {
                    Value = textVal,
                    Placeholder = field.Placeholder ?? (field.Kind == FormDesignerFieldKind.Date ? "YYYY-MM-DD" : string.Empty),
                    Disabled = isDisabled,
                    Class = ArcProParts.Cn("h-8 w-full rounded-control border bg-background px-2.5 text-xs text-foreground outline-none focus:border-accent", borderCls),
                    OnInput = e => SetValue(key, e.Value),
                };
                input.Attributes["aria-label"] = field.Label;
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
}
