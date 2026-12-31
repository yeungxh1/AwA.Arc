using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Docs;

/// <summary>
/// Lazy, AOT-safe documentation loader and Markdown block parser for <c>AwA.Arc.Gallery</c>.
/// Reads <c>gallery-docs/&lt;Section&gt;/&lt;Category&gt;/&lt;slug&gt;/&lt;lang&gt;.md</c> on demand from disk (Desktop / tests /
/// single-file publish) or via <see cref="GalleryAssets.NetworkLoader"/> (NetWasm), caching pages behind
/// <see cref="WeakReference{T}"/> so inactive pages can be reclaimed by GC.
/// </summary>
public static partial class GalleryDocs
{
    private static readonly object s_gate = new();
    private static readonly Dictionary<string, WeakReference<GalleryDocPage>> s_cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Active documentation language (<c>en-US</c> or <c>zh-CN</c>). Observable inside <c>Component.Build()</c>.</summary>
    public static State<string> CurrentLanguage { get; } = new(GalleryDocLanguages.EnUs);

    /// <summary>Incremented when an on-demand language font finishes registering (e.g. CJK subset in NetWasm).</summary>
    public static State<int> FontVersion { get; } = new(0);

    /// <summary>Optional async hook registered by browser/WASM hosts to lazily load locale fonts (e.g. CJK for zh-CN).</summary>
    public static Func<string, Task>? LanguageFontLoader { get; set; }

    /// <summary>Optional host hook that stores the reader's choice, so the next bundle or visit can start in it.</summary>
    public static Action<string>? LanguageSaver { get; set; }

    /// <summary>Switches the documentation language on the reader's request: stores it and loads its font if needed.</summary>
    public static void SetLanguage(string? language)
    {
        string normalized = GalleryDocLanguages.Normalize(language);
        CurrentLanguage.Value = normalized;
        LanguageSaver?.Invoke(normalized);
        _ = EnsureLanguageFontAsync(normalized);
    }

    /// <summary>Triggers on-demand locale font loading if the host registered <see cref="LanguageFontLoader"/>.</summary>
    public static async Task EnsureLanguageFontAsync(string? language)
    {
        string normalized = GalleryDocLanguages.Normalize(language);
        if (LanguageFontLoader is { } loader)
        {
            await loader(normalized);
        }
    }

