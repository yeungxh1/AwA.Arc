using System;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Semantic tone of the footer status line in <see cref="DesignToCode"/>.</summary>
internal enum DesignToCodeStatusTone : byte
{
    Muted,
    Accent,
    Success,
    Danger,
}

/// <summary>Snapshot of the footer status line's parts (1:1 with <c>TKCode.Arc.DesignToCode.StatusParts</c>).</summary>
internal readonly record struct DesignToCodeStatusParts(
    SvgDocument Icon,
    string Label,
    string? File,
    string? Meta,
    DesignToCodeStatusTone Tone,
    bool IsError);

/// <summary>
/// Retained zero-DOM-rebuild footer status engine for <see cref="DesignToCode"/>:
/// draws the 16 px tone-colored icon, Medium label, optional TextSecondary file name, and optional TextMuted
/// <c>· meta</c>, crossfading smoothly over 160 ms whenever the status changes.
/// </summary>
internal sealed class DesignToCodeStatusEngine
{
    private DesignToCodeStatusParts _current;
    private DesignToCodeStatusParts? _leaving;
    private bool _hasCurrent;
    private double _fade = 1.0;
    private bool _fading;

    private TextEngine? _engine;
    private uint _paletteStamp;
    private TextLayout? _labelLayout;
    private string? _cachedLabel;
    private uint _cachedLabelColor;
    private TextLayout? _fileLayout;
    private string? _cachedFile;
    private TextLayout? _metaLayout;
    private string? _cachedMeta;

    public DesignToCodeStatusParts Current => _current;
    public int PaintCount { get; private set; }
    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full && _fading;

