using System;
using System.Collections.Generic;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Docs;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Lightweight, zero-dependency, AOT-safe Markdown renderer for <c>AwA.Arc.Gallery</c> documentation pages.
/// Works identically across all gallery bundles (including bundles without <c>AwA.Arc.Markdown</c> / StreamMark),
/// Desktop AOT, and NetWasm. Supports headings (registering anchor refs for the right TOC), paragraphs, inline
/// code/bold/italic/links, bullet &amp; ordered lists, blockquotes, GFM tables, fenced code blocks via Arc
/// <see cref="CodeBlock"/>, and inline <c>&lt;Demo name="..." /&gt;</c> live previews.
/// </summary>
internal static class GalleryDocMarkdownView
{
    public sealed record RenderResult(
        Node Content,
        IReadOnlyList<int> RenderedDemoIndices,
        bool RenderedApiTable,
        IReadOnlyDictionary<string, Ref<Element>> SectionAnchors);

    public static RenderResult Render(
        GalleryDocPage page,
        GalleryEntry entry,
        ComponentPageSpec spec,
        ToastStore toasts,
        Action<GalleryRoute>? onNavigate,
        Func<Node?> renderApiTable,
        Action<string>? onOpenExternal = null)
    {
        var nodes = new NodeList();
        var renderedDemos = new List<int>();
        var renderedDemoSet = new HashSet<int>();
        var anchors = new Dictionary<string, Ref<Element>>(StringComparer.OrdinalIgnoreCase);
        bool renderedApi = false;

        if (page.IsFallback)
        {
            nodes.Add(new Div
            {
                Class = "mt-6 rounded-control border border-border-subtle bg-surface-muted/70 px-4 py-2.5 text-[13px] leading-relaxed text-secondary",
                Children = [new UIText(GalleryDocText.For(page.RequestedLanguage).UntranslatedNotice)],
            });
        }

        for (int i = 0; i < page.Blocks.Count; i++)
        {
            switch (page.Blocks[i])
            {
                case DocHeadingBlock h:
                {
                    var anchorRef = new Ref<Element>();
                    anchors[h.AnchorId] = anchorRef;
                    string cls = h.Level switch
                    {
                        1 => "mt-8 mb-3 text-[28px] font-semibold tracking-tight text-foreground",
                        2 => "mt-10 mb-3 text-[22px] font-semibold tracking-tight text-foreground border-b border-border-subtle/70 pb-2",
                        3 => "mt-7 mb-2 text-[17px] font-semibold tracking-tight text-foreground",
                        _ => "mt-5 mb-1.5 text-[15px] font-semibold text-foreground",
                    };
                    var el = new Div
                    {
                        Ref = anchorRef,
                        Class = cls,
                        Children = RenderInlines(h.Text, onNavigate, onOpenExternal),
                    };
                    el.Attributes["data-doc-anchor"] = h.AnchorId;
                    nodes.Add(el);
                    break;
                }

                case DocParagraphBlock p:
                {
                    nodes.Add(new Div
                    {
                        Class = "my-2.5 text-[14px] leading-7 text-secondary",
                        Children = RenderInlines(p.Text, onNavigate, onOpenExternal),
                    });
                    break;
                }

                case DocQuoteBlock q:
                {
                    nodes.Add(new Div
                    {
                        Class = "my-4 rounded-r-control border-l-[3px] border-accent bg-surface-muted/60 px-4 py-3 text-[13.5px] leading-relaxed text-secondary",
                        Children = RenderInlines(q.Text.Replace('\n', ' '), onNavigate, onOpenExternal),
                    });
                    break;
                }

                case DocListBlock l:
                {
                    var listChildren = new NodeList(l.Items.Count);
                    for (int j = 0; j < l.Items.Count; j++)
                    {
                        Node marker = l.Ordered
                            ? new UIText($"{j + 1}.") { Class = "w-5 shrink-0 font-mono text-[13px] text-muted select-none pt-[2px]" }
                            : new Span { Class = "mt-[10px] size-1.5 shrink-0 rounded-full bg-muted/70" };
                        listChildren.Add(new Div
                        {
                            Class = "flex items-start gap-2.5 text-[14px] leading-7 text-secondary",
                            Children =
                            [
                                marker,
                                new Div
                                {
                                    Class = "flex-1 min-w-0",
                                    Children = RenderInlines(l.Items[j], onNavigate, onOpenExternal),
                                },
                            ],
                        });
                    }
                    nodes.Add(new Div { Class = "my-3 flex flex-col gap-1.5 pl-1", Children = listChildren });
                    break;
                }

                case DocCodeFenceBlock c:
                {
                    string lang = NormalizeCodeLanguage(c.Language);
                    string fileName = lang switch
                    {
                        "xml" or "awaui" => $"{entry.ClassName}.awaui",
                        "csharp" or "cs" => $"{entry.ClassName}.cs",
                        "bash" or "sh" or "shell" => "terminal",
                        "css" => "styles.css",
                        "json" => "config.json",
                        _ => lang.Length > 0 ? lang : "snippet",
                    };
                    nodes.Add(new Div
                    {
                        Class = "my-4 w-full",
                        Children =
                        [
                            new CodeBlock
                            {
                                FileName = fileName,
                                Language = lang == "xml" ? "awaui" : lang,
                                Code = c.Code,
                                ShowLineNumbers = c.Code.Contains('\n'),
                                ShowCopyButton = true,
                            },
                        ],
                    });
                    break;
                }

                case DocTableBlock t:
                {
                    nodes.Add(BuildMarkdownTable(t, onNavigate, onOpenExternal));
                    break;
                }

                case DocDemoBlock d:
                {
                    int demoIdx = GalleryDocs.FindDemoIndex(spec, d.Name);
                    if (demoIdx >= 0 && renderedDemoSet.Add(demoIdx))
                    {
                        renderedDemos.Add(demoIdx);
                        var ex = spec.Examples[demoIdx];
                        var anchorRef = new Ref<Element>();
                        if (d.IsHero && !anchors.ContainsKey("sec-preview"))
                        {
                            anchors["sec-preview"] = anchorRef;
                        }
                        bool hasPrecedingIntro = i > 0 && page.Blocks[i - 1] is DocHeadingBlock or DocParagraphBlock;
                        nodes.Add(new Div
                        {
                            Ref = d.IsHero ? anchorRef : null,
                            Class = d.IsHero ? "mt-6 mb-4 w-full" : "my-5 w-full",
                            Children =
                            [
                                new GalleryDemoView
                                {
                                    Key = $"{entry.Slug}-docdemo-{demoIdx}",
                                    Section = ex,
                                    Entry = entry,
                                    Toasts = toasts,
                                    ShowHeading = !d.IsHero && !hasPrecedingIntro,
                                },
                            ],
                        });
                    }
                    break;
                }

                case DocApiDirectiveBlock:
                {
                    var apiNode = renderApiTable();
                    if (apiNode is not null)
                    {
                        renderedApi = true;
                        nodes.Add(apiNode);
                    }
                    break;
                }

                case DocRuleBlock:
                {
                    nodes.Add(new Div { Class = "my-7 h-px w-full bg-border-subtle" });
                    break;
                }
            }
        }

        return new RenderResult(
            new Div { Class = "flex w-full flex-col", Children = nodes },
            renderedDemos,
            renderedApi,
            anchors);
    }

