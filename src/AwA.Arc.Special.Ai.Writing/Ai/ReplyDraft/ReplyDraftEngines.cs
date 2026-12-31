using System;
using System.Collections.Generic;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Which semantic visual state the <see cref="ReplyDraftStatusEngine"/> renders.</summary>
internal enum ReplyDraftStatusKind
{
    Idle,
    Working,
    Ready,
    Done,
    Failed,
}

/// <summary>Which visual mode the <see cref="ReplyDraftStreamEngine"/> renders inside the draft box.</summary>
internal enum ReplyDraftStreamVisualMode
{
    Hidden,
    Reading,
    Streaming,
    RewriteCrossfade,
}

/// <summary>
/// Retained zero-DOM-rebuild gliding highlight pill renderer for <see cref="ReplyDraft"/> Tone &amp; Length
/// option groups (1:1 port of <c>ReplyDraftOptionGroup</c>'s <c>GlidingIndicator</c>).
/// Animates X and Width on the bounce-free 0.26s settle spring (<see cref="ReplyDraftToken.SettleOmega"/>)
/// under <c>Full</c> motion; snaps immediately under <c>Reduced</c>/<c>Off</c>.
/// </summary>
internal sealed class ReplyDraftOptionGlideEngine
{
    private double _x;
    private double _vx;
    private double _targetX;
    private double _width;
    private double _vw;
    private double _targetWidth;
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
            || Math.Abs(_width - _targetWidth) > 0.05 || Math.Abs(_vw) > 0.05);

    public bool MoveTo(double targetX, double targetWidth, ArcMotionLevel level, bool animate)
    {
        if (targetWidth <= 0.5)
        {
            return false;
        }
        if (_hasTarget && Math.Abs(_targetX - targetX) < 0.25 && Math.Abs(_targetWidth - targetWidth) < 0.25)
        {
            return false;
        }

        _targetX = targetX;
        _targetWidth = targetWidth;

        if (!_hasTarget || !animate || level != ArcMotionLevel.Full)
        {
            _x = targetX;
            _vx = 0.0;
            _width = targetWidth;
            _vw = 0.0;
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

        bool movedX = ReplyDraftToken.StepCriticallyDamped(ref _x, ref _vx, _targetX, dt, ReplyDraftToken.SettleOmega, 0.05, 0.05);
        bool movedW = ReplyDraftToken.StepCriticallyDamped(ref _width, ref _vw, _targetWidth, dt, ReplyDraftToken.SettleOmega, 0.05, 0.05);
        return movedX || movedW;
    }

    public void Snap()
    {
        _x = _targetX;
        _vx = 0.0;
        _width = _targetWidth;
        _vw = 0.0;
    }

    private static readonly Stroke s_pillStroke = new(1f);

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (!_hasTarget || _width <= 1.0 || bounds.Height <= 1.0)
        {
            return;
        }

        float pad = ReplyDraftToken.TrackPadding;
        float h = MathF.Max(1f, bounds.Height - pad * 2f);
        float radius = h * 0.5f;
        var pill = new Rect((float)_x, pad, (float)_width, h);

        bool dark = ReplyDraftToken.IsDarkPalette(tokens);
        Color shadowColor = dark
            ? new Color(0f, 0f, 0f, 0.28f)
            : new Color(0f, 0f, 0f, 0.07f);
        dc.FillRoundRect(new RoundRect(new Rect(pill.X, pill.Y + 1f, pill.Width, pill.Height), radius), shadowColor);

        dc.FillRoundRect(new RoundRect(pill, radius), tokens.Surface);
        dc.StrokeRoundRect(
            new RoundRect(pill, radius),
            ArcSpecialAiParts.WithAlpha(tokens.Border, dark ? 0.85f : 0.95f),
            s_pillStroke);
    }
}

/// <summary>
/// Retained zero-DOM-rebuild status indicator for <see cref="ReplyDraft"/> (1:1 port of <c>ReplyDraftStatusView</c>):
/// semantic glyph (<c>Sparkles</c> / <c>CircleCheck</c> / <c>CheckCheck</c> / <c>CircleAlert</c> / <c>PenLine</c>)
/// plus a crossfading status word that shimmers calmly while <see cref="ReplyDraftStatusKind.Working"/>.
/// </summary>
internal sealed class ReplyDraftStatusEngine
{
    public bool SimpleCheck { get; set; }

