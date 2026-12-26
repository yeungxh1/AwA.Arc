using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Closed-form velocity-preserving physical spring scalar backed by <see cref="SpringSolver"/>.
/// Settles cleanly to <see cref="Target"/> with zero residual drift or idle timers.
/// </summary>
internal struct ToolCallSpringScalar
{
    private SpringSpec _spec;
    private double _x0;
    private double _v0;
    private double _elapsed;
    private double _value;
    private double _velocity;
    private double _target;
    private bool _animating;
    private bool _initialized;

    public readonly double Value => _value;
    public readonly double Target => _target;
    public readonly bool IsAnimating => _animating;

    public void Jump(double value)
    {
        _initialized = true;
        _value = value;
        _target = value;
        _x0 = 0.0;
        _v0 = 0.0;
        _velocity = 0.0;
        _elapsed = 0.0;
        _animating = false;
    }

    public void AnimateTo(double target, in SpringSpec spec, bool animate, double restDelta = 0.002)
    {
        if (!_initialized)
        {
            _initialized = true;
            if (!animate)
            {
                Jump(target);
                return;
            }
        }
        if (Math.Abs(_target - target) < restDelta && (_animating || Math.Abs(_value - target) < restDelta))
        {
            return;
        }
        if (!animate)
        {
            Jump(target);
            return;
        }
        _spec = spec;
        _target = target;
        _x0 = _value - target;
        _v0 = _velocity;
        _elapsed = 0.0;
        if (Math.Abs(_x0) < restDelta && Math.Abs(_v0) < 0.01)
        {
            Jump(target);
            return;
        }
        _animating = true;
    }

    public bool Step(double dt, double restDelta = 0.002, double restVelocity = 0.01)
    {
        if (!_animating)
        {
            return false;
        }
        _elapsed += Math.Max(0.0, dt);
        var (disp, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
        _value = _target + disp;
        _velocity = vel;
        if (Math.Abs(disp) <= restDelta && Math.Abs(vel) <= restVelocity)
        {
            Jump(_target);
            return true;
        }
        if (_elapsed > 4.0)
        {
            Jump(_target);
            return true;
        }
        return true;
    }
}

/// <summary>Zero-allocation steady-state DisplayList cache for 24×24 SVG icons and tool marks.</summary>
internal sealed class ToolCallIconCache
{
    private const int MaxEntries = 192;

    private readonly record struct Key(SvgDocument Doc, uint ColorKey, int SizeTenths);

    private Dictionary<Key, DisplayList>? _cache;

    private static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new Key(doc, colorKey, sizeTenths);
        var cache = _cache ??= new Dictionary<Key, DisplayList>(32);
        if (!cache.TryGetValue(key, out var list))
        {
            if (cache.Count >= MaxEntries)
            {
                cache.Clear();
            }
            list = doc.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            cache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public void Clear() => _cache?.Clear();
}

/// <summary>
/// Retained 16×16 copy confirmation morph engine shared across AI components:
/// Copy icon fades out over the first third while Success Check fades in over the first half
/// and scales <c>0.85 → 1.0</c>, holds for 1.9 s, then morphs back.
/// </summary>
internal sealed class ToolCallCopyGlyphEngine
{
    private const float CopyIconSize = 16f;
    private static readonly TimeSpan CopyHoldDuration = TimeSpan.FromMilliseconds(1900);
    private static readonly SpringSpec CopySpring = ArcMotionPresets.Quick;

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
        _holdRemaining = CopyHoldDuration.TotalSeconds;
        _swap.AnimateTo(1.0, CopySpring, animate: level == ArcMotionLevel.Full);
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
                _swap.AnimateTo(0.0, CopySpring, animate: level == ArcMotionLevel.Full);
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

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, bool hovered, ToolCallIconCache icons)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f) return;
        double p = _swap.Value;
        double q = Math.Clamp(p, 0.0, 1.0);
        float copyAlpha = (float)Math.Clamp(1.0 - q * 3.0, 0.0, 1.0);
        float checkAlpha = (float)Math.Clamp(q * 2.0, 0.0, 1.0);
        float checkScale = (float)(0.85 + 0.15 * Math.Clamp(p, 0.0, 1.05));

        float size = CopyIconSize;
        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;

        if (copyAlpha > 0.002f)
        {
            Color baseColor = hovered ? tokens.Foreground : tokens.TextSecondary;
            icons.Draw(dc, ArcIcons.Copy, new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size), ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * copyAlpha));
        }

        if (checkAlpha > 0.002f)
        {
            dc.Save();
            dc.Translate(cx, cy);
            if (MathF.Abs(checkScale - 1f) > 0.001f)
            {
                dc.Transform(Matrix3x2.CreateScale(checkScale, checkScale));
            }
            icons.Draw(dc, ArcIcons.Check, new Rect(-size * 0.5f, -size * 0.5f, size, size), ArcSpecialAiParts.WithAlpha(tokens.Success, tokens.Success.A * checkAlpha));
            dc.Restore();
        }
    }
}
