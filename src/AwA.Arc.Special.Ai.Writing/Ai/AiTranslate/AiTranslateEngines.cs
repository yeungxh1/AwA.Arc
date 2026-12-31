using System;
using System.Collections.Generic;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-DOM-rebuild paragraph renderer for <see cref="AiTranslate"/> (1:1 port of official
/// <c>TKCode.Arc.AiTranslateParagraph</c>):
/// <list type="bullet">
///   <item>Shows a stable text or a streaming translation using a single reusable <see cref="ParagraphBuilder"/>
///     and 32-step quantized alpha <see cref="TextStyle"/> cache.</item>
///   <item>Each newly arrived chunk fades in independently over <c>140 ms</c>; remaining old text dims to
///     <c>45%</c> over <c>200 ms</c> (<c>StandardEase</c>), retiring one old sentence per started new sentence.</item>
///   <item>Swapping between stable texts crossfades (<c>100 ms</c> out / <c>160 ms</c> in with <c>2 px</c> rise).</item>
///   <item>Height follows the measured text on a critically damped spring (<c>visualDuration 0.24 s</c>, bounce 0),
///     jumping immediately on passive container width changes or under <c>Reduced</c>/<c>Off</c> motion.</item>
/// </list>
/// </summary>
internal sealed class AiTranslateParagraphEngine
{
    public bool CompactMessage { get; set; }
    private float LinePixels => CompactMessage ? 19 : AiTranslateToken.TextLineHeight;
    private const int AlphaSteps = 32;

    private readonly struct FadingChunk(int start, int length, double born)
    {
        public readonly int Start = start;
        public readonly int Length = length;
        public readonly double Born = born;
    }

    private readonly StringBuilder _new = new();
    private readonly List<FadingChunk> _chunks = new(16);
    private List<string> _old = [];
    private string _stable = string.Empty;
    private string _composite = string.Empty;
    private int _oldStart = -1;
    private int _retired;
    private bool _streaming;

    private double _now;
    private double _dimBorn = double.NegativeInfinity;
    private double _leaveBorn = double.NegativeInfinity;
    private double _enterBorn = double.NegativeInfinity;
    private string? _leavingText;

    // Height spring state
    private double _displayedHeight = AiTranslateToken.TextLineHeight * 2.0;
    private double _heightVelocity;
    private double _naturalHeight = AiTranslateToken.TextLineHeight * 2.0;
    private bool _heightInitialized;
    private float _lastMeasureWidth = float.NaN;
    private bool _contentChanged;
    private bool _dirty = true;

    // Cached text engine, builder, styles & layouts
    private TextEngine? _engine;
    private ParagraphBuilder? _builder;
    private uint _colorStamp;
    private Color _cachedColor;
    private readonly TextStyle?[] _alphaStyles = new TextStyle?[AlphaSteps + 1];
    private TextLayout? _layout;
    private float _layoutWidth = float.NaN;

    public string DisplayedText => _composite;
    public string StreamedText => _streaming ? _new.ToString() : string.Empty;
    public int RemainingOldSentences => _streaming ? Math.Max(0, _old.Count - _retired) : 0;
    public bool IsStreaming => _streaming;
    public double DisplayedHeight => _displayedHeight;
    public double NaturalHeight => _naturalHeight;
    public int PaintCount { get; private set; }

    public double CurrentDim(ArcMotionLevel level)
    {
        if (!_streaming || _oldStart < 0) return 1.0;
        return DimAt(_now, level);
    }

    public bool IsFading
    {
        get
        {
            if (_chunks.Count > 0) return true;
            if (_leavingText is not null) return true;
            if (_now - _enterBorn < AiTranslateToken.EnterDuration) return true;
            if (_streaming && _oldStart >= 0 && _now - _dimBorn < AiTranslateToken.DimDuration) return true;
            return false;
        }
    }

    public bool IsHeightAnimating =>
        _heightInitialized
        && (Math.Abs(_displayedHeight - _naturalHeight) > 0.15 || Math.Abs(_heightVelocity) > 0.15);

    public bool IsAnimating => IsFading || IsHeightAnimating;

    /// <summary>Shows a stable text; <paramref name="crossfade"/> swaps from the text on screen with 100ms/160ms+2px crossfade.</summary>
    public void Show(string text, bool crossfade, ArcMotionLevel level)
    {
        string next = text ?? string.Empty;
        bool full = level == ArcMotionLevel.Full;
        bool animate = crossfade && full && _composite.Length > 0 && !string.Equals(next, _composite, StringComparison.Ordinal);

        if (animate)
        {
            _leavingText = _composite;
            _leaveBorn = _now;
            _enterBorn = _now;
        }
        else
        {
            _leavingText = null;
            _leaveBorn = double.NegativeInfinity;
            _enterBorn = double.NegativeInfinity;
        }

        _streaming = false;
        _new.Clear();
        _chunks.Clear();
        _old.Clear();
        _retired = 0;
        _stable = next;
        Recompose();
    }

    /// <summary>Starts streaming over <paramref name="from"/>: the existing text dims to 45% over 200ms.</summary>
    public void BeginStream(string from, ArcMotionLevel level)
    {
        _leavingText = null;
        _leaveBorn = double.NegativeInfinity;
        _enterBorn = double.NegativeInfinity;

        _streaming = true;
        _new.Clear();
        _chunks.Clear();
        _old = AiTranslateText.Sentences(from);
        _retired = 0;
        _stable = from;
        _dimBorn = level == ArcMotionLevel.Full ? _now : double.NegativeInfinity;
        Recompose();
    }

    /// <summary>Appends one streamed chunk; each started sentence retires one dimmed old sentence.</summary>
    public void Append(string chunk, ArcMotionLevel level)
    {
        if (!_streaming || string.IsNullOrEmpty(chunk)) return;

        if (level == ArcMotionLevel.Full)
        {
            _chunks.Add(new FadingChunk(_new.Length, chunk.Length, _now));
        }
        _new.Append(chunk);
        _retired = Math.Min(_old.Count, AiTranslateText.StartedSentences(_new.ToString()));
        Recompose();
    }

    /// <summary>Ends the stream on its final text; active chunk fades finish smoothly when streamed text matches final.</summary>
    public void EndStream(string text, ArcMotionLevel level)
    {
        string final = text ?? string.Empty;
        bool same = _streaming && string.Equals(_new.ToString(), final, StringComparison.Ordinal);
        _streaming = false;
        _old.Clear();
        _retired = 0;
        if (!same || level != ArcMotionLevel.Full)
        {
            _chunks.Clear();
        }
        _new.Clear();
        _stable = final;
        _enterBorn = double.NegativeInfinity;
        _leavingText = null;
        Recompose();
    }

    /// <summary>Settles all fades and springs immediately (on unmount or Reduced/Off motion).</summary>
    public void Settle()
    {
        _chunks.Clear();
        _leavingText = null;
        _leaveBorn = double.NegativeInfinity;
        _enterBorn = double.NegativeInfinity;
        _dimBorn = double.NegativeInfinity;
        _displayedHeight = _naturalHeight;
        _heightVelocity = 0.0;
        _dirty = true;
    }

    /// <summary>Advances fades and the critically damped height spring by <paramref name="dt"/> seconds.</summary>
    public bool Step(double dt, ArcMotionLevel level)
    {
        if (dt <= 0.0) return IsAnimating;

        if (level != ArcMotionLevel.Full)
        {
            bool wasAnimating = IsAnimating;
            Settle();
            return wasAnimating;
        }

        _now += dt;
        bool changed = false;

        if (_chunks.Count > 0)
        {
            for (int i = _chunks.Count - 1; i >= 0; i--)
            {
                if (_now - _chunks[i].Born >= AiTranslateToken.ChunkFade)
                {
                    _chunks.RemoveAt(i);
                }
            }
            _dirty = true;
            changed = true;
        }

        if (_streaming && _oldStart >= 0 && _now - _dimBorn < AiTranslateToken.DimDuration + dt)
        {
            _dirty = true;
            changed = true;
        }

        if (_leavingText is not null)
        {
            if (_now - _leaveBorn >= AiTranslateToken.LeaveDuration)
            {
                _leavingText = null;
            }
            changed = true;
        }

        if (_now - _enterBorn < AiTranslateToken.EnterDuration + dt)
        {
            changed = true;
        }

        if (IsHeightAnimating)
        {
            AiTranslateToken.StepCriticallyDamped(
                ref _displayedHeight,
                ref _heightVelocity,
                _naturalHeight,
                dt,
                AiTranslateToken.HeightSpringOmega,
                posEps: 0.15,
                velEps: 0.15);
            changed = true;
        }

        return changed || IsAnimating;
    }

    /// <summary>Measures natural height at <paramref name="width"/> and updates the height spring target.</summary>
    public bool Measure(float width, TextEngine? textEngine, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        float safeW = MathF.Max(40f, float.IsFinite(width) ? width : 560f);
        double natural;

        if (textEngine is not null)
        {
            EnsureLayout(textEngine, tokens.Foreground, safeW, level);
            natural = Math.Max(LinePixels, _layout?.Height ?? LinePixels);
        }
        else
        {
            // Deterministic fallback estimate before first Paint provides TextEngine
            int approxCharsPerLine = Math.Max(16, (int)(safeW / 7.8f));
            int lines = Math.Max(1, (_composite.Length + approxCharsPerLine - 1) / approxCharsPerLine);
            natural = lines * LinePixels;
        }

        bool passiveResize = !float.IsNaN(_lastMeasureWidth) && MathF.Abs(safeW - _lastMeasureWidth) > 0.5f;
        _lastMeasureWidth = safeW;
        double prevDisplayed = _displayedHeight;

        if (!_heightInitialized)
        {
            _naturalHeight = natural;
            _displayedHeight = natural;
            _heightVelocity = 0.0;
            _heightInitialized = true;
        }
        else if (passiveResize || level != ArcMotionLevel.Full)
        {
            _naturalHeight = natural;
            _displayedHeight = natural;
            _heightVelocity = 0.0;
        }
        else if (Math.Abs(natural - _naturalHeight) > 0.25)
        {
            _naturalHeight = natural;
            if (!_contentChanged)
            {
                _displayedHeight = natural;
                _heightVelocity = 0.0;
            }
        }

        _contentChanged = false;
        return Math.Abs(_displayedHeight - prevDisplayed) > 0.1;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine, ArcMotionLevel level)
    {
        PaintCount++;
        if (textEngine is null || bounds.Width <= 1f || bounds.Height <= 1f) return;

        Color fg = tokens.Foreground;
        float w = MathF.Max(40f, bounds.Width);
        Measure(w, textEngine, tokens, level);

        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, bounds.Width, bounds.Height));

        // 1. Leaving text crossfade (100 ms StandardEase out)
        if (_leavingText is not null && level == ArcMotionLevel.Full)
        {
            double leftT = Math.Clamp((_now - _leaveBorn) / AiTranslateToken.LeaveDuration, 0.0, 1.0);
            float outAlpha = (float)(1.0 - AiTranslateToken.StandardEase(leftT));
            if (outAlpha > 0.01f)
            {
                var leaveLayout = GetCachedPlainLayout(textEngine, _leavingText, w, ref _leaveCacheLayout, ref _leaveCacheText, ref _leaveCacheWidth);
                leaveLayout.Paint(dc, new Point(0f, 0f), new Paint(ArcSpecialAiParts.WithAlpha(fg, outAlpha)));
            }
        }

        // 2. Current text (with 160 ms EnterEase + 2 px rise when crossfading, or per-chunk/dimmed spans when streaming)
        if (_composite.Length > 0)
        {
            double enterT = level == ArcMotionLevel.Full
                ? Math.Clamp((_now - _enterBorn) / AiTranslateToken.EnterDuration, 0.0, 1.0)
                : 1.0;

            if (enterT >= 0.999)
            {
                EnsureLayout(textEngine, fg, w, level);
                _layout?.Paint(dc, new Point(0f, 0f));
            }
            else
            {
                double eased = AiTranslateToken.EnterEase(enterT);
                float alpha = (float)eased;
                float riseY = AiTranslateToken.Rise * (float)(1.0 - eased);
                if (alpha > 0.01f)
                {
                    var enterLayout = GetCachedPlainLayout(textEngine, _composite, w, ref _enterCacheLayout, ref _enterCacheText, ref _enterCacheWidth);
                    enterLayout.Paint(dc, new Point(0f, riseY), new Paint(ArcSpecialAiParts.WithAlpha(fg, alpha)));
                }
            }
        }

        dc.Restore();
    }

    private void Recompose()
    {
        if (_streaming)
        {
            string streamed = _new.ToString();
            string rest;
            if (_retired >= _old.Count)
            {
                rest = string.Empty;
            }
            else if (_retired == 0 && _old.Count == 1)
            {
                rest = _old[0];
            }
            else
            {
                var sb = new StringBuilder();
                for (int i = _retired; i < _old.Count; i++)
                {
                    sb.Append(_old[i]);
                }
                rest = sb.ToString();
            }

            string separator = AiTranslateText.Separator(streamed, rest);
            _composite = streamed + separator + rest;
            _oldStart = rest.Length > 0 ? streamed.Length + separator.Length : -1;
        }
        else
        {
            _composite = _stable;
            _oldStart = -1;
        }
        _dirty = true;
        _contentChanged = true;
    }

    private double DimAt(double now, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            return AiTranslateToken.DimOpacity;
        }
        double t = Math.Clamp((now - _dimBorn) / AiTranslateToken.DimDuration, 0.0, 1.0);
        return 1.0 - (1.0 - AiTranslateToken.DimOpacity) * AiTranslateToken.StandardEase(t);
    }

    private void EnsureStyleCache(Color fg)
    {
        uint stamp = AiTranslateToken.PackRgba(fg);
        if (_colorStamp == stamp && _alphaStyles[AlphaSteps] is not null) return;
        _colorStamp = stamp;
        _cachedColor = fg;
        Array.Clear(_alphaStyles);
    }

    private TextStyle StyleAt(Color fg, double opacity)
    {
        EnsureStyleCache(fg);
        int step = (int)Math.Round(Math.Clamp(opacity, 0.0, 1.0) * AlphaSteps);
        return _alphaStyles[step] ??= new TextStyle
        {
            FontFamilies = AiTranslateToken.UiFonts,
            FontSize = CompactMessage ? 13 : AiTranslateToken.TextFontSize,
            FontWeight = FontWeight.Normal,
            LineHeight = new LineHeight(new PixelLineHeight(LinePixels)),
            Color = ArcSpecialAiParts.WithAlpha(_cachedColor, step / (float)AlphaSteps),
        };
    }

    private ParagraphBuilder GetBuilder(TextEngine engine, TextStyle baseStyle)
    {
        var paraStyle = new ParagraphStyle
        {
            TextStyle = baseStyle,
            WhiteSpace = WhiteSpace.Normal,
        };
        if (!ReferenceEquals(_engine, engine) || _builder is null)
        {
            _engine = engine;
            _builder = engine.CreateParagraphBuilder(paraStyle);
        }
        else
        {
            _builder.Reset(paraStyle);
        }
        return _builder;
    }

    private TextEngine? _plainCacheEngine;
    private TextLayout? _leaveCacheLayout;
    private string? _leaveCacheText;
    private float _leaveCacheWidth = float.NaN;
    private TextLayout? _enterCacheLayout;
    private string? _enterCacheText;
    private float _enterCacheWidth = float.NaN;

    private TextLayout GetCachedPlainLayout(
        TextEngine engine,
        string text,
        float width,
        ref TextLayout? slot,
        ref string? cachedText,
        ref float cachedWidth)
    {
        if (!ReferenceEquals(_plainCacheEngine, engine))
        {
            _plainCacheEngine = engine;
            _leaveCacheLayout = null;
            _enterCacheLayout = null;
        }
        if (slot is null || !string.Equals(cachedText, text, StringComparison.Ordinal) || MathF.Abs(cachedWidth - width) >= 0.5f)
        {
            var style = StyleAt(Color.Black, 1.0);
            var builder = GetBuilder(engine, style);
            builder.AddText(text);
            var layout = builder.Build();
            layout.Layout(width);
            slot = layout;
            cachedText = text;
            cachedWidth = width;
        }
        return slot;
    }

    private void EnsureLayout(TextEngine engine, Color fg, float width, ArcMotionLevel level)
    {
        uint stamp = AiTranslateToken.PackRgba(fg);
        bool widthSame = !float.IsNaN(_layoutWidth) && MathF.Abs(_layoutWidth - width) < 0.25f;
        if (!_dirty && _layout is not null && ReferenceEquals(_engine, engine) && _colorStamp == stamp && widthSame)
        {
            return;
        }

        var fullStyle = StyleAt(fg, 1.0);
        var builder = GetBuilder(engine, fullStyle);
        string text = _composite;
        int len = text.Length;

        if (len > 0)
        {
            bool hasDim = _streaming && _oldStart >= 0 && _oldStart < len;
            int newLimit = hasDim ? _oldStart : len;
            int cursor = 0;

            if (level == ArcMotionLevel.Full && _chunks.Count > 0)
            {
                for (int i = 0; i < _chunks.Count; i++)
                {
                    var c = _chunks[i];
                    int s = Math.Clamp(c.Start, cursor, newLimit);
                    int e = Math.Clamp(c.Start + c.Length, s, newLimit);
                    if (s > cursor)
                    {
                        builder.AddText(text.AsSpan(cursor, s - cursor));
                    }
                    if (e > s)
                    {
                        double alpha = Math.Clamp((_now - c.Born) / AiTranslateToken.ChunkFade, 0.0, 1.0);
                        if (alpha < 0.999)
                        {
                            builder.PushStyle(StyleAt(fg, alpha));
                            builder.AddText(text.AsSpan(s, e - s));
                            builder.Pop();
                        }
                        else
                        {
                            builder.AddText(text.AsSpan(s, e - s));
                        }
                    }
                    cursor = e;
                }
            }

            if (cursor < newLimit)
            {
                builder.AddText(text.AsSpan(cursor, newLimit - cursor));
            }

            if (hasDim)
            {
                double dim = DimAt(_now, level);
                builder.PushStyle(StyleAt(fg, dim));
                builder.AddText(text.AsSpan(_oldStart, len - _oldStart));
                builder.Pop();
            }
        }

        var layout = builder.Build();
        layout.Layout(width);
        _layout = layout;
        _layoutWidth = width;
        _dirty = false;
    }
}

