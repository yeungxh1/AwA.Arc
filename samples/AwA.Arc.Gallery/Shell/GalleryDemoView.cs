using System;
using System.Collections.Generic;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Replicates ArcGallery's GalleryDemoView: Preview / Code tabs on the left, "Live preview" + Fit/Mobile
/// viewport toggle + Fullscreen button on the right, Hero Playground side-by-side panel (280px), and a
/// dual .awaui | C# code viewer defaulting to .awaui declarative markup.
/// </summary>
public sealed partial class GalleryDemoView : Component
{
    private static readonly SegmentedOption[] s_tabOptions =
    [
        new("preview", "Preview", ArcIcons.Eye),
        new("code", "Code", ArcIcons.Code),
    ];

    private static readonly SegmentedOption[] s_viewportOptions =
    [
        new("fit", "Fit"),
        new("mobile", "Mobile"),
    ];

    private static readonly SegmentedOption[] s_codeLangOptions =
    [
        new("awaui", ".awaui"),
        new("csharp", "C#"),
    ];

    private readonly State<string> _tab = new("preview");
    private readonly State<string> _viewport = new("fit");
    private readonly State<string> _codeLang = new("awaui");
    private readonly State<bool> _fullscreen = new(false);
    private readonly State<bool> _playgroundOpen = new(false);
    private readonly State<int> _knobVersion = new(0);
    private Dictionary<string, object>? _knobValues;
    private ComponentPlaygroundSpec? _boundPlayground;

    public ComponentDemoSection? Section { get; set; }
    public ToastStore? Toasts { get; set; }
    public bool ShowHeading { get; set; }
    public GalleryEntry? Entry { get; set; }

    protected override void OnUnmount()
    {
        _knobValues?.Clear();
        _knobValues = null;
        _boundPlayground = null;
    }