    private static readonly Stroke s_stroke14 = new(1.4f);
    private static readonly Stroke s_stroke13 = new(1.3f);
    private static readonly Stroke s_stroke12 = new(1.2f);
    private static readonly ParagraphStyle s_statusParaStyle = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = ReplyDraftToken.UiFonts,
            FontSize = ReplyDraftToken.StatusFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        },
        MaxLines = 1,
        Ellipsis = "\u2026",
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private ReplyDraftStatusKind _kind = ReplyDraftStatusKind.Ready;
    private string _text = string.Empty;
    private string? _leavingText;
    private double _fade = 1.0;
    private bool _fading;
    private double _shimmerPhase;
    private TextEngine? _engine;
    private TextLayout? _cachedLayout;
    private string? _cachedText;
    private float _cachedRoom;
    private TextLayout? _cachedLeaveLayout;
    private string? _cachedLeaveText;
    private float _cachedLeaveRoom;

    public ReplyDraftStatusKind Kind => _kind;
    public string Text => _text;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level) =>
        _fading || (_kind == ReplyDraftStatusKind.Working && level == ArcMotionLevel.Full);

    public bool SetStatus(ReplyDraftStatusKind kind, string text, ArcMotionLevel level, bool animate)
    {
        text ??= string.Empty;
        if (_kind == kind && string.Equals(_text, text, StringComparison.Ordinal))
        {
            return false;
        }

        if (animate && level == ArcMotionLevel.Full && _text.Length > 0)
        {
            _leavingText = _text;
            _fade = 0.0;
            _fading = true;
        }
        else
        {
            _leavingText = null;
            _fade = 1.0;
            _fading = false;
        }

        _kind = kind;
        _text = text;
        if (kind == ReplyDraftStatusKind.Working)
        {
            _shimmerPhase = 0.0;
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
                _leavingText = null;
                _fading = false;
            }
            else
            {
                _fade = Math.Min(1.0, _fade + dt / ReplyDraftToken.StatusSwapSeconds);
                if (_fade >= 1.0)
                {
                    _fade = 1.0;
                    _leavingText = null;
                    _fading = false;
                }
            }
            changed = true;
        }

        if (_kind == ReplyDraftStatusKind.Working && level == ArcMotionLevel.Full)
        {
            _shimmerPhase = (_shimmerPhase + dt / ReplyDraftToken.ShimmerPeriodSeconds) % 1.0;
            changed = true;
        }

        return changed;
    }

    public void Snap()
    {
        _leavingText = null;
        _fade = 1.0;
        _fading = false;
        _shimmerPhase = 0.0;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine, ArcMotionLevel level)
    {
        PaintCount++;
        float h = bounds.Height;
        if (h <= 1f || bounds.Width <= 1f) return;

        float glyphSize = ReplyDraftToken.StatusGlyphSize;
        float textWidth = 0f;
        TextLayout? activeLayout = null;
        Color baseTextColor = _kind == ReplyDraftStatusKind.Failed
            ? tokens.Danger
            : _kind == ReplyDraftStatusKind.Working
                ? tokens.TextSecondary
                : tokens.TextMuted;

        float maxTextRoom = MathF.Max(1f, bounds.Width - glyphSize - ReplyDraftToken.StatusGap);
        Color activeTextColor = baseTextColor;
        if (textEngine is not null && _text.Length > 0)
        {
            float inA = _fading ? (float)ReplyDraftToken.StandardEase(_fade) : 1f;
            if (_kind == ReplyDraftStatusKind.Working && level == ArcMotionLevel.Full)
            {
                float wave = 0.5f + 0.5f * MathF.Sin((float)(_shimmerPhase * Math.PI * 2.0));
                Color shimmerColor = LerpColor(tokens.TextMuted, tokens.Foreground, 0.25f + 0.55f * wave);
                activeTextColor = ArcSpecialAiParts.WithAlpha(shimmerColor, inA);
            }
            else
            {
                activeTextColor = ArcSpecialAiParts.WithAlpha(baseTextColor, inA);
            }
            activeLayout = GetCachedLayout(textEngine, _text, maxTextRoom);
            textWidth = activeLayout.MaxIntrinsicWidth > 0f
                ? MathF.Min(maxTextRoom, activeLayout.MaxIntrinsicWidth)
                : MathF.Min(maxTextRoom, activeLayout.Width);
        }

        // Right-aligned inside the status slot (matches TKCode.Arc HorizontalContentAlignment="Right")
        float totalW = glyphSize + (textWidth > 0f ? ReplyDraftToken.StatusGap + textWidth : 0f);
        float startX = MathF.Max(0f, bounds.Width - totalW);
        float cx = startX + glyphSize * 0.5f;
        float cy = h * 0.5f;

        Color glyphColor = _kind switch
        {
            ReplyDraftStatusKind.Working => tokens.Accent,
            ReplyDraftStatusKind.Ready => SimpleCheck ? tokens.TextSecondary : tokens.Success,
            ReplyDraftStatusKind.Done => tokens.Success,
            ReplyDraftStatusKind.Failed => tokens.Danger,
            _ => tokens.TextMuted,
        };

        DrawStatusGlyph(dc, cx, cy, _kind, glyphColor, level == ArcMotionLevel.Full ? _shimmerPhase : 0.0);

        float textX = startX + glyphSize + ReplyDraftToken.StatusGap;
        if (textEngine is not null && _leavingText is not null && _fade < 0.999)
        {
            float outA = (float)(1.0 - ReplyDraftToken.StandardEase(_fade));
            if (outA > 0.01f)
            {
                var outLayout = GetCachedLeaveLayout(textEngine, _leavingText, maxTextRoom);
                float outW = MathF.Min(maxTextRoom, outLayout.MaxIntrinsicWidth > 0f ? outLayout.MaxIntrinsicWidth : outLayout.Width);
                outLayout.Paint(dc, new Point(MathF.Max(textX, bounds.Width - outW), (h - outLayout.Height) * 0.5f),
                    new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, outA)));
            }
        }

        if (activeLayout is not null)
        {
            activeLayout.Paint(dc, new Point(textX, (h - activeLayout.Height) * 0.5f), new Paint(activeTextColor));
        }
    }

    private void DrawStatusGlyph(DrawingContext dc, float cx, float cy, ReplyDraftStatusKind kind, Color color, double phase)
    {
        var stroke = s_stroke14;
        switch (kind)
        {
            case ReplyDraftStatusKind.Working:
            {
                // 4-point sparkle star with subtle pulse
                float pulse = 0.88f + 0.12f * MathF.Sin((float)(phase * Math.PI * 2.0));
                float r = 5.4f * pulse;
                float inner = r * 0.34f;
                var pb = new PathBuilder();
                pb.MoveTo(cx, cy - r);
                pb.LineTo(cx + inner, cy - inner);
                pb.LineTo(cx + r, cy);
                pb.LineTo(cx + inner, cy + inner);
                pb.LineTo(cx, cy + r);
                pb.LineTo(cx - inner, cy + inner);
                pb.LineTo(cx - r, cy);
                pb.LineTo(cx - inner, cy - inner);
                pb.Close();
                dc.FillPath(pb.ToPath(), ArcSpecialAiParts.WithAlpha(color, 0.85f + 0.15f * pulse));
                break;
            }
            case ReplyDraftStatusKind.Ready:
            {
                if (SimpleCheck)
                {
                    dc.DrawLine(new Point(cx - 4f, cy + 0.2f), new Point(cx - 1.7f, cy + 2.5f), color, stroke);
                    dc.DrawLine(new Point(cx - 1.7f, cy + 2.5f), new Point(cx + 4f, cy - 3.2f), color, stroke);
                    break;
                }
                // CircleCheck
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy, 5.6f, color, s_stroke13);
                dc.DrawLine(new Point(cx - 2.4f, cy + 0.1f), new Point(cx - 0.5f, cy + 2.0f), color, stroke);
                dc.DrawLine(new Point(cx - 0.5f, cy + 2.0f), new Point(cx + 2.8f, cy - 1.8f), color, stroke);
                break;
            }
            case ReplyDraftStatusKind.Done:
            {
                // CheckCheck
                dc.DrawLine(new Point(cx - 5.2f, cy + 0.4f), new Point(cx - 2.6f, cy + 3.0f), color, stroke);
                dc.DrawLine(new Point(cx - 2.6f, cy + 3.0f), new Point(cx + 2.2f, cy - 2.6f), color, stroke);
                dc.DrawLine(new Point(cx + 0.2f, cy + 1.8f), new Point(cx + 1.4f, cy + 3.0f), color, stroke);
                dc.DrawLine(new Point(cx + 1.4f, cy + 3.0f), new Point(cx + 5.6f, cy - 2.0f), color, stroke);
                break;
            }
            case ReplyDraftStatusKind.Failed:
            {
                // CircleAlert
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy, 5.6f, color, s_stroke13);
                dc.DrawLine(new Point(cx, cy - 2.7f), new Point(cx, cy + 0.4f), color, stroke);
                ArcSpecialAiParts.DrawCircle(dc, cx, cy + 2.5f, 0.9f, color);
                break;
            }
            default:
            {
                // PenLine (Idle)
                dc.DrawLine(new Point(cx - 4.4f, cy + 4.4f), new Point(cx + 4.4f, cy + 4.4f), color, s_stroke12);
                dc.DrawLine(new Point(cx - 3.0f, cy + 2.2f), new Point(cx + 2.8f, cy - 3.6f), color, stroke);
                break;
            }
        }
    }

    private TextLayout GetCachedLayout(TextEngine engine, string text, float room)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _cachedLayout = null;
            _cachedLeaveLayout = null;
        }
        if (_cachedLayout is null || !string.Equals(_cachedText, text, StringComparison.Ordinal) || MathF.Abs(_cachedRoom - room) >= 0.5f)
        {
            _cachedLayout = engine.CreateLayout(text, s_statusParaStyle, room);
            _cachedText = text;
            _cachedRoom = room;
        }
        return _cachedLayout;
    }

    private TextLayout GetCachedLeaveLayout(TextEngine engine, string text, float room)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _cachedLayout = null;
            _cachedLeaveLayout = null;
        }
        if (_cachedLeaveLayout is null || !string.Equals(_cachedLeaveText, text, StringComparison.Ordinal) || MathF.Abs(_cachedLeaveRoom - room) >= 0.5f)
        {
            _cachedLeaveLayout = engine.CreateLayout(text, s_statusParaStyle, room);
            _cachedLeaveText = text;
            _cachedLeaveRoom = room;
        }
        return _cachedLeaveLayout;
    }

    internal static Color LerpColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }
}

