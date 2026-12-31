using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Css;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained backdrop engine for <see cref="ReasoningBlock"/> head row:
/// paints a 60% <c>SurfaceMuted</c> hover wash fading over 160 ms in Full motion with 0 DOM rebuilds.
/// </summary>
internal sealed class ReasoningBackdropEngine
{
    private double _hover;
    private double _hoverTarget;
    private float _headHeight = ReasoningBlockTokens.HeadHeight;

    public float HeadHeight
    {
        get => _headHeight;
        set => _headHeight = MathF.Max(0f, value);
    }

    public double HoverStrength => _hover;

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && Math.Abs(_hover - _hoverTarget) > 0.002;

    public bool SetHovered(bool hovered, ArcMotionLevel level)
    {
        double next = hovered ? 1.0 : 0.0;
        if (Math.Abs(_hoverTarget - next) < 0.001) return false;
        _hoverTarget = next;
        if (level != ArcMotionLevel.Full)
        {
            _hover = next;
        }
        return true;
    }

    public void Snap() => _hover = _hoverTarget;

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            bool changed = Math.Abs(_hover - _hoverTarget) > 0.002;
            Snap();
            return changed;
        }
        if (Math.Abs(_hover - _hoverTarget) <= 0.002)
        {
            return false;
        }
        double step = dt / ReasoningBlockTokens.HoverFadeSec;
        _hover = _hoverTarget > _hover
            ? Math.Min(_hoverTarget, _hover + step)
            : Math.Max(_hoverTarget, _hover - step);
        return true;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, ReasoningBlockVariant variant)
    {
        if (_hover <= 0.002 || bounds.Width <= 1f || bounds.Height <= 1f || _headHeight <= 1f)
        {
            return;
        }
        float hh = MathF.Min(bounds.Height, _headHeight);
        Color fill = ArcSpecialAiParts.WithAlpha(
            tokens.SurfaceMuted,
            tokens.SurfaceMuted.A * ReasoningBlockTokens.HoverOpacity * (float)_hover);
        if (variant == ReasoningBlockVariant.Plain)
        {
            dc.FillRoundRect(new RoundRect(new Rect(0f, 0f, bounds.Width, hh), 8f), fill);
        }
        else
        {
            dc.FillRect(new Rect(0f, 0f, bounds.Width, hh), fill);
        }
    }
}

/// <summary>
/// Retained 18×18 head mark engine (<c>Sparkles</c> in <c>Accent</c>, switching to <c>CircleAlert</c> in <c>Danger</c>
/// on Error) with smooth 240 ms OKLab color transition in Full motion. Zero DOM rebuilds.
/// </summary>
internal sealed class ReasoningMarkEngine
{
    private SvgDocument _icon = ArcIcons.Sparkles;
    private bool _isError;
    private double _errorMix;
    private double _errorTarget;
    private bool _initialized;

    public bool IsError => _isError;
    public double ErrorMix => _errorMix;

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && Math.Abs(_errorMix - _errorTarget) > 0.002;

    public bool Configure(SvgDocument? customMark, bool isError, ArcMotionLevel level, bool animate)
    {
        SvgDocument nextIcon = isError ? ArcIcons.CircleAlert : (customMark ?? ArcIcons.Sparkles);
        double nextTarget = isError ? 1.0 : 0.0;
        bool changed = !ReferenceEquals(_icon, nextIcon) || _isError != isError || !_initialized;
        _icon = nextIcon;
        _isError = isError;

        if (!_initialized || !animate || level != ArcMotionLevel.Full)
        {
            _initialized = true;
            _errorTarget = nextTarget;
            _errorMix = nextTarget;
            return changed;
        }

        _errorTarget = nextTarget;
        return changed;
    }

    public void Snap() => _errorMix = _errorTarget;

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            bool changed = Math.Abs(_errorMix - _errorTarget) > 0.002;
            Snap();
            return changed;
        }
        if (Math.Abs(_errorMix - _errorTarget) <= 0.002)
        {
            return false;
        }
        double step = dt / ReasoningBlockTokens.MarkColorSec;
        _errorMix = _errorTarget > _errorMix
            ? Math.Min(_errorTarget, _errorMix + step)
            : Math.Max(_errorTarget, _errorMix - step);
        return true;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, Color? customColor, ToolCallIconCache icons)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f) return;
        Color normal = customColor ?? tokens.Accent;
        Color color = _errorMix <= 0.001
            ? normal
            : _errorMix >= 0.999
                ? tokens.Danger
                : Oklch.MixOklab(normal, tokens.Danger, _errorMix);

        float sz = MathF.Min(bounds.Width, bounds.Height);
        float x = (bounds.Width - sz) * 0.5f;
        float y = (bounds.Height - sz) * 0.5f;
        icons.Draw(dc, _icon, new Rect(x, y, sz, sz), color);
    }
}

/// <summary>
/// Retained tabular time phrase engine (<c>"for 7s"</c>, <c>"for 1m 5s"</c>, <c>"after 4s"</c>)
/// matching <c>TKCode.Arc.ReasoningBlock</c> <c>PART_Time</c>: 14/20, letter-spacing −0.14, <c>Foreground</c>.
/// Updates directly on the retained surface with 0 DOM rebuilds as live seconds increment.
/// </summary>
internal sealed class ReasoningTimeEngine
{
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private string _text = string.Empty;
    private TextEngine? _engine;
    private string? _cachedText;
    private TextLayout? _layout;
    private float _cachedFontSize = -1f;
    private float _cachedLineHeight = -1f;

    public float FontSize { get; set; } = ReasoningBlockTokens.LabelFontSize;
    public float LineHeight { get; set; } = ReasoningBlockTokens.LabelLineHeight;

    private Color _cachedColor;
    private bool _hasPaint;
    private Paint _paint;

    public string Text => _text;

    public bool Configure(string text)
    {
        text ??= string.Empty;
        if (string.Equals(_text, text, StringComparison.Ordinal))
        {
            return false;
        }
        _text = text;
        return true;
    }