/// <summary>
/// Retained zero-DOM-rebuild gliding highlight pill renderer for the language pill switcher.
/// Animates X and Width on a critically damped 0.24 s spring under <c>Full</c> motion; snaps under <c>Reduced</c>/<c>Off</c>.
/// </summary>
internal sealed class AiTranslatePillGlideEngine
{
    private double _x;
    private double _vx;
    private double _targetX;
    private double _width;
    private double _vw;
    private double _targetWidth;
    private double _y;
    private double _vy;
    private double _targetY;
    private double _height;
    private double _vh;
    private double _targetHeight;
    private bool _hasTarget;

    public bool HasTarget => _hasTarget;
    public double CurrentX => _x;
    public double CurrentWidth => _width;
    public double TargetX => _targetX;
    public double TargetWidth => _targetWidth;
    public int PaintCount { get; private set; }

    public bool IsAnimating =>
        _hasTarget
        && (Math.Abs(_x - _targetX) > 0.05 || Math.Abs(_vx) > 0.05
            || Math.Abs(_width - _targetWidth) > 0.05 || Math.Abs(_vw) > 0.05
            || Math.Abs(_y - _targetY) > 0.05 || Math.Abs(_vy) > 0.05
            || Math.Abs(_height - _targetHeight) > 0.05 || Math.Abs(_vh) > 0.05);

