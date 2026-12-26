using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Css;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained 16×16 status icon engine (1:1 port of <c>TKCode.Arc.ToolCallStatusGlyph</c>):
/// <list type="bullet">
///   <item><c>Running</c>: r=6 ring track at 20% TextMuted + quarter arc spinning at 450°/s (0.8s/turn) in Full motion; Reduced holds spinner still with soft breathing opacity pulse; Off holds still.</item>
///   <item><c>Success</c>: checkmark polyline <c>(3.25, 8.25) → (6.5, 11.75) → (12.75, 4.75)</c> drawing in over 330 ms on standard curve after a 50 ms delay.</item>
///   <item><c>Error</c>: Lucide circle-alert in Danger.</item>
///   <item><c>Approval</c>: Lucide shield-question-mark in Accent.</item>
///   <item><c>Denied</c>: Lucide ban in TextMuted.</item>
/// </list>
/// Overlapping status swaps fade over 120 ms (ease-out) while scaling 0.6 ↔ 1 on <see cref="ToolCallTokens.SwapSpring"/>.
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class ToolCallStatusGlyphEngine
{
    private const float BoxSize = 16f;
    private static readonly Point Center = new(8f, 8f);
    private const float SpinnerRadius = 6f;
    private const float StrokeW = 1.75f;

    // Exact TKCode.Arc check polyline in 16×16 box: (3.25, 8.25) -> (6.5, 11.75) -> (12.75, 4.75)
    private static readonly Point s_chk0 = new(3.25f, 8.25f);
    private static readonly Point s_chk1 = new(6.5f, 11.75f);
    private static readonly Point s_chk2 = new(12.75f, 4.75f);
    private static readonly float s_chkLen1 = MathF.Sqrt((s_chk1.X - s_chk0.X) * (s_chk1.X - s_chk0.X) + (s_chk1.Y - s_chk0.Y) * (s_chk1.Y - s_chk0.Y));
    private static readonly float s_chkLen2 = MathF.Sqrt((s_chk2.X - s_chk1.X) * (s_chk2.X - s_chk1.X) + (s_chk2.Y - s_chk1.Y) * (s_chk2.Y - s_chk1.Y));
    private static readonly float s_chkTotal = s_chkLen1 + s_chkLen2;

    private static readonly VectorPath s_ringPath = VectorPath.FromEllipse(new Rect(Center.X - SpinnerRadius, Center.Y - SpinnerRadius, SpinnerRadius * 2f, SpinnerRadius * 2f));
    private static readonly VectorPath s_quarterArc = BuildQuarterArc(Center, SpinnerRadius, 24);
    private static readonly Stroke s_roundStroke = new(StrokeW, StrokeCap.Round, StrokeJoin.Round);

    private sealed class GlyphSlot
    {
        public ToolCallStatus Status;
        public bool Leaving;
        public double Opacity;
        public double FadeElapsed;
        public double FadeFrom;
        public double FadeTarget;
        public bool Fading;
        public ToolCallSpringScalar Scale;
        public double DrawElapsed;
        public bool DrawingCheck;
    }

    private readonly List<GlyphSlot> _glyphs = new(2);
    private bool _initialized;
    private ToolCallStatus _status = ToolCallStatus.Success;
    private double _spinAngle;
    private double _pulsePhase;

    public ToolCallStatus Status => _status;
    public double Angle => _spinAngle;
    public int GlyphCount => _glyphs.Count;
    public bool IsSpinning(ArcMotionLevel level) => HasRunningGlyph() && level == ArcMotionLevel.Full;
    public bool IsPulsing(ArcMotionLevel level) => HasRunningGlyph() && level == ArcMotionLevel.Reduced;

    public (double Opacity, double Scale, double Draw) Current
    {
        get
        {
            for (int i = _glyphs.Count - 1; i >= 0; i--)
            {
                var g = _glyphs[i];
                if (!g.Leaving)
                {
                    return (g.Opacity, g.Scale.Value, EvalCheckDraw(g));
                }
            }
            return (0.0, 0.0, 0.0);
        }
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        if (HasRunningGlyph()) return true;
        for (int i = 0; i < _glyphs.Count; i++)
        {
            var g = _glyphs[i];
            if (g.Fading || g.Scale.IsAnimating || g.DrawingCheck)
            {
                return true;
            }
        }
        return false;
    }

    public bool SetStatus(ToolCallStatus next, ArcMotionLevel level, bool animate)
    {
        if (_initialized && next == _status)
        {
            return false;
        }
        _initialized = true;
        _status = next;

        if (!animate || level != ArcMotionLevel.Full || _glyphs.Count == 0)
        {
            _glyphs.Clear();
            var slot = new GlyphSlot
            {
                Status = next,
                Opacity = 1.0,
                FadeTarget = 1.0,
                DrawElapsed = ToolCallTokens.CheckDelaySec + ToolCallTokens.CheckDrawSec,
                DrawingCheck = false,
            };
            slot.Scale.Jump(1.0);
            _glyphs.Add(slot);
            if (next == ToolCallStatus.Running)
            {
                _spinAngle = 0.0;
                _pulsePhase = 0.0;
            }
            return true;
        }

        // Full motion swap: outgoing fades 120ms ease-out + scales 1 -> 0.6; incoming fades 120ms ease-out + scales 0.6 -> 1.
        for (int i = 0; i < _glyphs.Count; i++)
        {
            var old = _glyphs[i];
            if (old.Leaving) continue;
            old.Leaving = true;
            old.FadeFrom = old.Opacity;
            old.FadeTarget = 0.0;
            old.FadeElapsed = 0.0;
            old.Fading = true;
            old.Scale.AnimateTo(0.6, ToolCallTokens.SwapSpring, animate: true);
        }

        var entering = new GlyphSlot
        {
            Status = next,
            Opacity = 0.0,
            FadeFrom = 0.0,
            FadeTarget = 1.0,
            FadeElapsed = 0.0,
            Fading = true,
            DrawElapsed = next == ToolCallStatus.Success ? 0.0 : ToolCallTokens.CheckDelaySec + ToolCallTokens.CheckDrawSec,
            DrawingCheck = next == ToolCallStatus.Success,
        };
        entering.Scale.Jump(0.6);
        entering.Scale.AnimateTo(1.0, ToolCallTokens.SwapSpring, animate: true);
        _glyphs.Add(entering);

        if (next == ToolCallStatus.Running)
        {
            _spinAngle = 0.0;
            _pulsePhase = 0.0;
        }
        return true;
    }

    public void Snap()
    {
        for (int i = _glyphs.Count - 1; i >= 0; i--)
        {
            if (_glyphs[i].Leaving)
            {
                _glyphs.RemoveAt(i);
            }
            else
            {
                var g = _glyphs[i];
                g.Opacity = 1.0;
                g.Fading = false;
                g.Scale.Jump(1.0);
                g.DrawingCheck = false;
                g.DrawElapsed = ToolCallTokens.CheckDelaySec + ToolCallTokens.CheckDrawSec;
            }
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            bool had = _glyphs.Count > 1;
            Snap();
            return had;
        }

        bool dirty = false;
        if (HasRunningGlyph())
        {
            if (level == ArcMotionLevel.Full)
            {
                _spinAngle = (_spinAngle + (360.0 / ToolCallTokens.SpinTurnSeconds) * dt) % 360.0;
                dirty = true;
            }
            else
            {
                _pulsePhase += dt;
                dirty = true;
            }
        }

        for (int i = _glyphs.Count - 1; i >= 0; i--)
        {
            var g = _glyphs[i];
            if (g.Fading)
            {
                g.FadeElapsed += dt;
                double p = Math.Clamp(g.FadeElapsed / ToolCallTokens.StatusSwapFadeSec, 0.0, 1.0);
                double eased = ToolCallTokens.EaseOut(p);
                g.Opacity = g.FadeFrom + (g.FadeTarget - g.FadeFrom) * eased;
                if (p >= 1.0)
                {
                    g.Opacity = g.FadeTarget;
                    g.Fading = false;
                }
                dirty = true;
            }

            if (g.Scale.Step(dt))
            {
                dirty = true;
            }

            if (g.DrawingCheck)
            {
                g.DrawElapsed += dt;
                if (g.DrawElapsed >= ToolCallTokens.CheckDelaySec + ToolCallTokens.CheckDrawSec)
                {
                    g.DrawElapsed = ToolCallTokens.CheckDelaySec + ToolCallTokens.CheckDrawSec;
                    g.DrawingCheck = false;
                }
                dirty = true;
            }

            if (g.Leaving && !g.Fading && !g.Scale.IsAnimating)
            {
                _glyphs.RemoveAt(i);
                dirty = true;
            }
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, ArcMotionLevel level, ToolCallIconCache icons)
    {
        if (_glyphs.Count == 0 || bounds.Width <= 0.5f || bounds.Height <= 0.5f)
        {
            return;
        }
        float size = MathF.Min(bounds.Width, bounds.Height);
        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        float unit = size / BoxSize;

        for (int i = 0; i < _glyphs.Count; i++)
        {
            var g = _glyphs[i];
            float alpha = (float)Math.Clamp(g.Opacity, 0.0, 1.0);
            if (alpha <= 0.002f) continue;

            float scale = (float)Math.Clamp(g.Scale.Value, 0.2, 1.3) * unit;
            dc.Save();
            dc.Translate(cx, cy);
            if (MathF.Abs(scale - 1f) > 0.001f)
            {
                dc.Transform(Matrix3x2.CreateScale(scale, scale));
            }
            dc.Translate(-8f, -8f);

            switch (g.Status)
            {
                case ToolCallStatus.Running:
                    PaintSpinner(dc, tokens, level, alpha);
                    break;
                case ToolCallStatus.Success:
                    PaintCheck(dc, tokens, alpha, (float)EvalCheckDraw(g));
                    break;
                case ToolCallStatus.Error:
                    icons.Draw(dc, ArcIcons.CircleAlert, new Rect(0f, 0f, BoxSize, BoxSize), WithA(tokens.Danger, alpha));
                    break;
                case ToolCallStatus.Approval:
                    icons.Draw(dc, ToolCallTokens.ShieldQuestion, new Rect(0f, 0f, BoxSize, BoxSize), WithA(tokens.Accent, alpha));
                    break;
                default:
                    icons.Draw(dc, ArcIcons.Ban, new Rect(0f, 0f, BoxSize, BoxSize), WithA(tokens.TextMuted, alpha));
                    break;
            }

            dc.Restore();
        }
    }

    private void PaintSpinner(DrawingContext dc, ArcDesignTokens tokens, ArcMotionLevel level, float alpha)
    {
        Color muted = tokens.TextMuted;
        dc.StrokePath(s_ringPath, WithA(muted, alpha * 0.20f), s_roundStroke);

        float arcAlpha = level == ArcMotionLevel.Reduced
            ? alpha * (float)ToolCallTokens.BusyPulseOpacity(_pulsePhase)
            : alpha;

        dc.Save();
        dc.Translate(Center.X, Center.Y);
        if (level == ArcMotionLevel.Full)
        {
            dc.Transform(Matrix3x2.CreateRotation((float)(_spinAngle * Math.PI / 180.0)));
        }
        dc.Translate(-Center.X, -Center.Y);
        dc.StrokePath(s_quarterArc, WithA(muted, arcAlpha), s_roundStroke);
        dc.Restore();
    }

    private static void PaintCheck(DrawingContext dc, ArcDesignTokens tokens, float alpha, float progress)
    {
        if (progress <= 0.001f) return;
        Color color = WithA(tokens.Success, alpha);
        float drawn = s_chkTotal * Math.Clamp(progress, 0f, 1f);

        float t1 = Math.Clamp(drawn / s_chkLen1, 0f, 1f);
        Point end1 = t1 >= 1f
            ? s_chk1
            : new Point(s_chk0.X + (s_chk1.X - s_chk0.X) * t1, s_chk0.Y + (s_chk1.Y - s_chk0.Y) * t1);
        dc.DrawLine(s_chk0, end1, color, s_roundStroke);

        if (drawn > s_chkLen1)
        {
            float t2 = Math.Clamp((drawn - s_chkLen1) / s_chkLen2, 0f, 1f);
            Point end2 = t2 >= 1f
                ? s_chk2
                : new Point(s_chk1.X + (s_chk2.X - s_chk1.X) * t2, s_chk1.Y + (s_chk2.Y - s_chk1.Y) * t2);
            dc.DrawLine(s_chk1, end2, color, s_roundStroke);
        }
    }

    private static double EvalCheckDraw(GlyphSlot g)
    {
        if (g.Status != ToolCallStatus.Success) return 1.0;
        if (!g.DrawingCheck) return 1.0;
        if (g.DrawElapsed <= ToolCallTokens.CheckDelaySec) return 0.0;
        double p = Math.Clamp((g.DrawElapsed - ToolCallTokens.CheckDelaySec) / ToolCallTokens.CheckDrawSec, 0.0, 1.0);
        return ToolCallTokens.StandardEase(p);
    }

    private bool HasRunningGlyph()
    {
        for (int i = 0; i < _glyphs.Count; i++)
        {
            if (_glyphs[i].Status == ToolCallStatus.Running) return true;
        }
        return false;
    }

    private static Color WithA(Color c, float alpha) => ArcSpecialAiParts.WithAlpha(c, c.A * Math.Clamp(alpha, 0f, 1f));

    private static VectorPath BuildQuarterArc(Point c, float r, int segments)
    {
        var pb = new PathBuilder();
        const float start = -MathF.PI * 0.5f;
        const float sweep = MathF.PI * 0.5f;
        for (int i = 0; i <= segments; i++)
        {
            float a = start + sweep * (i / (float)segments);
            float x = c.X + MathF.Cos(a) * r;
            float y = c.Y + MathF.Sin(a) * r;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }
}

/// <summary>
/// Retained single-line text engine with ellipsis truncation, <c>Rise</c>/<c>Fade</c>/<c>Lift</c> crossfade swap,
/// and 1.8 s 4.4 em bell-band shimmer sweep (1:1 port of <c>TKCode.Arc.ToolCallText</c>).
/// Zero steady-state per-frame allocations and zero DOM rebuilds.
/// </summary>
internal sealed class ToolCallTextEngine
{
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private sealed class LabelSlot
    {
        public required string Text;
        public Color Color;
        public bool Leaving;
        public ToolCallTextSwap Swap;
        public bool Shimmers;
        public double Sweep;
        public double Presence;
        public double Elapsed;
        public double Duration;
        public double StartPresence;
        public bool FullMotion;

        // Cached layout
        public TextEngine? Engine;
        public TextLayout? Layout;
        public float LayoutWidth = float.NaN;
        public float NaturalWidth;
        public float FontSize;
        public float LineHeight;
        public float LetterSpacing;
        public FontWeight Weight;
        public bool Tabular;
    }

    private readonly List<LabelSlot> _leaving = new(2);
    private LabelSlot? _current;
    private bool _shimmering;
    private double _pause = ToolCallTokens.ShimmerFirstDelaySec;
    private double _settle = 1.0; // 0 = dimmed/shimmering, 1 = solid
    private double _settleElapsed = ToolCallTokens.ShimmerSettleSec;
    private double _settleFrom = 1.0;
    private bool _settling;
    private bool _settleFull = true;

    // Cached paints (0 B/frame steady state)
    private Color _cachedSolid;
    private Color _cachedDim;
    private Color _cachedBandColor;
    private float _cachedBandHalf;
    private bool _hasSolid;
    private bool _hasDim;
    private bool _hasBand;
    private Paint _solidPaint;
    private Paint _dimPaint;
    private Paint _bandPaint;

    public string CurrentText => _current?.Text ?? string.Empty;
    public bool IsShimmering => _shimmering;
    public double Sweep => _current?.Sweep ?? 0.0;
    public int DrawnCount => _leaving.Count + (_current is null ? 0 : 1);
    public ToolCallTextSwap SwapMode { get; set; } = ToolCallTextSwap.Rise;
    public float FontSize { get; set; } = ToolCallTokens.TitleFontSize;
    public float LineHeight { get; set; } = ToolCallTokens.TitleLineHeight;
    public float LetterSpacing { get; set; } = ToolCallTokens.TitleLetterSpacing;
    public FontWeight FontWeight { get; set; } = FontWeight.Normal;
    public bool Tabular { get; set; }
    public bool AlignRight { get; set; }

    public void ApplyStyle(ComputedStyle? style, string sizeVar, string lineHeightVar, float defaultSize, float defaultLineHeight)
    {
        float fs = SpecialAiCssMetrics.ResolveFontSize(style, sizeVar, defaultSize);
        float lh = SpecialAiCssMetrics.ResolveLineHeight(style, lineHeightVar, fs, defaultSize, defaultLineHeight);
        if (MathF.Abs(FontSize - fs) > 0.05f) FontSize = fs;
        if (MathF.Abs(LineHeight - lh) > 0.05f) LineHeight = lh;
    }

    /// <summary>Exact TKCode.Arc band center: <c>t * width + (2t - 1) * 2.2 * em</c>.</summary>
    public static double BandCenter(double t, double width, double em)
        => t * width + (2.0 * t - 1.0) * ToolCallTokens.ShimmerBandEm * em;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        if (_leaving.Count > 0) return true;
        if (_current is { } cur && cur.Elapsed < cur.Duration) return true;
        if (_settling) return true;
        if (_shimmering && level == ArcMotionLevel.Full) return true;
        return false;
    }

    public bool Configure(string text, Color color, bool isShimmering, ArcMotionLevel level, bool animate)
    {
        text ??= string.Empty;
        bool textChanged = _current is null || !string.Equals(_current.Text, text, StringComparison.Ordinal);
        bool shimmerChanged = _shimmering != isShimmering;
        bool colorChanged = _current is not null && !_current.Color.Equals(color);

        if (_current is null || !animate || level == ArcMotionLevel.Off)
        {
            _leaving.Clear();
            _shimmering = isShimmering;
            _settle = isShimmering && level != ArcMotionLevel.Off ? 0.0 : 1.0;
            _settling = false;
            _pause = ToolCallTokens.ShimmerFirstDelaySec;
            if (_current is null || textChanged)
            {
                _current = new LabelSlot
                {
                    Text = text,
                    Color = color,
                    Shimmers = isShimmering,
                    Presence = 1.0,
                    Elapsed = 1.0,
                    Duration = 0.0,
                };
            }
            else
            {
                _current.Color = color;
                _current.Shimmers = isShimmering;
                _current.Presence = 1.0;
                _current.Elapsed = _current.Duration;
            }
            return textChanged || shimmerChanged || colorChanged;
        }

        if (textChanged)
        {
            bool full = level == ArcMotionLevel.Full;
            var outgoing = _current;
            outgoing.Leaving = true;
            outgoing.Swap = SwapMode;
            outgoing.Shimmers = outgoing.Shimmers && _settle < 0.999;
            outgoing.StartPresence = Math.Clamp(outgoing.Presence, 0.0, 1.0);
            outgoing.Elapsed = 0.0;
            outgoing.FullMotion = full;
            outgoing.Duration = full
                ? SwapMode == ToolCallTextSwap.Lift
                    ? ToolCallTokens.TextLiftExitSec
                    : ToolCallTokens.TextRiseExitSec
                : ToolCallTokens.TextReducedExitSec;
            _leaving.Add(outgoing);

            _shimmering = isShimmering;
            _current = new LabelSlot
            {
                Text = text,
                Color = color,
                Swap = SwapMode,
                Shimmers = isShimmering,
                Presence = full ? 0.0 : 1.0,
                StartPresence = full ? 0.0 : 1.0,
                Elapsed = full ? 0.0 : 1.0,
                Duration = full
                    ? SwapMode == ToolCallTextSwap.Rise ? ToolCallTokens.TextRiseEnterSec : ToolCallTokens.TextFadeSec
                    : 0.0,
                FullMotion = full,
            };
            _pause = ToolCallTokens.ShimmerFirstDelaySec;
            _settle = isShimmering ? 0.0 : 1.0;
            _settling = false;
            return true;
        }

        if (colorChanged)
        {
            _current.Color = color;
        }

        if (shimmerChanged)
        {
            _shimmering = isShimmering;
            _current.Shimmers = isShimmering;
            if (isShimmering)
            {
                _settle = 0.0;
                _settling = false;
                _pause = ToolCallTokens.ShimmerFirstDelaySec;
                _current.Sweep = 0.0;
            }
            else
            {
                _settleFrom = _settle;
                _settleElapsed = 0.0;
                _settleFull = level == ArcMotionLevel.Full;
                _settling = true;
            }
            return true;
        }

        return colorChanged;
    }

    public void Snap(ArcMotionLevel level)
    {
        _leaving.Clear();
        if (_current is not null)
        {
            _current.Presence = 1.0;
            _current.Elapsed = _current.Duration;
        }
        _settling = false;
        _settle = _shimmering && level != ArcMotionLevel.Off ? 0.0 : 1.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            bool had = _leaving.Count > 0 || _settling;
            Snap(level);
            return had;
        }

        bool dirty = false;

        // Leaving texts fade out; any active shimmer speeds up 3× as it exits
        for (int i = _leaving.Count - 1; i >= 0; i--)
        {
            var slot = _leaving[i];
            slot.Elapsed += dt;
            if (slot.Shimmers && slot.Sweep > 0.0 && slot.Sweep < 1.0 && level == ArcMotionLevel.Full)
            {
                slot.Sweep = Math.Min(1.0, slot.Sweep + 3.0 * dt / ToolCallTokens.ShimmerSweepSec);
            }
            double p = slot.Duration <= 0.0001 ? 1.0 : Math.Clamp(slot.Elapsed / slot.Duration, 0.0, 1.0);
            double eased = slot.FullMotion
                ? (slot.Swap == ToolCallTextSwap.Fade ? ToolCallTokens.EaseOut(p) : ToolCallTokens.StandardEase(p))
                : p;
            slot.Presence = slot.StartPresence * (1.0 - eased);
            dirty = true;
            if (p >= 1.0)
            {
                _leaving.RemoveAt(i);
            }
        }

        // Entering current text
        if (_current is { } cur)
        {
            if (cur.Elapsed < cur.Duration)
            {
                cur.Elapsed += dt;
                double p = Math.Clamp(cur.Elapsed / cur.Duration, 0.0, 1.0);
                double eased = cur.Swap == ToolCallTextSwap.Fade
                    ? ToolCallTokens.EaseOut(p)
                    : ToolCallTokens.EnterEase(p);
                cur.Presence = eased;
                if (p >= 1.0)
                {
                    cur.Presence = 1.0;
                }
                dirty = true;
            }

            // Shimmer sweep (1.8 s pass, 0.6 s rest, 0.3 s first delay)
            if (_shimmering && level == ArcMotionLevel.Full)
            {
                double left = dt;
                if (_pause > 0.0)
                {
                    _pause -= left;
                    left = _pause < 0.0 ? -_pause : 0.0;
                    if (_pause <= 0.0)
                    {
                        _pause = 0.0;
                        if (cur.Sweep >= 1.0)
                        {
                            cur.Sweep = 0.0;
                        }
                    }
                }
                if (left > 0.0)
                {
                    cur.Sweep = Math.Min(1.0, cur.Sweep + left / ToolCallTokens.ShimmerSweepSec);
                    if (cur.Sweep >= 1.0)
                    {
                        _pause = ToolCallTokens.ShimmerRestSec;
                    }
                }
                dirty = true;
            }
        }

        // Shimmer settle back to solid (360 ms Full, 120 ms Reduced)
        if (_settling)
        {
            _settleElapsed += dt;
            double dur = _settleFull ? ToolCallTokens.ShimmerSettleSec : 0.120;
            double p = Math.Clamp(_settleElapsed / dur, 0.0, 1.0);
            double eased = _settleFull ? ToolCallTokens.StandardEase(p) : p;
            _settle = _settleFrom + (1.0 - _settleFrom) * eased;
            if (p >= 1.0)
            {
                _settle = 1.0;
                _settling = false;
            }
            dirty = true;
        }

        return dirty;
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        float height = LineHeight > 0f ? LineHeight : FontSize * 1.4f;
        if (_current is null || string.IsNullOrEmpty(_current.Text))
        {
            return new Size(0f, height);
        }
        EnsureNaturalWidth(_current, engine);
        float w = float.IsFinite(availableWidth) ? MathF.Min(MathF.Ceiling(_current.NaturalWidth), availableWidth) : MathF.Ceiling(_current.NaturalWidth);
        return new Size(MathF.Max(0f, w), height);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, Color mutedColor, ArcMotionLevel level)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f)
        {
            return;
        }
        dc.Save();
        // Slight vertical breathing room for 0.3em rise/lift swap without clipping ascenders
        dc.ClipRect(new Rect(-1f, -6f, bounds.Width + 2f, bounds.Height + 12f));

        for (int i = 0; i < _leaving.Count; i++)
        {
            var slot = _leaving[i];
            float q = (float)Math.Clamp(slot.Presence, 0.0, 1.0);
            if (q <= 0.002f) continue;
            float dy = slot.FullMotion && slot.Swap == ToolCallTextSwap.Rise ? -0.24f * FontSize * (1f - q) : 0f;
            PaintSlot(dc, engine, slot, bounds, mutedColor, level, q, dy);
        }

        if (_current is { } cur && !string.IsNullOrEmpty(cur.Text))
        {
            float p = (float)Math.Clamp(cur.Presence, 0.0, 1.0);
            if (p > 0.002f)
            {
                float dy = cur.FullMotion
                    ? cur.Swap switch
                    {
                        ToolCallTextSwap.Rise => 0.30f * FontSize * (1f - p),
                        ToolCallTextSwap.Lift => 2.0f * (1f - p),
                        _ => 0f,
                    }
                    : 0f;
                PaintSlot(dc, engine, cur, bounds, mutedColor, level, p, dy);
            }
        }

        dc.Restore();
    }

    private void PaintSlot(
        DrawingContext dc,
        TextEngine engine,
        LabelSlot slot,
        Size bounds,
        Color mutedColor,
        ArcMotionLevel level,
        float alpha,
        float dy)
    {
        var layout = EnsureLayout(slot, engine, bounds.Width);
        float textWidth = MathF.Min(bounds.Width, slot.NaturalWidth);
        float x = AlignRight ? MathF.Max(0f, bounds.Width - textWidth) : 0f;
        float y = (bounds.Height - layout.Height) * 0.5f + dy;

        EnsurePaints(slot.Color, mutedColor);

        double settle = slot.Leaving ? (slot.Shimmers ? 0.0 : 1.0) : Math.Clamp(_settle, 0.0, 1.0);
        if ((!slot.Shimmers && settle >= 0.999) || level == ArcMotionLevel.Off)
        {
            PaintWithAlpha(dc, layout, x, y, _solidPaint, alpha);
            return;
        }

        // Dimmed base (Oklab 12% foreground into muted)
        PaintWithAlpha(dc, layout, x, y, _dimPaint, alpha);
        if (settle > 0.002)
        {
            PaintWithAlpha(dc, layout, x, y, _solidPaint, alpha * (float)settle);
        }

        // Sweeping 4.4em bell-shaped highlight band in Full motion (0 B/frame via CTM translation)
        if (level == ArcMotionLevel.Full && slot.Sweep > 0.0 && slot.Sweep < 1.0 && _hasBand)
        {
            float centerX = x + (float)BandCenter(slot.Sweep, textWidth, FontSize);
            bool pushed = alpha < 0.995f;
            if (pushed) dc.PushLayer(new LayerOptions(alpha));
            dc.Save();
            dc.Translate(centerX, 0f);
            layout.Paint(dc, new Point(x - centerX, y), _bandPaint);
            dc.Restore();
            if (pushed) dc.PopLayer();
        }
    }

    private void EnsurePaints(Color solidColor, Color mutedColor)
    {
        Color dimColor = Oklch.MixOklab(mutedColor, solidColor, 0.12);
        float bandHalf = (float)(FontSize * ToolCallTokens.ShimmerBandEm);

        if (!_hasSolid || !_cachedSolid.Equals(solidColor))
        {
            _hasSolid = true;
            _cachedSolid = solidColor;
            _solidPaint = new Paint(solidColor);
        }
        if (!_hasDim || !_cachedDim.Equals(dimColor))
        {
            _hasDim = true;
            _cachedDim = dimColor;
            _dimPaint = new Paint(dimColor);
        }
        if (!_hasBand || !_cachedBandColor.Equals(solidColor) || MathF.Abs(_cachedBandHalf - bandHalf) > 0.1f)
        {
            _hasBand = true;
            _cachedBandColor = solidColor;
            _cachedBandHalf = bandHalf;
            // Exact TKCode.Arc bell stops: 0, .5, .9, 1, .9, .5, 0 at 0, 25, 40, 50, 60, 75, 100%
            Span<GradientStop> stops =
            [
                new GradientStop(0.00f, Oklch.WithAlpha(solidColor, 0.00)),
                new GradientStop(0.25f, Oklch.WithAlpha(solidColor, 0.50 * solidColor.A)),
                new GradientStop(0.40f, Oklch.WithAlpha(solidColor, 0.90 * solidColor.A)),
                new GradientStop(0.50f, solidColor),
                new GradientStop(0.60f, Oklch.WithAlpha(solidColor, 0.90 * solidColor.A)),
                new GradientStop(0.75f, Oklch.WithAlpha(solidColor, 0.50 * solidColor.A)),
                new GradientStop(1.00f, Oklch.WithAlpha(solidColor, 0.00)),
            ];
            _bandPaint = new Paint(new LinearGradientBrush(new Point(-bandHalf, 0f), new Point(bandHalf, 0f), stops));
        }
    }

    private void EnsureNaturalWidth(LabelSlot slot, TextEngine engine)
    {
        if (ReferenceEquals(slot.Engine, engine)
            && !float.IsNaN(slot.LayoutWidth)
            && MathF.Abs(slot.FontSize - FontSize) < 0.05f
            && MathF.Abs(slot.LineHeight - LineHeight) < 0.05f
            && MathF.Abs(slot.LetterSpacing - LetterSpacing) < 0.01f
            && slot.Weight == FontWeight
            && slot.Tabular == Tabular)
        {
            return;
        }
        var natural = CreateLayout(engine, slot.Text, float.PositiveInfinity);
        slot.NaturalWidth = natural.Width;
        slot.Engine = engine;
        slot.Layout = natural;
        slot.LayoutWidth = float.PositiveInfinity;
        slot.FontSize = FontSize;
        slot.LineHeight = LineHeight;
        slot.LetterSpacing = LetterSpacing;
        slot.Weight = FontWeight;
        slot.Tabular = Tabular;
    }

    private TextLayout EnsureLayout(LabelSlot slot, TextEngine engine, float maxWidth)
    {
        EnsureNaturalWidth(slot, engine);
        bool fits = slot.NaturalWidth <= maxWidth + 0.5f;
        float targetWidth = fits ? float.PositiveInfinity : MathF.Floor(MathF.Max(8f, maxWidth));
        if (slot.Layout is not null &&
            (float.IsPositiveInfinity(targetWidth) ? float.IsPositiveInfinity(slot.LayoutWidth) : MathF.Abs(slot.LayoutWidth - targetWidth) <= 0.75f))
        {
            return slot.Layout;
        }
        slot.Layout = CreateLayout(engine, slot.Text, targetWidth);
        slot.LayoutWidth = targetWidth;
        return slot.Layout;
    }

    private TextLayout CreateLayout(TextEngine engine, string text, float maxWidth)
    {
        var style = new TextStyle
        {
            FontFamilies = ToolCallTokens.UiFonts,
            FontSize = FontSize,
            FontWeight = FontWeight,
            Color = Color.Black,
            LetterSpacing = LetterSpacing,
            LineHeight = LineHeight > 0f ? new LineHeight(new PixelLineHeight(LineHeight)) : default,
            Features = Tabular ? s_tabular : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = float.IsFinite(maxWidth) ? ParagraphStyle.HorizontalEllipsis : null,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        return engine.CreateLayout(text, para, maxWidth);
    }

    private static void PaintWithAlpha(DrawingContext dc, TextLayout layout, float x, float y, Paint paint, float alpha)
    {
        if (alpha >= 0.995f)
        {
            layout.Paint(dc, new Point(x, y), paint);
            return;
        }
        dc.PushLayer(new LayerOptions(Math.Clamp(alpha, 0f, 1f)));
        layout.Paint(dc, new Point(x, y), paint);
        dc.PopLayer();
    }
}

