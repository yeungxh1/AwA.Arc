using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Docs;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Replicates ArcGallery's GalleryPageView: breadcrumb, 42px display title, summary,
/// "$ dotnet add package ..." + Ready status bar + "Copy page" action, rich Markdown docs page
/// with embedded live <see cref="GalleryDemoView"/> demos, sortable API Reference table,
/// and sticky right 196px "On this page" TOC synchronized with section anchors and scroll position.
/// </summary>
public sealed partial class GalleryPageView : Component
{
    private static readonly TableColumn[] s_apiColumns =
    [
        new TableColumn("Property", "prop", Sortable: true),
        new TableColumn("Type", "type", Sortable: false),
        new TableColumn("Default", "default", Sortable: false),
        new TableColumn("Description", "desc", Sortable: false),
    ];

    private string? _cachedSpecSlug;
    private ComponentPageSpec? _cachedSpec;
    private string? _cachedApiSlug;
    private IReadOnlyList<TableRow>? _cachedApiRows;
    private Ref<Element>?[] _sectionAnchors = [];

    private readonly Ref<Element> _scrollViewportRef = new();
    private readonly Ref<Element> _scrollContentRef = new();
    private readonly ScrollController _scroll = new();
    private readonly State<int> _activeToc = new(0);
    private readonly State<string?> _fallbackKey = new((string?)null);
    private readonly State<GalleryDocPage?> _asyncDoc = new((GalleryDocPage?)null);

    public GalleryEntry? Entry { get; set; }
    public ToastStore? Toasts { get; set; }
    public Action<GalleryRoute>? OnNavigate { get; set; }

    protected override void OnUnmount()
    {
        _scroll.Stop();
        _cachedSpec = null;
        _cachedSpecSlug = null;
        _cachedApiRows = null;
        _cachedApiSlug = null;
        _sectionAnchors = [];
    }