    public bool MoveTo(double x, double y, double width, double height, ArcMotionLevel level, bool animate)
    {
        if (width <= 0.5 || height <= 0.5) return false;
        if (_hasTarget
            && Math.Abs(_targetX - x) < 0.25
            && Math.Abs(_targetY - y) < 0.25
            && Math.Abs(_targetWidth - width) < 0.25
            && Math.Abs(_targetHeight - height) < 0.25)
        {
            return false;
        }

        _targetX = x;
        _targetY = y;
        _targetWidth = width;
        _targetHeight = height;

        if (!_hasTarget || !animate || level != ArcMotionLevel.Full)
        {
            Snap();
            _hasTarget = true;
            return true;
        }

        _hasTarget = true;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_hasTarget || !IsAnimating) return false;

        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }

        bool mx = AiTranslateToken.StepCriticallyDamped(ref _x, ref _vx, _targetX, dt, AiTranslateToken.GlideOmega, 0.05, 0.05);
        bool my = AiTranslateToken.StepCriticallyDamped(ref _y, ref _vy, _targetY, dt, AiTranslateToken.GlideOmega, 0.05, 0.05);
        bool mw = AiTranslateToken.StepCriticallyDamped(ref _width, ref _vw, _targetWidth, dt, AiTranslateToken.GlideOmega, 0.05, 0.05);
        bool mh = AiTranslateToken.StepCriticallyDamped(ref _height, ref _vh, _targetHeight, dt, AiTranslateToken.GlideOmega, 0.05, 0.05);
        return mx || my || mw || mh;
    }

    public void Snap()
    {
        _x = _targetX;
        _vx = 0.0;
        _y = _targetY;
        _vy = 0.0;
        _width = _targetWidth;
        _vw = 0.0;
        _height = _targetHeight;
        _vh = 0.0;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (!_hasTarget || _width <= 1.0 || _height <= 1.0) return;

        var pill = new Rect((float)_x, (float)_y, (float)_width, (float)_height);
        float radius = pill.Height * 0.5f;
        bool dark = AiTranslateToken.IsDarkPalette(tokens);

        // Resting shadow underneath raised surface pill
        Color shadow = dark ? new Color(0f, 0f, 0f, 0.30f) : new Color(0f, 0f, 0f, 0.07f);
        dc.FillRoundRect(new RoundRect(new Rect(pill.X, pill.Y + 1f, pill.Width, pill.Height), radius), shadow);

        dc.FillRoundRect(new RoundRect(pill, radius), tokens.Surface);
        dc.StrokeRoundRect(new RoundRect(pill, radius), ArcSpecialAiParts.WithAlpha(tokens.BorderStrong, dark ? 0.45f : 0.65f), new Stroke(1f));
    }
}