    public bool Update(DesignToCodeStatusParts next, ArcMotionLevel level, bool animate)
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
        if (!_fading) return false;
        if (level != ArcMotionLevel.Full)
        {
            _fade = 1.0;
            _leaving = null;
            _fading = false;
            return true;
        }
        _fade = Math.Min(1.0, _fade + dt / DesignToCodeToken.StatusSwapSeconds);
        if (_fade >= 1.0)
        {
            _fade = 1.0;
            _leaving = null;
            _fading = false;
        }
        return true;
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens, DesignToCodeIconCache icons)
    {
        PaintCount++;
        if (!_hasCurrent || contentBox.Width <= 1f || contentBox.Height <= 1f) return;

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);
        dc.ClipRect(new Rect(0f, 0f, contentBox.Width, contentBox.Height));

        double p = DesignToCodeToken.StandardEase(_fade);
        if (_fading && _leaving is { } leave)
        {
            float a = DesignToCodeToken.OutgoingAlpha(_fade);
            if (a > 0.004f)
            {
                DrawParts(dc, contentBox.Width, contentBox.Height, engine, tokens, icons, leave, a, useCache: false);
            }
        }
        float curAlpha = _fading ? (float)p : 1f;
        if (curAlpha > 0.004f)
        {
            DrawParts(dc, contentBox.Width, contentBox.Height, engine, tokens, icons, _current, curAlpha, useCache: true);
        }

        dc.Restore();
    }

    private void DrawParts(
        DrawingContext dc,
        float w,
        float h,
        TextEngine engine,
        ArcDesignTokens tokens,
        DesignToCodeIconCache icons,
        DesignToCodeStatusParts parts,
        float alpha,
        bool useCache)
    {
        Color iconColor = parts.Tone switch
        {
            DesignToCodeStatusTone.Accent => tokens.Accent,
            DesignToCodeStatusTone.Success => tokens.Success,
            DesignToCodeStatusTone.Danger => tokens.Danger,
            _ => tokens.TextMuted,
        };
        Color labelColor = parts.IsError ? tokens.Danger : tokens.Foreground;

        const float iconSize = 16f;
        const float gap = 6f;
        float x = 0f;

        icons.Draw(
            dc,
            parts.Icon,
            new Rect(x, (h - iconSize) * 0.5f, iconSize, iconSize),
            ArcSpecialAiParts.WithAlpha(iconColor, iconColor.A * alpha));
        x += iconSize + gap;

        float rem = MathF.Max(0f, w - x);
        if (rem <= 2f) return;

        uint stamp = DesignToCodeToken.PackRgba(tokens.TextSecondary) ^ (DesignToCodeToken.PackRgba(tokens.TextMuted) * 16777619u);
        if (!ReferenceEquals(_engine, engine) || _paletteStamp != stamp)
        {
            _engine = engine;
            _paletteStamp = stamp;
            _labelLayout = null;
            _fileLayout = null;
            _metaLayout = null;
        }

        var labelLayout = GetOrCreateLabel(engine, parts.Label, labelColor, rem, useCache);
        PaintLayoutAlpha(dc, labelLayout, x, (h - labelLayout.Height) * 0.5f, alpha);
        x += MathF.Min(rem, labelLayout.Width) + gap;

        if (!string.IsNullOrEmpty(parts.File) && x < w - 12f)
        {
            float fileRem = w - x;
            var fileLayout = GetOrCreateFile(engine, parts.File!, tokens.TextSecondary, fileRem, useCache);
            PaintLayoutAlpha(dc, fileLayout, x, (h - fileLayout.Height) * 0.5f, alpha);
            x += MathF.Min(fileRem, fileLayout.Width) + gap;
        }

        if (!string.IsNullOrEmpty(parts.Meta) && x < w - 12f)
        {
            float metaRem = w - x;
            string metaText = "· " + parts.Meta;
            var metaLayout = GetOrCreateMeta(engine, metaText, tokens.TextMuted, metaRem, useCache);
            PaintLayoutAlpha(dc, metaLayout, x, (h - metaLayout.Height) * 0.5f, alpha);
        }
    }

    private TextLayout GetOrCreateLabel(TextEngine engine, string text, Color color, float maxW, bool useCache)
    {
        uint ck = DesignToCodeToken.PackRgba(color);
        if (useCache && _labelLayout is not null && string.Equals(_cachedLabel, text, StringComparison.Ordinal) && _cachedLabelColor == ck)
        {
            if (_labelLayout.Width <= maxW + 0.5f) return _labelLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = DesignToCodeToken.UiFonts,
            FontSize = 13f,
            FontWeight = FontWeight.Medium,
            Color = color,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis, WhiteSpace = WhiteSpace.NoWrap };
        var layout = engine.CreateLayout(text, para, maxW);
        if (useCache)
        {
            _labelLayout = layout;
            _cachedLabel = text;
            _cachedLabelColor = ck;
        }
        return layout;
    }

    private TextLayout GetOrCreateFile(TextEngine engine, string text, Color color, float maxW, bool useCache)
    {
        if (useCache && _fileLayout is not null && string.Equals(_cachedFile, text, StringComparison.Ordinal) && _fileLayout.Width <= maxW + 0.5f)
        {
            return _fileLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = DesignToCodeToken.UiFonts,
            FontSize = 13f,
            FontWeight = FontWeight.Normal,
            Color = color,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis, WhiteSpace = WhiteSpace.NoWrap };
        var layout = engine.CreateLayout(text, para, maxW);
        if (useCache)
        {
            _fileLayout = layout;
            _cachedFile = text;
        }
        return layout;
    }

    private TextLayout GetOrCreateMeta(TextEngine engine, string text, Color color, float maxW, bool useCache)
    {
        if (useCache && _metaLayout is not null && string.Equals(_cachedMeta, text, StringComparison.Ordinal) && _metaLayout.Width <= maxW + 0.5f)
        {
            return _metaLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = DesignToCodeToken.UiFonts,
            FontSize = 13f,
            FontWeight = FontWeight.Normal,
            Color = color,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis, WhiteSpace = WhiteSpace.NoWrap };
        var layout = engine.CreateLayout(text, para, maxW);
        if (useCache)
        {
            _metaLayout = layout;
            _cachedMeta = text;
        }
        return layout;
    }

    private static void PaintLayoutAlpha(DrawingContext dc, TextLayout layout, float x, float y, float alpha)
    {
        if (alpha >= 0.995f)
        {
            layout.Paint(dc, new Point(x, y));
            return;
        }
        dc.PushLayer(new LayerOptions(Math.Clamp(alpha, 0f, 1f)));
        layout.Paint(dc, new Point(x, y));
        dc.PopLayer();
    }
}