    public Size Measure(TextEngine engine)
    {
        float lh = LineHeight > 0f ? LineHeight : FontSize * 1.4f;
        if (string.IsNullOrEmpty(_text))
        {
            return new Size(0f, lh);
        }
        var layout = EnsureLayout(engine, _text);
        return new Size(MathF.Ceiling(layout.Width), lh);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens)
    {
        if (string.IsNullOrEmpty(_text) || bounds.Width <= 0.5f || bounds.Height <= 0.5f)
        {
            return;
        }
        var layout = EnsureLayout(engine, _text);
        if (!_hasPaint || !_cachedColor.Equals(tokens.TextMuted))
        {
            _hasPaint = true;
            _cachedColor = tokens.TextMuted;
            _paint = new Paint(tokens.TextMuted);
        }
        float y = (bounds.Height - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(0f, y), _paint);
    }

    private TextLayout EnsureLayout(TextEngine engine, string text)
    {
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && string.Equals(_cachedText, text, StringComparison.Ordinal)
            && MathF.Abs(_cachedFontSize - FontSize) < 0.05f
            && MathF.Abs(_cachedLineHeight - LineHeight) < 0.05f)
        {
            return _layout;
        }
        var style = new TextStyle
        {
            FontFamilies = ToolCallTokens.UiFonts,
            FontSize = FontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
            LetterSpacing = ReasoningBlockTokens.LabelLetterSpacing,
            LineHeight = new LineHeight(new PixelLineHeight(LineHeight > 0f ? LineHeight : FontSize * 1.4f)),
            Features = s_tabular,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        _layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        _engine = engine;
        _cachedText = text;
        _cachedFontSize = FontSize;
        _cachedLineHeight = LineHeight;
        return _layout;
    }
}

/// <summary>
/// 1:1 spring-height + fade drawer controller modeled on <c>TKCode.Arc.AiHeightBox</c>:
/// critically damped <see cref="ReasoningBlockTokens.SettleSpring"/> (0.26 s, bounce 0) height progress
/// paired with independent fade-in (160 ms) and fade-out (120 ms preview / 160 ms body) tweens.
/// Drives imperative <c>max-height</c>/<c>opacity</c>/<c>display</c> overrides with 0 per-frame DOM rebuilds.
/// </summary>
internal sealed class ReasoningHeightEngine
{
    private ToolCallSpringScalar _height;
    private double _opacity;
    private double _fadeFrom;
    private double _fadeTarget;
    private double _fadeElapsed;
    private double _fadeDuration;
    private bool _fading;
    private bool _expanded;
    private bool _initialized;

    public double FadeInSec { get; set; } = ReasoningBlockTokens.FadeInSec;
    public double FadeOutSec { get; set; } = ReasoningBlockTokens.BodyFadeOutSec;

    public bool IsExpanded => _expanded;
    public double Progress => Math.Clamp(_height.Value, 0.0, 1.0);
    public double Opacity => Math.Clamp(_opacity, 0.0, 1.0);
    public bool IsVisible => _expanded || _height.Value > 0.005 || _opacity > 0.005;

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && (_height.IsAnimating || _fading);

    public bool SetExpanded(bool expanded, ArcMotionLevel level, bool animate)
    {
        if (!_initialized)
        {
            _initialized = true;
            _expanded = expanded;
            double v = expanded ? 1.0 : 0.0;
            _height.Jump(v);
            _opacity = v;
            _fadeTarget = v;
            _fading = false;
            return true;
        }
        if (_expanded == expanded)
        {
            return false;
        }
        _expanded = expanded;
        double target = expanded ? 1.0 : 0.0;
        bool anim = animate && level == ArcMotionLevel.Full;
        _height.AnimateTo(target, ReasoningBlockTokens.SettleSpring, anim, restDelta: 0.003);

        if (!anim)
        {
            _opacity = target;
            _fadeTarget = target;
            _fading = false;
        }
        else
        {
            double dur = expanded ? FadeInSec : FadeOutSec;
            if (dur <= 0.0001)
            {
                _opacity = target;
                _fadeTarget = target;
                _fading = false;
            }
            else
            {
                _fadeFrom = _opacity;
                _fadeTarget = target;
                _fadeElapsed = 0.0;
                _fadeDuration = dur;
                _fading = true;
            }
        }
        return true;
    }

    public void Snap()
    {
        double target = _expanded ? 1.0 : 0.0;
        _height.Jump(target);
        _opacity = target;
        _fadeTarget = target;
        _fading = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (_height.IsAnimating || _fading)
            {
                Snap();
                return true;
            }
            return false;
        }

        bool dirty = _height.Step(dt, restDelta: 0.003, restVelocity: 0.01);
        if (_fading)
        {
            _fadeElapsed += dt;
            double p = Math.Clamp(_fadeElapsed / _fadeDuration, 0.0, 1.0);
            double eased = ToolCallTokens.StandardEase(p);
            _opacity = _fadeFrom + (_fadeTarget - _fadeFrom) * eased;
            if (p >= 1.0)
            {
                _opacity = _fadeTarget;
                _fading = false;
            }
            dirty = true;
        }
        return dirty;
    }
}

/// <summary>
/// Retained 2-line streaming preview engine (1:1 port of <c>TKCode.Arc.ReasoningBlock</c> <c>PART_Preview</c>):
/// <list type="bullet">
///   <item>Fixed 40 px (<c>2 × 20 px</c>) height clipped box, bottom-aligned <c>13/20 TextMuted</c> wrapped text.</item>
///   <item>Exact line-wrap upward glide: when wrapped height increases (<c>grew &gt; 0.5 px</c>), jumps offset down by <c>grew</c> and glides to 0 on the 0.24 s bounce-free <see cref="ReasoningBlockTokens.GlideSpring"/>.</item>
///   <item>Smooth 140 ms ease-out per-chunk fade-in for newly streamed words in Full motion.</item>
/// </list>
/// Zero per-frame DOM rebuilds.
/// </summary>
internal sealed class ReasoningPreviewEngine
{
    private struct FadeChunk
    {
        public int Start;
        public int End;
        public double Elapsed;
    }