internal enum AiTranslateSlotGlyph : byte
{
    None,
    Sparkles,
    Warning,
    Eye,
}

internal enum AiTranslateSlotTone : byte
{
    Muted,
    Secondary,
    Accent,
    Warning,
}

/// <summary>
/// Retained zero-DOM-rebuild crossfading label slot (1:1 port of official <c>TKCode.Arc.AiTranslateSlot</c>):
/// crossfades between versions (100 ms out, 160 ms in) with an optional leading glyph (Sparkles / Warning / Eye),
/// optional pulsing accent mark while translating, and left or right alignment inside a reserved width.
/// </summary>
internal sealed class AiTranslateSlotEngine
{
    private string _text = string.Empty;
    private string? _leavingText;
    private AiTranslateSlotGlyph _glyph;
    private AiTranslateSlotTone _tone;
    private bool _pulse;
    private bool _alignRight;
    private float _fontSize;
    private FontWeight _fontWeight;

    private double _elapsed = AiTranslateToken.EnterDuration;
    private bool _fading;
    private double _pulsePhase;

    // Layout cache when settled
    private TextEngine? _engine;
    private TextLayout? _layout;
    private string? _cachedText;
    private float _cachedRoom = float.NaN;

    public AiTranslateSlotEngine(float fontSize, FontWeight fontWeight, bool alignRight = false)
    {
        _fontSize = fontSize;
        _fontWeight = fontWeight;
        _alignRight = alignRight;
    }