/// <summary>
/// Retained 16×16 Copy → Check spring morph engine for <see cref="DesignToCode"/>'s copy code button
/// (1.9 s confirmation hold, Quick spring swap, zero DOM rebuilds, zero per-button timers).
/// </summary>
internal sealed class DesignToCodeCopyEngine
{
    private ToolCallSpringScalar _swap;
    private bool _copied;
    private double _holdRemaining;
    private bool _initialized;

    public bool IsCopied => _copied;
    public double Progress => _swap.Value;

    public bool IsAnimating(ArcMotionLevel level)
        => _holdRemaining > 0.0 || (level == ArcMotionLevel.Full && _swap.IsAnimating);

    public void TriggerCopied(ArcMotionLevel level)
    {
        if (!_initialized)
        {
            _initialized = true;
            _swap.Jump(0.0);
        }
        _copied = true;
        _holdRemaining = DesignToCodeToken.CopyHoldSeconds;
        _swap.AnimateTo(1.0, DesignToCodeToken.QuickSpring, animate: level == ArcMotionLevel.Full);
    }

    public void Reset()
    {
        _initialized = true;
        _copied = false;
        _holdRemaining = 0.0;
        _swap.Jump(0.0);
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        if (_holdRemaining > 0.0)
        {
            _holdRemaining -= dt;
            if (_holdRemaining <= 0.0)
            {
                _holdRemaining = 0.0;
                _copied = false;
                _swap.AnimateTo(0.0, DesignToCodeToken.QuickSpring, animate: level == ArcMotionLevel.Full);
                dirty = true;
            }
        }
        if (level != ArcMotionLevel.Full)
        {
            if (_swap.IsAnimating)
            {
                _swap.Jump(_swap.Target);
                dirty = true;
            }
        }
        else if (_swap.Step(dt))
        {
            dirty = true;
        }
        return dirty;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, bool hovered, bool disabled, DesignToCodeIconCache icons)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f) return;
        double p = _swap.Value;
        double q = Math.Clamp(p, 0.0, 1.0);
        float copyAlpha = (float)Math.Clamp(1.0 - q * 3.0, 0.0, 1.0);
        float checkAlpha = (float)Math.Clamp(q * 2.0, 0.0, 1.0);
        float checkScale = (float)(0.85 + 0.15 * Math.Clamp(p, 0.0, 1.05));

        const float size = 16f;
        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        float dim = disabled ? 0.4f : 1f;

        if (copyAlpha > 0.002f)
        {
            Color baseColor = hovered && !disabled ? tokens.Foreground : tokens.TextSecondary;
            icons.Draw(dc, ArcIcons.Copy, new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size), ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * copyAlpha * dim));
        }

        if (checkAlpha > 0.002f)
        {
            Color ok = tokens.Success;
            dc.Save();
            dc.Translate(cx, cy);
            if (MathF.Abs(checkScale - 1f) > 0.002f)
            {
                dc.Transform(Matrix3x2.CreateScale(checkScale, checkScale));
            }
            icons.Draw(dc, ArcIcons.Check, new Rect(-size * 0.5f, -size * 0.5f, size, size), ArcSpecialAiParts.WithAlpha(ok, ok.A * checkAlpha));
            dc.Restore();
        }
    }
}

/// <summary>
/// Retained main action button label engine (<c>"Generate code"</c> / <c>"Stop"</c> / <c>"Regenerate"</c> / <c>"Try again"</c>)
/// with Quick-spring width tracking and smooth crossfade — enables zero DOM rebuilds across all phase transitions.
/// </summary>
internal sealed class DesignToCodeMainLabelEngine
{
    private string _label = string.Empty;
    private string? _leaving;
    private double _fade = 1.0;
    private bool _fading;
    private bool _isSecondary;
    private ToolCallSpringScalar _widthSpring;
    private bool _widthInitialized;

    private TextEngine? _engine;
    private TextLayout? _layout;
    private string? _cachedText;
    private uint _cachedColor;

    public string Label => _label;
    public bool IsSecondary => _isSecondary;
    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full && (_fading || _widthSpring.IsAnimating);