/// <summary>
/// Retained 16×16 (or 14×14) chevron engine: rotates 0° ↔ 180° on <see cref="ToolCallTokens.ChevronSpring"/>
/// and smoothly blends hover foreground (<c>TextMuted</c> ↔ <c>TextSecondary</c>) with 0 DOM rebuilds.
/// </summary>
internal sealed class ToolCallChevronEngine
{
    private ToolCallSpringScalar _angle;
    private double _hover;
    private double _hoverTarget;
    private bool _initialized;

    public double Angle => _angle.Value;
    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && (_angle.IsAnimating || Math.Abs(_hover - _hoverTarget) > 0.002);

    public bool SetExpanded(bool expanded, ArcMotionLevel level, bool animate)
    {
        double target = expanded ? 180.0 : 0.0;
        if (!_initialized)
        {
            _initialized = true;
            _angle.Jump(target);
            return true;
        }
        bool anim = animate && level == ArcMotionLevel.Full;
        double before = _angle.Target;
        _angle.AnimateTo(target, ToolCallTokens.ChevronSpring, anim, restDelta: 0.2);
        return Math.Abs(before - target) > 0.1;
    }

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

    public void Snap()
    {
        _angle.Jump(_angle.Target);
        _hover = _hoverTarget;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            bool changed = _angle.IsAnimating || Math.Abs(_hover - _hoverTarget) > 0.002;
            Snap();
            return changed;
        }
        bool dirty = _angle.Step(dt, restDelta: 0.25, restVelocity: 0.5);
        if (Math.Abs(_hover - _hoverTarget) > 0.002)
        {
            double step = dt / ToolCallTokens.HoverFadeSec;
            _hover = _hoverTarget > _hover
                ? Math.Min(_hoverTarget, _hover + step)
                : Math.Max(_hoverTarget, _hover - step);
            dirty = true;
        }
        return dirty;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, ToolCallIconCache icons, float iconSize = 0f)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f) return;
        float resolvedSize = iconSize > 0.5f ? iconSize : MathF.Min(bounds.Width, bounds.Height);
        Color color = _hover <= 0.001
            ? tokens.TextMuted
            : _hover >= 0.999
                ? tokens.TextSecondary
                : Oklch.MixOklab(tokens.TextMuted, tokens.TextSecondary, _hover);
        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        dc.Save();
        dc.Translate(cx, cy);
        if (Math.Abs(_angle.Value) > 0.1)
        {
            dc.Transform(Matrix3x2.CreateRotation((float)(_angle.Value * Math.PI / 180.0)));
        }
        icons.Draw(dc, ArcIcons.ChevronDown, new Rect(-resolvedSize * 0.5f, -resolvedSize * 0.5f, resolvedSize, resolvedSize), color);
        dc.Restore();
    }
}