    public string Text => _text;
    public AiTranslateSlotGlyph Glyph => _glyph;
    public AiTranslateSlotTone Tone => _tone;
    public bool AlignRight { get => _alignRight; set => _alignRight = value; }
    public bool IsAnimating => _fading || _pulse;
    public int PaintCount { get; private set; }

    public bool Show(string text, AiTranslateSlotGlyph glyph, AiTranslateSlotTone tone, bool pulse, ArcMotionLevel level, bool animate)
    {
        string next = text ?? string.Empty;
        bool sameText = string.Equals(_text, next, StringComparison.Ordinal);
        bool sameVisual = sameText && _glyph == glyph && _tone == tone && _pulse == pulse;
        if (sameVisual) return false;

        if (!sameText && animate && level == ArcMotionLevel.Full && _text.Length > 0)
        {
            _leavingText = _text;
            _elapsed = 0.0;
            _fading = true;
        }
        else if (!sameText)
        {
            _leavingText = null;
            _elapsed = AiTranslateToken.EnterDuration;
            _fading = false;
        }

        _text = next;
        _glyph = glyph;
        _tone = tone;
        _pulse = pulse && level == ArcMotionLevel.Full;
        if (!_pulse) _pulsePhase = 0.0;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (dt <= 0.0) return IsAnimating;

        bool changed = false;
        if (_fading)
        {
            if (level != ArcMotionLevel.Full)
            {
                _fading = false;
                _leavingText = null;
                _elapsed = AiTranslateToken.EnterDuration;
                changed = true;
            }
            else
            {
                _elapsed += dt;
                if (_elapsed >= AiTranslateToken.EnterDuration)
                {
                    _elapsed = AiTranslateToken.EnterDuration;
                    _leavingText = null;
                    _fading = false;
                }
                changed = true;
            }
        }

        if (_pulse)
        {
            if (level != ArcMotionLevel.Full)
            {
                _pulse = false;
                _pulsePhase = 0.0;
                changed = true;
            }
            else
            {
                _pulsePhase = (_pulsePhase + dt * 3.8) % (Math.PI * 2.0);
                changed = true;
            }
        }

        return changed || IsAnimating;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (textEngine is null || bounds.Width <= 1f || bounds.Height <= 1f) return;

        float h = bounds.Height;
        bool hasGlyph = _glyph != AiTranslateSlotGlyph.None;
        float glyphSize = hasGlyph ? AiTranslateToken.StatusMarkSize : 0f;
        float gap = hasGlyph ? AiTranslateToken.StatusGap : 0f;
        float lead = glyphSize + gap;
        float room = MathF.Max(1f, bounds.Width - lead);

        Color textColor = _tone switch
        {
            AiTranslateSlotTone.Warning => tokens.Warning,
            AiTranslateSlotTone.Accent => tokens.TextSecondary,
            AiTranslateSlotTone.Secondary => tokens.TextSecondary,
            _ => tokens.TextMuted,
        };
        Color glyphColor = _tone switch
        {
            AiTranslateSlotTone.Warning => tokens.Warning,
            AiTranslateSlotTone.Accent => tokens.Accent,
            _ => tokens.TextSecondary,
        };

        if (_pulse)
        {
            float pulseAlpha = 0.55f + 0.45f * (float)(0.5 + 0.5 * Math.Sin(_pulsePhase));
            glyphColor = ArcSpecialAiParts.WithAlpha(glyphColor, pulseAlpha);
        }

        // Measure current text to position glyph + text cleanly for left or right alignment
        float inAlpha = _fading
            ? (float)AiTranslateToken.EnterEase(Math.Clamp(_elapsed / AiTranslateToken.EnterDuration, 0.0, 1.0))
            : 1f;

        TextLayout? curLayout = null;
        Color curColor = textColor;
        if (_text.Length > 0 && inAlpha > 0.01f)
        {
            curColor = ArcSpecialAiParts.WithAlpha(textColor, inAlpha);
            curLayout = GetCachedLayout(textEngine, _text, room);
        }

        float contentWidth = lead + (curLayout?.Width ?? 0f);
        float startX = _alignRight ? MathF.Max(0f, bounds.Width - contentWidth) : 0f;

        if (hasGlyph && _text.Length > 0)
        {
            float cx = startX + glyphSize * 0.5f;
            float cy = h * 0.5f;
            DrawGlyph(dc, _glyph, cx, cy, glyphSize, glyphColor);
        }

        if (_leavingText is not null && _elapsed < AiTranslateToken.LeaveDuration)
        {
            float outAlpha = (float)(1.0 - AiTranslateToken.StandardEase(Math.Clamp(_elapsed / AiTranslateToken.LeaveDuration, 0.0, 1.0)));
            if (outAlpha > 0.01f)
            {
                var outLayout = GetCachedLeaveLayout(textEngine, _leavingText, room);
                float outX = _alignRight ? MathF.Max(lead, bounds.Width - outLayout.Width) : lead;
                outLayout.Paint(dc, new Point(outX, (h - outLayout.Height) * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, outAlpha)));
            }
        }

