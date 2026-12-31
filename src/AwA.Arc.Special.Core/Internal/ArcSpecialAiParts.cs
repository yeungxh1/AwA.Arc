using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

internal static class ArcSpecialAiParts
{
    private static long s_idCounter;
    private static readonly ConcurrentDictionary<uint, string> s_cssColorCache = new();

    // Drawing surfaces and portal roots do not inherit the preview's CSS custom properties.
    // Match the live examples without replacing the application palette or high-contrast mode.
    [ThreadStatic] private static ArcDesignTokens? s_source;
    [ThreadStatic] private static ArcDesignTokens? s_example;
    [ThreadStatic] private static string? s_exampleStyle;

    internal static ArcDesignTokens ExampleTokens
    {
        get
        {
            var source = ArcThemeManager.PeekTokens();
            if (ReferenceEquals(s_source, source) && s_example is not null) return s_example;
            s_source = source;
            s_exampleStyle = null;
            if (source.IsHighContrast) return s_example = source;
            bool dark = source.IsDark;
            static Color Rgb(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f, 1f);
            static Color Gray(int value) => Rgb(value, value, value);
            var accent = dark ? Rgb(41, 124, 239) : Rgb(15, 103, 224);
            return s_example = source with
            {
                Surface = dark ? Rgb(21, 21, 22) : Gray(255),
                SurfaceMuted = dark ? Rgb(30, 30, 31) : Gray(246),
                Foreground = Gray(dark ? 235 : 23),
                TextSecondary = Gray(dark ? 149 : 105),
                TextMuted = Gray(dark ? 149 : 105),
                Border = dark ? Rgb(37, 37, 38) : Gray(236),
                BorderSubtle = dark ? Rgb(29, 29, 30) : Gray(244),
                Accent = accent,
                AccentStrong = dark ? Rgb(60, 139, 255) : Rgb(12, 87, 190),
                AccentSubtle = WithAlpha(accent, dark ? .16f : .08f),
                AccentForeground = Gray(255),
                Success = dark ? Rgb(82, 214, 120) : Rgb(0, 129, 46),
                Series1 = accent,
                Series2 = dark ? Rgb(148, 26, 160) : Rgb(124, 33, 154),
                Series3 = dark ? Rgb(206, 104, 0) : Rgb(205, 138, 0),
                Series4 = dark ? Rgb(0, 128, 79) : Rgb(0, 143, 140),
                ControlFill = accent,
                ControlOn = accent,
                ControlThumb = Gray(dark ? 245 : 255),
                ControlThumbOn = Gray(dark ? 245 : 255),
                ControlTrack = Gray(dark ? 48 : 225),
            };
        }
    }

    internal static string ExampleStyle
    {
        get
        {
            _ = ArcThemeManager.Tokens;
            var t = ExampleTokens;
            if (t.IsHighContrast) return "";
            return s_exampleStyle ??= $"--arc-accent:{CssColor(t.Accent)};--arc-accent-strong:{CssColor(t.AccentStrong)};" +
                $"--arc-accent-foreground:#fff;--arc-control-fill:{CssColor(t.ControlFill)};--arc-control-on:{CssColor(t.ControlOn)};" +
                $"--arc-control-thumb:{CssColor(t.ControlThumb)};--arc-control-thumb-on:{CssColor(t.ControlThumbOn)};--arc-control-track:{CssColor(t.ControlTrack)};" +
                $"--arc-surface:{CssColor(t.Surface)};--arc-surface-muted:{CssColor(t.SurfaceMuted)};--arc-foreground:{CssColor(t.Foreground)};" +
                $"--arc-text-secondary:{CssColor(t.TextSecondary)};--arc-text-muted:{CssColor(t.TextMuted)};" +
                $"--arc-border:{CssColor(t.Border)};--arc-border-subtle:{CssColor(t.BorderSubtle)};--arc-success:{CssColor(t.Success)};";
        }
    }

