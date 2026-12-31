using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Gallery.Catalog;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Replicates ArcGallery's GalleryPlaygroundPanel: a 280px side card next to the Hero Preview stage
/// with grouped property editors (Switch, Choice, Number slider, Text + preset chips), per-knob and
/// global Reset buttons, changed count badge, and a live .awaui / C# code snippet preview.
/// </summary>
public sealed partial class GalleryPlaygroundPanel : Component
{
    private readonly State<string> _snippetLang = new("awaui");

    public ComponentPlaygroundSpec? Playground { get; set; }
    public IReadOnlyDictionary<string, object>? Values { get; set; }
    public int Version { get; set; }
    public Action<string, object>? OnChange { get; set; }
    public Action? OnResetAll { get; set; }
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        var spec = Playground!;
        var values = Values!;
        var toasts = Toasts ?? new ToastStore();

        int changedCount = 0;
        for (int i = 0; i < spec.Knobs.Count; i++)
        {
            var knob = spec.Knobs[i];
            if (values.TryGetValue(knob.Name, out var cur) && !ValuesEqual(cur, knob.DefaultValue))
            {
                changedCount++;
            }
        }

        // Header: Playground  · N   [Reset]
        var titleRow = new Div
        {
            Class = "flex min-h-[30px] shrink-0 items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new UIText("Playground") { Class = "text-sm font-semibold text-foreground" },
                        changedCount > 0
                            ? new UIText($"· {changedCount}") { Class = "text-xs text-muted" }
                            : new Fragment([]),
                    ],
                },
                changedCount > 0
                    ? ResetIconButton("Reset all properties", () => OnResetAll?.Invoke(), "size-7")
                    : new Fragment([]),
            ],
        };

        // Grouped knob editors
        var rows = new NodeList();
        string? lastGroup = null;
        for (int i = 0; i < spec.Knobs.Count; i++)
        {
            var knob = spec.Knobs[i];
            if (!string.IsNullOrEmpty(knob.Group) && !string.Equals(knob.Group, lastGroup, StringComparison.Ordinal))
            {
                lastGroup = knob.Group;
                if (!string.Equals(knob.Group, knob.Name, StringComparison.OrdinalIgnoreCase))
                {
                    rows.Add(new UIText(knob.Group)
                    {
                        Class = rows.Count == 0
                            ? "text-xs font-semibold text-muted"
                            : "mt-1 text-xs font-semibold text-muted",
                    });
                }
            }

            var current = values.TryGetValue(knob.Name, out var v) ? v : knob.DefaultValue;
            bool isChanged = !ValuesEqual(current, knob.DefaultValue);
            rows.Add(BuildKnobRow(knob, current, isChanged));
        }

        var knobsScroll = new Div
        {
            Class = "flex shrink-0 flex-col gap-3.5",
            Children = rows,
        };

        // Live snippet box (.awaui | C# + Copy)
        bool isAwaui = _snippetLang.Value == "awaui";
        string snippet = isAwaui ? spec.BuildAwaui(values) : spec.BuildCSharp(values);

        var snippetBox = new Div
        {
            Class = "flex shrink-0 flex-col gap-1.5 rounded-control bg-surface-muted px-2.5 py-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "inline-flex items-center gap-1 rounded-full bg-surface p-0.5 border border-border-subtle",
                            Children =
                            [
                                MiniLangChip(".awaui", isAwaui, () => _snippetLang.Value = "awaui"),
                                MiniLangChip("C#", !isAwaui, () => _snippetLang.Value = "csharp"),
                            ],
                        },
                        new CopyButton
                        {
                            Text = snippet,
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Ghost,
                            Class = "min-h-6 h-6 px-1.5",
                            OnCopy = _ => toasts.Show(new ToastOptions
                            {
                                Title = isAwaui ? "Copied .awaui snippet" : "Copied C# snippet",
                                Tone = ToastTone.Success,
                                DurationMs = 2000,
                            }),
                        },
                    ],
                },
                new Div
                {
                    Class = "max-h-[140px] overflow-y-auto overflow-x-hidden",
                    Children =
                    [
                        new UIText(snippet)
                        {
                            Class = "font-mono text-[11.5px] leading-relaxed text-secondary whitespace-pre-wrap break-words",
                        },
                    ],
                },
            ],
        };

        var panel = new Div
        {
            Class = "self-start flex w-full flex-col gap-3 rounded-panel border border-border-subtle bg-surface px-4 py-3.5",
            Children = [titleRow, knobsScroll, snippetBox],
        };
        panel.Attributes["data-slot"] = "gallery-playground-panel";
        return panel;
    }

    private Node BuildKnobRow(PlaygroundKnob knob, object current, bool isChanged)
    {
        var header = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Children =
            [
                new UIText(knob.Name) { Class = "font-mono text-xs text-secondary" },
                isChanged
                    ? ResetIconButton($"Reset {knob.Name}", () => OnChange?.Invoke(knob.Name, knob.DefaultValue), "size-5")
                    : new Fragment([]),
            ],
        };

        Node editor = knob.Kind switch
        {
            PlaygroundKnobKind.Switch => BuildSwitchEditor(knob, current),
            PlaygroundKnobKind.Choice => BuildChoiceEditor(knob, current),
            PlaygroundKnobKind.Number => BuildNumberEditor(knob, current),
            _ => BuildTextEditor(knob, current),
        };

        return new Div
        {
            Class = "flex flex-col gap-1.5",
            Children = [header, editor],
        };
    }

    private Node BuildSwitchEditor(PlaygroundKnob knob, object current)
    {
        bool isOn = current is bool b && b;
        return new Switch
        {
            Checked = isOn,
            CheckedChanged = v => OnChange?.Invoke(knob.Name, v),
        };
    }

    private static readonly ParagraphStyle s_segmentLabel = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"],
            FontSize = 12f,
            FontWeight = FontWeight.Medium,
        },
        MaxLines = 1,
    };
    private Dictionary<string, float>? _labelWidths;

    private bool FitsChoiceRow(IReadOnlyList<PlaygroundChoice> choices)
    {
        if (choices.Count > 4) return false;
        if (Root?.Pipeline is not RenderPipeline pipeline) return true;

        // Use the narrow two-column layout as the budget, even when the panel
        // stacks. A resize must not replace a focused radio group with a select.
        const float available = 280 - 2 * (16 + 1); // panel padding and border
        float width = 8 + 2 * (choices.Count - 1); // track padding, border and gaps
        var widths = _labelWidths ??= new(StringComparer.Ordinal);
        for (int i = 0; i < choices.Count; ++i)
        {
            var label = choices[i].Label;
            if (!widths.TryGetValue(label, out float advance))
            {
                // Intrinsic width needs shaping only, not line layout. Reuse it
                // when other knobs (especially sliders) change in this panel.
                var builder = new ParagraphBuilder(s_segmentLabel, pipeline.TextEngine);
                builder.AddText(label);
                widths[label] = advance = MathF.Ceiling(builder.Build().MaxIntrinsicWidth);
            }
            width += advance + 22; // small segment padding and border
            if (width > available) return false;
        }
        return true;
    }

    private Node BuildChoiceEditor(PlaygroundKnob knob, object current)
    {
        var choices = knob.Choices ?? Array.Empty<PlaygroundChoice>();
        string val = current?.ToString() ?? string.Empty;

        if (FitsChoiceRow(choices))
        {
            var opts = new SegmentedOption[choices.Count];
            for (int i = 0; i < choices.Count; i++)
            {
                opts[i] = new SegmentedOption(choices[i].Value, choices[i].Label);
            }
            return new SegmentedControl
            {
                Size = ControlSize.Small,
                FullWidth = true,
                Options = opts,
                Value = val,
                ValueChanged = next => OnChange?.Invoke(knob.Name, next),
            };
        }

        var selectOpts = new SelectOption[choices.Count];
        for (int i = 0; i < choices.Count; i++)
        {
            selectOpts[i] = new SelectOption(choices[i].Value, choices[i].Label);
        }
        return new Select
        {
            Size = ControlSize.Small,
            Options = selectOpts,
            Rest = new AttributeDictionary { ["aria-label"] = knob.Name },
            Value = val,
            ValueChanged = next => OnChange?.Invoke(knob.Name, next),
        };
    }

    private Node BuildNumberEditor(PlaygroundKnob knob, object current)
    {
        double num = Convert.ToDouble(current, CultureInfo.InvariantCulture);
        string text = knob.IsInteger
            ? ((int)Math.Round(num)).ToString(CultureInfo.InvariantCulture)
            : num.ToString("0.##", CultureInfo.InvariantCulture);

        return new Div
        {
            Class = "flex items-center gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex-1 min-w-0",
                    Children =
                    [
                        new Slider
                        {
                            Min = knob.Min,
                            Max = knob.Max,
                            Step = knob.Step,
                            Value = num,
                            ShowValue = false,
                            ValueChanged = next =>
                            {
                                object boxed = knob.IsInteger ? (int)Math.Round(next) : next;
                                OnChange?.Invoke(knob.Name, boxed);
                            },
                        },
                    ],
                },
                new UIText(text) { Class = "w-9 text-right font-mono text-xs text-muted shrink-0" },
            ],
        };
    }

    private Node BuildTextEditor(PlaygroundKnob knob, object current)
    {
        string text = current?.ToString() ?? string.Empty;
        var input = new Input
        {
            Size = ControlSize.Small,
            Value = text,
            ValueChanged = next => OnChange?.Invoke(knob.Name, next),
        };

        if (knob.Presets is not { Count: > 0 } presets)
        {
            return input;
        }

        var chips = new NodeList();
        for (int i = 0; i < presets.Count; i++)
        {
            string preset = presets[i];
            chips.Add(new Button
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                Class = "min-h-6 h-6 px-2 text-[11px]",
                OnClick = _ => OnChange?.Invoke(knob.Name, preset),
                Children = [new UIText(preset) { Class = "max-w-[180px] truncate" }],
            });
        }

        return new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                input,
                new Div { Class = "flex flex-wrap gap-1", Children = chips },
            ],
        };
    }

    private static Node MiniLangChip(string label, bool active, Action onClick)
    {
        var btn = new UIButton
        {
            Class = active
                ? "h-5 rounded-full bg-surface-muted px-2 font-mono text-[11px] font-medium text-foreground cursor-pointer border-0 outline-none"
                : "h-5 rounded-full bg-transparent px-2 font-mono text-[11px] text-muted hover:text-foreground cursor-pointer border-0 outline-none",
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private static Node ResetIconButton(string ariaLabel, Action onClick, string sizeClass)
    {
        var btn = new UIButton
        {
            Class = $"inline-flex {sizeClass} items-center justify-center rounded-full bg-transparent text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer border-0 outline-none",
            OnClick = _ => onClick(),
            Children = [Glyph(ArcIcons.RotateCcw, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        return btn;
    }

    private static bool ValuesEqual(object? a, object? b)
    {
        if (a is double da && b is double db) return Math.Abs(da - db) < 1e-6;
        if (a is int ia && b is int ib) return ia == ib;
        if (a is double da2 && b is int ib2) return Math.Abs(da2 - ib2) < 1e-6;
        if (a is int ia2 && b is double db2) return Math.Abs(ia2 - db2) < 1e-6;
        return Equals(a, b);
    }

    private static UISvg Glyph(SvgDocument doc, string cls)
    {
        var svg = new UISvg(doc) { Class = cls };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}