/// <summary>
/// Retained syntax-tinted JSON renderer (1:1 port of <c>TKCode.Arc.ToolCallJsonView</c>):
/// mono 12/20 lines cached per-line as <see cref="Paragraph"/>s with OKLab-mixed syntax colors:
/// <list type="bullet">
///   <item>Key: <c>Foreground</c></item>
///   <item>String: <c>Oklch.MixOklab(Foreground, Success, 0.80)</c></item>
///   <item>Number: <c>Oklch.MixOklab(Foreground, Warning, 0.82)</c></item>
///   <item>Literal (<c>true</c>/<c>false</c>/<c>null</c>): <c>TextMuted</c></item>
///   <item>Punctuation: <c>TextSecondary</c></item>
/// </list>
/// Rebuilds layouts only when the JSON text or theme changes — zero per-frame allocations.
/// </summary>
internal sealed class ToolCallJsonEngine
{
    private string _json = string.Empty;
    private ToolCallJsonToken[][] _lines = [];
    private TextLayout?[] _paragraphs = [];
    private TextEngine? _engine;
    private uint _paletteStamp;
    private float _maxLineWidth;

    public int LineCount => _lines.Length;
    public IReadOnlyList<ToolCallJsonToken[]> Lines => _lines;
    public float NaturalHeight => _lines.Length * ToolCallTokens.JsonLineHeight;