    protected override Node Build()
    {
        var section = Section!;
        var toasts = Toasts ?? new ToastStore();
        bool showCode = _tab.Value == "code";
        bool mobile = _viewport.Value == "mobile";
        bool isAwaui = _codeLang.Value == "awaui";
        _ = _knobVersion.Value;

        // AI showcases include their own scenario controls, clocks and replay actions. Keep
        // the configurable instance separate so it cannot replace the live example on entry.
        bool ai = Entry?.CategoryCode == "Special.Ai";
        bool showcase = ai && section.IsHero;
        bool inset = showcase && UsesInsetCanvas(Entry!.ClassName);
        bool showPlayground = !ai || _playgroundOpen.Value;
        var playground = showPlayground ? section.Playground : null;
        EnsurePlaygroundValues(section.Playground);

        Node Preview() => playground is not null && _knobValues is not null
            ? playground.CreatePreview(_knobValues, toasts)
            : section.CreatePreview(toasts);

        var nodes = new NodeList();

        if (ShowHeading)
        {
            nodes.Add(new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new UIText(section.Title) { Class = "text-[20px] font-semibold tracking-tight text-foreground" },
                    string.IsNullOrEmpty(section.Description)
                        ? new Fragment([])
                        : new UIText(section.Description) { Class = "text-sm leading-relaxed text-secondary" },
                ],
            });
        }

        // Top toolbar: [Preview | Code]   ...   Live preview   [Fit | Mobile]  [Fullscreen]
        var tabsLeft = new SegmentedControl
        {
            Size = showcase ? ControlSize.Small : ControlSize.Medium,
            Options = showcase ? s_showcaseTabs : s_tabOptions,
            Class = showcase ? "gallery-ai-tabs" : null,
            Value = _tab.Value,
            ValueChanged = v => _tab.Value = v,
        };

        var rightTools = new NodeList();
        if (!showCode)
        {
            if (showcase)
            {
                if (section.Playground is not null)
                {
                    var configure = IconButton(ArcIcons.SlidersHorizontal, "Playground",
                        () => _playgroundOpen.Value = !showPlayground, showPlayground);
                    configure.Attributes["data-slot"] = "gallery-toggle-playground";
                    rightTools.Add(configure);
                }
                rightTools.Add(IconButton(FitIcon, "Fit", () => _viewport.Value = "fit", !mobile));
                rightTools.Add(IconButton(ArcIcons.Smartphone, "Mobile", () => _viewport.Value = "mobile", mobile));
                var expand = IconButton(ArcIcons.Maximize2, "Open fullscreen preview", () => _fullscreen.Value = true);
                expand.Ref = _fullscreenTrigger;
                rightTools.Add(expand);
            }
            else
            {
                rightTools.Add(new UIText("Live preview") { Class = "text-[13px] text-muted" });
            }
            if (section.IsHero && !showcase)
            {
                rightTools.Add(new SegmentedControl
                {
                    Size = ControlSize.Small,
                    Options = s_viewportOptions,
                    Value = _viewport.Value,
                    ValueChanged = v => _viewport.Value = v,
                });

                var expandBtn = new UIButton
                {
                    Class = "inline-flex size-8 items-center justify-center rounded-full border border-border-subtle bg-surface text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
                    OnClick = _ => _fullscreen.Value = true,
                    Children = [Glyph(ArcIcons.Maximize2, "size-3.5 pointer-events-none")],
                };
                expandBtn.Attributes["type"] = "button";
                expandBtn.Attributes["aria-label"] = "Open fullscreen preview";
                rightTools.Add(expandBtn);
            }
        }
        else
        {
            rightTools.Add(new SegmentedControl
            {
                Size = ControlSize.Small,
                Options = s_codeLangOptions,
                Value = _codeLang.Value,
                ValueChanged = v => _codeLang.Value = v,
            });
        }

        var bar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3",
            Children =
            [
                tabsLeft,
                new Div { Class = showcase ? "flex items-center gap-0.5" : "flex items-center gap-2.5", Children = rightTools },
            ],
        };
        if (showcase) bar.Attributes["data-slot"] = "gallery-ai-toolbar";
        nodes.Add(bar);

        // Body: Preview stage (+ optional side-by-side Playground panel) OR dual-language CodeBlock
        bool isFullscreen = _fullscreen.Value;
        if (!showCode)
        {
            // When fullscreen overlay is active, skip mounting a duplicate live background instance (halves memory & active timers)
            Node stageChild = isFullscreen
                ? new UIText("Viewing in fullscreen…") { Class = "text-xs text-muted" }
                : showcase ? ShowcaseViewport(Preview(), mobile, inset, false)
                : WrapViewport(Preview(), mobile);

            bool hasPlayground = section.IsHero && playground is not null;
            string stageClass = showcase
                ? "gallery-ai-stage relative flex w-full min-w-0 items-center justify-center rounded-[24px] border border-border "
                    + (inset || mobile ? "bg-surface-muted" : "bg-surface")
                : hasPlayground
                ? "relative flex min-h-[360px] w-full items-center justify-center rounded-panel border border-border-subtle bg-surface-muted px-8 py-10"
                : section.IsHero
                    ? "relative flex min-h-[340px] w-full items-center justify-center rounded-panel border border-border-subtle bg-surface-muted px-8 py-10"
                    : "relative flex min-h-[180px] w-full items-center justify-center rounded-panel border border-border-subtle bg-surface-muted px-8 py-10";

            var stage = new Div
            {
                Class = stageClass,
                Children = [stageChild],
            };
            stage.Attributes["data-slot"] = "gallery-preview-stage";
            if (showcase)
            {
                stage.Attributes["data-phone"] = mobile ? "true" : "false";
                ApplyPreviewTheme(stage, inset, mobile);
            }

            if (hasPlayground && _knobValues is not null)
            {
                var panel = new GalleryPlaygroundPanel
                {
                    Playground = section.Playground,
                    Values = _knobValues,
                    Version = _knobVersion.Value,
                    Toasts = toasts,
                    OnChange = (name, val) =>
                    {
                        _knobValues[name] = val;
                        _knobVersion.Value++;
                    },
                    OnResetAll = () =>
                    {
                        ResetPlaygroundValues(section.Playground!);
                        _knobVersion.Value++;
                    },
                };

                nodes.Add(new Div
                {
                    Class = ai
                        ? "flex w-full min-w-0 flex-col gap-4"
                        : "grid w-full grid-cols-1 xl:grid-cols-[minmax(0,1fr)_280px] gap-4 items-start",
                    Children = [stage, panel],
                });
            }
            else
            {
                nodes.Add(stage);
            }
        }
        else
        {
            string baseFile = SanitizeFileName(section.Title);
            string codeText;
            string fileName;
            string language;

            if (isAwaui)
            {
                fileName = $"{baseFile}Demo.awaui";
                language = "awaui";
                if (playground is { } pg && _knobValues is not null)
                {
                    codeText = pg.BuildAwaui(_knobValues);
                }
                else if (!string.IsNullOrWhiteSpace(section.AwauiCode))
                {
                    codeText = section.AwauiCode!;
                }
                else
                {
                    codeText = BuildFallbackAwaui(section.Code, ai);
                }
            }
            else
            {
                fileName = $"{baseFile}Demo.cs";
                language = "csharp";
                codeText = playground is { } pg && _knobValues is not null
                    ? pg.BuildCSharp(_knobValues)
                    : section.Code;
            }

            nodes.Add(new CodeBlock
            {
                FileName = fileName,
                Language = language,
                Code = codeText,
                ShowLineNumbers = true,
                ShowCopyButton = true,
            });
        }

        // Optional Fullscreen preview overlay (matching ArcGallery GalleryPreviewFullscreen)
        if (isFullscreen && showcase)
        {
            nodes.Add(FullscreenShowcase(Preview(), Entry!.Title, mobile, inset));
        }
        else if (isFullscreen)
        {
            var fsPreview = Preview();

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-8 items-center justify-center rounded-full border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
                OnClick = _ => _fullscreen.Value = false,
                Children = [Glyph(ArcIcons.X, "size-4 pointer-events-none")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close fullscreen preview";

            var fsModal = new Div
            {
                Class = "fixed inset-0 z-50 flex flex-col bg-background/95 p-6 animate-arc-pop-in",
                Children =
                [
                    new Div
                    {
                        Class = "mb-4 flex items-center justify-between gap-4",
                        Children =
                        [
                            new UIText(section.Title) { Class = "text-base font-semibold text-foreground" },
                            new Div
                            {
                                Class = "flex items-center gap-3",
                                Children =
                                [
                                    new SegmentedControl
                                    {
                                        Size = ControlSize.Small,
                                        Options = s_viewportOptions,
                                        Value = _viewport.Value,
                                        ValueChanged = v => _viewport.Value = v,
                                    },
                                    closeBtn,
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "relative flex flex-1 min-h-0 flex-col items-center rounded-panel border border-border-subtle bg-surface-muted p-10 overflow-auto overscroll-contain",
                        Children = [WrapViewport(fsPreview, mobile)],
                    },
                ],
            };
            fsModal.Attributes["data-slot"] = "gallery-fullscreen-preview";
            nodes.Add(new Portal { Children = [fsModal] });
        }

        return new Div
        {
            Class = showcase ? "flex w-full min-w-0 flex-col gap-[18px]" : "flex w-full flex-col gap-3",
            Children = nodes,
        };
    }

    private void EnsurePlaygroundValues(ComponentPlaygroundSpec? playground)
    {
        if (ReferenceEquals(_boundPlayground, playground) && _knobValues is not null)
        {
            return;
        }
        _boundPlayground = playground;
        if (playground is null)
        {
            _knobValues = null;
            return;
        }
        _knobValues = new Dictionary<string, object>(StringComparer.Ordinal);
        ResetPlaygroundValues(playground);
    }

    private void ResetPlaygroundValues(ComponentPlaygroundSpec playground)
    {
        _knobValues ??= new Dictionary<string, object>(StringComparer.Ordinal);
        _knobValues.Clear();
        for (int i = 0; i < playground.Knobs.Count; i++)
        {
            var knob = playground.Knobs[i];
            _knobValues[knob.Name] = knob.DefaultValue;
        }
    }

    private static Node WrapViewport(Node previewNode, bool mobile) => mobile
        ? new Div
        {
            Class = "m-auto flex w-[390px] shrink-0 max-w-full flex-col rounded-[36px] border-2 border-border-strong bg-background p-5 shadow-floating transition-all duration-200",
            Children =
            [
                new Div { Class = "mx-auto mb-4 h-1.5 w-20 rounded-full bg-border-strong" },
                new Div { Class = "flex flex-col items-center justify-center min-h-[260px]", Children = [previewNode] },
            ],
        }
        : new Div
        {
            Class = "my-auto flex w-full min-w-0 shrink-0 items-center justify-center",
            Children = [previewNode],
        };

    private static string SanitizeFileName(string title)
    {
        var sb = new StringBuilder(title.Length);
        for (int i = 0; i < title.Length; i++)
        {
            char c = title[i];
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
            }
        }
        return sb.Length > 0 ? sb.ToString() : "Example";
    }

    /// <summary>
    /// Synthesizes clean idiomatic .awaui declarative markup when a demo section only supplies C# code.
    /// </summary>
    internal static string BuildFallbackAwaui(string csharpCode, bool isAi)
    {
        var sb = new StringBuilder();
        if (isAi)
        {
            sb.AppendLine("@using System");
            if (csharpCode.Contains(".First(", StringComparison.Ordinal) ||
                csharpCode.Contains(".Select(", StringComparison.Ordinal))
                sb.AppendLine("@using System.Linq");
            if (csharpCode.Contains("Task.", StringComparison.Ordinal)) sb.AppendLine("@using System.Threading.Tasks");
            if (csharpCode.Contains("Color.", StringComparison.Ordinal)) sb.AppendLine("@using AwAUI");
        }
        sb.AppendLine("@using AwA.Arc");
        if (isAi) sb.AppendLine("@using AwA.Arc.Special.Ai");
        sb.AppendLine();
        sb.AppendLine(isAi
            ? "<div class=\"flex w-full items-center justify-center\">"
            : "<div class=\"flex flex-wrap items-center justify-center gap-3\">");
        sb.AppendLine("    @(BuildExample())");
        sb.AppendLine("</div>");
        sb.AppendLine();
        sb.AppendLine("@code {");
        bool method = isAi && csharpCode.StartsWith("Node BuildExample()", StringComparison.Ordinal);
        if (!method) sb.AppendLine("    Node BuildExample() =>");
        foreach (var rawLine in csharpCode.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            sb.Append(method ? "    " : "        ").AppendLine(rawLine);
        }
        sb.Append('}');
        return sb.ToString();
    }

    private static UISvg Glyph(SvgDocument doc, string cls)
    {
        var svg = new UISvg(doc) { Class = cls };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}