        if (curLayout is not null)
        {
            float textX = startX + lead;
            curLayout.Paint(dc, new Point(textX, (h - curLayout.Height) * 0.5f), new Paint(curColor));
        }
    }

    private static readonly Stroke s_glyphStroke = new(1.35f);
    private static readonly Stroke s_glyphThinStroke = new(1.1f);
    private TextLayout? _leaveLayout;
    private string? _cachedLeaveText;
    private float _cachedLeaveRoom;
    private ParagraphStyle? _slotPara;

    private TextLayout GetCachedLayout(TextEngine engine, string text, float room)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _layout = null;
            _leaveLayout = null;
        }
        if (_layout is null || !string.Equals(_cachedText, text, StringComparison.Ordinal) || MathF.Abs(_cachedRoom - room) >= 0.5f)
        {
            _layout = CreateLayout(engine, text, Color.Black, room);
            _cachedText = text;
            _cachedRoom = room;
        }
        return _layout;
    }

    private TextLayout GetCachedLeaveLayout(TextEngine engine, string text, float room)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _layout = null;
            _leaveLayout = null;
        }
        if (_leaveLayout is null || !string.Equals(_cachedLeaveText, text, StringComparison.Ordinal) || MathF.Abs(_cachedLeaveRoom - room) >= 0.5f)
        {
            _leaveLayout = CreateLayout(engine, text, Color.Black, room);
            _cachedLeaveText = text;
            _cachedLeaveRoom = room;
        }
        return _leaveLayout;
    }

    private TextLayout CreateLayout(TextEngine engine, string text, Color color, float room)
    {
        _slotPara ??= new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = AiTranslateToken.UiFonts,
                FontSize = _fontSize,
                FontWeight = _fontWeight,
                Color = color,
            },
            MaxLines = 1,
            Ellipsis = "\u2026",
            WhiteSpace = WhiteSpace.NoWrap,
        };
        return engine.CreateLayout(text, _slotPara, room);
    }

    private static void DrawGlyph(DrawingContext dc, AiTranslateSlotGlyph glyph, float cx, float cy, float size, Color color)
    {
        float r = size * 0.42f;
        var stroke = s_glyphStroke;
        switch (glyph)
        {
            case AiTranslateSlotGlyph.Sparkles:
            {
                // 4-point star sparkle
                dc.DrawLine(new Point(cx, cy - r), new Point(cx, cy + r), color, stroke);
                dc.DrawLine(new Point(cx - r, cy), new Point(cx + r, cy), color, stroke);
                float d = r * 0.48f;
                dc.DrawLine(new Point(cx - d, cy - d), new Point(cx + d, cy + d), color, s_glyphThinStroke);
                dc.DrawLine(new Point(cx + d, cy - d), new Point(cx - d, cy + d), color, s_glyphThinStroke);
                ArcSpecialAiParts.DrawCircle(dc, cx + r * 0.72f, cy - r * 0.72f, 1.1f, color);
                break;
            }
            case AiTranslateSlotGlyph.Warning:
            {
                // Warning triangle with exclamation
                var top = new Point(cx, cy - r);
                var bl = new Point(cx - r, cy + r * 0.82f);
                var br = new Point(cx + r, cy + r * 0.82f);
                dc.DrawLine(top, br, color, stroke);
                dc.DrawLine(br, bl, color, stroke);
                dc.DrawLine(bl, top, color, stroke);
                dc.DrawLine(new Point(cx, cy - r * 0.25f), new Point(cx, cy + r * 0.22f), color, stroke);
                ArcSpecialAiParts.DrawCircle(dc, cx, cy + r * 0.52f, 0.85f, color);
                break;
            }
            case AiTranslateSlotGlyph.Eye:
            {
                // Minimal eye glyph
                dc.StrokeRoundRect(new RoundRect(new Rect(cx - r, cy - r * 0.58f, r * 2f, r * 1.16f), r * 0.58f), color, stroke);
                ArcSpecialAiParts.DrawCircle(dc, cx, cy, r * 0.34f, color);
                break;
            }
        }
    }
}

