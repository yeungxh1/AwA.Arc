using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Closed-form velocity-preserving physical spring scalar backed by <see cref="SpringSolver"/>.
/// Settles cleanly to <see cref="Target"/> with zero residual drift or idle timers.
/// </summary>
internal struct TeamSwitcherSpringScalar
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

    public void AnimateTo(double target, in SpringSpec spec, bool animate, double restDelta = 0.05)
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
        if (Math.Abs(_x0) < restDelta && Math.Abs(_v0) < 0.05)
        {
            Jump(target);
            return;
        }
        _animating = true;
    }

    public bool Step(double dt, double restDelta = 0.05, double restVelocity = 0.05)
    {
        if (!_animating)
        {
            return false;
        }
        _elapsed += Math.Max(0.0, dt);
        var (disp, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
        _value = _target + disp;
        _velocity = vel;
        if ((Math.Abs(disp) <= restDelta && Math.Abs(vel) <= restVelocity) || _elapsed > 3.5)
        {
            Jump(_target);
            return true;
        }
        return true;
    }
}

/// <summary>Cubic easing helpers matching ArcMotion enter / standard / exit curves.</summary>
internal static class TeamSwitcherEasing
{
    public static double Enter(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return CubicBezierY(t, 0.16, 1.0, 0.3, 1.0);
    }

    public static double Standard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return CubicBezierY(t, 0.2, 0.0, 0.0, 1.0);
    }

    public static double Exit(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return CubicBezierY(t, 0.4, 0.0, 1.0, 1.0);
    }

    private static double CubicBezierY(double x, double x1, double y1, double x2, double y2)
    {
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double u = 1.0 - t;
            double cx = 3.0 * u * u * t * x1 + 3.0 * u * t * t * x2 + t * t * t;
            double dx = 3.0 * u * u * x1 + 6.0 * u * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (cx - x) / dx, 0.0, 1.0);
        }
        double u2 = 1.0 - t;
        return 3.0 * u2 * u2 * t * y1 + 3.0 * u2 * t * t * y2 + t * t * t;
    }
}

/// <summary>Zero-allocation steady-state DisplayList cache for 24×24 SVG glyphs and brand marks.</summary>
internal sealed class TeamSwitcherIconCache
{
    private const int MaxEntries = 192;

    private readonly record struct Key(SvgDocument Doc, uint ColorKey, int SizeTenths);

    private readonly Dictionary<Key, DisplayList> _cache = new(32);

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new Key(doc, colorKey, sizeTenths);
        if (!_cache.TryGetValue(key, out var list))
        {
            if (_cache.Count >= MaxEntries)
            {
                _cache.Clear();
            }
            list = doc.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _cache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public void Clear() => _cache.Clear();

    private static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }
}

/// <summary>
/// Retained trigger face renderer (1:1 with <c>TKCode.Arc.TeamSwitcherFace</c>):
/// draws the 32 px workspace tile, name line, and plan/switching-shimmer/error line on a single
/// <see cref="DrawingSurface"/> with independent label-swap crossfades (100 ms out / 160 ms in + 2 px rise)
/// and zero per-frame DOM rebuilds.
/// </summary>
internal sealed class TeamSwitcherFaceEngine
{
    internal bool Compact { get; set; }
    private struct SwapSlot<T>
    {
        public T? Outgoing;
        public T? Current;
        public double OutElapsed;
        public double InElapsed;
        public double OutDuration;
        public double InDuration;
        public bool Animating;
        public bool Rise;

        public void Set(T? next, bool isEqual, ArcMotionLevel motion)
        {
            if (isEqual)
            {
                Current = next;
                return;
            }
            if (motion == ArcMotionLevel.Off || Current is null)
            {
                Outgoing = default;
                Current = next;
                OutElapsed = 0;
                InElapsed = 0;
                OutDuration = 0;
                InDuration = 0;
                Animating = false;
                Rise = false;
                return;
            }
            Outgoing = Current;
            Current = next;
            OutElapsed = 0;
            InElapsed = 0;
            if (motion == ArcMotionLevel.Reduced)
            {
                OutDuration = TeamSwitcherTokens.FaceReducedSeconds;
                InDuration = TeamSwitcherTokens.FaceReducedSeconds;
                Rise = false;
            }
            else
            {
                OutDuration = TeamSwitcherTokens.FaceOutSeconds;
                InDuration = TeamSwitcherTokens.FaceInSeconds;
                Rise = true;
            }
            Animating = true;
        }