/// <summary>
/// Retained zero-DOM-rebuild draft stream &amp; crossfade surface for <see cref="ReplyDraft"/>
/// (1:1 port of <c>ReplyDraftPending</c>, <c>ReplyDraftStreamText</c>, and <c>Rewrite</c> crossfade).
/// Renders:
/// <list type="bullet">
///   <item><b>Reading</b>: calm shimmering "Reading Maya's email" line holding 1-line height.</item>
///   <item><b>Streaming</b>: multi-span <see cref="ParagraphBuilder"/> layout where each appended 3–8 word chunk
///     fades in over 140ms on <c>cubic-bezier(0.2, 0, 0, 1)</c> using <see cref="ParagraphBuilder.BuildOrUpdateInPlace"/>.</item>
///   <item><b>RewriteCrossfade</b>: old dimmed draft fades out over 100ms while new draft fades in over 160ms rising 2px.</item>
/// </list>
/// </summary>
internal sealed class ReplyDraftStreamEngine
{
    private struct ChunkEntry
    {
        public string Text;
        public double Age;
    }

    private readonly List<ChunkEntry> _chunks = [];
    private ReplyDraftStreamVisualMode _mode = ReplyDraftStreamVisualMode.Hidden;
    private string _readingText = string.Empty;
    private double _shimmerPhase;

