using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the circular Play / Pause / Replay / Retry / Preparing
/// button of <see cref="SpeechPlayer"/>:
/// <list type="bullet">
/// <item>Filled <c>Foreground</c> circular disc with <c>Surface</c> glyphs (hover opacity 0.86).</item>
/// <item>Smooth bounce-free 200 ms scale (0.6→1.0) &amp; opacity swap across states under
/// <see cref="ArcMotionLevel.Full"/>, fast crossfade under <see cref="ArcMotionLevel.Reduced"/>, instant under <see cref="ArcMotionLevel.Off"/>.</item>
/// <item>Zero-allocation 60 fps rotating spinner arc while <see cref="SpeechPlayerState.Preparing"/> (all vector paths cached statically).</item>
/// </list>
/// </summary>
internal sealed class SpeechPlayerPlayButtonEngine
{
    private const double SwapDurationFull = 0.20;
    private const double SwapDurationReduced = 0.10;
    private const double SpinnerRadPerSec = Math.PI * 2.2;

    private static readonly Stroke s_glyphStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_spinnerStroke = new(1.85f, StrokeCap.Round, StrokeJoin.Round);

    // Pre-built origin-centered VectorPaths -> 0 heap allocations per paint!
    private static readonly VectorPath s_playPath = BuildPlayPath();
    private static readonly VectorPath s_spinnerArcPath = BuildArcPath(5.4f, 0.0, Math.PI * 1.35, 16);
    private static readonly VectorPath s_replayArcPath = BuildArcPath(5.2f, -Math.PI * 0.72, Math.PI * 1.52, 14);
    private static readonly VectorPath s_replayHeadPath = BuildArrowHeadPath(5.2f, -Math.PI * 0.72, ccw: true);
    private static readonly VectorPath s_retryArcPath = BuildArcPath(5.2f, -Math.PI * 0.28, -Math.PI * 1.52, 14);
    private static readonly VectorPath s_retryHeadPath = BuildArrowHeadPath(5.2f, -Math.PI * 0.28, ccw: false);

    private SpeechPlayerState _shown = SpeechPlayerState.Paused;
    private SpeechPlayerState _previous = SpeechPlayerState.Paused;
    private double _swapProgress = 1.0;
    private double _spinnerAngle;
    private bool _initialized;

    public bool Hovered { get; set; }
    public bool Pressed { get; set; }

    /// <summary>The state whose glyph is active.</summary>
    public SpeechPlayerState Shows => _shown;

    /// <summary>Current preparing spinner angle in radians.</summary>
    public double SpinnerAngle => _spinnerAngle;

    public void SyncState(SpeechPlayerState state, ArcMotionLevel motionLevel)
    {
        if (!_initialized)
        {
            _initialized = true;
            _shown = state;
            _previous = state;
            _swapProgress = 1.0;
            return;
        }
        if (state == _shown)
        {
            return;
        }
        _previous = _shown;
        _shown = state;
        _swapProgress = motionLevel == ArcMotionLevel.Off ? 1.0 : 0.0;
    }