    private readonly List<FadeChunk> _chunks = new(6);
    private ToolCallSpringScalar _glide;
    private string _text = string.Empty;
    private float _prevMeasuredHeight;
    private float _lastWidth = float.NaN;
    private TextEngine? _engine;
    private TextLayout? _cachedSolid;
    private string? _cachedSolidText;
    private float _cachedSolidWidth = float.NaN;
    private float _cachedFontSize = -1f;
    private float _cachedLineHeight = -1f;
    private uint _paletteStamp;

    public float FontSize { get; set; } = ReasoningBlockTokens.PreviewFontSize;
    public float LineHeight { get; set; } = ReasoningBlockTokens.PreviewLineHeight;

    public string Text => _text;
    private const double SwapSeconds = .16;
    private TextLayout? _outgoing;
    private double _swap;
    public bool AlignTop { get; set; }
    public double GlideOffset => _glide.Value;
    public int ActiveChunkCount => _chunks.Count;

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && (_glide.IsAnimating || _chunks.Count > 0 || _outgoing is not null);

    public bool Configure(string latestTail, ArcMotionLevel level, bool animate)
    {
        latestTail ??= string.Empty;
        if (string.Equals(_text, latestTail, StringComparison.Ordinal))
        {
            return false;
        }

        string prev = _text;
        if (AlignTop && animate && level == ArcMotionLevel.Full && latestTail.Length > 0
            && !latestTail.StartsWith(prev, StringComparison.Ordinal))
        {
            _outgoing = _cachedSolid;
            _swap = 0;
            _chunks.Clear();
        }
        else if (latestTail.Length == 0 || !animate || level != ArcMotionLevel.Full)
        {
            _outgoing = null;
        }
        _text = latestTail;
        _cachedSolid = null;

        if (string.IsNullOrEmpty(latestTail))
        {
            _chunks.Clear();
            _prevMeasuredHeight = 0f;
            _glide.Jump(0.0);
            return true;
        }

        if (animate && level == ArcMotionLevel.Full && prev.Length > 0)
        {
            int newStart = -1;
            if (latestTail.Length > prev.Length && latestTail.StartsWith(prev, StringComparison.Ordinal))
            {
                newStart = prev.Length;
            }
            else if (latestTail.StartsWith('…') && latestTail.Length > 2)
            {
                // Tail window slid forward: locate the newest trailing words after the last matching anchor
                int tailProbeLen = Math.Min(18, Math.Max(4, prev.Length / 4));
                ReadOnlySpan<char> probe = prev.AsSpan(prev.Length - tailProbeLen, tailProbeLen);
                int idx = latestTail.AsSpan().LastIndexOf(probe);
                if (idx >= 0)
                {
                    int endOfOld = idx + tailProbeLen;
                    if (endOfOld < latestTail.Length)
                    {
                        newStart = endOfOld;
                    }
                    _chunks.Clear();
                }
            }

            if (newStart >= 0 && newStart < latestTail.Length)
            {
                if (_chunks.Count >= 4)
                {
                    _chunks.RemoveAt(0);
                }
                _chunks.Add(new FadeChunk
                {
                    Start = newStart,
                    End = latestTail.Length,
                    Elapsed = 0.0,
                });
            }
        }
        else
        {
            _chunks.Clear();
            if (!animate || level != ArcMotionLevel.Full)
            {
                _glide.Jump(0.0);
            }
        }

        return true;
    }

    public void InvalidateTheme() => _paletteStamp = 0;

    public void Snap()
    {
        _chunks.Clear();
        _outgoing = null;
        _glide.Jump(0.0);
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (_glide.IsAnimating || _chunks.Count > 0 || _outgoing is not null)
            {
                Snap();
                return true;
            }
            return false;
        }

