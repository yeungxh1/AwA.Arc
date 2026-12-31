using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using GfxPaint = AwAUI.Graphics.Paint;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the <see cref="AgentCursor"/> header left/status strip:
/// agent avatar disc (28px, 14% agent tint, 2px surface ring, 15px SVG mark), overlapping collaborator avatar
/// (-6px overlap, 28px, 2px surface ring, initials), and crossfading status icon + shimmering label.
/// Zero DOM rebuilds on status transitions or shimmer frames.
/// </summary>
internal sealed class AgentCursorHeaderEngine
{
    internal bool LaunchBrief { get; set; }
    private readonly AgentCursorIconCache _icons = new();

    private SvgDocument _agentMark = ArcIcons.Sparkles;
    private Color _agentColor = AgentCursorSimulation.DefaultAgentColor;
    private Color _teammateColor;
    private string _teammateInitials = string.Empty;
    private bool _showTeammate;

    // Crossfading status layers (outgoing + current)
    private string _currentText = string.Empty;
    private SvgDocument _currentGlyph = ArcIcons.Sparkles;
    private Color _currentGlyphColor;
    private bool _currentGlyphUsesAgent = true;
    private bool _currentShimmers;

    private string? _prevText;
    private SvgDocument? _prevGlyph;
    private Color _prevGlyphColor;
    private bool _prevGlyphUsesAgent;

    private AgentCursorTween _enterFade = new(1.0);
    private AgentCursorTween _exitFade = new(0.0);
    private double _shimmerPhase;
    private string? _statusKey;

    private TextEngine? _cachedEngine;
    private string? _cachedCurText;
    private float _cachedMaxW;
    private TextLayout? _curLayout;
    private string? _cachedPrevText;
    private TextLayout? _prevLayout;
    private string? _cachedInitText;
    private TextLayout? _initLayout;

    /// <summary>Center of the agent avatar in header-surface coordinates (where the agent cursor launches from).</summary>
    public Point AgentAvatarCenter => new(AgentCursorTokens.AvatarSize * 0.5f, AgentCursorTokens.AvatarSize * 0.5f);

    public bool IsAnimating(ArcMotionLevel motion) =>
        _enterFade.IsAnimating
        || _exitFade.IsAnimating
        || (_currentShimmers && motion != ArcMotionLevel.Off);

    public void SetIdentity(SvgDocument? agentMark, Color agentColor, Color teammateColor, string teammateInitials, bool showTeammate)
    {
        _agentMark = agentMark ?? ArcIcons.Sparkles;
        _agentColor = agentColor;
        _teammateColor = teammateColor;
        _teammateInitials = teammateInitials;
        _showTeammate = showTeammate && !string.IsNullOrEmpty(teammateInitials);
    }