    public bool NeedsFrames(ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            return false;
        }
        return _shown == SpeechPlayerState.Preparing || _swapProgress < 0.998;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            bool changed = _swapProgress < 1.0;
            _swapProgress = 1.0;
            return changed;
        }

        double clamped = Math.Clamp(dt, 0.0, 0.1);
        bool dirty = false;

        if (_swapProgress < 1.0)
        {
            double dur = motionLevel == ArcMotionLevel.Full ? SwapDurationFull : SwapDurationReduced;
            _swapProgress = Math.Min(1.0, _swapProgress + clamped / dur);
            dirty = true;
        }

        if (_shown == SpeechPlayerState.Preparing)
        {
            _spinnerAngle = (_spinnerAngle + clamped * SpinnerRadPerSec) % (Math.PI * 2.0);
            dirty = true;
        }

        return dirty;
    }

    public void Paint(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        SpeechPlayerTokens sTokens,
        ArcMotionLevel motionLevel,
        bool roundedSquare = false)
    {
        float size = MathF.Min(bounds.Width, bounds.Height);
        if (size <= 2f)
        {
            return;
        }
        float cx = bounds.X + bounds.Width * 0.5f;
        float cy = bounds.Y + bounds.Height * 0.5f;
        float r = size * 0.5f;

        Color disc = Pressed
            ? sTokens.PlayDiscPressed
            : Hovered
                ? sTokens.PlayDiscHover
                : tokens.Foreground;
        if (roundedSquare) dc.FillRoundRect(new RoundRect(bounds, 12f), disc);
        else ArcSpecialAiParts.DrawCircle(dc, cx, cy, r, disc);

        double p = Math.Clamp(_swapProgress, 0.0, 1.0);
        double ease = 1.0 - (1.0 - p) * (1.0 - p) * (1.0 - p);

        if (p < 0.995 && _previous != _shown)
        {
            float outAlpha = (float)(1.0 - ease);
            float outScale = motionLevel == ArcMotionLevel.Full ? (float)(1.0 - 0.4 * ease) : 1f;
            PaintStateGlyph(dc, cx, cy, _previous, ArcSpecialAiParts.WithAlpha(tokens.Surface, tokens.Surface.A * outAlpha), outScale);
        }

        float inAlpha = (float)ease;
        float inScale = motionLevel == ArcMotionLevel.Full ? (float)(0.6 + 0.4 * ease) : 1f;
        PaintStateGlyph(dc, cx, cy, _shown, ArcSpecialAiParts.WithAlpha(tokens.Surface, tokens.Surface.A * inAlpha), inScale);
    }

    private void PaintStateGlyph(DrawingContext dc, float cx, float cy, SpeechPlayerState state, Color ink, float scale)
    {
        if (ink.A <= 0.004f || scale <= 0.05f)
        {
            return;
        }

        dc.Save();
        dc.Translate(cx, cy);
        if (MathF.Abs(scale - 1f) > 0.002f)
        {
            dc.Transform(Matrix3x2.CreateScale(scale));
        }

        switch (state)
        {
            case SpeechPlayerState.Playing:
                dc.FillRoundRect(new RoundRect(new Rect(-4.2f, -4.8f, 2.8f, 9.6f), 0.9f), ink);
                dc.FillRoundRect(new RoundRect(new Rect(1.4f, -4.8f, 2.8f, 9.6f), 0.9f), ink);
                break;

            case SpeechPlayerState.Finished:
                dc.StrokePath(s_replayArcPath, ink, s_glyphStroke);
                dc.StrokePath(s_replayHeadPath, ink, s_glyphStroke);
                break;

            case SpeechPlayerState.Failed:
                dc.StrokePath(s_retryArcPath, ink, s_glyphStroke);
                dc.StrokePath(s_retryHeadPath, ink, s_glyphStroke);
                break;

            case SpeechPlayerState.Preparing:
                ArcSpecialAiParts.StrokeCircle(dc, 0f, 0f, 5.4f, ArcSpecialAiParts.WithAlpha(ink, ink.A * 0.25f), s_spinnerStroke);
                dc.Transform(Matrix3x2.CreateRotation((float)_spinnerAngle));
                dc.StrokePath(s_spinnerArcPath, ink, s_spinnerStroke);
                break;

            default:
                dc.FillPath(s_playPath, ink);
                break;
        }

        dc.Restore();
    }

    private static VectorPath BuildPlayPath()
    {
        var pb = new PathBuilder();
        pb.MoveTo(-3.0f, -5.0f);
        pb.LineTo(5.2f, 0f);
        pb.LineTo(-3.0f, 5.0f);
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildArcPath(float radius, double startRad, double sweepRad, int segments)
    {
        var pb = new PathBuilder();
        for (int i = 0; i <= segments; i++)
        {
            double a = startRad + sweepRad * i / segments;
            float x = radius * (float)Math.Cos(a);
            float y = radius * (float)Math.Sin(a);
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }

    private static VectorPath BuildArrowHeadPath(float radius, double angleRad, bool ccw)
    {
        float ax = radius * (float)Math.Cos(angleRad);
        float ay = radius * (float)Math.Sin(angleRad);
        var pb = new PathBuilder();
        if (ccw)
        {
            pb.MoveTo(ax - 0.5f, ay - 3.2f);
            pb.LineTo(ax - 0.5f, ay + 0.5f);
            pb.LineTo(ax + 3.2f, ay + 0.5f);
        }
        else
        {
            pb.MoveTo(ax + 0.5f, ay - 3.2f);
            pb.LineTo(ax + 0.5f, ay + 0.5f);
            pb.LineTo(ax - 3.2f, ay + 0.5f);
        }
        return pb.ToPath();
    }
}