        bool dirty = _glide.Step(dt, restDelta: 0.1, restVelocity: 0.5);
        if (_outgoing is not null)
        {
            _swap += dt;
            if (_swap >= SwapSeconds) _outgoing = null;
            dirty = true;
        }
        for (int i = _chunks.Count - 1; i >= 0; i--)
        {
            var c = _chunks[i];
            c.Elapsed += dt;
            if (c.Elapsed >= ReasoningBlockTokens.ChunkFadeSec)
            {
                _chunks.RemoveAt(i);
            }
            else
            {
                _chunks[i] = c;
            }
            dirty = true;
        }
        return dirty;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) ? MathF.Max(0f, availableWidth) : 480f;
        float lh = LineHeight > 0f ? LineHeight : ReasoningBlockTokens.PreviewLineHeight;
        return new Size(w, ReasoningBlockTokens.PreviewMaxLines * lh);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        if (string.IsNullOrEmpty(_text) || bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        float wrapWidth = MathF.Max(8f, MathF.Floor(bounds.Width));
        if (!float.IsNaN(_lastWidth) && MathF.Abs(_lastWidth - wrapWidth) > 0.75f)
        {
            // Width change rewraps text without spurious upward glide
            _prevMeasuredHeight = 0f;
            _glide.Jump(0.0);
        }
        _lastWidth = wrapWidth;

        TextLayout layout = BuildLayout(engine, wrapWidth, tokens, level);
        float measuredH = layout.Height;

        if (_prevMeasuredHeight > 0.5f)
        {
            float grew = measuredH - _prevMeasuredHeight;
            if (!AlignTop && grew > 0.5f && level == ArcMotionLevel.Full)
            {
                double startY = Math.Max(0.0, _glide.Value) + grew;
                _glide.Jump(startY);
                _glide.AnimateTo(0.0, ReasoningBlockTokens.GlideSpring, animate: true, restDelta: 0.1);
            }
        }
        _prevMeasuredHeight = measuredH;

        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, bounds.Width, bounds.Height));
        // VerticalAlignment="Bottom" inside the 40px 2-line clip + upward glide transform
        float y = (AlignTop ? MathF.Min(0f, bounds.Height - measuredH) : bounds.Height - measuredH) + (float)_glide.Value;
        if (_outgoing is { } previous && level == ArcMotionLevel.Full)
        {
            float t = (float)Math.Clamp(_swap / SwapSeconds, 0, 1);
            dc.PushLayer(new LayerOptions(1f - t));
            previous.Paint(dc, new Point(0, -3 * t));
            dc.PopLayer();
            dc.PushLayer(new LayerOptions(t));
            layout.Paint(dc, new Point(0, y + 3 * (1 - t)));
            dc.PopLayer();
        }
        else
        {
            layout.Paint(dc, new Point(0f, y));
        }
        dc.Restore();
    }

    private TextLayout BuildLayout(TextEngine engine, float wrapWidth, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        uint stamp = ToolCallTokens.PackRgba(tokens.TextMuted);
        bool hasActiveChunks = level == ArcMotionLevel.Full && _chunks.Count > 0;

        if (!hasActiveChunks
            && _cachedSolid is not null
            && ReferenceEquals(_engine, engine)
            && string.Equals(_cachedSolidText, _text, StringComparison.Ordinal)
            && MathF.Abs(_cachedSolidWidth - wrapWidth) <= 0.75f
            && MathF.Abs(_cachedFontSize - FontSize) < 0.05f
            && MathF.Abs(_cachedLineHeight - LineHeight) < 0.05f
            && _paletteStamp == stamp)
        {
            return _cachedSolid;
        }

        float lh = LineHeight > 0f ? LineHeight : ReasoningBlockTokens.PreviewLineHeight;
        var baseStyle = new TextStyle
        {
            FontFamilies = ToolCallTokens.UiFonts,
            FontSize = FontSize,
            FontWeight = FontWeight.Normal,
            Color = tokens.TextMuted,
            LineHeight = new LineHeight(new PixelLineHeight(lh)),
        };
        var paraStyle = new ParagraphStyle
        {
            TextStyle = baseStyle,
            WhiteSpace = WhiteSpace.Normal,
        };

        if (!hasActiveChunks)
        {
            var solid = engine.CreateLayout(_text, paraStyle, wrapWidth);
            _engine = engine;
            _cachedSolid = solid;
            _cachedSolidText = _text;
            _cachedSolidWidth = wrapWidth;
            _cachedFontSize = FontSize;
            _cachedLineHeight = LineHeight;
            _paletteStamp = stamp;
            return solid;
        }

        var pb = engine.CreateParagraphBuilder(paraStyle);
        int cursor = 0;
        for (int i = 0; i < _chunks.Count; i++)
        {
            var c = _chunks[i];
            int start = Math.Clamp(c.Start, cursor, _text.Length);
            int end = Math.Clamp(c.End, start, _text.Length);
            if (start > cursor)
            {
                pb.PushStyle(baseStyle);
                pb.AddText(_text.Substring(cursor, start - cursor));
                pb.Pop();
            }
            if (end > start)
            {
                double p = Math.Clamp(c.Elapsed / ReasoningBlockTokens.ChunkFadeSec, 0.0, 1.0);
                float a = (float)ToolCallTokens.EaseOut(p);
                var fadedStyle = new TextStyle
                {
                    FontFamilies = baseStyle.FontFamilies,
                    FontSize = baseStyle.FontSize,
                    FontWeight = baseStyle.FontWeight,
                    Color = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * a),
                    LineHeight = baseStyle.LineHeight,
                };
                pb.PushStyle(fadedStyle);
                pb.AddText(_text.Substring(start, end - start));
                pb.Pop();
            }
            cursor = end;
        }
        if (cursor < _text.Length)
        {
            pb.PushStyle(baseStyle);
            pb.AddText(_text.Substring(cursor));
            pb.Pop();
        }
        var para = pb.Build();
        para.Layout(wrapWidth);
        return para;
    }
}

/// <summary>
/// Retained vertical-rail reasoning steps renderer (1:1 port of <c>TKCode.Arc.ReasoningStepView</c> list):
/// <list type="bullet">
///   <item>16 px rail column with 1 px <c>Border</c> hairline (first step starts at dot center 10.5 px, last step ends at 10.5 px, single step draws no line) and 7 px hollow dot (<c>Surface</c> fill, 1.5 px <c>BorderStrong</c> stroke).</item>
///   <item>13/20 Medium <c>Foreground</c> heading + 13/20 Normal <c>TextSecondary</c> wrapped paragraphs honoring blank-line breaks.</item>
///   <item>Smooth 160 ms per-step arrival fade-in and 140 ms per-chunk streaming fade-in in Full motion — 0 DOM rebuilds across 150+ streaming frames!</item>
/// </list>
/// </summary>
internal sealed class ReasoningStepsEngine
{
    private struct ChunkFade
    {
        public int Start;
        public int End;
        public double Elapsed;
    }

    private sealed class StepSlot
    {
        public string? Heading;
        public string Text = string.Empty;
        public double Opacity = 1.0;
        public double FadeElapsed = ReasoningBlockTokens.StepFadeSec;
        public bool Fading;
        public readonly List<ChunkFade> Chunks = new(4);

        // Cached layouts & metrics
        public TextLayout? HeadingLayout;
        public TextLayout? BodyLayout;
        public float LayoutWidth = float.NaN;
        public float TopY;
        public float Height;
    }

    private static readonly Stroke s_dotStroke = new(ReasoningBlockTokens.DotStrokeWidth, StrokeCap.Round, StrokeJoin.Round);

    private readonly List<StepSlot> _slots = new(6);
    private ReasoningStatus? _stepStatus;
    private double _pulse;
    private TextEngine? _engine;
    private uint _paletteStamp;
    private float _measuredWidth = float.NaN;
    private float _cachedFontSize = -1f;
    private float _cachedLineHeight = -1f;
    private float _totalHeight;