    public void SetStatus(string text, SvgDocument glyph, Color? explicitGlyphColor, bool shimmers, ArcMotionLevel motion, bool animate)
    {
        string key = text + "|" + (explicitGlyphColor.HasValue ? AgentCursorTokens.PackRgba(explicitGlyphColor.Value).ToString() : "agent") + "|" + shimmers;
        if (string.Equals(_statusKey, key, StringComparison.Ordinal))
        {
            return;
        }
        bool hadPrev = _statusKey is not null && !string.IsNullOrEmpty(_currentText);
        _statusKey = key;

        if (hadPrev && animate && motion != ArcMotionLevel.Off)
        {
            _prevText = _currentText;
            _prevGlyph = _currentGlyph;
            _prevGlyphColor = _currentGlyphColor;
            _prevGlyphUsesAgent = _currentGlyphUsesAgent;
            _exitFade.Jump(_enterFade.Value);
            _exitFade.AnimateTo(0.0, AgentCursorTokens.StatusSwapExitSeconds, AgentCursorEase.Exit, animate: true);
            _enterFade.Jump(0.0);
            _enterFade.AnimateTo(1.0, AgentCursorTokens.StatusSwapEnterSeconds, AgentCursorEase.Enter, animate: true);
        }
        else
        {
            _prevText = null;
            _prevGlyph = null;
            _exitFade.Jump(0.0);
            _enterFade.Jump(1.0);
        }

        _currentText = text;
        _currentGlyph = glyph;
        _currentGlyphUsesAgent = !explicitGlyphColor.HasValue;
        _currentGlyphColor = explicitGlyphColor ?? _agentColor;
        _currentShimmers = shimmers;
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        bool dirty = false;
        if (_enterFade.Step(dt)) dirty = true;
        if (_exitFade.Step(dt))
        {
            dirty = true;
            if (!_exitFade.IsAnimating && _exitFade.Value <= 0.002)
            {
                _prevText = null;
                _prevGlyph = null;
            }
        }
        if (_currentShimmers && motion != ArcMotionLevel.Off)
        {
            _shimmerPhase = (_shimmerPhase + Math.Clamp(dt, 0.0, 0.1) / AgentCursorTokens.ShimmerPeriodSeconds) % 1.0;
            dirty = true;
        }
        return dirty;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 40f ? availableWidth : 420f;
        return new Size(w, AgentCursorTokens.AvatarSize);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect contentBox, in AgentCursorPalette palette, ArcMotionLevel motion)
    {
        float yCenter = contentBox.Y + contentBox.Height * 0.5f;
        float avSize = AgentCursorTokens.AvatarSize;
        float avTop = yCenter - avSize * 0.5f;
        float x = contentBox.X;

        // 1. Collaborator avatar (behind agent avatar if visible, overlapped -6px)
        float avatarsRight = x + avSize;
        if (_showTeammate)
        {
            float tmLeft = x + avSize + AgentCursorTokens.TeammateOverlap;
            var tmRect = new Rect(tmLeft, avTop, avSize, avSize);
            if (LaunchBrief) PaintEmma(dc, tmRect);
            else dc.FillEllipse(tmRect, ArcSpecialAiParts.WithAlpha(_teammateColor, 0.18f));
            dc.StrokePath(VectorPath.FromEllipse(tmRect), palette.Surface, new Stroke(AgentCursorTokens.AvatarRingWidth));

            var initLayout = GetInitialsLayout(engine, _teammateInitials);
            if (!LaunchBrief && initLayout is not null)
            {
                float ix = tmRect.X + (avSize - initLayout.Width) * 0.5f;
                float iy = tmRect.Y + (avSize - initLayout.Height) * 0.5f;
                initLayout.Paint(dc, new Point(ix, iy), new GfxPaint(_teammateColor));
            }
            avatarsRight = tmRect.Right;
        }

        // 2. Agent avatar (on top with 2px Surface ring, 14% agent color fill, 15px SVG mark)
        var agRect = new Rect(x, avTop, avSize, avSize);
        dc.FillEllipse(agRect, palette.Surface);
        dc.FillEllipse(agRect, LaunchBrief ? palette.SurfaceMuted : ArcSpecialAiParts.WithAlpha(_agentColor, 0.14f));
        dc.StrokePath(VectorPath.FromEllipse(agRect), palette.Surface, new Stroke(AgentCursorTokens.AvatarRingWidth));
        float markSize = LaunchBrief ? 17f : AgentCursorTokens.AgentMarkSize;
        _icons.Draw(dc, _agentMark, new Rect(agRect.X + (avSize - markSize) * 0.5f, agRect.Y + (avSize - markSize) * 0.5f, markSize, markSize), _agentColor);

        // 3. Status crossfade strip
        float statusLeft = avatarsRight + 12f;
        float statusMaxW = MathF.Max(40f, contentBox.Right - statusLeft - 6f);

        if (_prevText is not null && _prevGlyph is not null && _exitFade.Value > 0.004)
        {
            Color gCol = _prevGlyphUsesAgent ? _agentColor : _prevGlyphColor;
            PaintStatusLayer(dc, engine, statusLeft, yCenter, statusMaxW, _prevText, _prevGlyph, gCol, shimmers: false, (float)_exitFade.Value, palette, motion, isCurrent: false);
        }

        if (!string.IsNullOrEmpty(_currentText) && _enterFade.Value > 0.004)
        {
            Color gCol = _currentGlyphUsesAgent ? _agentColor : _currentGlyphColor;
            PaintStatusLayer(dc, engine, statusLeft, yCenter, statusMaxW, _currentText, _currentGlyph, gCol, _currentShimmers, (float)_enterFade.Value, palette, motion, isCurrent: true);
        }
    }