        public bool Step(double dt)
        {
            if (!Animating)
            {
                return false;
            }
            OutElapsed += dt;
            InElapsed += dt;
            if (OutElapsed >= OutDuration && InElapsed >= InDuration)
            {
                Outgoing = default;
                Animating = false;
            }
            return true;
        }

        public readonly float OutOpacity
            => !Animating || OutDuration <= 0.0 || OutElapsed >= OutDuration
                ? 0f
                : (float)(1.0 - TeamSwitcherEasing.Standard(OutElapsed / OutDuration));

        public readonly float InOpacity
            => !Animating || InDuration <= 0.0
                ? 1f
                : (float)TeamSwitcherEasing.Enter(InElapsed / InDuration);

        public readonly float InRiseY
            => !Animating || !Rise || InDuration <= 0.0
                ? 0f
                : (float)((1.0 - TeamSwitcherEasing.Enter(InElapsed / InDuration)) * TeamSwitcherTokens.FaceRisePx);
    }

    private readonly record struct PlanEntry(TeamSwitcherFaceLine Line, string Text);

    private SwapSlot<TeamSwitcherWorkspace?> _tileSlot;
    private SwapSlot<string> _nameSlot;
    private SwapSlot<PlanEntry> _planSlot;
    private bool _hasInitialized;
    private double _shimmerPhase;
    private ArcMotionLevel _lastMotion = ArcMotionLevel.Full;

    public TeamSwitcherWorkspace? Workspace => _tileSlot.Current;
    public TeamSwitcherFaceLine Line => _planSlot.Current.Line;
    public string LineText => _planSlot.Current.Text ?? string.Empty;
    public string NameText => _nameSlot.Current ?? string.Empty;

    public bool IsAnimating
        => _tileSlot.Animating
           || _nameSlot.Animating
           || _planSlot.Animating
           || (_planSlot.Current.Line == TeamSwitcherFaceLine.Switching && _lastMotion == ArcMotionLevel.Full);