    // Rewrite crossfade state
    private string _rewriteOutText = string.Empty;
    private string _rewriteInText = string.Empty;
    private double _rewriteElapsed;

    // Cached layout for in-place recoloring during chunk fades
    private TextLayout? _streamLayout;
    private int _streamLayoutChunkCount;
    private float _streamLayoutWidth;
    private TextEngine? _streamLayoutEngine;

    // Spring-measured content height
    private double _currentHeight = ReplyDraftToken.DraftMinHeight;
    private double _heightVelocity;
    private double _targetHeight = ReplyDraftToken.DraftMinHeight;
    private bool _holdHeight;
    private double _heldMinHeight;

    public ReplyDraftStreamVisualMode Mode => _mode;
    public int ChunkCount => _chunks.Count;
    public double CurrentHeight => _currentHeight;
    public double TargetHeight => _targetHeight;
    public int PaintCount { get; private set; }

    public bool HasFadingChunks
    {
        get
        {
            for (int i = _chunks.Count - 1; i >= 0; i--)
            {
                if (_chunks[i].Age < ReplyDraftToken.ChunkFadeSeconds) return true;
            }
            return false;
        }
    }

    public bool IsRewriteCrossfading =>
        _mode == ReplyDraftStreamVisualMode.RewriteCrossfade
        && _rewriteElapsed < ReplyDraftToken.RewriteOutSeconds + ReplyDraftToken.RewriteInSeconds;

