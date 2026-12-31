using System;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Icon kind drawn by the retained footer status bar of <see cref="CodeSuggestion"/>.</summary>
internal enum CodeSuggestionStatusIconKind : byte
{
    Spinner,
    Dot,
    Review,
    Check,
    Cross,
    Alert,
}

/// <summary>Immutable snapshot of the footer status bar state.</summary>
internal readonly record struct CodeSuggestionStatusState(
    CodeSuggestionStatusIconKind Icon,
    string Text,
    bool Shimmers,
    bool IsError);

/// <summary>
/// Retained zero-DOM-rebuild footer status renderer for <see cref="CodeSuggestion"/>:
/// draws the animated 14 px spinner / 7 px accent dot / check / cross / alert glyph plus the 13 px status label
/// (with subtle shimmer sweep while Thinking/Streaming under Full motion), crossfading over 160 ms on state changes.
/// </summary>
internal sealed class CodeSuggestionStatusEngine
{
    public bool InlineReview { get; set; }
    private CodeSuggestionStatusState _current;
    private CodeSuggestionStatusState? _leaving;
    private bool _hasCurrent;
    private double _fade = 1.0;
    private bool _fading;
    private double _spinAngle;
    private double _shimmerPhase;

    private TextEngine? _engine;
    private TextLayout? _labelLayout;
    private string? _cachedText;
    private uint _cachedColor;
    private float _cachedRoom = float.NaN;