    public void Show(
        TeamSwitcherWorkspace? workspace,
        string emptyName,
        TeamSwitcherFaceLine line,
        string lineText,
        ArcMotionLevel motion)
    {
        _lastMotion = motion;
        var effectiveMotion = _hasInitialized ? motion : ArcMotionLevel.Off;
        _hasInitialized = true;

        bool sameTile = ReferenceEquals(_tileSlot.Current, workspace)
                        || (_tileSlot.Current is not null && workspace is not null
                            && string.Equals(_tileSlot.Current.Id, workspace.Id, StringComparison.Ordinal)
                            && string.Equals(_tileSlot.Current.Name, workspace.Name, StringComparison.Ordinal)
                            && ReferenceEquals(_tileSlot.Current.Logo, workspace.Logo)
                            && _tileSlot.Current.TileBackground == workspace.TileBackground
                            && _tileSlot.Current.TileForeground == workspace.TileForeground);
        _tileSlot.Set(workspace, sameTile, effectiveMotion);

        string name = workspace?.Name ?? emptyName;
        _nameSlot.Set(name, string.Equals(_nameSlot.Current, name, StringComparison.Ordinal), effectiveMotion);

        var nextPlan = new PlanEntry(line, lineText);
        bool samePlan = _planSlot.Current.Line == nextPlan.Line
                        && string.Equals(_planSlot.Current.Text, nextPlan.Text, StringComparison.Ordinal);
        _planSlot.Set(nextPlan, samePlan, effectiveMotion);

        if (line != TeamSwitcherFaceLine.Switching)
        {
            _shimmerPhase = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        _lastMotion = motion;
        bool changed = false;
        if (_tileSlot.Step(dt)) changed = true;
        if (_nameSlot.Step(dt)) changed = true;
        if (_planSlot.Step(dt)) changed = true;
        if (_planSlot.Current.Line == TeamSwitcherFaceLine.Switching && motion == ArcMotionLevel.Full)
        {
            _shimmerPhase = (_shimmerPhase + dt / TeamSwitcherTokens.ShimmerPeriodSeconds) % 1.0;
            changed = true;
        }
        return changed;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? textEngine,
        Size bounds,
        ArcDesignTokens tokens,
        TeamSwitcherIconCache iconCache,
        ArcMotionLevel motion)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        float tileSize = TeamSwitcherTokens.TriggerTileSize;
        float tileY = (bounds.Height - tileSize) * 0.5f;
        var tileSlot = new Rect(0f, tileY, tileSize, tileSize);

        // 1. Tile (independent crossfade)
        if (_tileSlot.Outgoing is { } outWs && _tileSlot.OutOpacity > 0.005f)
        {
            TeamSwitcherTile.PaintTile(dc, textEngine, tileSlot, tileSize, outWs, tokens, iconCache, _tileSlot.OutOpacity);
        }
        if (_tileSlot.Current is { } curWs && _tileSlot.InOpacity > 0.005f)
        {
            var inSlot = new Rect(tileSlot.X, tileSlot.Y + _tileSlot.InRiseY, tileSlot.Width, tileSlot.Height);
            TeamSwitcherTile.PaintTile(dc, textEngine, inSlot, tileSize, curWs, tokens, iconCache, _tileSlot.InOpacity);
        }

        if (textEngine is null)
        {
            return;
        }

        float textX = tileSize + (Compact ? 12 : TeamSwitcherTokens.TriggerGap);
        float textW = MathF.Max(1f, bounds.Width - textX);
        float blockH = TeamSwitcherTokens.NameLineHeight + TeamSwitcherTokens.PlanLineHeight;
        float topY = (bounds.Height - blockH) * 0.5f;

        // 2. Name line (independent crossfade)
        if (!string.IsNullOrEmpty(_nameSlot.Outgoing) && _nameSlot.OutOpacity > 0.005f)
        {
            PaintSingleLine(dc, textEngine, _nameSlot.Outgoing, textX, topY, textW, TeamSwitcherTokens.NameLineHeight,
                Compact ? 13 : TeamSwitcherTokens.NameFontSize, FontWeight.Medium,
                ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * _nameSlot.OutOpacity));
        }
        if (!string.IsNullOrEmpty(_nameSlot.Current) && _nameSlot.InOpacity > 0.005f)
        {
            PaintSingleLine(dc, textEngine, _nameSlot.Current, textX, topY + _nameSlot.InRiseY, textW, TeamSwitcherTokens.NameLineHeight,
                Compact ? 13 : TeamSwitcherTokens.NameFontSize, FontWeight.Medium,
                ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * _nameSlot.InOpacity));
        }

        // 3. Plan / Switching / Error line (independent crossfade)
        float planY = topY + TeamSwitcherTokens.NameLineHeight;
        if (!string.IsNullOrEmpty(_planSlot.Outgoing.Text) && _planSlot.OutOpacity > 0.005f)
        {
            PaintPlanEntry(dc, textEngine, iconCache, _planSlot.Outgoing, textX, planY, textW, tokens, _planSlot.OutOpacity, motion);
        }
        if (!string.IsNullOrEmpty(_planSlot.Current.Text) && _planSlot.InOpacity > 0.005f)
        {
            PaintPlanEntry(dc, textEngine, iconCache, _planSlot.Current, textX, planY + _planSlot.InRiseY, textW, tokens, _planSlot.InOpacity, motion);
        }
    }

    private void PaintPlanEntry(
        DrawingContext dc,
        TextEngine textEngine,
        TeamSwitcherIconCache iconCache,
        PlanEntry entry,
        float x,
        float y,
        float maxW,
        ArcDesignTokens tokens,
        float opacity,
        ArcMotionLevel motion)
    {
        if (entry.Line == TeamSwitcherFaceLine.Error)
        {
            const float glyphSize = 12f;
            const float gap = 4f;
            Color danger = ArcSpecialAiParts.WithAlpha(tokens.Danger, tokens.Danger.A * opacity);
            float gy = y + (TeamSwitcherTokens.PlanLineHeight - glyphSize) * 0.5f;
            iconCache.Draw(dc, ArcIcons.CircleAlert, new Rect(x, gy, glyphSize, glyphSize), danger);
            PaintSingleLine(dc, textEngine, entry.Text, x + glyphSize + gap, y, MathF.Max(1f, maxW - glyphSize - gap),
                TeamSwitcherTokens.PlanLineHeight, TeamSwitcherTokens.PlanFontSize, FontWeight.Normal, danger);
            return;
        }

        if (entry.Line == TeamSwitcherFaceLine.Switching)
        {
            // Shimmering "Switching…" wave between TextMuted and Foreground under Full motion
            float pulse = motion == ArcMotionLevel.Full
                ? 0.5f + 0.5f * MathF.Sin((float)(_shimmerPhase * Math.PI * 2.0))
                : 0.5f;
            Color c = LerpColor(tokens.TextMuted, tokens.Foreground, 0.25f + 0.55f * pulse);
            c = ArcSpecialAiParts.WithAlpha(c, c.A * opacity);
            PaintSingleLine(dc, textEngine, entry.Text, x, y, maxW,
                TeamSwitcherTokens.PlanLineHeight, TeamSwitcherTokens.PlanFontSize, FontWeight.Normal, c);
            return;
        }

        Color muted = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * opacity);
        PaintSingleLine(dc, textEngine, entry.Text, x, y, maxW,
            TeamSwitcherTokens.PlanLineHeight, TeamSwitcherTokens.PlanFontSize, FontWeight.Normal, muted);
    }

    private static void PaintSingleLine(
        DrawingContext dc,
        TextEngine textEngine,
        string text,
        float x,
        float y,
        float maxW,
        float lineHeight,
        float fontSize,
        FontWeight weight,
        Color color)
    {
        var style = new TextStyle
        {
            FontFamilies = TeamSwitcherTile.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = color,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "\u2026",
        };
        var layout = textEngine.CreateLayout(text, para, maxW);
        float ty = y + (lineHeight - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(x, ty), new AwAUI.Graphics.Paint(color));
    }

    private static Color LerpColor(Color a, Color b, float t)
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
/// Retained trigger right-side indicator: <c>ChevronsUpDown</c> with spring rotation on open/close,
/// smoothly morphing to a rotating <c>LoaderCircle</c> spinner while switching.
/// </summary>
internal sealed class TeamSwitcherChevronEngine
{
    internal bool Compact { get; set; }
    private TeamSwitcherSpringScalar _openSpring;
    private double _spinAngle;
    private bool _isSwitching;
    private bool _isOpen;
    private ArcMotionLevel _lastMotion = ArcMotionLevel.Full;