    public float FontSize { get; set; } = ReasoningBlockTokens.StepFontSize;
    public float LineHeight { get; set; } = ReasoningBlockTokens.StepTextLineHeight;

    public int StepCount => _slots.Count;
    public float NaturalHeight => _totalHeight;

    public (bool IsFirst, bool IsLast) GetStepPosition(int index)
    {
        if (index < 0 || index >= _slots.Count) return (false, false);
        return (index == 0, index == _slots.Count - 1);
    }

    public string? GetStepHeading(int index)
        => index >= 0 && index < _slots.Count ? _slots[index].Heading : null;

    public string GetStepText(int index)
        => index >= 0 && index < _slots.Count ? _slots[index].Text : string.Empty;

    public double GetStepOpacity(int index)
        => index >= 0 && index < _slots.Count ? _slots[index].Opacity : 0.0;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full) return false;
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Fading || _slots[i].Chunks.Count > 0) return true;
        }
        return false;
    }

    public bool SyncSteps(IReadOnlyList<ReasoningStep> steps, bool isExpanded, ArcMotionLevel level, bool animate, ReasoningStatus? status = null)
    {
        bool changed = _stepStatus != status;
        _stepStatus = status;
        if (changed) _pulse = 0;
        int count = steps.Count;

        // Check if existing slots form a compatible prefix (matching TKCode.Arc SyncStepViews)
        bool isPrefix = _slots.Count > 0 && _slots.Count <= count;
        if (isPrefix)
        {
            for (int i = 0; i < _slots.Count - 1; i++)
            {
                if (!string.Equals(_slots[i].Heading, steps[i].Heading, StringComparison.Ordinal)
                    || !string.Equals(_slots[i].Text, steps[i].Text ?? string.Empty, StringComparison.Ordinal))
                {
                    isPrefix = false;
                    break;
                }
            }
            if (isPrefix)
            {
                var lastSlot = _slots[^1];
                var candidate = steps[_slots.Count - 1];
                string candText = candidate.Text ?? string.Empty;
                bool sameHead = string.Equals(lastSlot.Heading, candidate.Heading, StringComparison.Ordinal);
                bool grows = candText.StartsWith(lastSlot.Text, StringComparison.Ordinal);
                if (!sameHead || !grows)
                {
                    isPrefix = false;
                }
            }
        }

        bool fadeNewSteps = animate && isPrefix && _slots.Count > 0 && isExpanded && level == ArcMotionLevel.Full;

        if (!isPrefix && (_slots.Count != count || count == 0))
        {
            _slots.Clear();
            changed = true;
        }
        else if (_slots.Count > count)
        {
            _slots.RemoveRange(count, _slots.Count - count);
            changed = true;
        }

        for (int i = 0; i < count; i++)
        {
            var src = steps[i];
            string nextText = src.Text ?? string.Empty;
            if (i == _slots.Count)
            {
                var slot = new StepSlot
                {
                    Heading = src.Heading,
                    Text = nextText,
                    Opacity = fadeNewSteps ? 0.0 : 1.0,
                    FadeElapsed = fadeNewSteps ? 0.0 : ReasoningBlockTokens.StepFadeSec,
                    Fading = fadeNewSteps,
                };
                _slots.Add(slot);
                changed = true;
            }
            else
            {
                var slot = _slots[i];
                if (!string.Equals(slot.Heading, src.Heading, StringComparison.Ordinal))
                {
                    slot.Heading = src.Heading;
                    slot.HeadingLayout = null;
                    changed = true;
                }
                if (!string.Equals(slot.Text, nextText, StringComparison.Ordinal))
                {
                    if (animate && isExpanded && level == ArcMotionLevel.Full
                        && nextText.Length > slot.Text.Length
                        && nextText.StartsWith(slot.Text, StringComparison.Ordinal))
                    {
                        if (slot.Chunks.Count >= 4)
                        {
                            slot.Chunks.RemoveAt(0);
                        }
                        slot.Chunks.Add(new ChunkFade
                        {
                            Start = slot.Text.Length,
                            End = nextText.Length,
                            Elapsed = 0.0,
                        });
                    }
                    else
                    {
                        slot.Chunks.Clear();
                    }
                    slot.Text = nextText;
                    slot.BodyLayout = null;
                    changed = true;
                }
            }
        }

        return changed;
    }

    public void InvalidateTheme() => _paletteStamp = 0;

    public void Snap()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            s.Opacity = 1.0;
            s.Fading = false;
            s.Chunks.Clear();
            s.BodyLayout = null;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (IsAnimating(ArcMotionLevel.Full))
            {
                Snap();
                return true;
            }
            return false;
        }

        bool dirty = _stepStatus == ReasoningStatus.Thinking && _slots.Count > 0;
        if (dirty) _pulse = (_pulse + dt / 1.6) % 1.0;
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (s.Fading)
            {
                s.FadeElapsed += dt;
                double p = Math.Clamp(s.FadeElapsed / ReasoningBlockTokens.StepFadeSec, 0.0, 1.0);
                s.Opacity = ToolCallTokens.EaseOut(p);
                if (p >= 1.0)
                {
                    s.Opacity = 1.0;
                    s.Fading = false;
                }
                dirty = true;
            }
            if (s.Chunks.Count > 0)
            {
                for (int c = s.Chunks.Count - 1; c >= 0; c--)
                {
                    var ch = s.Chunks[c];
                    ch.Elapsed += dt;
                    if (ch.Elapsed >= ReasoningBlockTokens.ChunkFadeSec)
                    {
                        s.Chunks.RemoveAt(c);
                    }
                    else
                    {
                        s.Chunks[c] = ch;
                    }
                }
                s.BodyLayout = null;
                dirty = true;
            }
        }
        return dirty;
    }

    public Size Measure(TextEngine engine, float availableWidth, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        if (_slots.Count == 0)
        {
            _totalHeight = 0f;
            return new Size(0f, 0f);
        }
        float w = float.IsFinite(availableWidth) ? MathF.Max(80f, MathF.Floor(availableWidth)) : 520f;
        EnsureLaidOut(engine, w, tokens, level);
        return new Size(w, _totalHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens, ReasoningBlockVariant variant, ArcMotionLevel level, ToolCallIconCache icons)
    {
        if (_slots.Count == 0 || bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }
        float w = MathF.Max(80f, MathF.Floor(bounds.Width));
        EnsureLaidOut(engine, w, tokens, level);

        float railCenterX = ReasoningBlockTokens.RailWidth * 0.5f;
        float textLeft = ReasoningBlockTokens.RailWidth + ReasoningBlockTokens.RailTextGap;
        float dotRadius = ReasoningBlockTokens.DotSize * 0.5f;
        Color dotFill = variant == ReasoningBlockVariant.Plain ? tokens.Background : tokens.Surface;
        int count = _slots.Count;

        for (int i = 0; i < count; i++)
        {
            var s = _slots[i];
            float alpha = (float)Math.Clamp(s.Opacity, 0.0, 1.0);
            if (alpha <= 0.002f) continue;

            bool pushed = alpha < 0.995f;
            if (pushed) dc.PushLayer(new LayerOptions(alpha));

            float top = s.TopY;
            float bottom = top + s.Height;
            float dotCenterY = top + ReasoningBlockTokens.RailCenter;

            // 1. Vertical rail hairline (exact TKCode.Arc: hidden if single step; first starts at dot center; last ends at dot center)
            if (count > 1)
            {
                float lineTop = i == 0 ? dotCenterY : top;
                float lineBottom = i == count - 1 ? dotCenterY : bottom;
                if (lineBottom > lineTop + 0.25f)
                {
                    float lx = MathF.Round(railCenterX) - ReasoningBlockTokens.RailLineWidth * 0.5f;
                    dc.FillRect(new Rect(lx, lineTop, ReasoningBlockTokens.RailLineWidth, lineBottom - lineTop), tokens.Border);
                }
            }

            // 2. Hollow dot on rail (7 px, Surface fill, 1.5 px BorderStrong stroke)
            var dotCenter = new Point(MathF.Round(railCenterX), dotCenterY);
            bool active = _stepStatus == ReasoningStatus.Thinking && i == count - 1;
            if (active)
            {
                float strength = level == ArcMotionLevel.Full ? (float)(.5 - .5 * Math.Cos(_pulse * Math.Tau)) : 0;
                dc.FillCircle(dotCenter, dotRadius + 4f + 2f * strength,
                    ArcSpecialAiParts.WithAlpha(tokens.Foreground, .06f + .04f * strength));
            }
            float radius = _stepStatus.HasValue ? dotRadius - .75f : dotRadius;
            dc.FillCircle(dotCenter, radius, dotFill);
            ArcSpecialAiParts.StrokeCircle(dc, dotCenter.X, dotCenter.Y, radius,
                active ? tokens.Foreground : _stepStatus.HasValue ? tokens.TextMuted : tokens.BorderStrong, s_dotStroke);
            if (_stepStatus.HasValue)
            {
                var glyph = i < count - 1 || _stepStatus == ReasoningStatus.Done ? ArcIcons.Check : ArcIcons.Clock;
                icons.Draw(dc, glyph, new Rect(dotCenter.X - dotRadius, dotCenter.Y - dotRadius, 14f, 14f), tokens.Foreground);
            }

            // 3. Heading + wrapped body text
            float y = top;
            if (s.HeadingLayout is not null)
            {
                s.HeadingLayout.Paint(dc, new Point(textLeft, y));
                y += s.HeadingLayout.Height;
                if (s.BodyLayout is not null)
                {
                    y += ReasoningBlockTokens.StepTextGap;
                }
            }
            if (s.BodyLayout is not null)
            {
                s.BodyLayout.Paint(dc, new Point(textLeft, y));
            }

            if (pushed) dc.PopLayer();
        }
    }

    private void EnsureLaidOut(TextEngine engine, float totalWidth, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        uint stamp = ComputeStamp(tokens);
        bool fontChanged = MathF.Abs(_cachedFontSize - FontSize) >= 0.05f || MathF.Abs(_cachedLineHeight - LineHeight) >= 0.05f;
        bool paletteChanged = _paletteStamp != stamp || !ReferenceEquals(_engine, engine) || fontChanged;
        bool widthChanged = float.IsNaN(_measuredWidth) || MathF.Abs(_measuredWidth - totalWidth) > 0.75f;

        if (paletteChanged)
        {
            _engine = engine;
            _paletteStamp = stamp;
            _cachedFontSize = FontSize;
            _cachedLineHeight = LineHeight;
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].HeadingLayout = null;
                _slots[i].BodyLayout = null;
            }
        }
        _measuredWidth = totalWidth;

        float textWidth = MathF.Max(40f, totalWidth - ReasoningBlockTokens.RailWidth - ReasoningBlockTokens.RailTextGap);
        float lh = LineHeight > 0f ? LineHeight : ReasoningBlockTokens.StepTextLineHeight;

        var headingStyle = new TextStyle
        {
            FontFamilies = ToolCallTokens.UiFonts,
            FontSize = FontSize,
            FontWeight = FontWeight.Medium,
            Color = tokens.Foreground,
            LineHeight = new LineHeight(new PixelLineHeight(ReasoningBlockTokens.StepHeadingLineHeight)),
        };
        var headingPara = new ParagraphStyle
        {
            TextStyle = headingStyle,
            WhiteSpace = WhiteSpace.Normal,
        };

        var bodyStyle = new TextStyle
        {
            FontFamilies = ToolCallTokens.UiFonts,
            FontSize = FontSize,
            FontWeight = FontWeight.Normal,
            Color = tokens.TextSecondary,
            LineHeight = new LineHeight(new PixelLineHeight(lh)),
        };
        var bodyPara = new ParagraphStyle
        {
            TextStyle = bodyStyle,
            WhiteSpace = WhiteSpace.PreWrap,
        };

        float y = 0f;
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            bool needRelayout = widthChanged || float.IsNaN(s.LayoutWidth) || MathF.Abs(s.LayoutWidth - textWidth) > 0.75f;

            if (!string.IsNullOrEmpty(s.Heading))
            {
                if (s.HeadingLayout is null || needRelayout)
                {
                    s.HeadingLayout = engine.CreateLayout(s.Heading!, headingPara, textWidth);
                }
            }
            else
            {
                s.HeadingLayout = null;
            }

            if (!string.IsNullOrEmpty(s.Text))
            {
                bool hasChunks = level == ArcMotionLevel.Full && s.Chunks.Count > 0;
                if (s.BodyLayout is null || needRelayout || hasChunks)
                {
                    s.BodyLayout = BuildStepBodyLayout(engine, s, bodyStyle, bodyPara, textWidth, tokens, hasChunks);
                }
            }
            else
            {
                s.BodyLayout = null;
            }

            s.LayoutWidth = textWidth;
            s.TopY = y;

            float contentH = 0f;
            if (s.HeadingLayout is not null)
            {
                contentH += s.HeadingLayout.Height;
                if (s.BodyLayout is not null)
                {
                    contentH += ReasoningBlockTokens.StepTextGap;
                }
            }
            if (s.BodyLayout is not null)
            {
                contentH += s.BodyLayout.Height;
            }
            if (contentH < ReasoningBlockTokens.StepHeadingLineHeight)
            {
                contentH = ReasoningBlockTokens.StepHeadingLineHeight;
            }

            s.Height = contentH + (i < _slots.Count - 1 ? ReasoningBlockTokens.StepGap : 0f);
            y += s.Height;
        }
        _totalHeight = y;
    }

    private static TextLayout BuildStepBodyLayout(
        TextEngine engine,
        StepSlot slot,
        TextStyle baseStyle,
        ParagraphStyle paraStyle,
        float maxWidth,
        ArcDesignTokens tokens,
        bool hasChunks)
    {
        if (!hasChunks)
        {
            return engine.CreateLayout(slot.Text, paraStyle, maxWidth);
        }

        var pb = engine.CreateParagraphBuilder(paraStyle);
        int cursor = 0;
        for (int i = 0; i < slot.Chunks.Count; i++)
        {
            var c = slot.Chunks[i];
            int start = Math.Clamp(c.Start, cursor, slot.Text.Length);
            int end = Math.Clamp(c.End, start, slot.Text.Length);
            if (start > cursor)
            {
                pb.PushStyle(baseStyle);
                pb.AddText(slot.Text.Substring(cursor, start - cursor));
                pb.Pop();
            }
            if (end > start)
            {
                double p = Math.Clamp(c.Elapsed / ReasoningBlockTokens.ChunkFadeSec, 0.0, 1.0);
                float a = (float)ToolCallTokens.EaseOut(p);
                pb.PushStyle(new TextStyle
                {
                    FontFamilies = baseStyle.FontFamilies,
                    FontSize = baseStyle.FontSize,
                    FontWeight = baseStyle.FontWeight,
                    Color = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * a),
                    LineHeight = baseStyle.LineHeight,
                });
                pb.AddText(slot.Text.Substring(start, end - start));
                pb.Pop();
            }
            cursor = end;
        }
        if (cursor < slot.Text.Length)
        {
            pb.PushStyle(baseStyle);
            pb.AddText(slot.Text.Substring(cursor));
            pb.Pop();
        }
        var para = pb.Build();
        para.Layout(maxWidth);
        return para;
    }

    private static uint ComputeStamp(ArcDesignTokens t)
    {
        unchecked
        {
            uint h = ToolCallTokens.PackRgba(t.Foreground);
            h = (h * 16777619u) ^ ToolCallTokens.PackRgba(t.TextSecondary);
            h = (h * 16777619u) ^ ToolCallTokens.PackRgba(t.Border);
            h = (h * 16777619u) ^ ToolCallTokens.PackRgba(t.BorderStrong);
            h = (h * 16777619u) ^ ToolCallTokens.PackRgba(t.Surface);
            return h == 0u ? 1u : h;
        }
    }
}