    /// <summary>Computes the canonical relative path for an entry's Markdown file.</summary>
    public static string GetRelativePath(GalleryEntry entry, string language)
    {
        string lang = GalleryDocLanguages.Normalize(language);
        if (entry.IsDoc)
        {
            return $"gallery-docs/Guides/{entry.Slug}/{lang}.md";
        }
        string categoryFolder = entry.CategoryCode.Replace('.', '/');
        if (!categoryFolder.StartsWith(entry.SectionCode + "/", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(categoryFolder, entry.SectionCode, StringComparison.OrdinalIgnoreCase))
        {
            return $"gallery-docs/{entry.SectionCode}/{categoryFolder}/{entry.Slug}/{lang}.md";
        }
        return $"gallery-docs/{categoryFolder}/{entry.Slug}/{lang}.md";
    }

    /// <summary>Synchronously loads and parses a doc page when available on local disk (Desktop / tests).</summary>
    public static GalleryDocPage? TryGet(GalleryEntry entry, string? language = null)
    {
        string requested = GalleryDocLanguages.Normalize(language ?? CurrentLanguage.Peek());
        string cacheKey = $"{entry.Slug}|{requested}";
        lock (s_gate)
        {
            if (s_cache.TryGetValue(cacheKey, out var cachedRef) && cachedRef.TryGetTarget(out var cached))
            {
                return cached;
            }
        }

        // If a browser network loader is registered, defer to GetAsync so we never block on disk.
        if (GalleryAssets.NetworkLoader is not null)
        {
            return null;
        }

        string actual = requested;
        string relPath = GetRelativePath(entry, requested);
        string? raw = TryReadDisk(relPath);

        if (raw is null && !string.Equals(requested, GalleryDocLanguages.EnUs, StringComparison.OrdinalIgnoreCase))
        {
            actual = GalleryDocLanguages.EnUs;
            relPath = GetRelativePath(entry, actual);
            raw = TryReadDisk(relPath);
        }

        if (raw is null)
        {
            return null;
        }

        var page = ParseDocument(entry, requested, actual, relPath, raw);
        lock (s_gate)
        {
            s_cache[cacheKey] = new WeakReference<GalleryDocPage>(page);
        }
        return page;
    }

    // Only the current navigation holds a strong reference. The next page
    // replaces it, and inactive documents remain in the weak cache above.
    private static string? s_preparedKey;
    private static Task<GalleryDocPage?>? s_prepared;

    /// <summary>Start the selected document while the browser sets up its renderer or schedules the next frame.</summary>
    public static void PrepareForNavigation(string? slug)
    {
        if (GalleryAssets.NetworkLoader is null) return;
        var entry = string.IsNullOrEmpty(slug) ? null : GalleryCatalog.FindBySlug(slug);
        string requested = GalleryDocLanguages.Normalize(CurrentLanguage.Peek());
        string? key = entry is null ? null : $"{entry.Slug}|{requested}";
        lock (s_gate)
        {
            if (key == s_preparedKey && s_prepared is { IsCompleted: false }) return;
        }
        var load = entry is null ? null : LoadPageAsync(entry, requested);
        lock (s_gate)
        {
            s_preparedKey = key;
            s_prepared = load;
        }
    }

    /// <summary>Asynchronously loads a doc page (local disk on Desktop, <c>fetch()</c> on NetWasm).</summary>
    public static Task<GalleryDocPage?> GetAsync(GalleryEntry entry, string? language = null)
    {
        string requested = GalleryDocLanguages.Normalize(language ?? CurrentLanguage.Peek());
        if (GalleryAssets.NetworkLoader is not null)
        {
            lock (s_gate)
            {
                if (s_prepared is { } task && s_preparedKey == $"{entry.Slug}|{requested}")
                {
                    s_prepared = null;
                    s_preparedKey = null;
                    return task;
                }
            }
        }
        return LoadPageAsync(entry, requested);
    }

    private static async Task<GalleryDocPage?> LoadPageAsync(GalleryEntry entry, string requested)
    {
        await EnsureLanguageFontAsync(requested);
        string cacheKey = $"{entry.Slug}|{requested}";
        lock (s_gate)
        {
            if (s_cache.TryGetValue(cacheKey, out var cachedRef) && cachedRef.TryGetTarget(out var cached))
            {
                return cached;
            }
        }

        string actual = requested;
        string relPath = GetRelativePath(entry, requested);
        string? raw = await TryReadAsync(relPath).ConfigureAwait(false);

        if (raw is null && !string.Equals(requested, GalleryDocLanguages.EnUs, StringComparison.OrdinalIgnoreCase))
        {
            actual = GalleryDocLanguages.EnUs;
            relPath = GetRelativePath(entry, actual);
            raw = await TryReadAsync(relPath).ConfigureAwait(false);
        }

        if (raw is null)
        {
            return null;
        }

        var page = ParseDocument(entry, requested, actual, relPath, raw);
        lock (s_gate)
        {
            s_cache[cacheKey] = new WeakReference<GalleryDocPage>(page);
        }
        return page;
    }

    /// <summary>Clears cached documents (useful for hot-reload or tests).</summary>
    public static void ClearCache()
    {
        lock (s_gate)
        {
            s_cache.Clear();
            s_prepared = null;
            s_preparedKey = null;
        }
    }

    private static string? TryReadDisk(string relativePath)
    {
        try
        {
            string fullPath = Path.Combine(AppContext.BaseDirectory, relativePath);
            if (File.Exists(fullPath))
            {
                return File.ReadAllText(fullPath, Encoding.UTF8);
            }
            if (relativePath.StartsWith("gallery-docs/", StringComparison.OrdinalIgnoreCase))
            {
                string fallbackPath = Path.Combine(AppContext.BaseDirectory, "Docs/" + relativePath["gallery-docs/".Length..]);
                if (File.Exists(fallbackPath))
                {
                    return File.ReadAllText(fallbackPath, Encoding.UTF8);
                }
            }
            return null;
        }
        catch
        {
            return null;
        }
    }

    private static async Task<string?> TryReadAsync(string relativePath)
    {
        if (GalleryAssets.NetworkLoader is { } loader)
        {
            try
            {
                byte[] bytes = await loader(relativePath).ConfigureAwait(false);
                return bytes.Length > 0 ? Encoding.UTF8.GetString(bytes) : null;
            }
            catch
            {
                return null;
            }
        }

        return TryReadDisk(relativePath);
    }

    /// <summary>Expands embedded demo tags and API directives into self-contained Markdown for Copy page.</summary>
    public static string BuildCopyMarkdown(GalleryDocPage page, GalleryEntry entry, ComponentPageSpec spec)
    {
        var sb = new StringBuilder(page.BodyMarkdown.Length + 1024);
        sb.Append("# ").AppendLine(page.Title);
        sb.AppendLine();
        if (!string.IsNullOrWhiteSpace(page.Summary))
        {
            sb.Append("> ").AppendLine(page.Summary);
            sb.AppendLine();
        }

        string pkgId = entry.Package.Replace("AwA.Arc", "AwAUI.Arc", StringComparison.Ordinal);
        sb.AppendLine("```bash");
        sb.Append("dotnet add package ").AppendLine(pkgId);
        sb.AppendLine("```");
        sb.AppendLine();

        for (int i = 0; i < page.Blocks.Count; i++)
        {
            var block = page.Blocks[i];
            switch (block)
            {
                case DocHeadingBlock h:
                    sb.Append('#', Math.Clamp(h.Level, 1, 6)).Append(' ').AppendLine(h.Text);
                    sb.AppendLine();
                    break;
                case DocParagraphBlock p:
                    sb.AppendLine(p.Text);
                    sb.AppendLine();
                    break;
                case DocQuoteBlock q:
                    foreach (var line in q.Text.Split('\n'))
                    {
                        sb.Append("> ").AppendLine(line);
                    }
                    sb.AppendLine();
                    break;
                case DocListBlock l:
                    for (int j = 0; j < l.Items.Count; j++)
                    {
                        sb.Append(l.Ordered ? $"{j + 1}. " : "- ").AppendLine(l.Items[j]);
                    }
                    sb.AppendLine();
                    break;
                case DocCodeFenceBlock c:
                    sb.Append("```").AppendLine(c.Language);
                    sb.AppendLine(c.Code);
                    sb.AppendLine("```");
                    sb.AppendLine();
                    break;
                case DocTableBlock t:
                    AppendMarkdownTable(sb, t.Headers, t.Rows);
                    sb.AppendLine();
                    break;
                case DocDemoBlock d:
                    var demo = FindDemo(spec, d.Name);
                    if (demo is not null)
                    {
                        sb.Append("### ").AppendLine(demo.Title);
                        if (!string.IsNullOrWhiteSpace(demo.Description))
                        {
                            sb.AppendLine();
                            sb.AppendLine(demo.Description);
                        }
                        if (!string.IsNullOrWhiteSpace(demo.AwauiCode))
                        {
                            sb.AppendLine();
                            sb.AppendLine("```xml");
                            sb.AppendLine(demo.AwauiCode!.Trim());
                            sb.AppendLine("```");
                        }
                        if (!string.IsNullOrWhiteSpace(demo.Code))
                        {
                            sb.AppendLine();
                            sb.AppendLine("```csharp");
                            sb.AppendLine(demo.Code.Trim());
                            sb.AppendLine("```");
                        }
                        sb.AppendLine();
                    }
                    break;
                case DocApiDirectiveBlock:
                    if (spec.ApiProps.Count > 0)
                    {
                        var rows = new List<IReadOnlyList<string>>(spec.ApiProps.Count);
                        for (int r = 0; r < spec.ApiProps.Count; r++)
                        {
                            var prop = spec.ApiProps[r];
                            rows.Add([
                                $"`{prop.Name}`",
                                $"`{prop.Type}`",
                                $"`{prop.Default}`",
                                prop.Description.Replace("|", "\\|", StringComparison.Ordinal),
                            ]);
                        }
                        AppendMarkdownTable(sb, ["Property", "Type", "Default", "Description"], rows);
                        sb.AppendLine();
                    }
                    break;
                case DocRuleBlock:
                    sb.AppendLine("---");
                    sb.AppendLine();
                    break;
            }
        }

        return sb.ToString().TrimEnd() + "\n";
    }

    private static void AppendMarkdownTable(StringBuilder sb, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        sb.Append("| ").Append(string.Join(" | ", headers)).AppendLine(" |");
        sb.Append('|');
        for (int i = 0; i < headers.Count; i++)
        {
            sb.Append(" --- |");
        }
        sb.AppendLine();
        for (int r = 0; r < rows.Count; r++)
        {
            sb.Append("| ").Append(string.Join(" | ", rows[r])).AppendLine(" |");
        }
    }

    /// <summary>Matches a <c>&lt;Demo name="..." /&gt;</c> tag against a page's registered live demos.</summary>
    public static ComponentDemoSection? FindDemo(ComponentPageSpec spec, string name)
    {
        int idx = FindDemoIndex(spec, name);
        return idx >= 0 ? spec.Examples[idx] : null;
    }

    /// <summary>Matches a <c>&lt;Demo name="..." /&gt;</c> tag to an index in <see cref="ComponentPageSpec.Examples"/>.</summary>
    public static int FindDemoIndex(ComponentPageSpec spec, string name)
    {
        if (spec.Examples.Count == 0 || string.IsNullOrWhiteSpace(name))
        {
            return -1;
        }

        if (string.Equals(name, "Hero", StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Playground", StringComparison.OrdinalIgnoreCase))
        {
            for (int i = 0; i < spec.Examples.Count; i++)
            {
                if (spec.Examples[i].IsHero)
                {
                    return i;
                }
            }
            return 0;
        }

        string needle = NormalizeKey(name);
        for (int i = 0; i < spec.Examples.Count; i++)
        {
            if (string.Equals(spec.Examples[i].Title, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(NormalizeKey(spec.Examples[i].Title), needle, StringComparison.Ordinal))
            {
                return i;
            }
        }

        // Index alias such as Demo-0, Demo-1
        if (name.StartsWith("Demo", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(name.AsSpan(4).TrimStart("-_"), out int parsed)
            && parsed >= 0 && parsed < spec.Examples.Count)
        {
            return parsed;
        }

        return -1;
    }

    public static string NormalizeKey(string text)
    {
        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }
        return sb.ToString();
    }

    public static GalleryDocPage ParseDocument(GalleryEntry entry, string requestedLang, string actualLang, string relPath, string raw)
    {
        string normalized = raw.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        string title = entry.Title;
        string summary = entry.Summary;
        string body = normalized;

        if (normalized.StartsWith("---\n", StringComparison.Ordinal))
        {
            int endIdx = normalized.IndexOf("\n---", 3, StringComparison.Ordinal);
            if (endIdx >= 4 && (endIdx + 4 == normalized.Length || normalized[endIdx + 4] == '\n'))
            {
                string fm = normalized.Substring(4, endIdx - 4);
                foreach (string fmLine in fm.Split('\n'))
                {
                    int colon = fmLine.IndexOf(':');
                    if (colon <= 0) continue;
                    string key = fmLine[..colon].Trim();
                    string val = fmLine[(colon + 1)..].Trim().Trim('"');
                    if (string.Equals(key, "title", StringComparison.OrdinalIgnoreCase) && val.Length > 0)
                    {
                        title = val;
                    }
                    else if (string.Equals(key, "summary", StringComparison.OrdinalIgnoreCase) && val.Length > 0)
                    {
                        summary = val;
                    }
                }
                int afterFm = Math.Min(normalized.Length, endIdx + 5);
                body = normalized[afterFm..].TrimStart('\n');
            }
        }

        var blocks = ParseBlocks(body);
        var toc = new List<GalleryDocTocItem>();
        bool seenH2 = false;
        bool hasDemoTags = false;
        bool hasApiDirective = false;
        var uiText = GalleryDocText.For(actualLang);

        for (int i = 0; i < blocks.Count; i++)
        {
            switch (blocks[i])
            {
                case DocDemoBlock d:
                    hasDemoTags = true;
                    if (!seenH2 && d.IsHero && !toc.Exists(t => t.AnchorId == "sec-preview"))
                    {
                        toc.Add(new GalleryDocTocItem(uiText.PreviewLabel, "sec-preview"));
                    }
                    break;
                case DocApiDirectiveBlock:
                    hasApiDirective = true;
                    break;
                case DocHeadingBlock h when h.Level == 2:
                    seenH2 = true;
                    toc.Add(new GalleryDocTocItem(h.Text, h.AnchorId));
                    break;
            }
        }

        return new GalleryDocPage
        {
            Slug = entry.Slug,
            RequestedLanguage = requestedLang,
            ActualLanguage = actualLang,
            RelativePath = relPath,
            Title = title,
            Summary = summary,
            BodyMarkdown = body,
            Blocks = blocks,
            TocItems = toc,
            HasDemoTags = hasDemoTags,
            HasApiDirective = hasApiDirective,
        };
    }

    private static List<GalleryDocBlock> ParseBlocks(string markdown)
    {
        var blocks = new List<GalleryDocBlock>();
        string[] lines = markdown.Split('\n');
        int i = 0;
        bool seenH2 = false;
        var usedAnchors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        while (i < lines.Length)
        {
            string line = lines[i];
            string trimmed = line.Trim();

            if (trimmed.Length == 0)
            {
                i++;
                continue;
            }

            // Fenced code block (supports ``` or ```` fences)
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                int fenceLen = 0;
                while (fenceLen < trimmed.Length && trimmed[fenceLen] == '`')
                {
                    fenceLen++;
                }
                string lang = trimmed[fenceLen..].Trim();
                string fence = new string('`', fenceLen);
                i++;
                var codeSb = new StringBuilder();
                while (i < lines.Length && !lines[i].Trim().StartsWith(fence, StringComparison.Ordinal))
                {
                    if (codeSb.Length > 0) codeSb.Append('\n');
                    codeSb.Append(lines[i]);
                    i++;
                }
                if (i < lines.Length) i++;
                blocks.Add(new DocCodeFenceBlock(lang, codeSb.ToString()));
                continue;
            }

            // Embedded <Demo name="..." /> tag
            var demoMatch = DemoTagRegex().Match(trimmed);
            if (demoMatch.Success)
            {
                blocks.Add(new DocDemoBlock(demoMatch.Groups[1].Value, IsHero: !seenH2));
                i++;
                continue;
            }

            // Embedded <!-- api: Type --> directive
            var apiMatch = ApiDirectiveRegex().Match(trimmed);
            if (apiMatch.Success)
            {
                blocks.Add(new DocApiDirectiveBlock(apiMatch.Groups[1].Value));
                i++;
                continue;
            }

            // Horizontal rule
            if (trimmed is "---" or "***" or "___")
            {
                blocks.Add(new DocRuleBlock());
                i++;
                continue;
            }

            // ATX Heading (# .. ######)
            if (trimmed[0] == '#')
            {
                int level = 0;
                while (level < trimmed.Length && trimmed[level] == '#')
                {
                    level++;
                }
                if (level <= 6 && level < trimmed.Length && trimmed[level] == ' ')
                {
                    string hText = trimmed[(level + 1)..].Trim();
                    string baseAnchor = "sec-" + NormalizeKey(hText);
                    if (baseAnchor == "sec-") baseAnchor = $"sec-{i}";
                    string anchor = baseAnchor;
                    int suffix = 2;
                    while (!usedAnchors.Add(anchor))
                    {
                        anchor = $"{baseAnchor}-{suffix++}";
                    }
                    if (level == 2) seenH2 = true;
                    blocks.Add(new DocHeadingBlock(level, hText, anchor));
                    i++;
                    continue;
                }
            }

            // Blockquote
            if (trimmed.StartsWith('>'))
            {
                var qSb = new StringBuilder();
                while (i < lines.Length)
                {
                    string qt = lines[i].Trim();
                    if (!qt.StartsWith('>')) break;
                    if (qSb.Length > 0) qSb.Append('\n');
                    qSb.Append(qt.Length > 1 && qt[1] == ' ' ? qt[2..] : qt[1..]);
                    i++;
                }
                blocks.Add(new DocQuoteBlock(qSb.ToString()));
                continue;
            }

            // GFM Table
            if (trimmed.Contains('|') && i + 1 < lines.Length && IsTableSeparator(lines[i + 1]))
            {
                var headers = SplitTableRow(line);
                i += 2;
                var rows = new List<IReadOnlyList<string>>();
                while (i < lines.Length)
                {
                    string rt = lines[i].Trim();
                    if (rt.Length == 0 || !rt.Contains('|')) break;
                    rows.Add(SplitTableRow(lines[i]));
                    i++;
                }
                blocks.Add(new DocTableBlock(headers, rows));
                continue;
            }

            // Unordered list
            if (IsUnorderedListLine(trimmed))
            {
                var items = new List<string>();
                while (i < lines.Length)
                {
                    string lt = lines[i].Trim();
                    if (IsUnorderedListLine(lt))
                    {
                        items.Add(lt[2..].Trim());
                        i++;
                    }
                    else if (lt.Length > 0 && (lines[i].StartsWith("  ") || lines[i].StartsWith('\t')) && items.Count > 0)
                    {
                        items[^1] = items[^1] + " " + lt;
                        i++;
                    }
                    else
                    {
                        break;
                    }
                }
                blocks.Add(new DocListBlock(Ordered: false, items));
                continue;
            }

            // Ordered list
            if (TryStripOrderedPrefix(trimmed, out string firstItem))
            {
                var items = new List<string> { firstItem };
                i++;
                while (i < lines.Length)
                {
                    string lt = lines[i].Trim();
                    if (TryStripOrderedPrefix(lt, out string nextItem))
                    {
                        items.Add(nextItem);
                        i++;
                    }
                    else if (lt.Length > 0 && (lines[i].StartsWith("  ") || lines[i].StartsWith('\t')))
                    {
                        items[^1] = items[^1] + " " + lt;
                        i++;
                    }
                    else
                    {
                        break;
                    }
                }
                blocks.Add(new DocListBlock(Ordered: true, items));
                continue;
            }

            // Paragraph (collect consecutive plain lines)
            var pSb = new StringBuilder();
            while (i < lines.Length)
            {
                string pl = lines[i].Trim();
                if (pl.Length == 0
                    || pl.StartsWith("```", StringComparison.Ordinal)
                    || pl.StartsWith('#')
                    || pl.StartsWith('>')
                    || pl is "---" or "***" or "___"
                    || IsUnorderedListLine(pl)
                    || TryStripOrderedPrefix(pl, out _)
                    || DemoTagRegex().IsMatch(pl)
                    || ApiDirectiveRegex().IsMatch(pl)
                    || (pl.Contains('|') && i + 1 < lines.Length && IsTableSeparator(lines[i + 1])))
                {
                    break;
                }
                if (pSb.Length > 0) pSb.Append(' ');
                pSb.Append(pl);
                i++;
            }
            if (pSb.Length > 0)
            {
                blocks.Add(new DocParagraphBlock(pSb.ToString()));
            }
            else
            {
                i++;
            }
        }

        return blocks;
    }

    private static bool IsUnorderedListLine(string trimmed)
        => trimmed.Length >= 2 && (trimmed[0] == '-' || trimmed[0] == '*') && trimmed[1] == ' ';

    private static bool TryStripOrderedPrefix(string trimmed, out string rest)
    {
        int d = 0;
        while (d < trimmed.Length && char.IsDigit(trimmed[d])) d++;
        if (d > 0 && d + 1 < trimmed.Length && trimmed[d] == '.' && trimmed[d + 1] == ' ')
        {
            rest = trimmed[(d + 2)..].Trim();
            return true;
        }
        rest = string.Empty;
        return false;
    }

    private static bool IsTableSeparator(string line)
    {
        string t = line.Trim();
        if (!t.Contains('-') || !t.Contains('|')) return false;
        for (int i = 0; i < t.Length; i++)
        {
            char c = t[i];
            if (c is not ('|' or '-' or ':' or ' ' or '\t')) return false;
        }
        return true;
    }

    private static string[] SplitTableRow(string line)
    {
        string t = line.Trim();
        if (t.StartsWith('|')) t = t[1..];
        if (t.EndsWith('|') && !t.EndsWith("\\|", StringComparison.Ordinal)) t = t[..^1];

        var cells = new List<string>();
        var sb = new StringBuilder();
        for (int i = 0; i < t.Length; i++)
        {
            char c = t[i];
            if (c == '\\' && i + 1 < t.Length && t[i + 1] == '|')
            {
                sb.Append('|');
                i++;
            }
            else if (c == '|')
            {
                cells.Add(sb.ToString().Trim());
                sb.Clear();
            }
            else
            {
                sb.Append(c);
            }
        }
        cells.Add(sb.ToString().Trim());
        return cells.ToArray();
    }

    [GeneratedRegex(@"^<Demo\s+name=""([^""]+)""\s*/?>$", RegexOptions.IgnoreCase)]
    private static partial Regex DemoTagRegex();

    [GeneratedRegex(@"^<!--\s*api:\s*([^>]+?)\s*-->$", RegexOptions.IgnoreCase)]
    private static partial Regex ApiDirectiveRegex();
}