    public TeamSwitcherChevronEngine()
    {
        _openSpring.Jump(0.0);
    }

    public bool IsAnimating => _openSpring.IsAnimating || (_isSwitching && _lastMotion == ArcMotionLevel.Full);

    public double OpenProgress => _openSpring.Value;

    public void SetState(bool isOpen, bool isSwitching, ArcMotionLevel motion)
    {
        _lastMotion = motion;
        _isSwitching = isSwitching;
        if (_isOpen != isOpen)
        {
            _isOpen = isOpen;
            _openSpring.AnimateTo(isOpen ? 1.0 : 0.0, TeamSwitcherTokens.ChevronSpring, motion == ArcMotionLevel.Full, restDelta: 0.002);
        }
        if (!isSwitching)
        {
            _spinAngle = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        _lastMotion = motion;
        bool changed = _openSpring.Step(dt, restDelta: 0.002, restVelocity: 0.01);
        if (_isSwitching && motion == ArcMotionLevel.Full)
        {
            _spinAngle = (_spinAngle + dt * (Math.PI * 2.0 / 0.9)) % (Math.PI * 2.0);
            changed = true;
        }
        return changed;
    }

    public void Paint(
        DrawingContext dc,
        Size bounds,
        ArcDesignTokens tokens,
        TeamSwitcherIconCache iconCache,
        ArcMotionLevel motion)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;

        if (_isSwitching)
        {
            const float spinSize = 14f;
            dc.Save();
            dc.Translate(cx, cy);
            if (motion == ArcMotionLevel.Full)
            {
                dc.Transform(Matrix3x2.CreateRotation((float)_spinAngle));
            }
            if (Compact)
            {
                var stroke = new Stroke(1.5f, StrokeCap.Round, StrokeJoin.Round);
                for (int i = 0; i < 8; ++i)
                {
                    float angle = i * (MathF.PI / 4);
                    float x = MathF.Cos(angle), y = MathF.Sin(angle);
                    dc.DrawLine(new Point(x * 3.5f, y * 3.5f), new Point(x * 6.5f, y * 6.5f),
                        ArcSpecialAiParts.WithAlpha(tokens.Foreground, .16f + i * .115f), stroke);
                }
            }
            else
            {
                iconCache.Draw(dc, ArcIcons.LoaderCircle, new Rect(-spinSize * .5f, -spinSize * .5f, spinSize, spinSize), tokens.TextMuted);
            }
            dc.Restore();
            return;
        }

        float glyphSize = TeamSwitcherTokens.TriggerGlyphSize;
        float progress = (float)Math.Clamp(_openSpring.Value, 0.0, 1.0);
        // Subtle 180-degree spring flip on ChevronsUpDown when open (symmetric vertical cue) + gentle foreground tint
        Color color = progress > 0.01f
            ? new Color(
                tokens.TextMuted.R + (tokens.Foreground.R - tokens.TextMuted.R) * (progress * 0.45f),
                tokens.TextMuted.G + (tokens.Foreground.G - tokens.TextMuted.G) * (progress * 0.45f),
                tokens.TextMuted.B + (tokens.Foreground.B - tokens.TextMuted.B) * (progress * 0.45f),
                tokens.TextMuted.A)
            : tokens.TextMuted;

        dc.Save();
        dc.Translate(cx, cy);
        if (progress > 0.001f)
        {
            dc.Transform(Matrix3x2.CreateRotation(progress * MathF.PI));
        }
        iconCache.Draw(dc, ArcIcons.ChevronsUpDown, new Rect(-glyphSize * 0.5f, -glyphSize * 0.5f, glyphSize, glyphSize), color);
        dc.Restore();
    }
}