    public CodeSuggestionStatusState Current => _current;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full) return false;
        return _fading || _current.Icon == CodeSuggestionStatusIconKind.Spinner || _current.Shimmers;
    }

    public bool Update(CodeSuggestionStatusState next, ArcMotionLevel level, bool animate)
    {
        if (_hasCurrent && _current.Equals(next))
        {
            return false;
        }
        if (_hasCurrent && animate && level == ArcMotionLevel.Full)
        {
            _leaving = _current;
            _current = next;
            _fade = 0.0;
            _fading = true;
        }
        else
        {
            _leaving = null;
            _current = next;
            _hasCurrent = true;
            _fade = 1.0;
            _fading = false;
        }
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (_fading)
        {
            if (level != ArcMotionLevel.Full)
            {
                _fade = 1.0;
                _leaving = null;
                _fading = false;
                changed = true;
            }
            else
            {
                _fade = Math.Min(1.0, _fade + dt / CodeSuggestionToken.StatusSwapSeconds);
                if (_fade >= 1.0)
                {
                    _fade = 1.0;
                    _leaving = null;
                    _fading = false;
                }
                changed = true;
            }
        }

        if (level == ArcMotionLevel.Full && (_current.Icon == CodeSuggestionStatusIconKind.Spinner || _current.Shimmers))
        {
            _spinAngle = (_spinAngle + dt * Math.PI * 2.15) % (Math.PI * 2.0);
            _shimmerPhase = (_shimmerPhase + dt / CodeSuggestionToken.ShimmerPeriodSeconds) % 1.0;
            changed = true;
        }

        return changed;
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens, CodeSuggestionIconCache icons, ArcMotionLevel level)
    {
        PaintCount++;
        if (!_hasCurrent || contentBox.Width <= 1f || contentBox.Height <= 1f) return;

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);
        dc.ClipRect(new Rect(0f, 0f, contentBox.Width, contentBox.Height));

        double p = CodeSuggestionToken.StandardEase(_fade);
        if (_fading && _leaving is { } leave)
        {
            float outAlpha = (float)(1.0 - p);
            if (outAlpha > 0.004f)
            {
                DrawState(dc, contentBox.Width, contentBox.Height, engine, tokens, icons, level, leave, outAlpha, useCache: false);
            }
        }

        float inAlpha = _fading ? (float)p : 1f;
        if (inAlpha > 0.004f)
        {
            DrawState(dc, contentBox.Width, contentBox.Height, engine, tokens, icons, level, _current, inAlpha, useCache: true);
        }

        dc.Restore();
    }

    private void DrawState(
        DrawingContext dc,
        float w,
        float h,
        TextEngine engine,
        ArcDesignTokens tokens,
        CodeSuggestionIconCache icons,
        ArcMotionLevel level,
        CodeSuggestionStatusState state,
        float alpha,
        bool useCache)
    {
        float iconSize = InlineReview ? 16f : CodeSuggestionToken.StatusGlyphSize;
        float iconY = (h - iconSize) * 0.5f;

        switch (state.Icon)
        {
            case CodeSuggestionStatusIconKind.Spinner:
            {
                float cx = iconSize * 0.5f;
                float cy = h * 0.5f;
                float r = 5.25f;
                var track = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.28f * alpha);
                var arcColor = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, alpha);
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, track, new Stroke(1.6f));
                float startRad = level == ArcMotionLevel.Full ? (float)_spinAngle : -MathF.PI * 0.5f;
                float sweepRad = MathF.PI * 1.15f;
                DrawArc(dc, cx, cy, r, startRad, sweepRad, arcColor, 1.6f);
                break;
            }
            case CodeSuggestionStatusIconKind.Dot:
            {
                float dotR = CodeSuggestionToken.StatusDotSize * 0.5f;
                ArcSpecialAiParts.DrawCircle(dc, iconSize * 0.5f, h * 0.5f, dotR, ArcSpecialAiParts.WithAlpha(tokens.Accent, alpha));
                break;
            }
            case CodeSuggestionStatusIconKind.Review:
            {
                var dl = icons.Get(ArcIcons.Eye, iconSize, ArcSpecialAiParts.WithAlpha(tokens.Accent, alpha));
                dc.Save();
                dc.Translate(0f, iconY);
                dc.DrawDisplayList(dl);
                dc.Restore();
                break;
            }
            case CodeSuggestionStatusIconKind.Check:
            {
                var dl = icons.Get(ArcIcons.Check, iconSize, ArcSpecialAiParts.WithAlpha(tokens.Success, alpha));
                dc.Save();
                dc.Translate(0f, iconY);
                dc.DrawDisplayList(dl);
                dc.Restore();
                break;
            }
            case CodeSuggestionStatusIconKind.Cross:
            {
                var dl = icons.Get(ArcIcons.X, iconSize, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha));
                dc.Save();
                dc.Translate(0f, iconY);
                dc.DrawDisplayList(dl);
                dc.Restore();
                break;
            }
            default:
            {
                var dl = icons.Get(ArcIcons.CircleAlert, iconSize, ArcSpecialAiParts.WithAlpha(tokens.Danger, alpha));
                dc.Save();
                dc.Translate(0f, iconY);
                dc.DrawDisplayList(dl);
                dc.Restore();
                break;
            }
        }

        float textX = iconSize + CodeSuggestionToken.StatusGap;
        float textRoom = MathF.Max(1f, w - textX);
        Color baseColor = state.IsError ? tokens.Danger : tokens.TextSecondary;
        if (state.Shimmers && level == ArcMotionLevel.Full)
        {
            float pulse = 0.72f + 0.28f * MathF.Sin((float)(_shimmerPhase * Math.PI * 2.0));
            baseColor = ArcSpecialAiParts.WithAlpha(baseColor, pulse * alpha);
        }
        else
        {
            baseColor = ArcSpecialAiParts.WithAlpha(baseColor, alpha);
        }

        TextLayout layout = GetLabelLayout(engine, state.Text, baseColor, textRoom, useCache && !state.Shimmers);
        float textY = (h - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(textX, textY));
    }

    private TextLayout GetLabelLayout(TextEngine engine, string text, Color color, float room, bool allowCache)
    {
        uint colorStamp = CodeSuggestionToken.PackRgba(color);
        if (allowCache
            && ReferenceEquals(_engine, engine)
            && _labelLayout is not null
            && string.Equals(_cachedText, text, StringComparison.Ordinal)
            && _cachedColor == colorStamp
            && MathF.Abs(_cachedRoom - room) < 0.5f)
        {
            return _labelLayout;
        }

        var style = new TextStyle
        {
            FontFamilies = CodeSuggestionToken.UiFonts,
            FontSize = CodeSuggestionToken.StatusFontSize,
            FontWeight = InlineReview ? FontWeight.Normal : FontWeight.Medium,
            Color = color,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = "\u2026",
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, room);
        if (allowCache)
        {
            _engine = engine;
            _labelLayout = layout;
            _cachedText = text;
            _cachedColor = colorStamp;
            _cachedRoom = room;
        }
        return layout;
    }

    private static void DrawArc(DrawingContext dc, float cx, float cy, float radius, float startRad, float sweepRad, Color color, float width)
    {
        const int segments = 14;
        var stroke = new Stroke(width);
        float prevX = cx + MathF.Cos(startRad) * radius;
        float prevY = cy + MathF.Sin(startRad) * radius;
        for (int i = 1; i <= segments; i++)
        {
            float a = startRad + sweepRad * (i / (float)segments);
            float x = cx + MathF.Cos(a) * radius;
            float y = cy + MathF.Sin(a) * radius;
            dc.DrawLine(new Point(prevX, prevY), new Point(x, y), color, stroke);
            prevX = x;
            prevY = y;
        }
    }
}