    private static Node BuildMarkdownTable(DocTableBlock table, Action<GalleryRoute>? onNavigate, Action<string>? onOpenExternal)
    {
        int colCount = table.Headers.Count;
        string gridCols = colCount switch
        {
            1 => "grid-cols-1",
            2 => "grid-cols-[minmax(160px,1fr)_minmax(220px,2fr)]",
            3 => "grid-cols-[minmax(140px,1fr)_minmax(120px,1fr)_minmax(200px,2fr)]",
            4 => "grid-cols-[minmax(140px,1.2fr)_minmax(130px,1.2fr)_minmax(100px,0.9fr)_minmax(220px,2.2fr)]",
            5 => "grid-cols-[minmax(120px,1fr)_minmax(110px,1fr)_minmax(90px,0.8fr)_minmax(80px,0.7fr)_minmax(180px,2fr)]",
            _ => "grid-cols-6",
        };

        var headerCells = new NodeList(colCount);
        for (int c = 0; c < colCount; c++)
        {
            headerCells.Add(new Div
            {
                Class = "px-3.5 py-2.5 text-xs font-semibold text-foreground",
                Children = RenderInlines(table.Headers[c], onNavigate, onOpenExternal),
            });
        }

        var rowNodes = new NodeList(table.Rows.Count + 1)
        {
            new Div
            {
                Class = $"grid {gridCols} border-b border-border-subtle bg-surface-muted/70",
                Children = headerCells,
            },
        };

        for (int r = 0; r < table.Rows.Count; r++)
        {
            var row = table.Rows[r];
            var cells = new NodeList(colCount);
            for (int c = 0; c < colCount; c++)
            {
                string val = c < row.Count ? row[c] : string.Empty;
                cells.Add(new Div
                {
                    Class = "px-3.5 py-2.5 text-[13px] leading-relaxed text-secondary break-words min-w-0",
                    Children = RenderInlines(val, onNavigate, onOpenExternal),
                });
            }
            string rowBorder = r < table.Rows.Count - 1 ? "border-b border-border-subtle/60" : string.Empty;
            rowNodes.Add(new Div
            {
                Class = $"grid {gridCols} {rowBorder} hover:bg-surface-muted/35 transition-colors",
                Children = cells,
            });
        }

        return new Div
        {
            Class = "my-4 w-full overflow-x-auto rounded-panel border border-border-subtle bg-surface",
            Children =
            [
                new Div { Class = "min-w-[540px] flex flex-col", Children = rowNodes },
            ],
        };
    }