    protected override Node Build()
    {
        var entry = Entry ?? GalleryCatalog.AllComponents[0];
        var toasts = Toasts ?? new ToastStore();
        int fontVersion = GalleryDocs.FontVersion.Value;
        string requestedLang = GalleryDocLanguages.Normalize(GalleryDocs.CurrentLanguage.Value);
        var uiText = GalleryDocText.For(requestedLang);

        ComponentPageSpec spec;
        if (string.Equals(_cachedSpecSlug, entry.Slug, StringComparison.Ordinal) && _cachedSpec is not null)
        {
            spec = _cachedSpec;
        }
        else
        {
            spec = ComponentDemoRegistry.Get(entry);
            _cachedSpecSlug = entry.Slug;
            _cachedSpec = spec;
        }

        // Sync read on Desktop/tests (zero flicker on frame 1); NetWasm fetches asynchronously via UseEffect.
        var syncDoc = GalleryDocs.TryGet(entry, requestedLang);
        var asyncLoaded = _asyncDoc.Value;
        GalleryDocPage? doc = syncDoc
            ?? (asyncLoaded is not null
                && string.Equals(asyncLoaded.Slug, entry.Slug, StringComparison.OrdinalIgnoreCase)
                && string.Equals(asyncLoaded.RequestedLanguage, requestedLang, StringComparison.OrdinalIgnoreCase)
                    ? asyncLoaded
                    : null);

        UseEffect(() =>
        {
            _scroll.ScrollTo(0, 0);
            _activeToc.Value = 0;

            if (syncDoc is null && GalleryAssets.NetworkLoader is not null)
            {
                bool cancelled = false;
                var targetEntry = entry;
                var targetLang = requestedLang;
                _ = LoadDocAsync(targetEntry, targetLang, () => cancelled);
                return () => { cancelled = true; };
            }
            return null;
        }, $"{entry.Slug}|{requestedLang}");

        // A provisional example would be laid out twice, often with a different
        // summary height. Keep the title stable while the selected document is
        // in flight. Offline or unusually slow hosts still get the built-in demo.
        bool waiting = doc is null && GalleryAssets.NetworkLoader is not null
            && _fallbackKey.Value != $"{entry.Slug}|{requestedLang}";
        string displayTitle = doc?.Title ?? entry.Title;
        string displaySummary = waiting ? uiText.LoadingText : doc?.Summary ?? entry.Summary;

        // 1. Breadcrumb: Components > Category > Title
        var breadcrumbItems = new NodeList();
        var rootCrumb = new UIButton
        {
            Class = "text-[13px] text-muted hover:text-foreground transition-colors cursor-pointer bg-transparent border-0 p-0 outline-none",
            OnClick = _ => OnNavigate?.Invoke(entry.IsDoc ? GalleryRoute.ForDoc("getting-started") : GalleryRoute.ComponentsIndex),
            Children = [GalleryShell.ButtonText(entry.IsDoc ? uiText.DocsCrumb : uiText.ComponentsCrumb)],
        };
        rootCrumb.Attributes["type"] = "button";
        breadcrumbItems.Add(rootCrumb);
        breadcrumbItems.Add(Glyph(ArcIcons.ChevronRight, "size-3 text-muted pointer-events-none"));
        if (!entry.IsDoc)
        {
            breadcrumbItems.Add(new UIText(entry.CategoryTitle) { Class = "text-[13px] text-muted" });
            breadcrumbItems.Add(Glyph(ArcIcons.ChevronRight, "size-3 text-muted pointer-events-none"));
        }
        breadcrumbItems.Add(new UIText(entry.Title) { Class = "text-[13px] font-medium text-foreground" });

        var breadcrumb = new Div
        {
            Class = "flex flex-wrap items-center gap-2",
            Children = breadcrumbItems,
        };

        var titleRowChildren = new NodeList
        {
            new UIText(entry.Title) { Class = "text-[42px] font-semibold tracking-tight leading-[1.08] text-foreground" },
        };
        if (doc is not null && !string.Equals(displayTitle, entry.Title, StringComparison.OrdinalIgnoreCase))
        {
            titleRowChildren.Add(new UIText(displayTitle) { Class = "text-[22px] font-normal text-muted self-end pb-1" });
        }

        // 2. Title (42px display) + Summary (max-w-680px)
        var headerBlock = new Div
        {
            Class = "flex flex-col gap-3",
            Children =
            [
                breadcrumb,
                new Div { Class = "mt-0.5 flex flex-wrap items-center gap-3", Children = titleRowChildren },
                new UIText(displaySummary) { Class = "max-w-[680px] text-base leading-relaxed text-secondary" },
            ],
        };

        if (waiting)
        {
            _sectionAnchors = [];
            return new Div
            {
                Class = "flex flex-1 min-w-0 min-h-0 bg-background",
                Children =
                [
                    new Div
                    {
                        Class = "mx-auto flex w-full max-w-[880px] flex-col px-8 lg:px-14 pt-9 pb-24",
                        Children = [headerBlock],
                    },
                    new Div { Class = "gallery-toc-rail w-[196px] shrink-0" },
                ],
            };
        }

        // 3. Install command + Ready status pill + Copy page / Copy code buttons
        // NuGet ids carry the AwAUI prefix, assembly names do not (Directory.Build.targets).
        string installCmd = "dotnet add package " + entry.Package.Replace("AwA.Arc", "AwAUI.Arc", StringComparison.Ordinal);
        var installBox = new Div
        {
            Class = "inline-flex h-9 min-w-0 max-w-full items-center gap-2 rounded-control border border-border-subtle bg-surface-muted pl-3 pr-1",
            Children =
            [
                new UIText("$") { Class = "font-mono text-[13px] text-muted select-none" },
                new UIText(installCmd) { Class = "min-w-0 truncate font-mono text-[13px] text-secondary" },
                new CopyButton
                {
                    Text = installCmd,
                    Size = ControlSize.Small,
                    Variant = ButtonVariant.Ghost,
                    Class = "min-h-7 h-7 px-2",
                    OnCopy = _ => toasts.Show(new ToastOptions
                    {
                        Title = "Copied install command",
                        Description = installCmd,
                        Tone = ToastTone.Success,
                        DurationMs = 2200,
                    }),
                },
            ],
        };

        var statusChip = new Div
        {
            Class = "inline-flex h-9 items-center gap-2 rounded-full bg-surface-muted px-3 text-[13px] font-medium text-secondary",
            Children =
            [
                new Span { Class = "size-2 rounded-full bg-success" },
                new UIText(entry.IsDoc ? uiText.Guide : uiText.Ready),
            ],
        };

        var rightActions = new NodeList();
        if (doc is not null)
        {
            var capturedDoc = doc;
            var capturedEntry = entry;
            var capturedSpec = spec;
            // Keyed: the doc arrives after the first render, and an unkeyed button would morph "Copy code" into "Copy page".
            // The font version is part of the key because the morphing label keeps the glyphs it shaped with the old fonts.
            rightActions.Add(new CopyButton
            {
                Key = $"copy-page-{fontVersion}",
                Text = capturedDoc.BuildCopyMarkdown(capturedEntry, capturedSpec),
                Label = uiText.CopyPage,
                CopiedLabel = uiText.Copied,
                Size = ControlSize.Small,
                Variant = ButtonVariant.Secondary,
                OnCopy = _ => toasts.Show(new ToastOptions
                {
                    Title = uiText.CopiedPageTitle,
                    Description = capturedEntry.Title,
                    Tone = ToastTone.Success,
                    DurationMs = 2200,
                }),
            });
        }

        string firstCode = spec.Examples.Count > 0
            ? (spec.Examples[0].AwauiCode ?? spec.Examples[0].Code)
            : $"<{entry.ClassName} />";
        rightActions.Add(new CopyButton
        {
            Key = $"copy-code-{fontVersion}",
            Text = firstCode,
            Label = uiText.CopyCode,
            CopiedLabel = uiText.Copied,
            Size = ControlSize.Small,
            Variant = doc is not null ? ButtonVariant.Ghost : ButtonVariant.Secondary,
            OnCopy = _ => toasts.Show(new ToastOptions
            {
                Title = $"Copied {entry.Title} snippet",
                Tone = ToastTone.Success,
                DurationMs = 2200,
            }),
        });

        var usageBar = new Div
        {
            Class = "mt-6 flex flex-wrap items-center justify-between gap-3",
            Children =
            [
                new Div { Class = "flex flex-wrap items-center gap-3", Children = [installBox, statusChip] },
                new Div { Class = "flex flex-wrap items-center gap-2", Children = rightActions },
            ],
        };

        // 4. Body + TOC construction
        var bodyChildren = new NodeList
        {
            headerBlock,
            usageBar,
        };

        var tocSections = new List<string>();
        var tocAnchorIds = new List<string>();
        var anchors = new Dictionary<string, Ref<Element>>(StringComparer.OrdinalIgnoreCase);

        Node? BuildApiTableSection()
        {
            if (spec.ApiProps.Count == 0)
            {
                return null;
            }
            if (!string.Equals(_cachedApiSlug, entry.Slug, StringComparison.Ordinal) || _cachedApiRows is null)
            {
                var builtRows = new List<TableRow>(spec.ApiProps.Count);
                for (int i = 0; i < spec.ApiProps.Count; i++)
                {
                    var p = spec.ApiProps[i];
                    builtRows.Add(new TableRow(
                        p.Name,
                        new Dictionary<string, string>
                        {
                            ["prop"] = p.Name,
                            ["type"] = p.Type,
                            ["default"] = p.Default,
                            ["desc"] = p.Description,
                        },
                        new Dictionary<string, Node>
                        {
                            ["prop"] = new Span
                            {
                                Class = "rounded-[calc(var(--arc-radius-control)*0.33)] bg-surface-muted px-1.5 py-0.5 font-mono text-xs font-medium text-foreground",
                                Children = [new UIText(p.Name)],
                            },
                            ["type"] = new UIText(p.Type) { Class = "font-mono text-xs text-accent-strong" },
                            ["default"] = new UIText(p.Default) { Class = "font-mono text-xs text-muted" },
                            ["desc"] = new UIText(p.Description) { Class = "text-[13px] text-secondary" },
                        }));
                }
                _cachedApiSlug = entry.Slug;
                _cachedApiRows = builtRows;
            }

            var apiRef = new Ref<Element>();
            anchors["sec-api-reference"] = apiRef;
            return new Div
            {
                Ref = apiRef,
                Class = "mt-10 flex flex-col gap-3",
                Children =
                [
                    new UIText(uiText.ApiReferenceTitle) { Class = "text-[22px] font-semibold tracking-tight text-foreground" },
                    new UIText(string.Format(uiText.ApiReferenceSubtitleFormat, entry.ClassName)) { Class = "text-sm text-secondary" },
                    new Table
                    {
                        Columns = s_apiColumns,
                        Rows = _cachedApiRows,
                        Striped = false,
                        Hoverable = true,
                    },
                ],
            };
        }

        if (doc is not null)
        {
            var rendered = GalleryDocMarkdownView.Render(doc, entry, spec, toasts, OnNavigate, BuildApiTableSection, OpenExternalUrl);
            bodyChildren.Add(rendered.Content);

            foreach (var kv in rendered.SectionAnchors)
            {
                anchors[kv.Key] = kv.Value;
            }
            foreach (var item in doc.TocItems)
            {
                tocSections.Add(item.Title);
                tocAnchorIds.Add(item.AnchorId);
            }

            // Guarantee no registered live demo is ever dropped when a doc omits a <Demo> tag
            var renderedSet = new HashSet<int>(rendered.RenderedDemoIndices);
            bool addedExtraHeader = false;
            for (int i = 0; i < spec.Examples.Count; i++)
            {
                if (renderedSet.Contains(i)) continue;
                var ex = spec.Examples[i];
                if (!addedExtraHeader && rendered.RenderedDemoIndices.Count > 0)
                {
                    addedExtraHeader = true;
                    var extraRef = new Ref<Element>();
                    anchors["sec-more-examples"] = extraRef;
                    tocSections.Add("More examples");
                    tocAnchorIds.Add("sec-more-examples");
                    bodyChildren.Add(new Div
                    {
                        Ref = extraRef,
                        Class = "mt-10 mb-3 text-[22px] font-semibold tracking-tight text-foreground border-b border-border-subtle/70 pb-2",
                        Children = [new UIText("More examples")],
                    });
                }
                else if (rendered.RenderedDemoIndices.Count == 0 && i == 0)
                {
                    var previewRef = new Ref<Element>();
                    anchors[$"sec-demo-{i}"] = previewRef;
                    tocSections.Insert(0, ex.Title);
                    tocAnchorIds.Insert(0, $"sec-demo-{i}");
                    bodyChildren.Add(new Div
                    {
                        Ref = previewRef,
                        Class = "mt-7 w-full",
                        Children =
                        [
                            new GalleryDemoView
                            {
                                Key = $"{entry.Slug}-demo-{i}",
                                Section = ex,
                                Entry = entry,
                                Toasts = toasts,
                                ShowHeading = false,
                            },
                        ],
                    });
                    continue;
                }

                bodyChildren.Add(new Div
                {
                    Class = i == 0 ? "mt-7 w-full" : "mt-8 w-full",
                    Children =
                    [
                        new GalleryDemoView
                        {
                            Key = $"{entry.Slug}-demo-{i}",
                            Section = ex,
                            Entry = entry,
                            Toasts = toasts,
                            ShowHeading = true,
                        },
                    ],
                });
            }

            bool hasApiHeading = tocSections.Exists(t =>
                string.Equals(t, uiText.ApiReferenceTitle, StringComparison.OrdinalIgnoreCase)
                || string.Equals(t, "API reference", StringComparison.OrdinalIgnoreCase)
                || string.Equals(t, "API 参考", StringComparison.OrdinalIgnoreCase));
            if (!rendered.RenderedApiTable && spec.ApiProps.Count > 0 && !hasApiHeading)
            {
                var apiNode = BuildApiTableSection();
                if (apiNode is not null)
                {
                    bodyChildren.Add(apiNode);
                    tocSections.Add(uiText.ApiReferenceTitle);
                    tocAnchorIds.Add("sec-api-reference");
                }
            }
        }
        else
        {
            if (!string.IsNullOrEmpty(spec.Guidance))
            {
                bodyChildren.Add(new Div
                {
                    Class = "mt-6 rounded-control border border-border-subtle bg-surface px-4 py-3 text-sm leading-relaxed text-secondary",
                    Children = [new UIText(spec.Guidance)],
                });
            }

            for (int i = 0; i < spec.Examples.Count; i++)
            {
                var ex = spec.Examples[i];
                var demoRef = new Ref<Element>();
                string demoAnchor = $"sec-demo-{i}";
                anchors[demoAnchor] = demoRef;
                tocSections.Add(ex.Title);
                tocAnchorIds.Add(demoAnchor);
                bodyChildren.Add(new Div
                {
                    Ref = demoRef,
                    Class = i == 0 ? "mt-7 w-full" : "mt-10 w-full",
                    Children =
                    [
                        new GalleryDemoView
                        {
                            Key = $"{entry.Slug}-demo-{i}",
                            Section = ex,
                            Entry = entry,
                            Toasts = toasts,
                            ShowHeading = i > 0,
                        },
                    ],
                });
            }

            var apiNode = BuildApiTableSection();
            if (apiNode is not null)
            {
                bodyChildren.Add(apiNode);
                tocSections.Add(uiText.ApiReferenceTitle);
                tocAnchorIds.Add("sec-api-reference");
            }
        }

        // Resolve ids once. Keep live refs so reflow (font load, demo resize) changes the offsets.
        _sectionAnchors = new Ref<Element>?[tocAnchorIds.Count];
        for (int i = 0; i < tocAnchorIds.Count; i++)
        {
            _sectionAnchors[i] = anchors.GetValueOrDefault(tocAnchorIds[i]);
        }

        // Main scrollable document column (max-w 880px + px-8 lg:px-14 pt-9 pb-24 matching ArcGallery)
        var mainScroll = new Div
        {
            Ref = _scrollViewportRef,
            Class = "relative flex-1 min-w-0 min-h-0 overflow-y-auto overscroll-contain",
            ScrollController = _scroll,
            OnScroll = HandleScroll,
            Children =
            [
                new Div
                {
                    Ref = _scrollContentRef,
                    Class = entry.CategoryCode == "Special.Ai"
                        ? "gallery-ai-document flex min-w-0 flex-col pt-9 pb-24"
                        : "mx-auto flex w-full max-w-[880px] flex-col px-8 lg:px-14 pt-9 pb-24",
                    Children = bodyChildren,
                },
            ],
        };

        Node tocColumn = tocSections.Count >= 2
            ? new GalleryToc
            {
                Sections = tocSections,
                ActiveIndexState = _activeToc,
                UiArcSlug = entry.ArcSlug,
                HeadingText = uiText.OnThisPage,
                BackToTopText = uiText.BackToTop,
                OnSelect = ScrollToSection,
                OnBackToTop = () =>
                {
                    _activeToc.Value = 0;
                    _scroll.ScrollTo(0, 0);
                },
            }
            : new Fragment([]);

        return new Div
        {
            Class = "flex h-full flex-1 min-w-0 bg-background",
            Children = [mainScroll, tocColumn],
        };
    }