/// <summary>
/// Retained error reason text engine (<c>13/20 Danger</c>) rendered at the end of a failed block with 0 DOM rebuilds.
/// </summary>
internal sealed class ReasoningErrorEngine
{
    private string _text = string.Empty;
    private TextEngine? _engine;
    private TextLayout? _layout;
    private float _layoutWidth = float.NaN;
    private uint _colorStamp;

    public string Text => _text;

    public bool Configure(string? text)
    {
        string next = text ?? string.Empty;
        if (string.Equals(_text, next, StringComparison.Ordinal))
        {
            return false;
        }
        _text = next;
        _layout = null;
        return true;
    }

    public void InvalidateTheme() => _colorStamp = 0;

    private float _fontSize = ReasoningBlockTokens.StepFontSize;
    private float _lineHeight = ReasoningBlockTokens.StepTextLineHeight;
    private float _cachedFontSize;
    private float _cachedLineHeight;

    public void ApplyStyle(ComputedStyle? style)
    {
        float fs = SpecialAiCssMetrics.ResolveFontSize(style, "--arc-reasoning-step-size", ReasoningBlockTokens.StepFontSize);
        float lh = SpecialAiCssMetrics.ResolveLineHeight(style, "--arc-reasoning-step-line-height", fs, ReasoningBlockTokens.StepFontSize, ReasoningBlockTokens.StepTextLineHeight);
        if (MathF.Abs(_fontSize - fs) > 0.05f) _fontSize = fs;
        if (MathF.Abs(_lineHeight - lh) > 0.05f) _lineHeight = lh;
    }