/// <summary>
/// Retained single gliding row highlight behind the workspace &amp; action rows (1:1 with <c>GlidingIndicator</c>):
/// moves on a bounce-free spring settling in ~0.24s and fades over 80 ms with zero DOM rebuilds.
/// </summary>
internal sealed class TeamSwitcherHighlightEngine
{
    internal bool Compact { get; set; }
    private TeamSwitcherSpringScalar _y;
    private TeamSwitcherSpringScalar _height;
    private double _opacity;
    private double _opacityTarget;
    private bool _visible;
    private bool _hasPosition;

    public bool IsVisible => _visible;
    public double CurrentY => _y.Value;
    public double TargetY => _y.Target;
    public double CurrentHeight => _height.Value;
    public double CurrentOpacity => _opacity;

    public bool IsAnimating => _y.IsAnimating || _height.IsAnimating || Math.Abs(_opacity - _opacityTarget) > 0.003;

    public void MoveTo(double y, double height, bool animate, ArcMotionLevel motion)
    {
        bool springAnimate = animate && _hasPosition && motion == ArcMotionLevel.Full;
        if (!_hasPosition || !springAnimate)
        {
            _y.Jump(y);
            _height.Jump(height);
            _hasPosition = true;
        }
        else
        {
            _y.AnimateTo(y, TeamSwitcherTokens.GlideSpring, animate: true);
            _height.AnimateTo(height, TeamSwitcherTokens.GlideSpring, animate: true);
        }
        _visible = true;
        _opacityTarget = 1.0;
        if (!animate || motion == ArcMotionLevel.Off)
        {
            _opacity = 1.0;
        }
    }

    public void Hide(bool animate, ArcMotionLevel motion)
    {
        _visible = false;
        _opacityTarget = 0.0;
        if (!animate || motion == ArcMotionLevel.Off)
        {
            _opacity = 0.0;
            _hasPosition = false;
            _y.Jump(_y.Target);
            _height.Jump(_height.Target);
        }
    }