    public static Color ColorFor(ToolCallJsonTokenKind kind, ArcDesignTokens tokens) => kind switch
    {
        ToolCallJsonTokenKind.Key => tokens.Foreground,
        ToolCallJsonTokenKind.String => Oklch.MixOklab(tokens.Foreground, tokens.Success, 0.80),
        ToolCallJsonTokenKind.Number => Oklch.MixOklab(tokens.Foreground, tokens.Warning, 0.82),
        ToolCallJsonTokenKind.Literal => tokens.TextMuted,
        _ => tokens.TextSecondary,
    };

    public bool SetJson(string json)
    {
        json ??= string.Empty;
        if (string.Equals(_json, json, StringComparison.Ordinal))
        {
            return false;
        }
        _json = json;
        _lines = ToolCallJson.Tokenize(json);
        _paragraphs = [];
        _maxLineWidth = 0f;
        return true;
    }

    public void InvalidateTheme() => _paletteStamp = 0;

    public Size Measure(TextEngine engine, ArcDesignTokens tokens)
    {
        EnsureBuilt(engine, tokens);
        return new Size(MathF.Ceiling(_maxLineWidth), _lines.Length * ToolCallTokens.JsonLineHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, ArcDesignTokens tokens)
    {
        EnsureBuilt(engine, tokens);
        for (int i = 0; i < _paragraphs.Length; i++)
        {
            _paragraphs[i]?.Paint(dc, new Point(0f, i * ToolCallTokens.JsonLineHeight));
        }
    }

    private void EnsureBuilt(TextEngine engine, ArcDesignTokens tokens)
    {
        uint stamp = ComputeStamp(tokens);
        if (_paragraphs.Length == _lines.Length && ReferenceEquals(_engine, engine) && _paletteStamp == stamp)
        {
            return;
        }
        _engine = engine;
        _paletteStamp = stamp;
        _paragraphs = new TextLayout?[_lines.Length];
        _maxLineWidth = 0f;

        var styles = new TextStyle[5];
        for (int k = 0; k < 5; k++)
        {
            styles[k] = new TextStyle
            {
                FontFamilies = ToolCallTokens.MonoFonts,
                FontSize = ToolCallTokens.JsonTextSize,
                FontWeight = FontWeight.Normal,
                Color = ColorFor((ToolCallJsonTokenKind)k, tokens),
                LineHeight = new LineHeight(new PixelLineHeight(ToolCallTokens.JsonLineHeight)),
            };
        }
        var paraStyle = new ParagraphStyle
        {
            TextStyle = styles[0],
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };

        for (int i = 0; i < _lines.Length; i++)
        {
            var tokensLine = _lines[i];
            if (tokensLine.Length == 0) continue;
            var pb = engine.CreateParagraphBuilder(paraStyle);
            for (int t = 0; t < tokensLine.Length; t++)
            {
                pb.PushStyle(styles[(int)tokensLine[t].Kind]);
                pb.AddText(tokensLine[t].Text);
                pb.Pop();
            }
            var p = pb.Build();
            p.Layout(float.PositiveInfinity);
            _paragraphs[i] = p;
            _maxLineWidth = MathF.Max(_maxLineWidth, p.Width);
        }
    }

    private static uint ComputeStamp(ArcDesignTokens t)
    {
        unchecked
        {
            uint h = ToolCallTokens.PackRgba(t.Foreground);
            h = (h * 16777619u) ^ ToolCallTokens.PackRgba(t.Success);
            h = (h * 16777619u) ^ ToolCallTokens.PackRgba(t.Warning);
            h = (h * 16777619u) ^ ToolCallTokens.PackRgba(t.TextMuted);
            h = (h * 16777619u) ^ ToolCallTokens.PackRgba(t.TextSecondary);
            return h == 0u ? 1u : h;
        }
    }
}

/// <summary>
/// Retained row meta + optional live running elapsed duration engine (tabular digits, 0 DOM rebuilds per frame).
/// </summary>
internal sealed class ToolCallMetaEngine
{
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private string? _text;
    private bool _liveRunning;
    private double _elapsedSeconds;
    private string _formattedLive = string.Empty;
    private double _opacity = 1.0;
    private double _targetOpacity = 1.0;
    private bool _fading;