    public bool Update(string label, bool isSecondary, ArcMotionLevel level, bool animate)
    {
        bool changed = !string.Equals(_label, label, StringComparison.Ordinal) || _isSecondary != isSecondary;
        if (!changed) return false;

        if (!string.IsNullOrEmpty(_label) && !string.Equals(_label, label, StringComparison.Ordinal) && animate && level == ArcMotionLevel.Full)
        {
            _leaving = _label;
            _fade = 0.0;
            _fading = true;
        }
        else
        {
            _leaving = null;
            _fade = 1.0;
            _fading = false;
        }
        // A reset has no active animation loop. Measure the new text at its
        // final width immediately instead of leaving it at the last label width.
        if (!animate || level != ArcMotionLevel.Full) _widthInitialized = false;
        _label = label;
        _isSecondary = isSecondary;
        _layout = null;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        if (_fading)
        {
            if (level != ArcMotionLevel.Full)
            {
                _fade = 1.0;
                _leaving = null;
                _fading = false;
                dirty = true;
            }
            else
            {
                _fade = Math.Min(1.0, _fade + dt / DesignToCodeToken.StatusSwapSeconds);
                if (_fade >= 1.0)
                {
                    _fade = 1.0;
                    _leaving = null;
                    _fading = false;
                }
                dirty = true;
            }
        }
        if (level != ArcMotionLevel.Full)
        {
            if (_widthSpring.IsAnimating)
            {
                _widthSpring.Jump(_widthSpring.Target);
                dirty = true;
            }
        }
        else if (_widthSpring.Step(dt, restDelta: 0.25, restVelocity: 0.5))
        {
            dirty = true;
        }
        return dirty;
    }

    public Size Measure(TextEngine engine, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        Color color = _isSecondary ? tokens.Foreground : tokens.AccentForeground;
        var layout = EnsureLayout(engine, _label, color);
        double targetW = MathF.Ceiling(layout.Width);
        if (!_widthInitialized)
        {
            _widthInitialized = true;
            _widthSpring.Jump(targetW);
        }
        else
        {
            _widthSpring.AnimateTo(targetW, DesignToCodeToken.QuickSpring, animate: level == ArcMotionLevel.Full, restDelta: 0.25);
        }
        float w = (float)Math.Max(1.0, _widthSpring.Value);
        return new Size(w, 20f);
    }

    public void Paint(DrawingContext dc, Size bounds, TextEngine engine, ArcDesignTokens tokens)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f) return;
        Color color = _isSecondary ? tokens.Foreground : tokens.AccentForeground;
        var layout = EnsureLayout(engine, _label, color);
        float x = (bounds.Width - layout.Width) * 0.5f;
        float y = (bounds.Height - layout.Height) * 0.5f;
        double p = DesignToCodeToken.StandardEase(_fade);

        if (_fading && !string.IsNullOrEmpty(_leaving))
        {
            float la = DesignToCodeToken.OutgoingAlpha(_fade);
            if (la > 0.004f)
            {
                var leaveLayout = CreateLayout(engine, _leaving!, color);
                dc.PushLayer(new LayerOptions(la));
                leaveLayout.Paint(dc, new Point((bounds.Width - leaveLayout.Width) * 0.5f, (bounds.Height - leaveLayout.Height) * 0.5f));
                dc.PopLayer();
            }
        }

        float ea = _fading ? (float)p : 1f;
        if (ea >= 0.995f)
        {
            layout.Paint(dc, new Point(x, y));
        }
        else if (ea > 0.004f)
        {
            dc.PushLayer(new LayerOptions(ea));
            layout.Paint(dc, new Point(x, y));
            dc.PopLayer();
        }
    }

    private TextLayout EnsureLayout(TextEngine engine, string text, Color color)
    {
        uint ck = DesignToCodeToken.PackRgba(color);
        if (_layout is not null && ReferenceEquals(_engine, engine) && string.Equals(_cachedText, text, StringComparison.Ordinal) && _cachedColor == ck)
        {
            return _layout;
        }
        _engine = engine;
        _cachedText = text;
        _cachedColor = ck;
        _layout = CreateLayout(engine, text, color);
        return _layout;
    }

    private static TextLayout CreateLayout(TextEngine engine, string text, Color color)
    {
        var style = new TextStyle
        {
            FontFamilies = DesignToCodeToken.UiFonts,
            FontSize = 13f,
            FontWeight = FontWeight.Medium,
            Color = color,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1, WhiteSpace = WhiteSpace.NoWrap }, float.PositiveInfinity);
    }
}