    public bool Step(double dt)
    {
        bool changed = false;
        if (_y.Step(dt)) changed = true;
        if (_height.Step(dt)) changed = true;
        if (Math.Abs(_opacity - _opacityTarget) > 0.003)
        {
            double step = dt / TeamSwitcherTokens.HighlightFadeSeconds;
            _opacity = _opacity < _opacityTarget
                ? Math.Min(_opacityTarget, _opacity + step)
                : Math.Max(_opacityTarget, _opacity - step);
            changed = true;
            if (_opacity <= 0.003 && !_visible)
            {
                _opacity = 0.0;
                _hasPosition = false;
                _y.Jump(_y.Target);
                _height.Jump(_height.Target);
            }
        }
        return changed;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens)
    {
        if (_opacity <= 0.003 || bounds.Width <= 1f || _height.Value <= 1.0)
        {
            return;
        }
        float y = (float)_y.Value;
        float h = (float)_height.Value;
        if (y + h <= 0f || y >= bounds.Height)
        {
            return;
        }
        Color fill = Compact
            ? ArcSpecialAiParts.WithAlpha(tokens.Accent, (tokens.IsDark ? .16f : .08f) * (float)_opacity)
            : ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * (float)_opacity);
        var rect = new RoundRect(new Rect(0f, y, bounds.Width, h), TeamSwitcherTokens.HighlightRadius);
        dc.FillRoundRect(rect, fill);
    }
}

/// <summary>
/// Retained active-workspace check mark renderer with smooth stroke draw-in animation (0 DOM rebuilds).
/// </summary>
internal sealed class TeamSwitcherCheckEngine
{
    private double _progress;
    private double _target;
    private bool _animating;

    public double Progress => _progress;
    public bool IsCurrent => _target > 0.5;
    public bool IsAnimating => _animating;

    public void SetCurrent(bool current, bool animate, ArcMotionLevel motion)
    {
        double next = current ? 1.0 : 0.0;
        if (Math.Abs(_target - next) < 0.001 && !_animating)
        {
            return;
        }
        _target = next;
        if (!animate || motion == ArcMotionLevel.Off)
        {
            _progress = next;
            _animating = false;
            return;
        }
        _animating = true;
    }

    public bool Step(double dt)
    {
        if (!_animating)
        {
            return false;
        }
        double step = dt / TeamSwitcherTokens.CheckDrawSeconds;
        if (_progress < _target)
        {
            _progress = Math.Min(_target, _progress + step);
        }
        else
        {
            _progress = Math.Max(_target, _progress - step);
        }
        if (Math.Abs(_progress - _target) < 0.002)
        {
            _progress = _target;
            _animating = false;
        }
        return true;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, ArcMotionLevel motion)
    {
        if (_progress <= 0.005 || bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }
        float p = (float)TeamSwitcherEasing.Enter(_progress);
        float size = MathF.Min(bounds.Width, bounds.Height);
        float ox = (bounds.Width - size) * 0.5f;
        float oy = (bounds.Height - size) * 0.5f;
        float scale = size / 24f;

        // Check path: (4, 12) -> (9, 17) -> (20, 6) in 24x24 Lucide coordinates
        var p0 = new Point(ox + 4f * scale, oy + 12f * scale);
        var p1 = new Point(ox + 9f * scale, oy + 17f * scale);
        var p2 = new Point(ox + 20f * scale, oy + 6f * scale);

        float drawT = motion == ArcMotionLevel.Full ? p : 1f;
        float alpha = motion == ArcMotionLevel.Full ? MathF.Min(1f, p * 1.4f) : p;
        Color color = ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * alpha);
        var stroke = new Stroke(1.85f * scale, StrokeCap.Round, StrokeJoin.Round);

        const float seg1Share = 0.32f;
        var pb = new PathBuilder();
        pb.MoveTo(p0);
        if (drawT <= seg1Share)
        {
            float t1 = Math.Clamp(drawT / seg1Share, 0f, 1f);
            pb.LineTo(new Point(p0.X + (p1.X - p0.X) * t1, p0.Y + (p1.Y - p0.Y) * t1));
        }
        else
        {
            pb.LineTo(p1);
            float t2 = Math.Clamp((drawT - seg1Share) / (1f - seg1Share), 0f, 1f);
            pb.LineTo(new Point(p1.X + (p2.X - p1.X) * t2, p1.Y + (p2.Y - p1.Y) * t2));
        }
        dc.StrokePath(pb.ToPath(), color, stroke);
    }
}