    private TextEngine? _engine;
    private string? _cachedText;
    private TextLayout? _layout;
    private float _lastMeasuredWidth = -1f;

    public string? DisplayedText => _liveRunning ? _formattedLive : _text;

    public bool IsAnimating(ArcMotionLevel level)
        => (_liveRunning && level != ArcMotionLevel.Off) || (_fading && level == ArcMotionLevel.Full);

    public bool Configure(string? staticMeta, bool liveRunning, ArcMotionLevel level, bool animate)
    {
        bool changed = false;
        if (_liveRunning != liveRunning)
        {
            _liveRunning = liveRunning;
            if (liveRunning)
            {
                _elapsedSeconds = 0.0;
                _formattedLive = ToolCallFormat.FormatDuration(TimeSpan.Zero);
            }
            changed = true;
        }
        if (!string.Equals(_text, staticMeta, StringComparison.Ordinal))
        {
            _text = staticMeta;
            changed = true;
        }

        string? shown = DisplayedText;
        double nextTarget = string.IsNullOrEmpty(shown) ? 0.0 : 1.0;
        if (Math.Abs(_targetOpacity - nextTarget) > 0.001)
        {
            _targetOpacity = nextTarget;
            if (animate && level == ArcMotionLevel.Full)
            {
                _fading = true;
            }
            else
            {
                _opacity = nextTarget;
                _fading = false;
            }
            changed = true;
        }
        return changed;
    }