    private async Task LoadDocAsync(GalleryEntry entry, string language, Func<bool> isCancelled)
    {
        string key = $"{entry.Slug}|{language}";
        var load = GalleryDocs.GetAsync(entry, language);
        if (!load.IsCompleted && await Task.WhenAny(load, Task.Delay(1200)) != load)
        {
            if (isCancelled()) return;
            _fallbackKey.Value = key;
        }
        var loaded = await load;
        if (isCancelled()) return;
        if (loaded is null) _fallbackKey.Value = key;
        else _asyncDoc.Value = loaded;
    }

    private void ScrollToSection(int index)
    {
        _activeToc.Value = index;
        if (_scrollContentRef.Current is { } content && content.GetBoundingClientRect() is { IsFinite: true } rect
            && TryGetAnchorOffsetY(index, rect.Y, out float targetY))
        {
            _scroll.ScrollTo(0, Math.Max(0f, targetY - 24f));
        }
        else
        {
            _scroll.ScrollTo(0, index * 360f);
        }
    }

    private void HandleScroll(ScrollEvent e)
    {
        if (_sectionAnchors.Length == 0 || _scrollContentRef.Current is not { } content)
        {
            return;
        }
        var contentRect = content.GetBoundingClientRect();
        if (!contentRect.IsFinite) return;
        float threshold = e.Offset.Y + 120f;
        int active = 0;
        // The last matching section wins, including when a heading has no anchor.
        for (int i = _sectionAnchors.Length - 1; i > 0; i--)
        {
            if (TryGetAnchorOffsetY(i, contentRect.Y, out float anchorY) && anchorY <= threshold)
            {
                active = i;
                break;
            }
        }
        if (active != _activeToc.Peek())
        {
            _activeToc.Value = active;
        }
    }

    private bool TryGetAnchorOffsetY(int index, float contentY, out float offsetY)
    {
        offsetY = 0f;
        if ((uint)index >= (uint)_sectionAnchors.Length || _sectionAnchors[index]?.Current is not { } anchorEl)
        {
            return false;
        }
        var anchorRect = anchorEl.GetBoundingClientRect();
        if (!anchorRect.IsFinite)
        {
            return false;
        }
        offsetY = anchorRect.Y - contentY;
        return true;
    }

    private void OpenExternalUrl(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && Platform.Launcher is { IsSupported: true } launcher
            && launcher.CanLaunchUri(uri))
        {
            _ = launcher.LaunchUriAsync(uri);
        }
    }

    private static UISvg Glyph(SvgDocument doc, string cls)
    {
        var svg = new UISvg(doc) { Class = cls };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}
