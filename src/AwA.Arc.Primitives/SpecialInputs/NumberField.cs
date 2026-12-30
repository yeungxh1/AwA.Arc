using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Numeric interpretation mode shared by <see cref="NumberField"/> and <see cref="ScrubInput"/>.</summary>
public enum NumberFieldMode
{
    /// <summary>Plain numeric value with optional unit suffix.</summary>
    Number,

    /// <summary>Percentage points (e.g. value <c>25</c> displays as <c>25 %</c>).</summary>
    Percentage,

    /// <summary>Decimal ratio (e.g. stored value <c>0.25</c> displays as <c>25 %</c>; entering <c>50</c> stores <c>0.5</c>).</summary>
    Ratio,
}

/// <summary>Arc numeric input with minus/plus stepper buttons, unit suffix, percentage/ratio mode, quick presets, zero/negative policy, precision, and min/max clamping.</summary>
public sealed partial class NumberField : Component
{
    private static readonly Cva<ControlSize> SizeVariants = new(
        "inline-flex w-full min-w-0 items-center rounded-control border border-border bg-surface shadow-resting " +
        "transition-[border-color,box-shadow] hover:border-border-strong " +
        "focus-within:border-border-strong focus-within:ring-2 focus-within:ring-focus-ring",
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "h-[var(--arc-control-sm)] px-1 text-[13px]",
            [ControlSize.Medium] = "h-[var(--arc-control-md)] px-1.5 text-sm",
            [ControlSize.Large] = "h-[var(--arc-control-lg)] px-2 text-[15px]",
        });

    private InputValue<double?> _valueProp;
    private ControllableState<double?> _value => field ??= new();
    private State<string?> _draft => field ??= new((string?)null);
    private double? _draftValue;
    private State<int> _shakeCount => field ??= new(0);
    private State<bool> _shaking => field ??= new(false);
    private IDisposable? _shakeTimer;

    /// <summary>Supply null for an empty field. Omit to use local state unless NullableValueChanged is set.</summary>
    public double? Value
    {
        get => _valueProp.Value;
        set => _valueProp.Assign(value, IsMounted);
    }
    public double DefaultValue { get; set; }
    public Action<double>? ValueChanged { get; set; }
    /// <summary>Enables controlled nullable input. A null Value displays an empty field, not DefaultValue.</summary>
    public Action<double?>? NullableValueChanged { get; set; }
    public bool Invalid { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    public double Step { get; set; } = 1;
    public string? Format { get; set; }
    /// <summary>Explicit decimal rounding/display precision (null preserves step-based rounding and general format).</summary>
    public int? Precision { get; set; }
    /// <summary>Rounding mode used when <see cref="Precision"/> is set or stepping.</summary>
    public MidpointRounding RoundingMode { get; set; } = MidpointRounding.AwayFromZero;
    /// <summary>Interpretation mode: plain Number, Percentage (25 -> 25%), or Ratio (0.25 -> 25%).</summary>
    public NumberFieldMode Mode { get; set; } = NumberFieldMode.Number;
    /// <summary>Optional unit suffix displayed inside the input shell (defaults to "%" in Percentage/Ratio modes).</summary>
    public string? Unit { get; set; }
    /// <summary>Optional quick-value preset chips rendered beneath the field.</summary>
    public IReadOnlyList<double>? Presets { get; set; }
    /// <summary>When false, forbids zero as a committed value and skips over zero when stepping.</summary>
    public bool AllowZero { get; set; } = true;
    /// <summary>When false, clamps or refuses negative values.</summary>
    public bool AllowNegative { get; set; } = true;
    public ControlSize Size { get; set; } = ControlSize.Medium;
    /// <summary>When false, hides the +/- stepper buttons for compact numeric inputs (e.g. IP octets or ports) while keeping keyboard stepping and clamping.</summary>
    public bool ShowSteppers { get; set; } = true;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _shakeTimer?.Dispose();
        _shakeTimer = null;
    }

    protected override bool CanAdoptProps(Component other) =>
        other is NumberField next && _valueProp.IsSpecified == next._valueProp.IsSpecified;

    protected override Node Build()
    {
        bool nullable = NullableValueChanged is not null;
        bool controlled = _valueProp.IsSpecified || nullable;
        double? bound = _value.Sync(controlled, Value, Clamp(DefaultValue), PublishValue);
        // Keep the nullable callback's step origin; an explicitly cleared Value otherwise steps from zero.
        double current = Clamp(bound ?? (nullable ? DefaultValue : 0));
        // Preserve intermediate text ("1.", "-") across echoed values, but never
        // commit a previous record's draft after an external value replacement.
        UseEffect(() =>
        {
            if (controlled && (!bound.HasValue || _draftValue != bound)) _draft.Value = null;
            return null;
        }, bound, controlled);

        double step = Step > 0 && double.IsFinite(Step) ? Step : 1;
        bool shaking = _shaking.Value;
        int shakeCount = _shakeCount.Value;
        double? effMin = EffectiveMin();
        string? effectiveUnit = !string.IsNullOrEmpty(Unit)
            ? Unit
            : (Mode is NumberFieldMode.Percentage or NumberFieldMode.Ratio ? "%" : null);

        bool canDecrement = !Disabled && (!effMin.HasValue || current > effMin.Value);
        bool canIncrement = !Disabled && (!Max.HasValue || current < Max.Value);

        string btnSize = Size switch
        {
            ControlSize.Small => "size-6",
            ControlSize.Large => "size-9",
            _ => "size-8",
        };
        string iconSize = Size == ControlSize.Small ? "size-3.5" : "size-4";
        string inputPadding = Size switch
        {
            ControlSize.Small => "px-1",
            ControlSize.Large => "px-2",
            _ => "px-1.5",
        };

        var decBtn = new UIButton
        {
            Disabled = !canDecrement,
            Class = ArcParts.Cn(
                "inline-flex shrink-0 items-center justify-center rounded-[12px] text-secondary transition-colors outline-none " +
                "hover:bg-surface-muted hover:text-foreground active:scale-95 " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-35 cursor-pointer",
                btnSize),
            OnClick = _ => StepBy(current, -step),
            Children = [ArcParts.Glyph(ArcIcons.Minus, iconSize + " pointer-events-none")],
        };
        decBtn.Attributes["type"] = "button";
        decBtn.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.NumberField.Decrease", "Decrease value");
        decBtn.Attributes["data-slot"] = "arc-number-decrement";

        var incBtn = new UIButton
        {
            Disabled = !canIncrement,
            Class = ArcParts.Cn(
                "inline-flex shrink-0 items-center justify-center rounded-[12px] text-secondary transition-colors outline-none " +
                "hover:bg-surface-muted hover:text-foreground active:scale-95 " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-35 cursor-pointer",
                btnSize),
            OnClick = _ => StepBy(current, step),
            Children = [ArcParts.Glyph(ArcIcons.Plus, iconSize + " pointer-events-none")],
        };
        incBtn.Attributes["type"] = "button";
        incBtn.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.NumberField.Increase", "Increase value");
        incBtn.Attributes["data-slot"] = "arc-number-increment";

        string display = _draft.Value ?? (bound.HasValue ? FormatValue(current) : string.Empty);

        var input = new UIInput
        {
            Value = display,
            InputMode = "decimal",
            Disabled = Disabled,
            Class = ArcParts.Cn(
                "h-full w-full min-w-0 flex-1 border-0 bg-transparent py-0 text-center font-medium tabular-nums text-foreground outline-none disabled:cursor-not-allowed",
                inputPadding),
                OnInput = e =>
                {
                    _draft.Value = e.Value;
                    _draftValue = bound;
                    if (nullable && string.IsNullOrWhiteSpace(e.Value))
                    {
                        _draftValue = null;
                        _value.Set(null);
                        return;
                    }
                    if (TryParse(e.Value, effectiveUnit, out double parsed))
                    {
                        double clamped = Clamp(parsed);
                        if (clamped == parsed && (AllowZero || Math.Abs(parsed) > 1e-12))
                        {
                            _draftValue = ApplyPrecision(parsed);
                            _value.Set(_draftValue);
                        }
                    }
                },
                OnBlur = _ => CommitDraft(current, effectiveUnit),
                OnSubmit = _ => CommitDraft(current, effectiveUnit),
                OnKeyDown = e =>
                {
                    if (Disabled) return;
                    switch (e.Key)
                    {
                        case "ArrowUp":
                            e.PreventDefault();
                            StepBy(current, step);
                            break;
                        case "ArrowDown":
                            e.PreventDefault();
                            StepBy(current, -step);
                            break;
                        case "PageUp":
                            e.PreventDefault();
                            StepBy(current, step * 10);
                            break;
                        case "PageDown":
                            e.PreventDefault();
                            StepBy(current, -step * 10);
                            break;
                        case "Home" when effMin.HasValue:
                            e.PreventDefault();
                            CommitValue(effMin.Value, current);
                            break;
                        case "End" when Max.HasValue:
                            e.PreventDefault();
                            CommitValue(Max.Value, current);
                            break;
                        case "Enter":
                            CommitDraft(current, effectiveUnit);
                            break;
                    }
                },
            };
            input.Attributes["data-slot"] = "arc-number-input";
            if (bound.HasValue) input.Attributes["aria-valuenow"] = current.ToString("R", CultureInfo.InvariantCulture);
            if (Invalid) input.Attributes["aria-invalid"] = "true";
            if (effMin.HasValue) input.Attributes["aria-valuemin"] = effMin.Value.ToString("R", CultureInfo.InvariantCulture);
            if (Max.HasValue) input.Attributes["aria-valuemax"] = Max.Value.ToString("R", CultureInfo.InvariantCulture);

        var decWrap = new Span
        {
            Class = "inline-flex shrink-0",
            OnClick = _ =>
            {
                if (!Disabled && !canDecrement)
                {
                    TriggerLimitShake();
                }
            },
            Children = [decBtn],
        };

        var incWrap = new Span
        {
            Class = "inline-flex shrink-0",
            OnClick = _ =>
            {
                if (!Disabled && !canIncrement)
                {
                    TriggerLimitShake();
                }
            },
            Children = [incBtn],
        };

        var children = new NodeList();
        if (ShowSteppers) children.Add(decWrap);
        children.Add(input);
        if (!string.IsNullOrEmpty(effectiveUnit))
        {
            var unitSpan = new Span(effectiveUnit)
            {
                Class = "inline-flex shrink-0 items-center px-1.5 text-xs font-medium text-muted select-none",
            };
            unitSpan.Attributes["data-slot"] = "arc-number-unit";
            children.Add(unitSpan);
        }
        if (ShowSteppers) children.Add(incWrap);

        var root = ArcParts.Style(
            new Div { Children = children },
            "arc-number-field",
            SizeVariants.Of(
                Size,
                ArcParts.Cn(
                    Disabled ? "pointer-events-none opacity-50" : null,
                    Invalid ? "border-danger hover:border-danger focus-within:border-danger" : null,
                    shaking ? "animate-arc-limit-shake" : null)),
            Class,
            Rest);
        if (!ShowSteppers) root.Attributes["data-steppers"] = "false";
        if (Mode != NumberFieldMode.Number) root.Attributes["data-mode"] = Mode.ToString().ToLowerInvariant();
        if (!AllowZero) root.Attributes["data-allow-zero"] = "false";
        if (!AllowNegative) root.Attributes["data-allow-negative"] = "false";
        if (Disabled) root.Attributes["data-disabled"] = "true";
        if (shaking)
        {
            root.Attributes["data-shaking"] = "true";
            root.Attributes["data-shake-count"] = shakeCount.ToString(CultureInfo.InvariantCulture);
        }

        if (Presets is not { Count: > 0 } presets)
        {
            return root;
        }

        var presetNodes = new NodeList(presets.Count);
        for (int i = 0; i < presets.Count; i++)
        {
            double preset = presets[i];
            bool active = bound.HasValue && Math.Abs(current - preset) < 1e-9;
            string label = FormatPresetLabel(preset, effectiveUnit);
            var btn = new UIButton
            {
                Key = "preset-" + i.ToString(CultureInfo.InvariantCulture),
                Disabled = Disabled,
                Class = ArcParts.Cn(
                    "inline-flex h-6 items-center rounded-pill border px-2.5 text-[11px] font-medium tabular-nums transition-colors outline-none " +
                    "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 cursor-pointer",
                    active
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border bg-surface-muted text-secondary hover:border-border-strong hover:text-foreground"),
                OnClick = _ => CommitValue(preset, current),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-number-preset";
            btn.Attributes["data-value"] = preset.ToString("R", CultureInfo.InvariantCulture);
            if (active) btn.Attributes["data-active"] = "true";
            presetNodes.Add(btn);
        }

        var presetRow = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children = presetNodes,
        };
        presetRow.Attributes["data-slot"] = "arc-number-presets";

        var container = new Div
        {
            Class = "flex w-full min-w-0 flex-col gap-1.5",
            Children = [root, presetRow],
        };
        container.Attributes["data-slot"] = "arc-number-field-container";
        return container;
    }

    private void PublishValue(double? value)
    {
        NullableValueChanged?.Invoke(value);
        if (value is double number) ValueChanged?.Invoke(number);
    }

    private void TriggerLimitShake()
    {
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            return;
        }

        _shakeTimer?.Dispose();
        _shakeTimer = null;
        _shakeCount.Update(c => c + 1);
        _shaking.Value = true;

        var clock = Root?.Clock;
        if (clock is not null)
        {
            _shakeTimer = clock.Schedule(TimeSpan.FromMilliseconds(340), () =>
            {
                _shakeTimer = null;
                if (IsMounted) _shaking.Value = false;
            });
        }
        else
        {
            _shaking.Value = false;
        }
    }

    private void StepBy(double current, double delta)
    {
        double? effMin = EffectiveMin();
        if ((delta < 0 && effMin.HasValue && current <= effMin.Value) ||
            (delta > 0 && Max.HasValue && current >= Max.Value))
        {
            TriggerLimitShake();
            return;
        }

        double next = RoundToStepOrPrecision(current + delta);
        if (!AllowZero && Math.Abs(next) < 1e-12)
        {
            next = RoundToStepOrPrecision(delta > 0 ? Math.Abs(delta) : -Math.Abs(delta));
            if (effMin.HasValue && next < effMin.Value)
            {
                TriggerLimitShake();
                return;
            }
            if (Max.HasValue && next > Max.Value)
            {
                TriggerLimitShake();
                return;
            }
        }
        CommitValue(next, current);
    }

    private void CommitDraft(double current, string? effectiveUnit)
    {
        string? raw = _draft.Peek();
        _draft.Value = null;
        if (raw is null) return;
        if (TryParse(raw, effectiveUnit, out double parsed))
        {
            CommitValue(parsed, current);
        }
    }

    private void CommitValue(double value, double fallback)
    {
        _draft.Value = null;
        double clamped = ApplyPrecision(Clamp(value));
        if (!AllowZero && Math.Abs(clamped) < 1e-12)
        {
            TriggerLimitShake();
            if (_value.Value.HasValue) _value.Set(fallback);
            return;
        }
        _value.Set(clamped);
    }

    private double? EffectiveMin()
    {
        double step = Step > 0 && double.IsFinite(Step) ? Step : 1;
        double? floor = null;
        if (!AllowNegative)
        {
            floor = AllowZero ? 0 : step;
        }
        if (Min.HasValue)
        {
            floor = floor.HasValue ? Math.Max(Min.Value, floor.Value) : Min.Value;
        }
        return floor;
    }

    private double Clamp(double value)
    {
        double? effMin = EffectiveMin();
        if (double.IsNaN(value)) return effMin ?? (AllowZero ? 0 : (Step > 0 ? Step : 1));
        if (effMin.HasValue && value < effMin.Value) value = effMin.Value;
        if (Max.HasValue && value > Max.Value) value = Max.Value;
        if (!AllowZero && Math.Abs(value) < 1e-12)
        {
            value = effMin ?? (Max is < 0 ? Max.Value : (Step > 0 ? Step : 1));
        }
        return value;
    }

    private double ApplyPrecision(double value)
    {
        if (!Precision.HasValue) return value;
        int prec = Math.Max(0, Math.Min(12, Precision.Value));
        double rounded = Math.Round(value, prec, RoundingMode);
        return Math.Abs(rounded) < 1e-12 ? 0 : rounded;
    }

    private double RoundToStepOrPrecision(double value)
    {
        if (Precision.HasValue)
        {
            return ApplyPrecision(value);
        }
        double step = Step > 0 && double.IsFinite(Step) ? Step : 1;
        int decimals = DecimalPlaces(step);
        return decimals <= 12 ? Math.Round(value, decimals, RoundingMode) : value;
    }

    private string FormatValue(double value)
    {
        double displayVal = Mode == NumberFieldMode.Ratio ? value * 100.0 : value;
        if (!string.IsNullOrEmpty(Format))
        {
            return displayVal.ToString(Format, CultureInfo.InvariantCulture);
        }
        if (Precision.HasValue)
        {
            int displayPrec = Math.Max(0, Mode == NumberFieldMode.Ratio ? Precision.Value - 2 : Precision.Value);
            return Math.Round(displayVal, displayPrec, RoundingMode).ToString("F" + displayPrec.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }
        return Math.Abs(displayVal) < 1e-12 ? "0" : displayVal.ToString("G", CultureInfo.InvariantCulture);
    }

    private string FormatPresetLabel(double preset, string? unit)
    {
        double shown = Mode == NumberFieldMode.Ratio ? preset * 100.0 : preset;
        string num = shown.ToString("G", CultureInfo.InvariantCulture);
        return string.IsNullOrEmpty(unit) ? num : num + unit;
    }

    private bool TryParse(string text, string? unit, out double result)
    {
        string cleaned = text.Trim();
        if (!string.IsNullOrEmpty(unit) && cleaned.EndsWith(unit, StringComparison.OrdinalIgnoreCase))
        {
            cleaned = cleaned[..^unit.Length].Trim();
        }
        if (cleaned.EndsWith('%'))
        {
            cleaned = cleaned[..^1].Trim();
        }
        if (double.TryParse(cleaned, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double parsed)
            && double.IsFinite(parsed))
        {
            result = Mode == NumberFieldMode.Ratio ? parsed / 100.0 : parsed;
            return true;
        }
        result = 0;
        return false;
    }

    private static int DecimalPlaces(double value)
    {
        string text = value.ToString("R", CultureInfo.InvariantCulture);
        int expIndex = text.IndexOf('E', StringComparison.OrdinalIgnoreCase);
        int end = expIndex < 0 ? text.Length : expIndex;
        int dot = text.IndexOf('.', StringComparison.Ordinal);
        int places = dot < 0 ? 0 : end - dot - 1;
        if (expIndex >= 0 && int.TryParse(text.AsSpan(expIndex + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int exp))
        {
            places -= exp;
        }
        return Math.Max(0, places);
    }
}