/// <summary>
/// Retained zero-DOM-rebuild Copy → Check spring-morphing icon renderer for <see cref="AiTranslate"/>.
/// Morphs over a 0.16 s critically damped spring and holds the check state for 1.8 s before returning.
/// </summary>
internal sealed class AiTranslateCopyEngine
{
    private double _morph;
    private double _velocity;
    private double _holdRemaining;
    private bool _copied;

    public bool IsCopied => _copied;
    public double MorphProgress => _morph;
    public int PaintCount { get; private set; }

    public bool IsAnimating =>
        _holdRemaining > 0.0
        || Math.Abs(_morph - (_copied ? 1.0 : 0.0)) > 0.002
        || Math.Abs(_velocity) > 0.002;

    public void Trigger(ArcMotionLevel level)
    {
        _copied = true;
        _holdRemaining = AiTranslateToken.CopyHoldSeconds;
        if (level != ArcMotionLevel.Full)
        {
            _morph = 1.0;
            _velocity = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (dt <= 0.0 || !IsAnimating) return false;

        if (_holdRemaining > 0.0)
        {
            _holdRemaining -= dt;
            if (_holdRemaining <= 0.0)
            {
                _holdRemaining = 0.0;
                _copied = false;
            }
        }

        double target = _copied ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            _morph = target;
            _velocity = 0.0;
            return _holdRemaining > 0.0;
        }

        AiTranslateToken.StepCriticallyDamped(
            ref _morph,
            ref _velocity,
            target,
            dt,
            AiTranslateToken.CopyMorphOmega,
            posEps: 0.002,
            velEps: 0.002);
        return IsAnimating;
    }

