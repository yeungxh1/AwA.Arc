using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Touch-first mobile numeric stepper with 44x44 minus and plus buttons, tabular value readout,
/// clamped [Min, Max] range, and <see cref="HapticKind.Selection"/> feedback on step.
/// </summary>
public sealed partial class NumberStepper : Component
{
    private readonly ControllableState<double> _value = new();

    public double? Value { get; set; }
    public double? DefaultValue { get; set; }
    public Action<double>? ValueChanged { get; set; }
    public double Min { get; set; }
    public double Max { get; set; } = 100;
    public double Step { get; set; } = 1;
    public string? Label { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        double min = double.IsFinite(Min) ? Min : 0;
        double max = double.IsFinite(Max) && Max >= min ? Max : min;
        double step = double.IsFinite(Step) && Step > 0 ? Step : 1;

        double defaultVal = Math.Clamp(DefaultValue ?? min, min, max);
        double current = Math.Clamp(_value.Sync(Value, defaultVal, ValueChanged), min, max);

        bool canDecrement = !Disabled && current > min + 1e-9;
        bool canIncrement = !Disabled && current < max - 1e-9;

        var minusBtn = new UIButton
        {
            Disabled = !canDecrement,
            Class = "arc-mobile-press inline-flex min-h-[44px] min-w-[44px] items-center justify-center border-0 bg-transparent text-foreground outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring disabled:opacity-35 disabled:pointer-events-none",
            Children = [MobileParts.Glyph(ArcIcons.Minus, "size-4 pointer-events-none")],
            OnClick = e =>
            {
                if (!canDecrement)
                {
                    e.PreventDefault();
                    return;
                }
                double next = Math.Max(min, current - step);
                Haptics.Trigger(HapticKind.Selection);
                _value.Set(next);
            },
        };
        minusBtn.Attributes["type"] = "button";
        minusBtn.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.Mobile.NumberStepper.Decrease", "Decrease");
        minusBtn.Attributes["data-slot"] = "arc-mobile-number-stepper-decrement";
        MobileParts.TouchTarget(minusBtn);

        var readout = new UIText(current.ToString("0.##", CultureInfo.InvariantCulture))
        {
            Class = "min-w-[44px] px-2 text-center text-[15px] font-semibold tabular-nums text-foreground select-none",
        };
        readout.Attributes["data-slot"] = "arc-mobile-number-stepper-value";
        readout.Attributes["aria-live"] = "polite";

        var plusBtn = new UIButton
        {
            Disabled = !canIncrement,
            Class = "arc-mobile-press inline-flex min-h-[44px] min-w-[44px] items-center justify-center border-0 bg-transparent text-foreground outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring disabled:opacity-35 disabled:pointer-events-none",
            Children = [MobileParts.Glyph(ArcIcons.Plus, "size-4 pointer-events-none")],
            OnClick = e =>
            {
                if (!canIncrement)
                {
                    e.PreventDefault();
                    return;
                }
                double next = Math.Min(max, current + step);
                Haptics.Trigger(HapticKind.Selection);
                _value.Set(next);
            },
        };
        plusBtn.Attributes["type"] = "button";
        plusBtn.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.Mobile.NumberStepper.Increase", "Increase");
        plusBtn.Attributes["data-slot"] = "arc-mobile-number-stepper-increment";
        MobileParts.TouchTarget(plusBtn);

        var divider1 = new Div { Class = "h-6 w-px bg-border-subtle" };
        divider1.Attributes["aria-hidden"] = "true";
        var divider2 = new Div { Class = "h-6 w-px bg-border-subtle" };
        divider2.Attributes["aria-hidden"] = "true";

        var pill = new Div
        {
            Class = MobileParts.Cn(
                "inline-flex min-h-[44px] items-center overflow-hidden rounded-pill border border-border bg-surface-muted/60",
                Disabled ? "opacity-50" : null),
            Children = [minusBtn, divider1, readout, divider2, plusBtn],
        };
        pill.Attributes["role"] = "group";
        pill.Attributes["data-value"] = current.ToString("R", CultureInfo.InvariantCulture);

        if (string.IsNullOrEmpty(Label))
        {
            return MobileParts.Style(pill, "arc-mobile-number-stepper", null, Class, Rest);
        }

        var row = new Div
        {
            Children =
            [
                new UIText(Label) { Class = "text-[15px] font-medium text-foreground" },
                pill,
            ],
        };
        row.Attributes["data-value"] = current.ToString("R", CultureInfo.InvariantCulture);
        return MobileParts.Style(
            row,
            "arc-mobile-number-stepper",
            "flex w-full items-center justify-between gap-3",
            Class,
            Rest);
    }
}
