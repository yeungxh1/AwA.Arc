using System;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class LlmCostCalculator
{
    // Comparison breakpoints are applied to the inner controls, after the panel gutter.
    private float _comparisonInset = 24f;
    private bool _extraSmall;

    private bool UpdateComparisonSize(float width)
    {
        float inset = Math.Clamp(MathF.Round((width + 86) * .05f), 16f, 24f);
        bool extraSmall = width < 300;
        if (inset == _comparisonInset && extraSmall == _extraSmall) return false;
        _comparisonInset = inset;
        _extraSmall = extraSmall;
        return true;
    }

    private Node BuildComparison(Div list, NodeList sliders, DrawingSurface total, DrawingSurface breakdown, Node announcer)
    {
        var heading = new Div
        {
            Class = "flex min-w-0 flex-col",
            Children =
            [
                new UIText(Title) { Class = "text-[15px] leading-5 font-medium" },
                new UIText(Description) { Class = "text-xs leading-4 text-muted" },
            ],
        };
        var widthProbe = new DrawingSurface
        {
            Class = "absolute inset-x-0 top-0 h-px pointer-events-none",
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 0) ApplyBreakpoints((float)(_containerWidthOverride ?? (box.Width + 2)), rebuildIfChanged: true);
            },
        };
        var root = new Div
        {
            Ref = _rootRef,
            Style = FormattableString.Invariant($"padding:{_comparisonInset}px {(_extraSmall ? 8 : _comparisonInset)}px"),
            Children =
            [
                widthProbe,
                new Div
                {
                    Class = _compact ? "flex flex-col" : "flex items-end justify-between gap-2",
                    Children = [heading, total],
                },
                new WorkloadTabs { Owner = this },
                new Div
                {
                    Class = _narrow ? "mt-[19px] flex w-full flex-col gap-2" : "mt-[19px] grid w-full grid-cols-3 gap-5",
                    Children = sliders,
                },
                new CacheChoice { Owner = this },
                new Div
                {
                    Class = "mt-5 flex items-center justify-between border-t border-border-subtle pt-4 pb-2 text-xs leading-[17px] text-muted",
                    Children = [new UIText("Model"), new UIText("Per month")],
                },
                list,
                new Div { Class = "mt-5 border-t border-border-subtle pt-4", Children = [breakdown] },
                announcer,
            ],
        };
        return ArcSpecialAiParts.Style(root, "arc-llm-cost-calculator",
            "relative flex w-full min-w-0 max-w-[720px] flex-col rounded-[20px] border border-border bg-surface text-foreground",
            Class, Rest);
    }

    private sealed partial class WorkloadTabs : Component
    {
        private readonly Ref<Element> _viewport = new();
        public required LlmCostCalculator Owner { get; init; }

        private void ShowActiveWorkload()
        {
            if (_viewport.Current is not { IsAttached: true } viewport || viewport.Children.Count == 0) return;
            var scroll = viewport.ScrollController;
            if (scroll.MaxOffset.X <= 0) return;
            var bounds = viewport.GetBoundingClientRect();
            foreach (var item in viewport.Children[0].Children)
            {
                if (item.GetAttribute("aria-checked") != "true") continue;
                var rect = item.GetBoundingClientRect();
                float delta = rect.Left < bounds.Left + 4 ? rect.Left - bounds.Left - 4
                    : rect.Right > bounds.Right - 4 ? rect.Right - bounds.Right + 4 : 0;
                if (MathF.Abs(delta) < .5f) return;
                var animation = Owner.EffectiveMotionLevel == ArcMotionLevel.Full
                    ? ScrollAnimation.Default : ScrollAnimation.Instant;
                _ = scroll.ScrollTo(scroll.OffsetX + delta, 0, animation);
                return;
            }
        }

        protected override Node Build()
        {
            var presets = Owner.DisplayedPresets;
            var labels = Owner.EffectiveLabels;
            var choices = new SegmentedOption[presets.Count + 1];
            for (int i = 0; i < presets.Count; i++)
                choices[i] = new(presets[i].Id, presets[i].Label);
            choices[^1] = new("custom", labels.Custom);
            string active = Owner._workload.Value;
            UseEffect(() =>
            {
                Root?.RequestAfterLayout(ShowActiveWorkload);
                return null;
            }, active);
            var tabs = new Div
            {
                Ref = _viewport,
                Class = "mt-5 flex min-w-0 max-w-full self-start overflow-x-auto rounded-[14px] scrollbar-none",
                Style = "--arc-radius-control:14px;--arc-control-sm:30px",
                Children =
                [
                    new SegmentedControl
                    {
                        Class = "shrink-0 rounded-[14px]",
                        Disabled = Owner.IsLoading,
                        Options = choices,
                        UseRovingFocus = true,
                        Value = active,
                        ValueChanged = value =>
                        {
                            // Custom reflects unmatched slider values. It is not a fifth preset.
                            foreach (var preset in presets)
                            {
                                if (preset.Id == value) Owner.SetUsageImperative(preset.Usage);
                            }
                        },
                        Rest = new AttributeDictionary { ["aria-label"] = labels.Workload },
                    },
                ],
            };
            tabs.Attributes["data-slot"] = "ai-preview-tabs";
            return tabs;
        }
    }

    private sealed partial class CacheChoice : Component
    {
        public required LlmCostCalculator Owner { get; init; }

        protected override Node Build()
        {
            bool enabled = Owner._cached.Value;
            var labels = Owner.EffectiveLabels;
            var toggle = new Switch
            {
                Disabled = Owner.IsLoading,
                Checked = enabled,
                CheckedChanged = useCache => Owner.SetUsageImperative(Owner._usage with { Cached = useCache }),
                Rest = new AttributeDictionary { ["aria-label"] = labels.CachedInput },
            };
            var row = new Div
            {
                Class = "mt-4 flex h-[38px] w-full items-center gap-3",
                Children =
                [
                    toggle,
                    new UIText(labels.CachedInput)
                    {
                        Class = "min-w-0 flex-1 text-[13px] cursor-pointer",
                        OnClick = _ =>
                        {
                            if (!Owner.IsLoading) Owner.SetUsageImperative(Owner._usage with { Cached = !enabled });
                        },
                    },
                    new UIText(enabled ? labels.CacheShare(Owner.CacheHitRate) : "Full input rate")
                    {
                        Class = "shrink-0 text-xs text-muted",
                    },
                ],
            };
            row.Attributes["data-slot"] = "arc-llm-cost-calculator-cache";
            return row;
        }
    }
}
