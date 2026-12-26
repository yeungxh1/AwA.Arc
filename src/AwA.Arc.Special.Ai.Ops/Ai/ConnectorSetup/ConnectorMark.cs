using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// An app's mark as <see cref="ConnectorSetup"/> draws it: a neutral Lucide glyph for the kind of app
/// (or a custom 24 × 24 stroked <see cref="Glyph"/>, or the first letter of <see cref="Monogram"/>) inside a quiet
/// rounded tile (36 × 36 px at default 20 px glyph size, 10 px radius, 1 px hairline border).
/// Rendered on a retained <see cref="DrawingSurface"/> with zero DOM churn.
/// </summary>
public sealed partial class ConnectorMark : Component
{
    private sealed class RuntimeState
    {
        public readonly Ref<Element> SurfaceRef = new();
        public readonly ConnectorIconCache IconCache = new();
        public Action<DrawingSurfacePaintContext> PaintAction = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureAction = null!;
        public Action<ArcThemeState> OnThemeChanged = null!;
    }

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.PaintAction = Paint;
        rt.MeasureAction = Measure;
        rt.OnThemeChanged = _ => (rt.SurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        return rt;
    }

    private bool _themeSubscribed;

    public ConnectorMark()
    {
    }

    /// <summary>The built-in glyph for the kind of app.</summary>
    public ConnectorMarkKind Kind { get; set; }

    /// <summary>Custom 24 × 24 stroked glyph that takes the place of the built-in <see cref="Kind"/> glyph.</summary>
    public SvgDocument? Glyph { get; set; }

    /// <summary>The name whose first letter is shown when neither <see cref="Glyph"/> nor <see cref="Kind"/> resolves.</summary>
    public string? Monogram { get; set; }

    /// <summary>The glyph's size in pixels; the tile adds 7 px padding and 1 px border around it (36 px default).</summary>
    public float Size { get; set; } = ConnectorSetupTokens.MarkDefaultGlyphSize;

    /// <summary>Optional explicit glyph color; uses <c>Foreground</c> design token by default.</summary>
    public Color? GlyphColor { get; set; }

    /// <summary>Optional extra CSS classes on the outer element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Returns the built-in Lucide glyph for <paramref name="kind"/>, or null for <see cref="ConnectorMarkKind.None"/>.</summary>
    public static SvgDocument? GlyphOf(ConnectorMarkKind kind) => kind switch
    {
        ConnectorMarkKind.Chat => ArcIcons.MessageSquare,
        ConnectorMarkKind.Code => ArcIcons.GitBranch,
        ConnectorMarkKind.Docs => ArcIcons.FileText,
        ConnectorMarkKind.Drive => ArcIcons.Folder,
        ConnectorMarkKind.Issues => ArcIcons.CircleDot,
        ConnectorMarkKind.Calendar => ArcIcons.Calendar,
        ConnectorMarkKind.Mail => ArcIcons.Mail,
        ConnectorMarkKind.Crm => ArcIcons.Users,
        ConnectorMarkKind.Database => ArcIcons.Database,
        ConnectorMarkKind.Analytics => ArcIcons.ChartBar,
        ConnectorMarkKind.Cloud => ArcIcons.Cloud,
        _ => null,
    };

    /// <summary>The glyph drawn now: custom <see cref="Glyph"/>, else built-in <see cref="Kind"/>, else null for monogram.</summary>
    internal SvgDocument? EffectiveGlyph => Glyph ?? GlyphOf(Kind);

    /// <summary>The uppercase initial drawn when there is no glyph.</summary>
    internal string MonogramText => ResolveMonogram(Monogram);

    internal static string ResolveMonogram(string? monogram)
        => string.IsNullOrWhiteSpace(monogram) ? "?" : monogram.Trim()[..1].ToUpperInvariant();