    public bool Step(double dt, ArcMotionLevel level) => Step(dt, level, out _);

    public bool Step(double dt, ArcMotionLevel level, out bool layoutChanged)
    {
        bool dirty = false;
        layoutChanged = false;
        if (_liveRunning)
        {
            _elapsedSeconds += dt;
            string formatted = ToolCallFormat.FormatDuration(TimeSpan.FromSeconds(_elapsedSeconds));
            if (!string.Equals(formatted, _formattedLive, StringComparison.Ordinal))
            {
                _formattedLive = formatted;
                dirty = true;
                if (_engine is not null)
                {
                    float nextW = MathF.Ceiling(EnsureLayout(_engine, formatted).Width);
                    if (nextW != _lastMeasuredWidth)
                    {
                        layoutChanged = true;
                    }
                }
                else
                {
                    layoutChanged = true;
                }
            }
        }
        if (_fading)
        {
            if (level != ArcMotionLevel.Full)
            {
                _opacity = _targetOpacity;
                _fading = false;
                dirty = true;
            }
            else
            {
                double step = dt / ToolCallTokens.HoverFadeSec;
                _opacity = _targetOpacity > _opacity
                    ? Math.Min(_targetOpacity, _opacity + step)
                    : Math.Max(_targetOpacity, _opacity - step);
                if (Math.Abs(_opacity - _targetOpacity) <= 0.002)
                {
                    _opacity = _targetOpacity;
                    _fading = false;
                }
                dirty = true;
            }
        }
        return dirty;
    }

    private float _fontSize = ToolCallTokens.MetaFontSize;
    private float _lineHeight = ToolCallTokens.MetaLineHeight;
    private float _cachedFontSize;
    private float _cachedLineHeight;

    public void ApplyStyle(ComputedStyle? style)
    {
        float fs = SpecialAiCssMetrics.ResolveFontSize(style, "--arc-tool-call-meta-size", ToolCallTokens.MetaFontSize);
        float lh = SpecialAiCssMetrics.ResolveLineHeight(style, "--arc-tool-call-meta-line-height", fs, ToolCallTokens.MetaFontSize, ToolCallTokens.MetaLineHeight);
        if (MathF.Abs(_fontSize - fs) > 0.05f) _fontSize = fs;
        if (MathF.Abs(_lineHeight - lh) > 0.05f) _lineHeight = lh;
    }

    public Size Measure(TextEngine engine, ComputedStyle? style = null)
    {
        if (style is not null) ApplyStyle(style);
        string? text = DisplayedText;
        if (string.IsNullOrEmpty(text))
        {
            _lastMeasuredWidth = 0f;
            return new Size(0f, _lineHeight);
        }
        var layout = EnsureLayout(engine, text);
        float w = MathF.Ceiling(layout.Width);
        _lastMeasuredWidth = w;
        return new Size(w, _lineHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens, ComputedStyle? style = null)
    {
        if (style is not null) ApplyStyle(style);
        string? text = DisplayedText;
        if (string.IsNullOrEmpty(text) || _opacity <= 0.002)
        {
            return;
        }
        var layout = EnsureLayout(engine, text);
        float x = MathF.Max(0f, bounds.Width - layout.Width);
        float y = (bounds.Height - layout.Height) * 0.5f;
        var paint = new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * (float)_opacity));
        layout.Paint(dc, new Point(x, y), paint);
    }

