using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Result of evaluating a <see cref="ScrubExpression"/>.</summary>
public readonly record struct ScrubExpressionResult(double Value, string? Unit);

/// <summary>What produced a <see cref="ScrubInput"/> value change.</summary>
public enum ScrubInputChangeSource
{
    Programmatic,
    Scrub,
    Type,
    Key,
    Reset,
}

/// <summary>
/// Arithmetic expression evaluator for <see cref="ScrubInput"/>: supports <c>+ - * / ( )</c>, <c>×</c>/<c>x</c>,
/// <c>÷</c>, <c>−</c>, decimal commas, and unit suffixes (with <c>deg</c> / <c>°</c> aliasing).
/// </summary>
public static partial class ScrubExpression
{
    private const int MaxDepth = 128;

    [GeneratedRegex(@"[×xX](?=\s*[0-9(.])")]
    private static partial Regex TimesRegex();

    [GeneratedRegex(@"[0-9]*\.?[0-9]+(?:[eE][+-]?[0-9]+)?|[a-zA-Z%°]+|[-+*/()]|\S")]
    private static partial Regex TokenRegex();

    [GeneratedRegex(@"^[0-9]*\.?[0-9]+")]
    private static partial Regex NumberStartRegex();

    [GeneratedRegex(@"^[a-zA-Z%°]+$")]
    private static partial Regex WordRegex();

    public static ScrubExpressionResult? Evaluate(string text, IReadOnlyList<string>? units = null)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var unitList = units ?? Array.Empty<string>();
        string source = text.Trim().Replace(',', '.');
        source = TimesRegex().Replace(source, "*").Replace('÷', '/').Replace('−', '-');
        if (source.Length == 0) return null;

        var matches = TokenRegex().Matches(source);
        if (matches.Count == 0) return null;

        var tokens = new string[matches.Count];
        for (int i = 0; i < matches.Count; i++) tokens[i] = matches[i].Value;

        var parser = new Parser(tokens, unitList);
        double value = parser.Sum(0);
        if (parser.Bad || parser.Index != tokens.Length || !double.IsFinite(value))
        {
            return null;
        }
        return new ScrubExpressionResult(value, parser.Unit);
    }

    private sealed class Parser
    {
        private readonly string[] _tokens;
        private readonly IReadOnlyList<string> _units;
        private readonly string[] _known;

        public Parser(string[] tokens, IReadOnlyList<string> units)
        {
            _tokens = tokens;
            _units = units;
            _known = new string[units.Count];
            for (int i = 0; i < units.Count; i++) _known[i] = units[i].ToLowerInvariant();
        }

        public int Index;
        public bool Bad;
        public string? Unit;

        private string? Peek() => Index < _tokens.Length ? _tokens[Index] : null;
        private string? Next() => Index < _tokens.Length ? _tokens[Index++] : null;

        private double Primary(int depth)
        {
            if (depth > MaxDepth) { Bad = true; return 0; }
            string? token = Next();
            if (token == "(")
            {
                double inner = Sum(depth + 1);
                if (Next() != ")") Bad = true;
                return inner;
            }
            if (token == "-") return -Primary(depth + 1);
            if (token == "+") return Primary(depth + 1);
            if (token is null || !NumberStartRegex().IsMatch(token)) { Bad = true; return 0; }

            double number = double.Parse(token, NumberStyles.Float, CultureInfo.InvariantCulture);
            string? next = Peek();
            if (next is not null && WordRegex().IsMatch(next))
            {
                Index++;
                string word = next.ToLowerInvariant();
                string alias = word == "°" ? "deg" : word == "deg" ? "°" : word;
                int found = Array.IndexOf(_known, word);
                if (found < 0) found = Array.IndexOf(_known, alias);
                if (found < 0) Bad = true;
                else Unit = _units[found];
            }
            return number;
        }

        private double Product(int depth)
        {
            double left = Primary(depth);
            while (Peek() is "*" or "/")
            {
                string? op = Next();
                double right = Primary(depth);
                left = op == "*" ? left * right : left / right;
            }
            return left;
        }

        public double Sum(int depth)
        {
            double left = Product(depth);
            while (Peek() is "+" or "-")
            {
                string? op = Next();
                double right = Product(depth);
                left = op == "+" ? left + right : left - right;
            }
            return left;
        }
    }
}

