using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>A feature item in <see cref="SpotlightGrid"/>.</summary>
public sealed record SpotlightFeature(
    string Id,
    string Title,
    string Description,
    string MetricValue,
    string MetricCaption,
    SvgDocument Icon);

/// <summary>
/// Feature card grid where selecting or hovering a card illuminates its accent spotlight border
/// and expands its metric callout.
/// </summary>
public sealed partial class SpotlightGrid : Component
{
    private static readonly SpotlightFeature[] DefaultFeatures =
    [
        new("perf", "Compiled styling", "Every utility class resolves to a static stylesheet at build time with zero runtime CSS parsing.", "0.4 ms", "Average style resolution", ArcIcons.Zap),
        new("tokens", "Semantic theming", "Surface elevation, semantic tones, and focus rings adapt automatically across light and dark modes.", "38 tokens", "Mapped across all 145 blocks", ArcIcons.Palette),
        new("a11y", "Accessible defaults", "Roving tabindex, polite live regions, and high-contrast focus outlines ship out of the box.", "WCAG AA", "Verified contrast ratios", ArcIcons.ShieldCheck),
        new("charts", "Vector data viz", "Crisp HiDPI sparklines, bar charts, and line charts rendered directly on GPU paths.", "120 fps", "Smooth scrubbed readouts", ArcIcons.ChartLine),
        new("aot", "NativeAOT ready", "Trim-safe C# component trees shrink cold startup and binary footprint for desktop apps.", "< 40 ms", "Cold launch to first frame", ArcIcons.Cpu),
        new("compose", "Composable slots", "Every block accepts custom Class, Rest attributes, and typed sample overrides.", "100%", "Parameterless defaults", ArcIcons.Layers),
    ];

    private Dictionary<string, State<bool>>? _litStates;
    private Action<string>? _onActivate;
    private string _litId = "perf";

    public string Heading { get; set; } = "Crafted primitives, illuminated on focus";
    public string Subheading { get; set; } = "Hover or click any card to focus the spotlight and reveal its benchmark metric.";
    public IReadOnlyList<SpotlightFeature>? Features { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private void ActivateCard(string id)
    {
        if (string.Equals(_litId, id, StringComparison.Ordinal))
        {
            return;
        }
        if (_litStates is not null && _litStates.TryGetValue(_litId, out var prev))
        {
            prev.Value = false;
        }
        _litId = id;
        if (_litStates is not null && _litStates.TryGetValue(id, out var next))
        {
            next.Value = true;
        }
    }

    protected override Node Build()
    {
        var items = Features is { Count: > 0 } ? Features : DefaultFeatures;
        var litStates = _litStates ??= new Dictionary<string, State<bool>>(items.Count, StringComparer.Ordinal);
        var onActivate = _onActivate ??= ActivateCard;

        var cards = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (!litStates.TryGetValue(item.Id, out var litState))
            {
                litState = new State<bool>(string.Equals(item.Id, _litId, StringComparison.Ordinal));
                litStates[item.Id] = litState;
            }

            cards.Add(new SpotlightCard
            {
                Key = item.Id,
                Feature = item,
                LitState = litState,
                OnActivate = onActivate,
            });
        }

        return BlockParts.Shell(
            "arc-block-spotlight-grid",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, null, ArcIcons.Sparkles),
                new Div { Class = "p-5 grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4", Children = cards },
            ]);
    }

    private sealed partial class SpotlightCard : Component
    {
        private Action<PointerEvent>? _onActivatePointer;

        public required SpotlightFeature Feature { get; set; }
        public required State<bool> LitState { get; set; }
        public required Action<string> OnActivate { get; set; }

        protected override Node Build()
        {
            var item = Feature;
            bool lit = LitState.Value;
            _onActivatePointer ??= _ => OnActivate(Feature.Id);

            var cardChildren = new NodeList(lit ? 4 : 3)
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = BlockParts.Cn(
                                "flex size-9 items-center justify-center rounded-control border transition-colors",
                                lit ? "border-accent bg-accent text-accent-foreground" : "border-border bg-surface text-secondary"),
                            Children = [BlockParts.Glyph(item.Icon, "size-4")],
                        },
                        new Badge
                        {
                            Variant = lit ? BadgeVariant.Accent : BadgeVariant.Outline,
                            Children = [new UIText(item.MetricValue)],
                        },
                    ],
                },
                new Div { Class = "text-sm font-semibold text-foreground mt-1", Children = [new UIText(item.Title)] },
                new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(item.Description)] },
            };

            if (lit)
            {
                cardChildren.Add(new Div
                {
                    Class = "mt-2 pt-3 border-t border-accent/30 flex items-center justify-between gap-2 text-xs",
                    Children =
                    [
                        new Span { Class = "text-muted", Children = [new UIText(item.MetricCaption)] },
                        new Span { Class = "font-semibold text-accent tabular-nums", Children = [new UIText(item.MetricValue)] },
                    ],
                });
            }

            return new Div
            {
                Class = BlockParts.Cn(
                    "arc-mkt-spotlight rounded-panel border p-5 flex flex-col gap-2 cursor-pointer",
                    lit
                        ? "border-accent bg-accent-subtle/25 shadow-raised"
                        : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _onActivatePointer,
                OnPointerEnter = _onActivatePointer,
                Children = cardChildren,
            };
        }
    }
}