    internal static string NextId(string prefix)
        => prefix + "-" + Interlocked.Increment(ref s_idCounter).ToString(CultureInfo.InvariantCulture);

    internal static string Cn(string? a, string? b = null, string? c = null, string? d = null)
    {
        bool ha = !string.IsNullOrEmpty(a);
        bool hb = !string.IsNullOrEmpty(b);
        bool hc = !string.IsNullOrEmpty(c);
        bool hd = !string.IsNullOrEmpty(d);
        int count = (ha ? 1 : 0) + (hb ? 1 : 0) + (hc ? 1 : 0) + (hd ? 1 : 0);
        if (count == 0) return "";
        if (count == 1) return ha ? a! : hb ? b! : hc ? c! : d!;
        if (count == 2)
        {
            string first = ha ? a! : hb ? b! : c!;
            string second = hd ? d! : hc ? c! : b!;
            return TailwindMerge.Cn(first, second);
        }
        return TailwindMerge.Cn(a, b, c, d);
    }

    internal static T Style<T>(T node, string slot, string? defaults, string? userClass, AttributeDictionary? rest)
        where T : ElementNode
    {
        node.Attributes["data-slot"] = slot;
        if (rest is { Count: > 0 })
        {
            node.MergeAttributes(rest);
        }
        node.Class = Cn(defaults, node.Class.Text, userClass);
        return node;
    }

    // An attribute override updates the DOM snapshot, but does not change the editor's
    // selection or backing buffer. Never replace the user's own input while it matches.
    internal static void SyncInput(Element? element, string value)
    {
        if (element is not InputElement input) return;
        if (!string.Equals(input.Value, value, StringComparison.Ordinal))
            input.ReplaceRange(0, input.Value.Length, value, preserveHistory: false);
        input.SetAttributeOverride("value", value);
    }

    internal static AwAUI.UI.Svg Glyph(SvgDocument doc, string? className = "size-4 shrink-0 pointer-events-none")
    {
        var svg = new AwAUI.UI.Svg(doc) { Class = className ?? "" };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    internal static Color WithAlpha(Color c, float alpha)
        => new(c.R, c.G, c.B, Math.Clamp(alpha, 0f, 1f));

    internal static Color ScaleAlpha(Color c, float opacity)
        => new(c.R, c.G, c.B, Math.Clamp(c.A * opacity, 0f, 1f));

    internal static Color SeriesColor(ArcDesignTokens tokens, int index, Color? explicitColor = null)
    {
        if (explicitColor.HasValue) return explicitColor.Value;
        return ((((index % 6) + 6) % 6)) switch
        {
            0 => tokens.Series1,
            1 => tokens.Series2,
            2 => tokens.Series3,
            3 => tokens.Series4,
            4 => tokens.Accent,
            _ => tokens.Success,
        };
    }

    internal static string CssColor(Color c, float? alphaOverride = null)
    {
        float aVal = alphaOverride.HasValue ? Math.Clamp(alphaOverride.Value, 0f, 1f) : Math.Clamp(c.A, 0f, 1f);
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(aVal * 255f), 0, 255);
        uint key = (r << 24) | (g << 16) | (b << 8) | a;
        if (s_cssColorCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        string css = a == 255
            ? FormattableString.Invariant($"rgb({r},{g},{b})")
            : FormattableString.Invariant($"rgba({r},{g},{b},{aVal:0.###})");
        if (s_cssColorCache.Count > 512)
        {
            s_cssColorCache.Clear();
        }
        s_cssColorCache[key] = css;
        return css;
    }

    internal static void DrawCircle(DrawingContext dc, float cx, float cy, float radius, Color fill)
    {
        if (radius <= 0.1f) return;
        dc.FillEllipse(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), fill);
    }

    internal static void StrokeCircle(DrawingContext dc, float cx, float cy, float radius, Color color, Stroke stroke)
    {
        if (radius <= 0.1f) return;
        dc.StrokePath(VectorPath.FromEllipse(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f)), color, stroke);
    }
}