    private TextLayout EnsureLayout(TextEngine engine, string text)
    {
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && string.Equals(_cachedText, text, StringComparison.Ordinal)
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
            Color = Color.Black,
            LineHeight = new LineHeight(new PixelLineHeight(_lineHeight)),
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
        _cachedFontSize = _fontSize;
        _cachedLineHeight = _lineHeight;
        return _layout;
    }
}

/// <summary>
/// Retained overlapping tool-mark disc stack engine for <see cref="ToolCallGroup"/>
/// (1:1 port of <c>TKCode.Arc.ToolCallMarkStack</c>):
/// up to 4 distinct 20 px discs overlapping by 4 px, each with a Surface outer cutout ring, 1 px Border ring,
/// Surface fill, and centered 12 px tool mark. Joining discs spring 0 → 1 on <see cref="ToolCallTokens.JoinSpring"/>
/// (scale 0.6 → 1, slot width 0 → 20/16 px, fade 160 ms ease-out). Zero DOM rebuilds per frame.
/// </summary>
internal sealed class ToolCallMarkStackEngine
{
    private sealed class DiscSlot
    {
        public required string Key;
        public SvgDocument? Mark;
        public Color? Color;
        public ToolCallSpringScalar Progress;
        public double Fade;
        public double FadeElapsed;
        public bool Fading;
    }

    private readonly List<DiscSlot> _discs = new(ToolCallTokens.MarkStackMaxDiscs);

    public int Count => _discs.Count;

    public IReadOnlyList<string> Keys
    {
        get
        {
            var keys = new string[_discs.Count];
            for (int i = 0; i < _discs.Count; i++) keys[i] = _discs[i].Key;
            return keys;
        }
    }

    public bool IsMoving
    {
        get
        {
            for (int i = 0; i < _discs.Count; i++)
            {
                if (_discs[i].Progress.IsAnimating || _discs[i].Fading) return true;
            }
            return false;
        }
    }

    public static float WidthFor(int count)
        => count <= 0 ? 0f : ToolCallTokens.MarkStackDiscSize + (count - 1) * (ToolCallTokens.MarkStackDiscSize - ToolCallTokens.MarkStackOverlap);

    public float CurrentWidth()
    {
        float width = 0f;
        for (int i = 0; i < _discs.Count; i++)
        {
            float p = (float)Math.Clamp(_discs[i].Progress.Value, 0.0, 1.2);
            width += i == 0
                ? ToolCallTokens.MarkStackDiscSize * p
                : (ToolCallTokens.MarkStackDiscSize - ToolCallTokens.MarkStackOverlap) * p;
        }
        return MathF.Max(0f, width);
    }

    public bool SetMarks(
        IReadOnlyList<ToolCallItem> items,
        ArcMotionLevel level,
        bool animate,
        int maxDiscs = ToolCallTokens.MarkStackMaxDiscs)
    {
        int cap = Math.Max(0, maxDiscs);
        var wanted = new List<(string Key, ToolCallItem Item, SvgDocument ResolvedMark)>(Math.Min(cap, 8));
        for (int i = 0; i < items.Count && wanted.Count < cap; i++)
        {
            var item = items[i];
            string key = string.IsNullOrEmpty(item.ToolName) ? "#" + item.Id : item.ToolName;
            SvgDocument resolvedMark = item.ToolMark ?? ArcIcons.Wrench;
            bool exists = false;
            for (int w = 0; w < wanted.Count; w++)
            {
                if (string.Equals(wanted[w].Key, key, StringComparison.OrdinalIgnoreCase)
                    || (ReferenceEquals(wanted[w].ResolvedMark, resolvedMark) && Nullable.Equals(wanted[w].Item.ToolMarkColor, item.ToolMarkColor)))
                {
                    exists = true;
                    break;
                }
            }
            if (exists) continue;
            wanted.Add((key, item, resolvedMark));
        }

        bool changed = false;
        for (int i = _discs.Count - 1; i >= 0; i--)
        {
            bool stillWanted = false;
            for (int w = 0; w < wanted.Count; w++)
            {
                if (string.Equals(_discs[i].Key, wanted[w].Key, StringComparison.OrdinalIgnoreCase))
                {
                    stillWanted = true;
                    break;
                }
            }
            if (!stillWanted)
            {
                _discs.RemoveAt(i);
                changed = true;
            }
        }

        bool grow = animate && level == ArcMotionLevel.Full;
        for (int i = 0; i < wanted.Count; i++)
        {
            var (key, item, _) = wanted[i];
            int idx = -1;
            for (int d = 0; d < _discs.Count; d++)
            {
                if (string.Equals(_discs[d].Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    idx = d;
                    break;
                }
            }
            DiscSlot disc;
            if (idx < 0)
            {
                disc = new DiscSlot { Key = key };
                if (grow)
                {
                    disc.Progress.Jump(0.0);
                    disc.Progress.AnimateTo(1.0, ToolCallTokens.JoinSpring, animate: true);
                    disc.Fade = 0.0;
                    disc.FadeElapsed = 0.0;
                    disc.Fading = true;
                }
                else
                {
                    disc.Progress.Jump(1.0);
                    disc.Fade = 1.0;
                    disc.Fading = false;
                }
                _discs.Insert(Math.Min(i, _discs.Count), disc);
                changed = true;
            }
            else
            {
                disc = _discs[idx];
            }
            disc.Mark = item.ToolMark;
            disc.Color = item.ToolMarkColor;
        }
        return changed;
    }

    public void Snap()
    {
        for (int i = 0; i < _discs.Count; i++)
        {
            _discs[i].Progress.Jump(1.0);
            _discs[i].Fade = 1.0;
            _discs[i].Fading = false;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (IsMoving)
            {
                Snap();
                return true;
            }
            return false;
        }
        bool dirty = false;
        for (int i = 0; i < _discs.Count; i++)
        {
            var disc = _discs[i];
            if (disc.Progress.Step(dt))
            {
                dirty = true;
            }
            if (disc.Fading)
            {
                disc.FadeElapsed += dt;
                double p = Math.Clamp(disc.FadeElapsed / ToolCallTokens.HoverFadeSec, 0.0, 1.0);
                disc.Fade = ToolCallTokens.EaseOut(p);
                if (p >= 1.0)
                {
                    disc.Fade = 1.0;
                    disc.Fading = false;
                }
                dirty = true;
            }
        }
        return dirty;
    }

    public Size Measure(ComputedStyle? style = null)
    {
        float discSize = ResolveDiscSize(style);
        float overlap = discSize * (ToolCallTokens.MarkStackOverlap / ToolCallTokens.MarkStackDiscSize);
        if (_discs.Count == 0)
        {
            return new Size(0f, discSize);
        }
        float width = 0f;
        for (int i = 0; i < _discs.Count; i++)
        {
            float p = (float)Math.Clamp(_discs[i].Progress.Value, 0.0, 1.2);
            width += i == 0 ? discSize * p : (discSize - overlap) * p;
        }
        return new Size(MathF.Max(0f, width), discSize);
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, ToolCallIconCache icons, ComputedStyle? style = null)
    {
        if (_discs.Count == 0) return;
        float discSize = ResolveDiscSize(style);
        float overlap = discSize * (ToolCallTokens.MarkStackOverlap / ToolCallTokens.MarkStackDiscSize);
        float baseMarkSize = ResolveDiscMarkSize(style, discSize);
        float cy = bounds.Height * 0.5f;
        float x = 0f;
        for (int i = 0; i < _discs.Count; i++)
        {
            var disc = _discs[i];
            float p = (float)Math.Clamp(disc.Progress.Value, 0.0, 1.2);
            float left = i == 0 ? x : x - overlap * p;
            float slot = discSize * p;
            x = left + slot;

            float alpha = (float)Math.Clamp(disc.Fade, 0.0, 1.0);
            if (alpha <= 0.002f) continue;

            float scale = 0.6f + 0.4f * p;
            var center = new Point(left + slot * 0.5f, cy);
            float r = discSize * 0.5f * scale;

            // Outer Surface cutout ring -> 1px Border ring -> Surface fill -> centered tool mark
            dc.FillCircle(center, r + 2f * scale, ArcSpecialAiParts.WithAlpha(tokens.Surface, tokens.Surface.A * alpha));
            dc.FillCircle(center, r + 1f * scale, ArcSpecialAiParts.WithAlpha(tokens.Border, tokens.Border.A * alpha));
            dc.FillCircle(center, r, ArcSpecialAiParts.WithAlpha(tokens.Surface, tokens.Surface.A * alpha));

            var mark = disc.Mark ?? ArcIcons.Wrench;
            var markColor = disc.Color ?? tokens.Foreground;
            float markSize = baseMarkSize * scale;
            icons.Draw(
                dc,
                mark,
                new Rect(center.X - markSize * 0.5f, center.Y - markSize * 0.5f, markSize, markSize),
                ArcSpecialAiParts.WithAlpha(markColor, markColor.A * alpha));
        }
    }

    private static float ResolveDiscSize(ComputedStyle? style)
    {
        if (SpecialAiCssMetrics.TryResolveLengthVar(style, "--arc-tool-call-disc-size", out float explicitDisc))
        {
            return explicitDisc;
        }
        if (SpecialAiCssMetrics.TryResolveLengthVar(style, "--arc-tool-call-icon-size", out float iconSize))
        {
            return MathF.Max(12f, iconSize * (ToolCallTokens.MarkStackDiscSize / ToolCallTokens.HeadCell));
        }
        return ToolCallTokens.MarkStackDiscSize;
    }

    private static float ResolveDiscMarkSize(ComputedStyle? style, float discSize)
    {
        if (SpecialAiCssMetrics.TryResolveLengthVar(style, "--arc-tool-call-disc-icon-size", out float explicitMark))
        {
            return explicitMark;
        }
        return discSize * (ToolCallTokens.MarkStackMarkSize / ToolCallTokens.MarkStackDiscSize);
    }
}

/// <summary>
/// Retained backdrop engine for a <see cref="ToolCall"/> row:
/// Approval tint (<c>Accent</c> at 3%) + 1 px inset Accent outline at 50% (240 ms fade) and
/// Head hover wash (<c>SurfaceMuted</c> at 75%, 160 ms fade). Zero DOM rebuilds.
/// </summary>
internal sealed class ToolCallBackdropEngine
{
    private double _approval;
    private double _approvalTarget;
    private double _hover;
    private double _hoverTarget;
    private float _headHeight = 40f;