/// <summary>
/// Arc scrub input: Figma-style compact inspector number field. Drag the label handle horizontally to scrub
/// (Shift ×10 coarser, Alt ×0.1 finer), double-click the label to reset to <see cref="ResetValue"/>, type arithmetic
/// expressions like <c>12*2</c> or <c>(100-24)/2</c>, step with arrow keys, and cycle <see cref="Units"/>.
/// </summary>
public sealed partial class ScrubInput : Component
{
    private InputValue<double?> _valueProp;
    private ControllableState<double?> _value => field ??= new();
    private ControllableState<string> _unit => field ??= new(StringComparer.OrdinalIgnoreCase);
    private State<string?> _draft => field ??= new((string?)null);
    private State<bool> _scrubbing => field ??= new(false);
    private State<string?> _modifierTag => field ??= new((string?)null);
    private State<bool> _invalidFlash => field ??= new(false);
    private DragSession? _drag;
    private IDisposable? _invalidTimer;
    private DateTimeOffset? _lastHandleClick;
    private double _lastScrubbedValue;

    /// <summary>Drag handle label (e.g. "W", "X", "Opacity", "Rotation").</summary>
    public string Label { get; set; } = "X";

    /// <summary>Controlled numeric value.</summary>
    public double? Value
    {
        get => _valueProp.Value;
        set => _valueProp.Assign(value, IsMounted);
    }

    /// <summary>Initial value when uncontrolled.</summary>
    public double DefaultValue { get; set; }

    /// <summary>Callback invoked when value changes.</summary>
    public Action<double>? ValueChanged { get; set; }

    /// <summary>Callback invoked with value and <see cref="ScrubInputChangeSource"/> when committed.</summary>
    public Action<double, ScrubInputChangeSource>? OnCommit { get; set; }

    /// <summary>Value restored when double-clicking the label handle.</summary>
    public double ResetValue { get; set; }

    /// <summary>Lower bound (default unbounded).</summary>
    public double Minimum { get; set; } = double.NegativeInfinity;

    /// <summary>Upper bound (default unbounded).</summary>
    public double Maximum { get; set; } = double.PositiveInfinity;

    /// <summary>Base step per arrow key or scrub unit (default 1).</summary>
    public double Step { get; set; } = 1;

    /// <summary>Pixels of horizontal drag per step (default 4).</summary>
    public double PixelsPerStep { get; set; } = 4;

    /// <summary>When true and both bounds are finite, values wrap modulo the range (e.g. 0–360°).</summary>
    public bool IsWrapping { get; set; }

    /// <summary>Current unit suffix (e.g. "px", "%", "°").</summary>
    public string? Unit { get; set; }

    /// <summary>Initial unit when uncontrolled.</summary>
    public string DefaultUnit { get; set; } = "";

    /// <summary>Callback invoked when unit changes.</summary>
    public Action<string>? UnitChanged { get; set; }

    /// <summary>Optional list of cycleable units (e.g. ["px", "%", "rem"]).</summary>
    public IReadOnlyList<string>? Units { get; set; }

    /// <summary>Interpretation mode: plain Number, Percentage (25 -> 25%), or Ratio (0.25 -> 25%).</summary>
    public NumberFieldMode Mode { get; set; } = NumberFieldMode.Number;

    /// <summary>Optional quick-value preset chips rendered beneath the scrub field.</summary>
    public IReadOnlyList<double>? Presets { get; set; }

    /// <summary>When false, forbids zero values and skips over zero while scrubbing or stepping.</summary>
    public bool AllowZero { get; set; } = true;

    /// <summary>When false, clamps or refuses negative values.</summary>
    public bool AllowNegative { get; set; } = true;

    /// <summary>Optional explicit decimal precision for rounding and display.</summary>
    public int? Precision { get; set; }

    /// <summary>Rounding strategy applied when rounding values.</summary>
    public MidpointRounding RoundingMode { get; set; } = MidpointRounding.AwayFromZero;

    /// <summary>Size preset (Small or Medium).</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private int _buildCount;

    internal int BuildCount => _buildCount;