    internal static float ComputeTileSize(float glyphSize)
    {
        float g = MathF.Max(1f, glyphSize);
        return g + (ConnectorSetupTokens.MarkTilePadding + ConnectorSetupTokens.MarkTileBorder) * 2f;
    }

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += Rt.OnThemeChanged;
            _themeSubscribed = true;
        }
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed && _rt is not null)
        {
            ArcThemeManager.Changed -= _rt.OnThemeChanged;
            _themeSubscribed = false;
        }
        _rt?.IconCache.Clear();
    }

    protected override Node Build()
    {
        var rt = Rt;
        float tileSize = ComputeTileSize(Size);
        var surface = new DrawingSurface(rt.PaintAction)
        {
            Ref = rt.SurfaceRef,
            Measure = rt.MeasureAction,
            ClipToBounds = false,
            Role = Role.Image,
            Class = "block shrink-0 pointer-events-none select-none",
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-kind"] = Kind.ToString().ToLowerInvariant();
        surface.Attributes["style"] = FormattableString.Invariant($"width:{tileSize:0.##}px;height:{tileSize:0.##}px;");

        return ArcSpecialAiParts.Style(surface, "arc-connector-mark", null, Class, Rest);
    }

    private Size Measure(DrawingSurfaceMeasureContext _)
    {
        float tileSize = ComputeTileSize(Size);
        return new Size(tileSize, tileSize);
    }

    private void Paint(DrawingSurfacePaintContext ctx)
    {
        PaintTile(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            EffectiveGlyph,
            MonogramText,
            MathF.Max(1f, Size),
            GlyphColor,
            Rt.IconCache);
    }

    internal static readonly string[] UiFonts =
        ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    internal static void PaintTile(
        DrawingContext dc,
        TextEngine? textEngine,
        Size bounds,
        ArcDesignTokens tokens,
        SvgDocument? glyph,
        string monogram,
        float glyphSize,
        Color? explicitColor,
        ConnectorIconCache iconCache)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        // Rounded tile background (SurfaceMuted) + 1px hairline border (BorderSubtle)
        float radius = ConnectorSetupTokens.MarkTileRadius;
        var bgRect = new RoundRect(new Rect(0f, 0f, bounds.Width, bounds.Height), radius);
        dc.FillRoundRect(bgRect, tokens.SurfaceMuted);

        var borderRect = new RoundRect(
            new Rect(0.5f, 0.5f, MathF.Max(0f, bounds.Width - 1f), MathF.Max(0f, bounds.Height - 1f)),
            MathF.Max(0f, radius - 0.5f));
        dc.StrokeRoundRect(borderRect, tokens.BorderSubtle, new Stroke(1f));

        Color fg = explicitColor ?? tokens.Foreground;
        if (glyph is not null)
        {
            float gx = (bounds.Width - glyphSize) * 0.5f;
            float gy = (bounds.Height - glyphSize) * 0.5f;
            iconCache.Draw(dc, glyph, new Rect(gx, gy, glyphSize, glyphSize), fg);
        }
        else if (textEngine is not null)
        {
            float fontSize = MathF.Round(glyphSize * 0.7f);
            var style = new TextStyle
            {
                FontFamilies = UiFonts,
                FontSize = fontSize,
                FontWeight = FontWeight.Medium,
                Color = fg,
            };
            var para = new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            };
            var layout = textEngine.CreateLayout(monogram, para, bounds.Width);
            float tx = (bounds.Width - layout.Width) * 0.5f;
            float ty = (bounds.Height - layout.Height) * 0.5f;
            layout.Paint(dc, new Point(tx, ty), new AwAUI.Graphics.Paint(fg));
        }
    }
}

/// <summary>Zero-allocation steady-state DisplayList cache for 24×24 SVG connector marks and glyphs.</summary>
internal sealed class ConnectorIconCache
{
    private const int MaxEntries = 192;

    private readonly record struct Key(SvgDocument Doc, uint ColorKey, int SizeTenths);

    private readonly Dictionary<Key, DisplayList> _cache = new(32);

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new Key(doc, colorKey, sizeTenths);
        if (!_cache.TryGetValue(key, out var list))
        {
            if (_cache.Count >= MaxEntries)
            {
                _cache.Clear();
            }
            list = doc.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _cache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public void Clear() => _cache.Clear();

    private static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }
}