    public bool IsHeightAnimating =>
        Math.Abs(_currentHeight - _targetHeight) > 0.25 || Math.Abs(_heightVelocity) > 0.25;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_mode == ReplyDraftStreamVisualMode.Reading)
        {
            return level == ArcMotionLevel.Full || IsHeightAnimating;
        }
        if (_mode == ReplyDraftStreamVisualMode.Streaming)
        {
            return (level == ArcMotionLevel.Full && HasFadingChunks) || IsHeightAnimating;
        }
        if (_mode == ReplyDraftStreamVisualMode.RewriteCrossfade)
        {
            return IsRewriteCrossfading || IsHeightAnimating;
        }
        return false;
    }

    public void SetReading(string readingText, bool holdHeight)
    {
        _mode = ReplyDraftStreamVisualMode.Reading;
        _readingText = readingText ?? string.Empty;
        _shimmerPhase = 0.0;
        _chunks.Clear();
        _streamLayout = null;
        _streamLayoutChunkCount = 0;
        _holdHeight = holdHeight;
        if (holdHeight)
        {
            _heldMinHeight = Math.Max(_heldMinHeight, _currentHeight);
            _targetHeight = Math.Max(ReplyDraftToken.DraftMinHeight, _heldMinHeight);
        }
        else
        {
            _heldMinHeight = 0.0;
            _targetHeight = ReplyDraftToken.DraftMinHeight;
            _currentHeight = ReplyDraftToken.DraftMinHeight;
            _heightVelocity = 0.0;
        }
    }

    public void BeginStreaming(bool holdHeight)
    {
        _mode = ReplyDraftStreamVisualMode.Streaming;
        _chunks.Clear();
        _streamLayout = null;
        _streamLayoutChunkCount = 0;
        _holdHeight = holdHeight;
        if (!holdHeight)
        {
            _heldMinHeight = 0.0;
        }
    }

    public void AppendChunk(string chunk, ArcMotionLevel level)
    {
        if (string.IsNullOrEmpty(chunk)) return;
        if (_mode != ReplyDraftStreamVisualMode.Streaming)
        {
            BeginStreaming(_holdHeight);
        }
        double initialAge = level == ArcMotionLevel.Full ? 0.0 : ReplyDraftToken.ChunkFadeSeconds;
        _chunks.Add(new ChunkEntry { Text = chunk, Age = initialAge });
    }

    public void BeginRewriteCrossfade(string oldText, string newText, ArcMotionLevel level)
    {
        _rewriteOutText = oldText ?? string.Empty;
        _rewriteInText = newText ?? string.Empty;
        _rewriteElapsed = 0.0;
        _holdHeight = false;
        _heldMinHeight = 0.0;

        if (level != ArcMotionLevel.Full)
        {
            _mode = ReplyDraftStreamVisualMode.Hidden;
            return;
        }

        _mode = ReplyDraftStreamVisualMode.RewriteCrossfade;
    }

    public void Hide()
    {
        _mode = ReplyDraftStreamVisualMode.Hidden;
        _chunks.Clear();
        _streamLayout = null;
        _streamLayoutChunkCount = 0;
        _holdHeight = false;
        _heldMinHeight = 0.0;
    }

    public void Snap()
    {
        for (int i = 0; i < _chunks.Count; i++)
        {
            var c = _chunks[i];
            c.Age = ReplyDraftToken.ChunkFadeSeconds;
            _chunks[i] = c;
        }
        _currentHeight = _targetHeight;
        _heightVelocity = 0.0;
        if (_mode == ReplyDraftStreamVisualMode.RewriteCrossfade)
        {
            _mode = ReplyDraftStreamVisualMode.Hidden;
        }
    }

    public bool Step(double dt, ArcMotionLevel level, out bool rewriteFinished)
    {
        rewriteFinished = false;
        bool changed = false;

        if (_mode == ReplyDraftStreamVisualMode.Reading && level == ArcMotionLevel.Full)
        {
            _shimmerPhase = (_shimmerPhase + dt / ReplyDraftToken.ShimmerPeriodSeconds) % 1.0;
            changed = true;
        }
        else if (_mode == ReplyDraftStreamVisualMode.Streaming)
        {
            for (int i = 0; i < _chunks.Count; i++)
            {
                if (_chunks[i].Age < ReplyDraftToken.ChunkFadeSeconds)
                {
                    var c = _chunks[i];
                    c.Age = level == ArcMotionLevel.Full
                        ? Math.Min(ReplyDraftToken.ChunkFadeSeconds, c.Age + dt)
                        : ReplyDraftToken.ChunkFadeSeconds;
                    _chunks[i] = c;
                    changed = true;
                }
            }
        }
        else if (_mode == ReplyDraftStreamVisualMode.RewriteCrossfade)
        {
            double total = ReplyDraftToken.RewriteOutSeconds + ReplyDraftToken.RewriteInSeconds;
            if (level != ArcMotionLevel.Full)
            {
                _rewriteElapsed = total;
                _mode = ReplyDraftStreamVisualMode.Hidden;
                rewriteFinished = true;
                changed = true;
            }
            else
            {
                _rewriteElapsed += dt;
                changed = true;
                if (_rewriteElapsed >= total)
                {
                    _mode = ReplyDraftStreamVisualMode.Hidden;
                    rewriteFinished = true;
                }
            }
        }

        if (IsHeightAnimating)
        {
            if (level != ArcMotionLevel.Full)
            {
                _currentHeight = _targetHeight;
                _heightVelocity = 0.0;
                changed = true;
            }
            else if (ReplyDraftToken.StepCriticallyDamped(
                         ref _currentHeight,
                         ref _heightVelocity,
                         _targetHeight,
                         dt,
                         ReplyDraftToken.SettleOmega,
                         0.25,
                         0.25))
            {
                changed = true;
            }
        }

        return changed;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine, ArcMotionLevel level)
    {
        PaintCount++;
        if (_mode == ReplyDraftStreamVisualMode.Hidden || textEngine is null || bounds.Width <= 1f)
        {
            return;
        }

        float room = MathF.Max(1f, bounds.Width);
        if (_mode == ReplyDraftStreamVisualMode.Reading)
        {
            PaintReading(dc, room, tokens, textEngine, level);
            return;
        }

        if (_mode == ReplyDraftStreamVisualMode.Streaming)
        {
            PaintStreaming(dc, room, tokens, textEngine, level);
            return;
        }

        if (_mode == ReplyDraftStreamVisualMode.RewriteCrossfade)
        {
            PaintRewriteCrossfade(dc, room, tokens, textEngine);
        }
    }

    private static readonly ParagraphStyle s_draftParaNormal = new()
    {
        TextStyle = CreateDraftStyle(Color.Black),
        WhiteSpace = WhiteSpace.Normal,
    };
    private static readonly ParagraphStyle s_draftParaDefault = new()
    {
        TextStyle = CreateDraftStyle(Color.Black),
    };

    private TextLayout? _readingLayout;
    private string? _readingLayoutText;
    private float _readingLayoutWidth;
    private TextEngine? _readingLayoutEngine;

    private TextLayout? _crossfadeLayout;
    private string? _crossfadeLayoutText;
    private float _crossfadeLayoutWidth;
    private TextEngine? _crossfadeLayoutEngine;

    private void PaintReading(DrawingContext dc, float room, ArcDesignTokens tokens, TextEngine textEngine, ArcMotionLevel level)
    {
        Color col = tokens.TextMuted;
        if (level == ArcMotionLevel.Full)
        {
            float wave = 0.5f + 0.5f * MathF.Sin((float)(_shimmerPhase * Math.PI * 2.0));
            col = ReplyDraftStatusEngine.LerpColor(tokens.TextMuted, tokens.Foreground, 0.2f + 0.55f * wave);
        }

        if (_readingLayout is null || !ReferenceEquals(_readingLayoutEngine, textEngine)
            || !string.Equals(_readingLayoutText, _readingText, StringComparison.Ordinal)
            || MathF.Abs(_readingLayoutWidth - room) >= 0.5f)
        {
            _readingLayout = textEngine.CreateLayout(_readingText, s_draftParaNormal, room);
            _readingLayoutEngine = textEngine;
            _readingLayoutText = _readingText;
            _readingLayoutWidth = room;
        }
        UpdateMeasuredHeight(MathF.Max(ReplyDraftToken.DraftMinHeight, _readingLayout.Height));
        _readingLayout.Paint(dc, new Point(0f, 0f), new Paint(col));
    }

    private void PaintStreaming(DrawingContext dc, float room, ArcDesignTokens tokens, TextEngine textEngine, ArcMotionLevel level)
    {
        if (_chunks.Count == 0)
        {
            UpdateMeasuredHeight(ReplyDraftToken.DraftMinHeight);
            return;
        }

        var baseStyle = CreateDraftStyle(tokens.Foreground);
        var para = new ParagraphStyle { TextStyle = baseStyle, WhiteSpace = WhiteSpace.Normal };
        var builder = textEngine.CreateParagraphBuilder(para);

        for (int i = 0; i < _chunks.Count; i++)
        {
            var entry = _chunks[i];
            float alpha = level == ArcMotionLevel.Full && entry.Age < ReplyDraftToken.ChunkFadeSeconds
                ? (float)ReplyDraftToken.StandardEase(entry.Age / ReplyDraftToken.ChunkFadeSeconds)
                : 1f;

            if (alpha < 0.999f)
            {
                var spanStyle = CreateDraftStyle(ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha));
                builder.PushStyle(spanStyle);
                builder.AddText(entry.Text);
                builder.Pop();
            }
            else
            {
                builder.AddText(entry.Text);
            }
        }

        bool canUpdateInPlace = _streamLayout is not null
            && ReferenceEquals(_streamLayoutEngine, textEngine)
            && _streamLayoutChunkCount == _chunks.Count
            && MathF.Abs(_streamLayoutWidth - room) < 0.5f;

        if (canUpdateInPlace)
        {
            _streamLayout = builder.BuildOrUpdateInPlace(_streamLayout);
        }
        else
        {
            _streamLayout = builder.Build();
            _streamLayout.Layout(room);
            _streamLayoutEngine = textEngine;
            _streamLayoutChunkCount = _chunks.Count;
            _streamLayoutWidth = room;
        }

        UpdateMeasuredHeight(MathF.Max(ReplyDraftToken.DraftMinHeight, _streamLayout.Height));
        _streamLayout.Paint(dc, new Point(0f, 0f));
    }

    private void PaintRewriteCrossfade(DrawingContext dc, float room, ArcDesignTokens tokens, TextEngine textEngine)
    {
        if (_rewriteElapsed < ReplyDraftToken.RewriteOutSeconds)
        {
            double t = Math.Clamp(_rewriteElapsed / ReplyDraftToken.RewriteOutSeconds, 0.0, 1.0);
            float alpha = (float)(ReplyDraftToken.DimOpacity * (1.0 - ReplyDraftToken.StandardEase(t)));
            if (alpha > 0.01f && _rewriteOutText.Length > 0)
            {
                var layout = GetCachedCrossfadeLayout(textEngine, _rewriteOutText, room);
                UpdateMeasuredHeight(MathF.Max(ReplyDraftToken.DraftMinHeight, layout.Height));
                layout.Paint(dc, new Point(0f, 0f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha)));
            }
        }
        else
        {
            double t = Math.Clamp((_rewriteElapsed - ReplyDraftToken.RewriteOutSeconds) / ReplyDraftToken.RewriteInSeconds, 0.0, 1.0);
            double eased = ReplyDraftToken.StandardEase(t);
            float alpha = (float)eased;
            float riseY = ReplyDraftToken.RewriteRisePx * (1f - (float)eased);
            if (alpha > 0.01f && _rewriteInText.Length > 0)
            {
                var layout = GetCachedCrossfadeLayout(textEngine, _rewriteInText, room);
                UpdateMeasuredHeight(MathF.Max(ReplyDraftToken.DraftMinHeight, layout.Height));
                layout.Paint(dc, new Point(0f, riseY), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha)));
            }
        }
    }

    private TextLayout GetCachedCrossfadeLayout(TextEngine engine, string text, float room)
    {
        if (_crossfadeLayout is null || !ReferenceEquals(_crossfadeLayoutEngine, engine)
            || !string.Equals(_crossfadeLayoutText, text, StringComparison.Ordinal)
            || MathF.Abs(_crossfadeLayoutWidth - room) >= 0.5f)
        {
            _crossfadeLayout = engine.CreateLayout(text, s_draftParaDefault, room);
            _crossfadeLayoutEngine = engine;
            _crossfadeLayoutText = text;
            _crossfadeLayoutWidth = room;
        }
        return _crossfadeLayout;
    }

    private void UpdateMeasuredHeight(double measured)
    {
        double clamped = Math.Max(ReplyDraftToken.DraftMinHeight, measured);
        if (_holdHeight)
        {
            clamped = Math.Max(clamped, _heldMinHeight);
        }
        _targetHeight = clamped;
    }

    private static TextStyle CreateDraftStyle(Color color) => new()
    {
        FontFamilies = ReplyDraftToken.UiFonts,
        FontSize = ReplyDraftToken.DraftFontSize,
        LineHeight = new AwAUI.Text.LineHeight(new PixelLineHeight(ReplyDraftToken.DraftLineHeight)),
        FontWeight = FontWeight.Normal,
        Color = color,
    };
}