    public Size Measure(TextEngine engine, float availableWidth, ArcDesignTokens tokens, ComputedStyle? style = null)
    {
        if (style is not null) ApplyStyle(style);
        if (string.IsNullOrEmpty(_text))
        {
            return new Size(0f, 0f);
        }
        float w = float.IsFinite(availableWidth) ? MathF.Max(40f, MathF.Floor(availableWidth)) : 480f;
        var layout = EnsureLayout(engine, w, tokens);
        return new Size(w, MathF.Ceiling(layout.Height));
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens, ComputedStyle? style = null)
    {
        if (style is not null) ApplyStyle(style);
        if (string.IsNullOrEmpty(_text) || bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }
        var layout = EnsureLayout(engine, MathF.Max(40f, MathF.Floor(bounds.Width)), tokens);
        layout.Paint(dc, new Point(0f, 0f));
    }

    private TextLayout EnsureLayout(TextEngine engine, float width, ArcDesignTokens tokens)
    {
        uint stamp = ToolCallTokens.PackRgba(tokens.Danger);
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && _colorStamp == stamp
            && MathF.Abs(_layoutWidth - width) <= 0.75f
            && MathF.Abs(_cachedFontSize - _fontSize) <= 0.05f
            && MathF.Abs(_cachedLineHeight - _lineHeight) <= 0.05f)
        {
            return _layout;
        }
        var style = new TextStyle
        {
            FontFamilies = ToolCallTokens.UiFonts,
            FontSize = _fontSize,
            FontWeight = FontWeight.Normal,
            Color = tokens.Danger,
            LineHeight = new LineHeight(new PixelLineHeight(_lineHeight)),
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            WhiteSpace = WhiteSpace.PreWrap,
        };
        _layout = engine.CreateLayout(_text, para, width);
        _engine = engine;
        _layoutWidth = width;
        _colorStamp = stamp;
        _cachedFontSize = _fontSize;
        _cachedLineHeight = _lineHeight;
        return _layout;
    }
}