    protected override void OnUnmount()
    {
        _invalidTimer?.Dispose();
        _invalidTimer = null;
        StopDrag();
    }

    private void OnValueChanged(double? next)
    {
        if (next.HasValue) ValueChanged?.Invoke(next.Value);
    }

    protected override bool CanAdoptProps(Component other) =>
        other is ScrubInput next && _valueProp.IsSpecified == next._valueProp.IsSpecified;

    protected override Node Build()
    {
        _buildCount++;
        double? selected = _value.Sync(_valueProp.IsSpecified, Value, Normalize(DefaultValue), OnValueChanged);
        double current = Normalize(selected ?? 0);
        bool cleared = _valueProp.IsSpecified && !selected.HasValue;
        UseEffect(() =>
        {
            if (cleared) _draft.Value = null;
            return null;
        }, cleared);

        string currentUnit = _unit.Sync(Unit is not null, Unit ?? "", DefaultUnit, UnitChanged);
        var units = BuildUnitList(currentUnit, Units);
        if (currentUnit.Length == 0 && units.Count == 0 && Mode is NumberFieldMode.Percentage or NumberFieldMode.Ratio)
        {
            currentUnit = "%";
        }
        bool scrubbing = _scrubbing.Value && !Disabled;
        bool invalid = _invalidFlash.Value;
        string? modTag = _modifierTag.Value;

        string heightClass = Size == ControlSize.Small ? "h-[32px] text-xs" : "h-[38px] text-[13px]";

        var handle = new UIButton
        {
            Disabled = Disabled,
            Class = ArcParts.Cn(
                "inline-flex h-full shrink-0 items-center justify-center px-2.5 font-medium select-none transition-colors outline-none " +
                "text-secondary hover:text-foreground cursor-ew-resize",
                scrubbing ? "text-accent" : null),
            OnPointerDown = e =>
            {
                if (Disabled) return;
                if (e.CurrentTarget is { } host)
                {
                    host.SetPointerCapture(e.PointerId);
                    _lastScrubbedValue = current;
                    _drag = new DragSession(host, e.PointerId, e.Position.X, current);
                    _scrubbing.Value = true;
                    UpdateModifierTag(e.Modifiers);
                }
            },
            OnPointerMove = e =>
            {
                if (Disabled || _drag is not { } drag || drag.PointerId != e.PointerId) return;
                if (!drag.Host.HasPointerCapture(drag.PointerId)) { StopDrag(); return; }
                UpdateModifierTag(e.Modifiers);
                double dx = e.Position.X - drag.StartX;
                double pxPerStep = PixelsPerStep > 0 ? PixelsPerStep : 4;
                double step = Step > 0 ? Step : 1;
                double scale = e.Modifiers.HasFlag(KeyModifiers.Shift) ? 10.0 : e.Modifiers.HasFlag(KeyModifiers.Alt) ? 0.1 : 1.0;
                double steps = Math.Truncate(dx / pxPerStep);
                double rawNext = Round(drag.StartValue + steps * step * scale, step * scale);
                if (!AllowZero && Math.Abs(rawNext) < 1e-12)
                {
                    rawNext = Round(steps >= 0 ? step * scale : -step * scale, step * scale);
                }
                double next = Normalize(rawNext);
                if (Math.Abs(next - _lastScrubbedValue) <= 1e-12)
                {
                    return;
                }
                _lastScrubbedValue = next;
                if (_draft.Peek() is not null)
                {
                    _draft.Value = null;
                }
                _value.Set(next);
            },
            OnPointerUp = e =>
            {
                if (_drag is { } drag && drag.PointerId == e.PointerId)
                {
                    double moved = Math.Abs(e.Position.X - drag.StartX);
                    double finalVal = _lastScrubbedValue;
                    StopDrag();
                    if (moved >= 3.0)
                    {
                        OnCommit?.Invoke(finalVal, ScrubInputChangeSource.Scrub);
                    }
                    else
                    {
                        var now = DateTimeOffset.UtcNow;
                        if (_lastHandleClick.HasValue && (now - _lastHandleClick.Value).TotalMilliseconds <= 400)
                        {
                            _lastHandleClick = null;
                            double reset = Normalize(ResetValue);
                            _draft.Value = null;
                            _value.Set(reset);
                            OnCommit?.Invoke(reset, ScrubInputChangeSource.Reset);
                        }
                        else
                        {
                            _lastHandleClick = now;
                        }
                    }
                }
            },
            OnPointerCancel = _ => StopDrag(),
            Children = [new UIText(Label)],
        };
        handle.Attributes["type"] = "button";
        handle.Attributes["data-slot"] = "arc-scrub-handle";
        handle.Attributes["aria-label"] = Label + " drag handle";

        string display = _draft.Value ?? (selected.HasValue ? FormatNumber(current) : string.Empty);
        var input = new UIInput
        {
            Value = display,
            Disabled = Disabled,
            Class = "h-full min-w-0 flex-1 border-0 bg-transparent px-1 text-right font-medium tabular-nums text-foreground outline-none disabled:cursor-not-allowed",
            OnInput = e => _draft.Value = e.Value,
            OnBlur = _ => CommitExpression(units, current),
            OnKeyDown = e =>
            {
                if (Disabled) return;
                double step = Step > 0 ? Step : 1;
                double scale = e.Modifiers.HasFlag(KeyModifiers.Shift) ? 10.0 : e.Modifiers.HasFlag(KeyModifiers.Alt) ? 0.1 : 1.0;
                switch (e.Key)
                {
                    case "ArrowUp":
                        e.PreventDefault();
                        CommitStepped(current, step * scale);
                        break;
                    case "ArrowDown":
                        e.PreventDefault();
                        CommitStepped(current, -step * scale);
                        break;
                    case "Enter":
                        e.PreventDefault();
                        CommitExpression(units, current);
                        break;
                    case "Escape":
                        e.PreventDefault();
                        _draft.Value = null;
                        break;
                }
            },
        };
        input.Attributes["data-slot"] = "arc-scrub-input-control";
        input.Attributes["aria-label"] = Label;

        var rowChildren = new NodeList { handle, input };

        if (currentUnit.Length > 0 || units.Count > 0)
        {
            string shownUnit = currentUnit.Length > 0 ? currentUnit : units[0];
            bool canCycle = units.Count > 1 && !Disabled;
            if (canCycle)
            {
                var unitBtn = new UIButton
                {
                    Class = "inline-flex h-full shrink-0 items-center px-2 text-xs font-medium text-muted transition-colors hover:text-foreground outline-none cursor-pointer",
                    OnClick = _ =>
                    {
                        int idx = IndexOfIgnoreCase(units, shownUnit);
                        string nextUnit = units[(idx + 1) % units.Count];
                        _unit.Set(nextUnit);
                    },
                    Children = [new UIText(shownUnit)],
                };
                unitBtn.Attributes["type"] = "button";
                unitBtn.Attributes["data-slot"] = "arc-scrub-unit";
                unitBtn.Attributes["aria-label"] = "Switch unit";
                rowChildren.Add(unitBtn);
            }
            else
            {
                var unitSpan = new Span(shownUnit)
                {
                    Class = "inline-flex shrink-0 items-center pr-2.5 pl-1 text-xs font-medium text-muted select-none",
                };
                unitSpan.Attributes["data-slot"] = "arc-scrub-unit";
                rowChildren.Add(unitSpan);
            }
        }
        else
        {
            rowChildren.Add(new Div { Class = "w-2 shrink-0" });
        }

        var shell = ArcParts.Style(
            new Div { Children = rowChildren },
            "arc-scrub-input",
            ArcParts.Cn(
                "relative inline-flex w-full min-w-[116px] items-center rounded-control border bg-surface transition-[border-color,box-shadow] " +
                "hover:border-border-strong focus-within:border-foreground",
                heightClass,
                invalid
                    ? "border-danger animate-arc-limit-shake"
                    : scrubbing
                        ? "border-accent ring-2 ring-focus-ring"
                        : "border-border",
                Disabled ? "pointer-events-none bg-surface-muted opacity-50" : null),
            Class,
            Rest);

        if (scrubbing) shell.Attributes["data-scrubbing"] = "true";
        if (invalid) shell.Attributes["data-invalid"] = "true";
        if (Mode != NumberFieldMode.Number) shell.Attributes["data-mode"] = Mode.ToString().ToLowerInvariant();
        if (!AllowZero) shell.Attributes["data-allow-zero"] = "false";
        if (!AllowNegative) shell.Attributes["data-allow-negative"] = "false";

        if (scrubbing && !string.IsNullOrEmpty(modTag))
        {
            var badge = new Span(modTag)
            {
                Class = "pointer-events-none absolute -top-6 left-2 rounded-pill bg-foreground px-2 py-0.5 text-[10px] font-medium text-background shadow-resting",
            };
            badge.Attributes["data-slot"] = "arc-scrub-modifier";
            shell.Children.Add(badge);
        }

        if (Presets is not { Count: > 0 } presets)
        {
            return shell;
        }

        string shownPresetUnit = currentUnit.Length > 0 ? currentUnit : (units.Count > 0 ? units[0] : "");
        var presetNodes = new NodeList(presets.Count);
        for (int i = 0; i < presets.Count; i++)
        {
            double preset = presets[i];
            bool active = selected.HasValue && Math.Abs(current - preset) < 1e-9;
            double shownVal = Mode == NumberFieldMode.Ratio ? preset * 100.0 : preset;
            string label = shownVal.ToString("G", CultureInfo.InvariantCulture) + shownPresetUnit;
            var btn = new UIButton
            {
                Key = "scrub-preset-" + i.ToString(CultureInfo.InvariantCulture),
                Disabled = Disabled,
                Class = ArcParts.Cn(
                    "inline-flex h-6 items-center rounded-pill border px-2 text-[11px] font-medium tabular-nums transition-colors outline-none " +
                    "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 cursor-pointer",
                    active
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border bg-surface-muted text-secondary hover:border-border-strong hover:text-foreground"),
                OnClick = _ => CommitValue(preset, ScrubInputChangeSource.Programmatic),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-scrub-preset";
            btn.Attributes["data-value"] = preset.ToString("R", CultureInfo.InvariantCulture);
            if (active) btn.Attributes["data-active"] = "true";
            presetNodes.Add(btn);
        }

        var presetRow = new Div { Class = "flex flex-wrap items-center gap-1.5", Children = presetNodes };
        presetRow.Attributes["data-slot"] = "arc-scrub-presets";

        var wrap = new Div
        {
            Class = "flex w-full min-w-[116px] flex-col gap-1.5",
            Children = [shell, presetRow],
        };
        wrap.Attributes["data-slot"] = "arc-scrub-container";
        return wrap;
    }

    private void CommitStepped(double current, double delta)
    {
        double next = Round(current + delta, Math.Abs(delta));
        if (!AllowZero && Math.Abs(next) < 1e-12)
        {
            next = Round(delta > 0 ? Math.Abs(delta) : -Math.Abs(delta), Math.Abs(delta));
        }
        CommitValue(next, ScrubInputChangeSource.Key);
    }

    private void CommitExpression(IReadOnlyList<string> units, double fallback)
    {
        string? raw = _draft.Peek();
        _draft.Value = null;
        if (raw is null) return;

        var evalUnits = units;
        if (Mode is NumberFieldMode.Percentage or NumberFieldMode.Ratio && IndexOfIgnoreCase(units, "%") < 0)
        {
            var copy = new List<string>(units.Count + 1);
            copy.AddRange(units);
            copy.Add("%");
            evalUnits = copy;
        }

        var eval = ScrubExpression.Evaluate(raw, evalUnits);
        if (eval is not { } res)
        {
            TriggerInvalidFlash();
            if (_value.Value.HasValue) _value.Set(fallback);
            return;
        }

        double candidate = Mode == NumberFieldMode.Ratio ? res.Value / 100.0 : res.Value;
        if ((!AllowZero && Math.Abs(candidate) < 1e-12) || (!AllowNegative && candidate < 0))
        {
            TriggerInvalidFlash();
            if (_value.Value.HasValue) _value.Set(fallback);
            return;
        }

        if (!string.IsNullOrEmpty(res.Unit) && IndexOfIgnoreCase(units, res.Unit) >= 0)
        {
            _unit.Set(res.Unit);
        }
        CommitValue(candidate, ScrubInputChangeSource.Type);
    }

    private void CommitValue(double val, ScrubInputChangeSource source)
    {
        double normalized = Normalize(val);
        _draft.Value = null;
        _value.Set(normalized);
        OnCommit?.Invoke(normalized, source);
    }

    private void TriggerInvalidFlash()
    {
        _invalidTimer?.Dispose();
        _invalidFlash.Value = true;
        if (Root?.Clock is { } clock)
        {
            _invalidTimer = clock.Schedule(TimeSpan.FromMilliseconds(900), () =>
            {
                _invalidTimer = null;
                if (IsMounted) _invalidFlash.Value = false;
            });
        }
        else
        {
            _invalidFlash.Value = false;
        }
    }

    private void UpdateModifierTag(KeyModifiers mods)
    {
        _modifierTag.Value = mods.HasFlag(KeyModifiers.Shift) ? "×10"
            : mods.HasFlag(KeyModifiers.Alt) ? "×0.1"
            : null;
    }

    private void StopDrag()
    {
        if (_drag is { } drag)
        {
            if (drag.Host.HasPointerCapture(drag.PointerId))
            {
                drag.Host.ReleasePointerCapture(drag.PointerId);
            }
            _drag = null;
        }
        if (_scrubbing.Peek()) _scrubbing.Value = false;
        if (_modifierTag.Peek() is not null) _modifierTag.Value = null;
    }

    private double Normalize(double v)
    {
        double step = Step > 0 ? Step : 1;
        double effectiveMin = Minimum;
        if (!AllowNegative)
        {
            double floor = AllowZero ? 0 : step;
            effectiveMin = double.IsFinite(effectiveMin) ? Math.Max(effectiveMin, floor) : floor;
        }
        if (!double.IsFinite(v)) return double.IsFinite(effectiveMin) ? effectiveMin : (AllowZero ? 0 : step);
        if (IsWrapping && double.IsFinite(effectiveMin) && double.IsFinite(Maximum) && Maximum > effectiveMin)
        {
            double span = Maximum - effectiveMin;
            double offset = (v - effectiveMin) % span;
            if (offset < 0) offset += span;
            return effectiveMin + offset;
        }
        if (double.IsFinite(effectiveMin) && v < effectiveMin) v = effectiveMin;
        if (double.IsFinite(Maximum) && v > Maximum) v = Maximum;
        if (!AllowZero && Math.Abs(v) < 1e-12)
        {
            v = double.IsFinite(effectiveMin) && effectiveMin > 0 ? effectiveMin : step;
        }
        return v;
    }

    private double Round(double value, double step)
    {
        if (Precision.HasValue)
        {
            return Math.Round(value, Math.Max(0, Math.Min(12, Precision.Value)), RoundingMode);
        }
        int decimals = step >= 1 ? 0 : step >= 0.1 ? 1 : step >= 0.01 ? 2 : 3;
        return Math.Round(value, decimals, RoundingMode);
    }

    private string FormatNumber(double value)
    {
        double display = Mode == NumberFieldMode.Ratio ? value * 100.0 : value;
        if (Math.Abs(display) < 1e-9) return "0";
        if (Precision.HasValue)
        {
            int displayPrec = Math.Max(0, Mode == NumberFieldMode.Ratio ? Precision.Value - 2 : Precision.Value);
            return Math.Round(display, displayPrec, RoundingMode).ToString("F" + displayPrec.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }
        return display.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static List<string> BuildUnitList(string currentUnit, IReadOnlyList<string>? configured)
    {
        var list = new List<string>();
        if (configured is not null)
        {
            for (int i = 0; i < configured.Count; i++)
            {
                if (!string.IsNullOrEmpty(configured[i])) list.Add(configured[i]);
            }
        }
        if (currentUnit.Length > 0 && IndexOfIgnoreCase(list, currentUnit) < 0)
        {
            list.Insert(0, currentUnit);
        }
        return list;
    }

    private static int IndexOfIgnoreCase(IReadOnlyList<string> list, string target)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], target, StringComparison.OrdinalIgnoreCase)) return i;
        }
        return -1;
    }

    private sealed record DragSession(Element Host, long PointerId, float StartX, double StartValue);
}