    /// <summary>
    /// Renders inline Markdown (<c>`code`</c>, <c>**bold**</c>, <c>*italic*</c>, <c>[text](url)</c>)
    /// as inline content that wraps like ordinary text. Plain runs are <see cref="TextNode"/>s: <c>Text</c> is a
    /// block-level element, so using it here would put every run and every code chip on a line of its own.
    /// </summary>
    private static NodeList RenderInlines(string text, Action<GalleryRoute>? onNavigate, Action<string>? onOpenExternal)
    {
        var nodes = new NodeList();
        if (string.IsNullOrEmpty(text))
        {
            return nodes;
        }

        int i = 0;
        int plainStart = 0;

        void FlushPlain(int end)
        {
            if (end > plainStart)
            {
                nodes.Add(new TextNode(text[plainStart..end]));
            }
        }

        while (i < text.Length)
        {
            char c = text[i];

            // Inline code: `...`
            if (c == '`')
            {
                int close = text.IndexOf('`', i + 1);
                if (close > i)
                {
                    FlushPlain(i);
                    string code = text.Substring(i + 1, close - i - 1);
                    nodes.Add(new Span
                    {
                        Class = "inline rounded-[calc(var(--arc-radius-control)*0.33)] bg-surface-muted px-1.5 py-0.5 font-mono text-[12.5px] font-medium text-foreground",
                        Children = [new TextNode(code)],
                    });
                    i = close + 1;
                    plainStart = i;
                    continue;
                }
            }

            // Bold: **...**
            if (c == '*' && i + 1 < text.Length && text[i + 1] == '*')
            {
                int close = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (close > i + 1)
                {
                    FlushPlain(i);
                    string bold = text.Substring(i + 2, close - i - 2);
                    nodes.Add(new Span
                    {
                        Class = "inline font-semibold text-foreground",
                        Children = RenderInlines(bold, onNavigate, onOpenExternal),
                    });
                    i = close + 2;
                    plainStart = i;
                    continue;
                }
            }

            // Italic: *...*
            if (c == '*' && (i + 1 >= text.Length || text[i + 1] != ' '))
            {
                int close = text.IndexOf('*', i + 1);
                if (close > i + 1)
                {
                    FlushPlain(i);
                    string italic = text.Substring(i + 1, close - i - 1);
                    nodes.Add(new Span
                    {
                        Class = "inline italic text-secondary",
                        Children = RenderInlines(italic, onNavigate, onOpenExternal),
                    });
                    i = close + 1;
                    plainStart = i;
                    continue;
                }
            }

            // Link: [label](url)
            if (c == '[')
            {
                int mid = text.IndexOf("](", i + 1, StringComparison.Ordinal);
                if (mid > i + 1)
                {
                    int endParen = text.IndexOf(')', mid + 2);
                    if (endParen > mid + 2)
                    {
                        FlushPlain(i);
                        string label = text.Substring(i + 1, mid - i - 1);
                        string href = text.Substring(mid + 2, endParen - mid - 2).Trim();
                        nodes.Add(BuildInlineLink(label, href, onNavigate, onOpenExternal));
                        i = endParen + 1;
                        plainStart = i;
                        continue;
                    }
                }
            }

            i++;
        }

        FlushPlain(text.Length);
        return nodes;
    }

    private static Node BuildInlineLink(string label, string href, Action<GalleryRoute>? onNavigate, Action<string>? onOpenExternal)
    {
        var btn = new UIButton
        {
            Class = "inline bg-transparent border-0 p-0 text-accent-strong hover:underline cursor-pointer outline-none font-medium",
            OnClick = _ => HandleLink(href, onNavigate, onOpenExternal),
            Children = RenderInlines(label, onNavigate: null, onOpenExternal: null),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["title"] = href;
        return btn;
    }

    private static void HandleLink(string href, Action<GalleryRoute>? onNavigate, Action<string>? onOpenExternal)
    {
        if (string.IsNullOrWhiteSpace(href))
        {
            return;
        }

        // Local gallery slug link or agentdocs cross-link
        if (href.StartsWith("/arc/", StringComparison.OrdinalIgnoreCase))
        {
            string slug = href.Split('/')[^1];
            if (GalleryCatalog.FindBySlug(slug) is { } found)
            {
                onNavigate?.Invoke(found.IsDoc ? GalleryRoute.ForDoc(found.Slug) : GalleryRoute.ForComponent(found.Slug));
                return;
            }
        }
        else if (!href.Contains("://", StringComparison.Ordinal) && !href.StartsWith('#'))
        {
            string cleanSlug = href.TrimStart('.').TrimStart('/').Replace(".md", "", StringComparison.OrdinalIgnoreCase);
            int lastSlash = cleanSlug.LastIndexOf('/');
            if (lastSlash >= 0) cleanSlug = cleanSlug[(lastSlash + 1)..];
            if (GalleryCatalog.FindBySlug(cleanSlug) is { } localEntry)
            {
                onNavigate?.Invoke(localEntry.IsDoc ? GalleryRoute.ForDoc(localEntry.Slug) : GalleryRoute.ForComponent(localEntry.Slug));
                return;
            }
        }

        onOpenExternal?.Invoke(href);
    }

    private static string NormalizeCodeLanguage(string raw) => raw.Trim().ToLowerInvariant() switch
    {
        "cs" or "c#" => "csharp",
        "sh" or "shell" or "zsh" => "bash",
        "awaui" => "awaui",
        "xml" or "xaml" => "xml",
        var s => s,
    };
}