/// <summary>
/// Retained footer outcome status engine (14 px <c>Check</c> in <c>Success</c> + <c>"Done"</c>,
/// or 14 px <c>Square</c> in <c>TextMuted</c> + <c>"Stopped"</c>) with 0 DOM rebuilds on status transition.
/// </summary>
internal sealed class ReasoningFooterStatusEngine
{
    private bool _isDone = true;
    private bool _isError;
    private string _text = "Done";
    private TextEngine? _engine;
    private string? _cachedText;
    private TextLayout? _layout;
    private Color _cachedColor;
    private bool _hasPaint;
    private Paint _paint;

    public string Text => _text;
    public bool IsDone => _isDone;

    public bool Configure(bool isDone, string text, bool error = false)
    {
        text ??= string.Empty;
        if (_isDone == isDone && _isError == error && string.Equals(_text, text, StringComparison.Ordinal))
        {
            return false;
        }
        _isDone = isDone;
        _isError = error;
        _text = text;
        return true;
    }

    private float _fontSize = ReasoningBlockTokens.StatusFontSize;
    private float _glyphSize = ReasoningBlockTokens.StatusGlyphSize;
    private float _cachedFontSize;

    public void ApplyStyle(ComputedStyle? style)
    {
        float fs = SpecialAiCssMetrics.ResolveFontSize(style, "--arc-reasoning-status-size", ReasoningBlockTokens.StatusFontSize);
        float gs = SpecialAiCssMetrics.ResolveIconSize(style, "--arc-reasoning-status-glyph-size", ReasoningBlockTokens.StatusGlyphSize);
        if (MathF.Abs(_fontSize - fs) > 0.05f) _fontSize = fs;
        if (MathF.Abs(_glyphSize - gs) > 0.05f) _glyphSize = gs;
    }

    public Size Measure(TextEngine engine, ComputedStyle? style = null)
    {
        if (style is not null) ApplyStyle(style);
        var layout = EnsureLayout(engine, _text);
        float w = _glyphSize + ReasoningBlockTokens.StatusGap + MathF.Ceiling(layout.Width);
        return new Size(w, ReasoningBlockTokens.FooterHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens, ToolCallIconCache icons, ComputedStyle? style = null)
    {
        if (style is not null) ApplyStyle(style);
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;
        float glyphSize = _glyphSize;
        float glyphY = (bounds.Height - glyphSize) * 0.5f;
        SvgDocument icon = _isDone ? ArcIcons.Check : _isError ? ArcIcons.CircleAlert : ArcIcons.Square;
        Color glyphColor = _isDone ? tokens.Success : _isError ? tokens.Danger : tokens.TextMuted;
        icons.Draw(dc, icon, new Rect(3f, glyphY, glyphSize, glyphSize), glyphColor);

        if (!string.IsNullOrEmpty(_text))
        {
            var layout = EnsureLayout(engine, _text);
            if (!_hasPaint || !_cachedColor.Equals(tokens.TextMuted))
            {
                _hasPaint = true;
                _cachedColor = tokens.TextMuted;
                _paint = new Paint(tokens.TextMuted);
            }
            float textX = glyphSize + ReasoningBlockTokens.StatusGap;
            float textY = (bounds.Height - layout.Height) * 0.5f;
            layout.Paint(dc, new Point(textX, textY), _paint);
        }
    }

    private TextLayout EnsureLayout(TextEngine engine, string text)
    {
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && string.Equals(_cachedText, text, StringComparison.Ordinal)
            && MathF.Abs(_cachedFontSize - _fontSize) <= 0.05f)
        {
            return _layout;
        }
        float lh = MathF.Max(14f, _fontSize * (16f / ReasoningBlockTokens.StatusFontSize));
        var style = new TextStyle
        {
            FontFamilies = ToolCallTokens.UiFonts,
            FontSize = _fontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
            LineHeight = new LineHeight(new PixelLineHeight(lh)),
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        _layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        _engine = engine;
        _cachedText = text;
        _cachedFontSize = _fontSize;
        return _layout;
    }
}