    public float HeadHeight
    {
        get => _headHeight;
        set => _headHeight = MathF.Max(0f, value);
    }

    public double ApprovalStrength => _approval;
    public double HoverStrength => _hover;

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full &&
           (Math.Abs(_approval - _approvalTarget) > 0.002 || Math.Abs(_hover - _hoverTarget) > 0.002);

    public bool SetApproval(bool isApproval, ArcMotionLevel level, bool animate)
    {
        double next = isApproval ? 1.0 : 0.0;
        if (Math.Abs(_approvalTarget - next) < 0.001) return false;
        _approvalTarget = next;
        if (!animate || level != ArcMotionLevel.Full)
        {
            _approval = next;
        }
        return true;
    }

    public bool SetHovered(bool isHovered, ArcMotionLevel level)
    {
        double next = isHovered ? 1.0 : 0.0;
        if (Math.Abs(_hoverTarget - next) < 0.001) return false;
        _hoverTarget = next;
        if (level != ArcMotionLevel.Full)
        {
            _hover = next;
        }
        return true;
    }

    public void Snap()
    {
        _approval = _approvalTarget;
        _hover = _hoverTarget;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            bool had = Math.Abs(_approval - _approvalTarget) > 0.002 || Math.Abs(_hover - _hoverTarget) > 0.002;
            Snap();
            return had;
        }
        bool dirty = false;
        if (Math.Abs(_approval - _approvalTarget) > 0.002)
        {
            double step = dt / ToolCallTokens.ApprovalFadeSec;
            _approval = _approvalTarget > _approval
                ? Math.Min(_approvalTarget, _approval + step)
                : Math.Max(_approvalTarget, _approval - step);
            dirty = true;
        }
        if (Math.Abs(_hover - _hoverTarget) > 0.002)
        {
            double step = dt / ToolCallTokens.HoverFadeSec;
            _hover = _hoverTarget > _hover
                ? Math.Min(_hoverTarget, _hover + step)
                : Math.Max(_hoverTarget, _hover - step);
            dirty = true;
        }
        return dirty;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        // 1. Approval tint (3% Accent) across the row
        if (_approval > 0.002)
        {
            var rr = new RoundRect(new Rect(0f, 0f, bounds.Width, bounds.Height), ToolCallTokens.RowCornerRadius);
            dc.FillRoundRect(rr, ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * ToolCallTokens.ApprovalTintOpacity * (float)_approval));
        }

        // 2. Head hover fill (75% SurfaceMuted) behind the head area
        if (_hover > 0.002 && _headHeight > 1f)
        {
            float hh = MathF.Min(bounds.Height, _headHeight);
            var hrr = new RoundRect(new Rect(0f, 0f, bounds.Width, hh), ToolCallTokens.RowCornerRadius);
            dc.FillRoundRect(hrr, ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * ToolCallTokens.HoverOpacity * (float)_hover));
        }

        // 3. Approval 1 px inset Accent outline at 50%
        if (_approval > 0.002)
        {
            var orr = new RoundRect(new Rect(0.5f, 0.5f, MathF.Max(0f, bounds.Width - 1f), MathF.Max(0f, bounds.Height - 1f)), ToolCallTokens.RowCornerRadius);
            dc.StrokeRoundRect(orr, ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * ToolCallTokens.ApprovalOutlineOpacity * (float)_approval), new Stroke(1f));
        }
    }
}

/// <summary>
/// Smooth physical spring height controller for collapsible panels (row body, folded output, group list).
/// Drives imperative <c>max-height</c> / <c>opacity</c> overrides with 0 per-frame DOM rebuilds.
/// </summary>
internal sealed class ToolCallHeightEngine
{
    private ToolCallSpringScalar _progress;
    private bool _expanded;
    private bool _initialized;

    public bool IsExpanded => _expanded;
    public double Progress => Math.Clamp(_progress.Value, 0.0, 1.0);
    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full && _progress.IsAnimating;
    public bool IsVisible => _expanded || _progress.Value > 0.005;

    public bool SetExpanded(bool expanded, ArcMotionLevel level, bool animate)
    {
        if (!_initialized)
        {
            _initialized = true;
            _expanded = expanded;
            _progress.Jump(expanded ? 1.0 : 0.0);
            return true;
        }
        if (_expanded == expanded) return false;
        _expanded = expanded;
        _progress.AnimateTo(expanded ? 1.0 : 0.0, ToolCallTokens.HeightSpring, animate && level == ArcMotionLevel.Full, restDelta: 0.003);
        return true;
    }

    public void Snap() => _progress.Jump(_expanded ? 1.0 : 0.0);

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (_progress.IsAnimating)
            {
                Snap();
                return true;
            }
            return false;
        }
        return _progress.Step(dt, restDelta: 0.003, restVelocity: 0.01);
    }
}