    internal static void PaintEmma(DrawingContext dc, Rect rect)
    {
        dc.FillEllipse(rect, new GfxPaint(new LinearGradientBrush(
            new Point(rect.Left, rect.Bottom), new Point(rect.Right, rect.Top),
            [
                new GradientStop(0, Color.FromRgb(86, 70, 154)),
                new GradientStop(.32f, Color.FromRgb(77, 141, 221)),
                new GradientStop(.72f, Color.FromRgb(194, 217, 251)),
                new GradientStop(1, Color.FromRgb(255, 164, 92)),
            ])));
    }

    private void PaintStatusLayer(
        DrawingContext dc,
        TextEngine engine,
        float left,
        float yCenter,
        float maxWidth,
        string text,
        SvgDocument glyph,
        Color glyphColor,
        bool shimmers,
        float alpha,
        in AgentCursorPalette palette,
        ArcMotionLevel motion,
        bool isCurrent)
    {
        float gSize = AgentCursorTokens.StatusGlyphSize;
        var gRect = new Rect(left, yCenter - gSize * 0.5f, gSize, gSize);
        bool hideIcon = LaunchBrief && shimmers;
        if (!hideIcon)
            _icons.Draw(dc, glyph, gRect, ArcSpecialAiParts.WithAlpha(glyphColor, glyphColor.A * alpha));

        float textLeft = hideIcon ? left : left + gSize + AgentCursorTokens.StatusGap;
        float textMaxW = MathF.Max(20f, maxWidth - gSize - AgentCursorTokens.StatusGap);
        var layout = GetStatusLayout(engine, text, textMaxW, isCurrent);
        if (layout is null) return;

        float ty = yCenter - layout.Height * 0.5f;
        var origin = new Point(textLeft, ty);

        if (!shimmers || motion == ArcMotionLevel.Off)
        {
            var baseText = LaunchBrief ? palette.TextSecondary : palette.Foreground;
            layout.Paint(dc, origin, new GfxPaint(ArcSpecialAiParts.WithAlpha(baseText, baseText.A * alpha)));
            return;
        }

        if (motion == ArcMotionLevel.Reduced)
        {
            float pulse = (float)(0.52 + 0.48 * (0.5 + 0.5 * Math.Cos(_shimmerPhase * Math.Tau)));
            layout.Paint(dc, origin, new GfxPaint(ArcSpecialAiParts.WithAlpha(palette.Foreground, palette.Foreground.A * alpha * pulse)));
            return;
        }

        // Full motion: smooth 1.8s bell-band luminance sweep (ToolCallText parity)
        float w = MathF.Max(48f, layout.Width);
        float bandHalf = 36f;
        float sweepCenter = -bandHalf + (w + bandHalf * 2f) * (float)_shimmerPhase;
        Color muted = ArcSpecialAiParts.WithAlpha(palette.TextMuted, palette.TextMuted.A * alpha);
        Color bright = ArcSpecialAiParts.WithAlpha(palette.Foreground, palette.Foreground.A * alpha);

        var gradient = new GfxPaint(new LinearGradientBrush(
            new Point(textLeft + sweepCenter - bandHalf, ty),
            new Point(textLeft + sweepCenter + bandHalf, ty),
            [
                new GradientStop(0f, muted),
                new GradientStop(0.5f, bright),
                new GradientStop(1f, muted),
            ]));
        layout.Paint(dc, origin, gradient);
    }

    private TextLayout? GetStatusLayout(TextEngine engine, string text, float maxWidth, bool isCurrent)
    {
        float qw = MathF.Floor(maxWidth);
        if (isCurrent)
        {
            if (_curLayout is not null && ReferenceEquals(_cachedEngine, engine) && string.Equals(_cachedCurText, text, StringComparison.Ordinal) && MathF.Abs(_cachedMaxW - qw) <= 1f)
            {
                return _curLayout;
            }
            _cachedEngine = engine;
            _cachedCurText = text;
            _cachedMaxW = qw;
            _curLayout = CreateSingleLine(engine, text, LaunchBrief ? 12f : AgentCursorTokens.StatusFontSize, LaunchBrief ? FontWeight.Normal : FontWeight.Medium, qw);
            return _curLayout;
        }

        if (_prevLayout is not null && ReferenceEquals(_cachedEngine, engine) && string.Equals(_cachedPrevText, text, StringComparison.Ordinal) && MathF.Abs(_cachedMaxW - qw) <= 1f)
        {
            return _prevLayout;
        }
        _cachedPrevText = text;
        _prevLayout = CreateSingleLine(engine, text, LaunchBrief ? 12f : AgentCursorTokens.StatusFontSize, LaunchBrief ? FontWeight.Normal : FontWeight.Medium, qw);
        return _prevLayout;
    }