/// <summary>
/// Retained zero-DOM-rebuild Copy → Check morphing icon engine for <see cref="CodeSuggestion"/>
/// (1.9 s hold, <see cref="CodeSuggestionToken.QuickSpring"/> crossfade/scale morph).
/// </summary>
internal sealed class CodeSuggestionCopyEngine
{
    private ToolCallSpringScalar _morph;
    private bool _copied;
    private double _holdElapsed;
    private bool _hovered;

    public bool IsCopied => _copied;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_copied) return true;
        return level == ArcMotionLevel.Full && _morph.IsAnimating;
    }

    public void SetHovered(bool hovered) => _hovered = hovered;

    public void TriggerCopied(ArcMotionLevel level)
    {
        _copied = true;
        _holdElapsed = 0.0;
        _morph.AnimateTo(1.0, CodeSuggestionToken.QuickSpring, animate: level == ArcMotionLevel.Full);
    }

    public void Reset(ArcMotionLevel level)
    {
        _copied = false;
        _holdElapsed = 0.0;
        _morph.AnimateTo(0.0, CodeSuggestionToken.QuickSpring, animate: level == ArcMotionLevel.Full);
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (_copied)
        {
            _holdElapsed += dt;
            if (_holdElapsed >= CodeSuggestionToken.CopyHoldSeconds)
            {
                _copied = false;
                _holdElapsed = 0.0;
                _morph.AnimateTo(0.0, CodeSuggestionToken.QuickSpring, animate: level == ArcMotionLevel.Full);
                changed = true;
            }
        }
        if (level == ArcMotionLevel.Full && _morph.Step(dt))
        {
            changed = true;
        }
        return changed;
    }

    public void Paint(DrawingContext dc, Rect contentBox, ArcDesignTokens tokens, CodeSuggestionIconCache icons)
    {
        PaintCount++;
        if (contentBox.Width <= 1f || contentBox.Height <= 1f) return;

        float t = Math.Clamp((float)_morph.Value, 0f, 1f);
        const float size = 14f;
        float cx = contentBox.X + contentBox.Width * 0.5f;
        float cy = contentBox.Y + contentBox.Height * 0.5f;

        float copyAlpha = 1f - t;
        if (copyAlpha > 0.01f)
        {
            float scale = 1f - 0.18f * t;
            Color col = ArcSpecialAiParts.WithAlpha(_hovered ? tokens.Foreground : tokens.TextSecondary, copyAlpha);
            var dl = icons.Get(ArcIcons.Copy, size, col);
            dc.Save();
            dc.Translate(cx, cy);
            dc.Transform(Matrix3x2.CreateScale(scale, scale));
            dc.Translate(-size * 0.5f, -size * 0.5f);
            dc.DrawDisplayList(dl);
            dc.Restore();
        }

        if (t > 0.01f)
        {
            float scale = 0.82f + 0.18f * t;
            Color col = ArcSpecialAiParts.WithAlpha(tokens.Success, t);
            var dl = icons.Get(ArcIcons.Check, size, col);
            dc.Save();
            dc.Translate(cx, cy);
            dc.Transform(Matrix3x2.CreateScale(scale, scale));
            dc.Translate(-size * 0.5f, -size * 0.5f);
            dc.DrawDisplayList(dl);
            dc.Restore();
        }
    }
}

/// <summary>
/// Retained zero-DOM-rebuild tabular monospace <c>+N −M</c> diff count pill rendered in the file tab header.
/// Zero counts render in <see cref="ArcDesignTokens.TextMuted"/>; positive counts render in
/// <see cref="ArcDesignTokens.Success"/> / <see cref="ArcDesignTokens.Danger"/>.
/// </summary>
internal sealed class CodeSuggestionCountsEngine
{
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private int _added;
    private int _removed;
    private TextEngine? _engine;
    private uint _paletteStamp;
    private TextLayout? _addLayout;
    private TextLayout? _remLayout;
    private int _cachedAdded = -1;
    private int _cachedRemoved = -1;

    public bool InlineReview { get; set; }
    private float Gap => InlineReview ? 8f : 14f;
    public int Added => _added;
    public int Removed => _removed;

    public bool Update(int added, int removed)
    {
        if (_added == added && _removed == removed) return false;
        _added = added;
        _removed = removed;
        return true;
    }