    public void Reset()
    {
        _copied = false;
        _holdRemaining = 0.0;
        _morph = 0.0;
        _velocity = 0.0;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        float m = (float)Math.Clamp(_morph, 0.0, 1.0);

        // Copy icon fades & scales out
        float copyAlpha = Math.Clamp(1f - m * 1.45f, 0f, 1f);
        if (copyAlpha > 0.02f)
        {
            float s = 1f - 0.25f * m;
            Color col = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, copyAlpha);
            var stroke = new Stroke(1.35f);
            float w = 7.6f * s;
            float h = 8.4f * s;
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 1.6f * s, cy - 2.4f * s, w, h), 1.8f), col, stroke);
            dc.DrawLine(new Point(cx - 4.8f * s, cy + 2.8f * s), new Point(cx - 4.8f * s, cy - 5.2f * s), col, stroke);
            dc.DrawLine(new Point(cx - 4.8f * s, cy - 5.2f * s), new Point(cx + 2.2f * s, cy - 5.2f * s), col, stroke);
        }

        // Checkmark scales & draws in with Success color
        float checkAlpha = Math.Clamp((m - 0.22f) / 0.78f, 0f, 1f);
        if (checkAlpha > 0.02f)
        {
            float drawT = Math.Clamp((m - 0.22f) / 0.78f, 0f, 1f);
            Color col = ArcSpecialAiParts.WithAlpha(tokens.Success, checkAlpha);
            var stroke = new Stroke(1.65f);
            var p1 = new Point(cx - 4.4f, cy + 0.3f);
            var p2 = new Point(cx - 1.2f, cy + 3.5f);
            var p3 = new Point(cx + 4.8f, cy - 3.2f);
            if (drawT <= 0.45f)
            {
                float u = drawT / 0.45f;
                dc.DrawLine(p1, new Point(p1.X + (p2.X - p1.X) * u, p1.Y + (p2.Y - p1.Y) * u), col, stroke);
            }
            else
            {
                float u = (drawT - 0.45f) / 0.55f;
                dc.DrawLine(p1, p2, col, stroke);
                dc.DrawLine(p2, new Point(p2.X + (p3.X - p2.X) * u, p2.Y + (p3.Y - p2.Y) * u), col, stroke);
            }
        }
    }
}
