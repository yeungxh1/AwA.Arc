using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A workspace's avatar tile on its own (1:1 with <c>TKCode.Arc.TeamSwitcherTile</c>): draws the brand mark
/// (<see cref="TeamSwitcherWorkspace.Logo"/>) on its brand color (<see cref="TeamSwitcherWorkspace.TileBackground"/>),
/// or the first letter of the name in a square tinted from the theme's accent and series colors (deterministic by name).
/// Rendered on a retained <see cref="DrawingSurface"/> with zero DOM churn.
/// </summary>
public sealed partial class TeamSwitcherTile : Component
{
    private readonly Ref<Element> _surfaceRef = new();
    private readonly TeamSwitcherIconCache _iconCache = new();
    private readonly Action<DrawingSurfacePaintContext> _paintAction;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private bool _themeSubscribed;

    public TeamSwitcherTile()
    {
        _paintAction = Paint;
        _measureAction = Measure;
        _onThemeChanged = _ => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    /// <summary>The workspace to draw.</summary>
    public TeamSwitcherWorkspace? Workspace { get; set; }

    /// <summary>The tile's width and height in pixels; corner radius, letter, and mark scale proportionally.</summary>
    public float TileSize { get; set; } = TeamSwitcherTokens.RowTileSize;

    /// <summary>Optional extra CSS classes on the outer element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>The monogram letter shown, or null when a brand logo is drawn.</summary>
    internal string? Letter => Workspace is { Logo: null } w ? TeamSwitcherLogic.Monogram(w.Name) : null;

    /// <summary>Deterministic theme tint index (0..4) for the current workspace.</summary>
    internal int TintIndex => TeamSwitcherLogic.TintIndex(Workspace?.Name);

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        _iconCache.Clear();
    }

    protected override Node Build()
    {
        float size = MathF.Max(1f, TileSize);
        var surface = new DrawingSurface(_paintAction)
        {
            Ref = _surfaceRef,
            Measure = _measureAction,
            ClipToBounds = false,
            Role = Role.Image,
            Class = "block shrink-0 pointer-events-none select-none",
        };
        surface.Attributes["aria-label"] = Workspace?.Name ?? string.Empty;
        surface.Style = FormattableString.Invariant($"width:{size:0.##}px;height:{size:0.##}px;");

        return ArcSpecialAiParts.Style(surface, "arc-team-switcher-tile", null, Class, Rest);
    }

    private Size Measure(DrawingSurfaceMeasureContext _)
    {
        float size = MathF.Max(1f, TileSize);
        return new Size(size, size);
    }

    private void Paint(DrawingSurfacePaintContext ctx)
    {
        PaintTile(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            MathF.Max(1f, TileSize),
            Workspace,
            ArcThemeManager.PeekTokens(),
            _iconCache,
            opacity: 1f);
    }

    internal static readonly string[] UiFonts =
        ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    internal static void PaintTile(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect slot,
        float tileSize,
        TeamSwitcherWorkspace? workspace,
        ArcDesignTokens tokens,
        TeamSwitcherIconCache iconCache,
        float opacity = 1f)
    {
        if (workspace is null || tileSize <= 0.5f || opacity <= 0.002f)
        {
            return;
        }

        float x = slot.X + (slot.Width - tileSize) * 0.5f;
        float y = slot.Y + (slot.Height - tileSize) * 0.5f;
        var bounds = new Rect(x, y, tileSize, tileSize);
        float radius = TeamSwitcherTokens.TileBaseRadius * (tileSize / 28f);
        var rounded = new RoundRect(bounds, radius);

        Color ink;
        if (workspace.TileBackground is { } brand)
        {
            dc.FillRoundRect(rounded, ArcSpecialAiParts.WithAlpha(brand, brand.A * opacity));
            Color baseInk = workspace.TileForeground ?? TeamSwitcherLogic.InkOn(brand);
            ink = ArcSpecialAiParts.WithAlpha(baseInk, baseInk.A * opacity);
        }
        else
        {
            int tintIdx = TeamSwitcherLogic.TintIndex(workspace.Name);
            Color tint = TeamSwitcherLogic.TintColor(tokens, tintIdx);
            dc.FillRoundRect(rounded, ArcSpecialAiParts.WithAlpha(tint, TeamSwitcherTokens.TileTintOpacity * opacity));
            Color baseInk = workspace.TileForeground ?? tint;
            ink = ArcSpecialAiParts.WithAlpha(baseInk, baseInk.A * opacity);
        }

        if (workspace.Logo is { } logo)
        {
            float mark = tileSize * 0.6f;
            float mx = bounds.X + (tileSize - mark) * 0.5f;
            float my = bounds.Y + (tileSize - mark) * 0.5f;
            iconCache.Draw(dc, logo, new Rect(mx, my, mark, mark), ink);
            return;
        }

        if (textEngine is not null)
        {
            string letter = TeamSwitcherLogic.Monogram(workspace.Name);
            float fontSize = MathF.Round(tileSize * 0.46f);
            var style = new TextStyle
            {
                FontFamilies = UiFonts,
                FontSize = fontSize,
                FontWeight = FontWeight.SemiBold,
                Color = ink,
            };
            var para = new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            };
            var layout = textEngine.CreateLayout(letter, para, tileSize);
            float tx = bounds.X + (tileSize - layout.Width) * 0.5f;
            float ty = bounds.Y + (tileSize - layout.Height) * 0.5f;
            layout.Paint(dc, new Point(tx, ty), new AwAUI.Graphics.Paint(ink));
        }
    }
}