    public Size Measure(TextEngine engine, ArcDesignTokens tokens)
    {
        EnsureLayouts(engine, tokens);
        float w = (_addLayout?.Width ?? 0f) + Gap + (_remLayout?.Width ?? 0f);
        return new Size(MathF.Max(28f, MathF.Ceiling(w)), 18f);
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        if (contentBox.Width <= 1f || contentBox.Height <= 1f) return;
        EnsureLayouts(engine, tokens);
        if (_addLayout is null || _remLayout is null) return;

        float totalW = _addLayout.Width + Gap + _remLayout.Width;
        float x = contentBox.X + MathF.Max(0f, contentBox.Width - totalW);
        float addY = contentBox.Y + (contentBox.Height - _addLayout.Height) * 0.5f;
        float remY = contentBox.Y + (contentBox.Height - _remLayout.Height) * 0.5f;

        _addLayout.Paint(dc, new Point(x, addY));
        _remLayout.Paint(dc, new Point(x + _addLayout.Width + Gap, remY));
    }

    private void EnsureLayouts(TextEngine engine, ArcDesignTokens tokens)
    {
        uint stamp = unchecked(CodeSuggestionToken.PackRgba(tokens.Success) * 31u
            ^ CodeSuggestionToken.PackRgba(tokens.Danger) * 17u
            ^ CodeSuggestionToken.PackRgba(tokens.TextMuted));
        if (ReferenceEquals(_engine, engine) && _paletteStamp == stamp && _cachedAdded == _added && _cachedRemoved == _removed
            && _addLayout is not null && _remLayout is not null)
        {
            return;
        }
        _engine = engine;
        _paletteStamp = stamp;
        _cachedAdded = _added;
        _cachedRemoved = _removed;

        _addLayout = Build(engine, "+" + _added.ToString(System.Globalization.CultureInfo.InvariantCulture),
            _added > 0 ? tokens.Success : tokens.TextMuted);
        _remLayout = Build(engine, "\u2212" + _removed.ToString(System.Globalization.CultureInfo.InvariantCulture),
            _removed > 0 ? tokens.Danger : tokens.TextMuted);
    }

    private TextLayout Build(TextEngine engine, string text, Color color)
    {
        var style = new TextStyle
        {
            FontFamilies = CodeSuggestionToken.MonoFonts,
            FontSize = CodeSuggestionToken.CountFontSize,
            FontWeight = InlineReview ? FontWeight.Normal : FontWeight.Medium,
            Color = color,
            Features = s_tabular,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1, WhiteSpace = WhiteSpace.NoWrap }, float.PositiveInfinity);
    }
}

/// <summary>
/// Retained zero-DOM-rebuild single-line ellipsized label engine used for hunk review bar summaries.
/// </summary>
internal sealed class CodeSuggestionSummaryEngine
{
    private string _text = string.Empty;
    private TextEngine? _engine;
    private TextLayout? _layout;
    private string? _cachedText;
    private uint _cachedColor;
    private float _cachedWidth = float.NaN;

    public string Text => _text;

    public bool Update(string text)
    {
        text ??= string.Empty;
        if (string.Equals(_text, text, StringComparison.Ordinal)) return false;
        _text = text;
        return true;
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        if (string.IsNullOrEmpty(_text) || contentBox.Width <= 4f || contentBox.Height <= 1f) return;

        uint colorStamp = CodeSuggestionToken.PackRgba(tokens.TextSecondary);
        if (!ReferenceEquals(_engine, engine)
            || _layout is null
            || !string.Equals(_cachedText, _text, StringComparison.Ordinal)
            || _cachedColor != colorStamp
            || MathF.Abs(_cachedWidth - contentBox.Width) > 0.5f)
        {
            _engine = engine;
            _cachedText = _text;
            _cachedColor = colorStamp;
            _cachedWidth = contentBox.Width;
            var style = new TextStyle
            {
                FontFamilies = CodeSuggestionToken.UiFonts,
                FontSize = CodeSuggestionToken.BarFontSize,
                FontWeight = FontWeight.Normal,
                Color = tokens.TextSecondary,
            };
            _layout = engine.CreateLayout(
                _text,
                new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = "\u2026", WhiteSpace = WhiteSpace.NoWrap },
                contentBox.Width);
        }

        float y = contentBox.Y + (contentBox.Height - _layout.Height) * 0.5f;
        _layout.Paint(dc, new Point(contentBox.X, y));
    }
}

