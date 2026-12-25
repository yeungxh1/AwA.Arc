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