/// <summary>
/// Retained zero-DOM-rebuild Copy → Check spring-morph button renderer for <see cref="ReplyDraft"/>.
/// Smoothly morphs the Copy icon into a Checkmark and crossfades "Copy" ↔ "Copied" over 1.6s hold.
/// </summary>
internal sealed class ReplyDraftCopyEngine
{
    private static readonly Stroke s_copyStroke = new(1.3f);
    private static readonly Stroke s_checkStroke = new(1.6f);
    private static readonly ParagraphStyle s_copyParaStyle = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = ReplyDraftToken.UiFonts,
            FontSize = ReplyDraftToken.ActionFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private bool _copied;
    private double _holdElapsed;
    private double _morph;
    private double _morphVel;
    private string _copyLabel = "Copy";
    private string _copiedLabel = "Copied";
    private TextEngine? _cachedEngine;
    private TextLayout? _cachedLayout;
    private string? _cachedText;
    private float _cachedRoom;

    public bool IsCopied => _copied;
    public double MorphProgress => _morph;
    public int PaintCount { get; private set; }

    public void SetLabels(string copyLabel, string copiedLabel)
    {
        _copyLabel = string.IsNullOrEmpty(copyLabel) ? "Copy" : copyLabel;
        _copiedLabel = string.IsNullOrEmpty(copiedLabel) ? "Copied" : copiedLabel;
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_copied) return true;
        double target = _copied ? 1.0 : 0.0;
        return level == ArcMotionLevel.Full
            && (Math.Abs(_morph - target) > 0.01 || Math.Abs(_morphVel) > 0.01);
    }

    public void TriggerCopied(ArcMotionLevel level)
    {
        _copied = true;
        _holdElapsed = 0.0;
        if (level != ArcMotionLevel.Full)
        {
            _morph = 1.0;
            _morphVel = 0.0;
        }
    }

    public void Reset()
    {
        _copied = false;
        _holdElapsed = 0.0;
        _morph = 0.0;
        _morphVel = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (_copied)
        {
            _holdElapsed += dt;
            if (_holdElapsed >= ReplyDraftToken.CopyHoldSeconds)
            {
                _copied = false;
                _holdElapsed = 0.0;
                changed = true;
            }
        }

        double target = _copied ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            if (_morph != target)
            {
                _morph = target;
                _morphVel = 0.0;
                changed = true;
            }
        }
        else if (ReplyDraftToken.StepCriticallyDamped(ref _morph, ref _morphVel, target, dt, ReplyDraftToken.CopyMorphOmega, 0.005, 0.005))
        {
            changed = true;
        }

        return changed;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        float h = bounds.Height;
        if (h <= 1f || bounds.Width <= 1f) return;

        float m = (float)Math.Clamp(_morph, 0.0, 1.0);
        float glyphSize = ReplyDraftToken.ActionGlyphSize;
        float cx = glyphSize * 0.5f;
        float cy = h * 0.5f;

        Color copyCol = tokens.TextSecondary;
        Color checkCol = tokens.Success;

        // Morph Copy icon out
        float copyA = 1f - m;
        if (copyA > 0.02f)
        {
            float s = 0.72f + 0.28f * copyA;
            Color c = ArcSpecialAiParts.WithAlpha(copyCol, copyA);
            float rw = 6.8f * s;
            float rh = 7.4f * s;
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 1.4f * s, cy - 1.8f * s, rw, rh), 1.6f * s), c, s_copyStroke);
            dc.DrawLine(new Point(cx - 4.4f * s, cy + 2.2f * s), new Point(cx - 4.4f * s, cy - 4.6f * s), c, s_copyStroke);
            dc.DrawLine(new Point(cx - 4.4f * s, cy - 4.6f * s), new Point(cx + 1.8f * s, cy - 4.6f * s), c, s_copyStroke);
        }

        // Morph Check icon in
        if (m > 0.02f)
        {
            float s = 0.72f + 0.28f * m;
            Color c = ArcSpecialAiParts.WithAlpha(checkCol, m);
            dc.DrawLine(new Point(cx - 3.6f * s, cy + 0.2f * s), new Point(cx - 1.0f * s, cy + 2.8f * s), c, s_checkStroke);
            dc.DrawLine(new Point(cx - 1.0f * s, cy + 2.8f * s), new Point(cx + 4.0f * s, cy - 2.6f * s), c, s_checkStroke);
        }

        if (textEngine is null) return;
        float textX = glyphSize + 6f;
        float room = MathF.Max(1f, bounds.Width - textX);
        string activeLabel = m >= 0.5f ? _copiedLabel : _copyLabel;
        Color textCol = m >= 0.5f ? checkCol : copyCol;
        if (_cachedLayout is null || !ReferenceEquals(_cachedEngine, textEngine)
            || !string.Equals(_cachedText, activeLabel, StringComparison.Ordinal)
            || MathF.Abs(_cachedRoom - room) >= 0.5f)
        {
            _cachedEngine = textEngine;
            _cachedLayout = textEngine.CreateLayout(activeLabel, s_copyParaStyle, room);
            _cachedText = activeLabel;
            _cachedRoom = room;
        }
        _cachedLayout.Paint(dc, new Point(textX, (h - _cachedLayout.Height) * 0.5f), new Paint(textCol));
    }
}