    private TextLayout? GetInitialsLayout(TextEngine engine, string initials)
    {
        if (_initLayout is not null && ReferenceEquals(_cachedEngine, engine) && string.Equals(_cachedInitText, initials, StringComparison.Ordinal))
        {
            return _initLayout;
        }
        _cachedEngine = engine;
        _cachedInitText = initials;
        _initLayout = CreateSingleLine(engine, initials, 10.5f, FontWeight.SemiBold, float.PositiveInfinity);
        return _initLayout;
    }

    private static TextLayout CreateSingleLine(TextEngine engine, string text, float size, FontWeight weight, float maxWidth)
    {
        var style = new TextStyle
        {
            FontFamilies = AgentCursorTokens.UiFonts,
            FontSize = size,
            FontWeight = weight,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = ParagraphStyle.HorizontalEllipsis,
        };
        return engine.CreateLayout(text, para, maxWidth);
    }
}

/// <summary>
/// Tiny retained single-line label <see cref="DrawingSurface"/> engine used inside dynamic buttons and the
/// floating review bar summary so label text updates require ZERO DOM rebuilds.
/// </summary>
internal sealed class AgentCursorLabelEngine
{
    internal SvgDocument? Mark { get; set; }
    internal Color? MarkColor { get; set; }

    internal void SetTypography(float size, FontWeight weight)
    {
        if (_fontSize == size && _weight == weight) return;
        _fontSize = size;
        _weight = weight;
        _layout = null;
    }

    private AgentCursorIconCache? _icons;
    private string _text = string.Empty;
    private float _fontSize;
    private FontWeight _weight;
    private TextEngine? _engine;
    private TextLayout? _layout;
    private float _lastMaxW = float.PositiveInfinity;

    public AgentCursorLabelEngine(float fontSize, FontWeight weight)
    {
        _fontSize = fontSize;
        _weight = weight;
    }

    public string Text
    {
        get => _text;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_text, next, StringComparison.Ordinal)) return;
            _text = next;
            _layout = null;
        }
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        float maxW = float.IsFinite(availableWidth) && availableWidth > 8f ? MathF.Floor(availableWidth) : float.PositiveInfinity;
        var layout = EnsureLayout(engine, maxW);
        return new Size(MathF.Ceiling(layout.Width) + (Mark is null ? 0f : 20f), MathF.Ceiling(MathF.Max(_fontSize * 1.35f, layout.Height)));
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect contentBox, Color color)
    {
        if (string.IsNullOrEmpty(_text)) return;
        float maxW = contentBox.Width > 8f ? MathF.Floor(contentBox.Width) : float.PositiveInfinity;
        float x = contentBox.X;
        if (Mark is { } mark)
        {
            (_icons ??= new AgentCursorIconCache()).Draw(dc, mark,
                new Rect(x, contentBox.Y + (contentBox.Height - 14f) * .5f, 14f, 14f), MarkColor ?? color);
            x += 20f;
            maxW = MathF.Max(1f, maxW - 20f);
        }
        var layout = EnsureLayout(engine, maxW);
        float y = contentBox.Y + (contentBox.Height - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(x, y), new GfxPaint(color));
    }

    private TextLayout EnsureLayout(TextEngine engine, float maxWidth)
    {
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && (float.IsPositiveInfinity(maxWidth) ? float.IsPositiveInfinity(_lastMaxW) : MathF.Abs(_lastMaxW - maxWidth) <= 1f))
        {
            return _layout;
        }
        _engine = engine;
        _lastMaxW = maxWidth;
        var style = new TextStyle
        {
            FontFamilies = AgentCursorTokens.UiFonts,
            FontSize = _fontSize,
            FontWeight = _weight,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = ParagraphStyle.HorizontalEllipsis,
        };
        _layout = engine.CreateLayout(_text, para, maxWidth);
        return _layout;
    }
}
