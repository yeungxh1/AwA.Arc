using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using GfxPaint = AwAUI.Graphics.Paint;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained multiplayer cursor pointer visual (1:1 port of <c>TKCode.Arc.AgentCursorPointer</c>):
/// arrow in cursor color with surface outline, tip at local origin, and a name pill tag beside it
/// (with an optional initials disc for a human collaborator) that flips left near the card's right edge.
/// </summary>
internal sealed class AgentCursorPointerVisual
{
    private string _label = string.Empty;
    private string? _initials;
    private TextLayout? _labelLayout;
    private TextLayout? _initialsLayout;
    private TextEngine? _layoutEngine;
    private bool _textDirty = true;

    public string Label
    {
        get => _label;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_label, next, StringComparison.Ordinal)) return;
            _label = next;
            _textDirty = true;
        }
    }

    public string? Initials
    {
        get => _initials;
        set
        {
            if (string.Equals(_initials, value, StringComparison.Ordinal)) return;
            _initials = value;
            _textDirty = true;
        }
    }

    public Color Color { get; set; } = AgentCursorSimulation.DefaultAgentColor;
    internal bool LaunchBrief { get; set; }
    private AgentCursorIconCache? _icons;
    public bool TagOnLeft { get; set; }
    public Point Position { get; set; }
    public float Opacity { get; set; }
    public float Scale { get; set; } = 1f;
    public bool IsVisible => Opacity > 0.004f;

    public float MeasureTagWidth(TextEngine? engine)
    {
        EnsureText(engine);
        float labelW = _labelLayout is not null ? _labelLayout.Width : _label.Length * 7.2f;
        if (LaunchBrief) return MathF.Ceiling(labelW + 33f);
        float width = AgentCursorTokens.TagPadding * 2f + labelW;
        if (!string.IsNullOrEmpty(_initials))
        {
            width += AgentCursorTokens.TagPortraitSize + 5f - AgentCursorTokens.TagPadding * 0.5f;
        }
        return MathF.Ceiling(width);
    }

    public void SetPresence(double presence, bool scales)
    {
        float p = (float)Math.Clamp(presence, 0.0, 1.0);
        Opacity = p;
        Scale = scales ? 0.5f + 0.5f * p : 1f;
    }

    private void EnsureText(TextEngine? engine)
    {
        if (engine is null) return;
        if (!_textDirty && ReferenceEquals(_layoutEngine, engine) && _labelLayout is not null)
        {
            return;
        }
        _layoutEngine = engine;
        _textDirty = false;

        var labelStyle = new TextStyle
        {
            FontFamilies = AgentCursorTokens.UiFonts,
            FontSize = AgentCursorTokens.TagFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.White,
        };
        _labelLayout = engine.CreateLayout(_label, new ParagraphStyle { TextStyle = labelStyle, MaxLines = 1 }, float.PositiveInfinity);

        if (string.IsNullOrEmpty(_initials))
        {
            _initialsLayout = null;
        }
        else
        {
            var initStyle = new TextStyle
            {
                FontFamilies = AgentCursorTokens.UiFonts,
                FontSize = MathF.Max(6f, AgentCursorTokens.TagPortraitSize * 0.5f),
                FontWeight = FontWeight.SemiBold,
                Color = Color.Black,
            };
            _initialsLayout = engine.CreateLayout(_initials, new ParagraphStyle { TextStyle = initStyle, MaxLines = 1 }, float.PositiveInfinity);
        }
    }

    public void Paint(DrawingContext dc, TextEngine engine, in AgentCursorPalette palette)
    {
        if (!IsVisible) return;
        EnsureText(engine);

        float alpha = Opacity;
        Color fill = ArcSpecialAiParts.WithAlpha(Color, Color.A * alpha);
        Color outline = ArcSpecialAiParts.WithAlpha(palette.Surface, palette.Surface.A * alpha);
        Color textBase = AgentCursorTokens.TagTextColor(Color, palette.TagLightText, palette.TagDarkText);
        Color textColor = ArcSpecialAiParts.WithAlpha(textBase, textBase.A * alpha);

        dc.Save();
        dc.Translate(Position.X, Position.Y);
        if (MathF.Abs(Scale - 1f) > 0.001f)
        {
            dc.Transform(Matrix3x2.CreateScale(Scale, Scale));
        }

        // 1. Arrow body + surface outline
        var arrow = LaunchBrief ? AgentCursorTokens.CollaborationArrow : AgentCursorTokens.ArrowPath;
        dc.FillPath(arrow, fill);
        dc.StrokePath(arrow, outline, new Stroke(AgentCursorTokens.CursorOutlineWidth, StrokeCap.Round, StrokeJoin.Round));

        // 2. Pill tag beside the arrow
        float tagWidth = MeasureTagWidth(engine);
        float tagHeight = LaunchBrief ? 24f : AgentCursorTokens.TagHeight;
        float left = TagOnLeft ? -tagWidth + 2f : AgentCursorTokens.TagLeft;
        var tagRect = new Rect(left, LaunchBrief ? 19f : AgentCursorTokens.TagTop, tagWidth, tagHeight);
        float radius = MathF.Min(AgentCursorTokens.TagCornerRadius, tagHeight * 0.5f);

        float x = tagRect.X + AgentCursorTokens.TagPadding;
        if (LaunchBrief)
        {
            var pill = new RoundRect(tagRect, 12f);
            dc.FillRoundRect(pill, outline);
            dc.FillRoundRect(pill, ArcSpecialAiParts.WithAlpha(Color, .12f * alpha));
            dc.StrokeRoundRect(pill, ArcSpecialAiParts.WithAlpha(Color, .35f * alpha), new Stroke(1f));
            var mark = new Rect(tagRect.X + 5f, tagRect.Y + 5f, 14f, 14f);
            if (_initialsLayout is null) (_icons ??= new AgentCursorIconCache()).Draw(dc, AiMarks.Claude, mark, fill);
            else AgentCursorHeaderEngine.PaintEmma(dc, mark);
            x = mark.Right + 5f;
            textColor = ArcSpecialAiParts.WithAlpha(palette.Foreground, alpha);
        }
        else dc.FillRoundRect(new RoundRect(tagRect, radius), fill);

        if (!LaunchBrief && _initialsLayout is not null)
        {
            float pSize = AgentCursorTokens.TagPortraitSize;
            var disc = new Rect(
                tagRect.X + (tagHeight - pSize) * 0.5f,
                tagRect.Y + (tagHeight - pSize) * 0.5f,
                pSize,
                pSize);
            dc.FillEllipse(disc, textColor);
            float ix = disc.X + (pSize - _initialsLayout.Width) * 0.5f;
            float iy = disc.Y + (pSize - _initialsLayout.Height) * 0.5f;
            _initialsLayout.Paint(dc, new Point(ix, iy), new GfxPaint(fill));
            x = disc.Right + 5f;
        }

        if (_labelLayout is not null)
        {
            float ly = tagRect.Y + (tagHeight - _labelLayout.Height) * 0.5f;
            _labelLayout.Paint(dc, new Point(x, ly), new GfxPaint(textColor));
        }

        dc.Restore();
    }
}

/// <summary>
/// Drives one <see cref="AgentCursorPointerVisual"/> (1:1 port of <c>TKCode.Arc.AgentCursorFlight</c>):
/// quadratic Bezier arc flights (280–600ms by distance, ease-in-out), velocity-preserving 2D springs for short
/// caret follows (0.25s) and teammate idle drift (1.1s), presence scale/fade (200ms), and right-edge tag flip.
/// Zero layout invalidation and zero DOM rebuilds.
/// </summary>
internal sealed class AgentCursorFlight
{
    private AgentCursorTween _progress = new(1.0);
    private AgentCursorSpring _springX;
    private AgentCursorSpring _springY;
    private AgentCursorTween _presence = new(0.0);

    private Point _from;
    private Point _to;
    private Point _control;
    private Point _position;

    public AgentCursorFlight(AgentCursorPointerVisual pointer)
    {
        Pointer = pointer;
        pointer.SetPresence(0.0, scales: false);
    }

    public event Action<Point>? Moved;

    public AgentCursorPointerVisual Pointer { get; }

    public Point Position => _position;
    public Point Target { get; private set; }
    public Func<Point?>? Anchor { get; set; }
    public float StageWidth { get; set; } = float.PositiveInfinity;
    public TextEngine? TextEngine { get; set; }

    public bool IsShown => _presence.Target > 0.5;
    public bool IsFlying => _progress.IsAnimating;
    public bool IsMoving => _progress.IsAnimating || _springX.IsAnimating || _springY.IsAnimating;
    public bool IsAnimating => IsMoving || _presence.IsAnimating;

    /// <summary>Flies to <paramref name="target"/> on a gentle upper quadratic arc; returns duration in story seconds.</summary>
    public double FlyTo(Point target, double speed, ArcMotionLevel motion)
    {
        Target = target;
        _from = _position;
        _to = target;
        double distance = Distance(_position, target);
        double seconds = AgentCursorText.FlightSeconds(distance) / Math.Max(0.05, speed);
        _springX.Stop();
        _springY.Stop();

        if (motion != ArcMotionLevel.Full || distance < 0.5)
        {
            _progress.Jump(1.0);
            Place(target);
            return seconds;
        }

        // Gentle upward bow: 12% of chord length (capped at 48px)
        float midX = (_from.X + _to.X) * 0.5f;
        float midY = (_from.Y + _to.Y) * 0.5f;
        float dx = _to.X - _from.X;
        float dy = _to.Y - _from.Y;
        float invLen = 1f / (float)Math.Max(distance, 0.001);
        float nx = -dy * invLen;
        float ny = dx * invLen;
        if (ny > 0f)
        {
            nx = -nx;
            ny = -ny;
        }
        float bow = (float)Math.Min(distance * 0.12, 48.0);
        _control = new Point(midX + nx * bow, midY + ny * bow);
        _progress.Jump(0.0);
        _progress.AnimateTo(1.0, seconds, AgentCursorEase.InOut, animate: true);
        return seconds;
    }

    /// <summary>Glides smoothly to <paramref name="target"/> on the velocity-preserving 2D spring.</summary>
    public void Follow(Point target, ArcMotionLevel motion, bool drift = false)
    {
        Target = target;
        _to = target;
        if (motion != ArcMotionLevel.Full)
        {
            _progress.Jump(1.0);
            _springX.Jump(target.X);
            _springY.Jump(target.Y);
            Place(target);
            return;
        }
        if (_progress.IsAnimating)
        {
            _progress.Stop();
        }
        if (!_springX.IsAnimating && !_springY.IsAnimating)
        {
            _springX.Jump(_position.X);
            _springY.Jump(_position.Y);
        }
        var spec = drift ? AgentCursorTokens.DriftSpring : AgentCursorTokens.FollowSpring;
        _springX.AnimateTo(target.X, spec, animate: true, restDelta: 0.1);
        _springY.AnimateTo(target.Y, spec, animate: true, restDelta: 0.1);
    }

    /// <summary>Puts the tip at <paramref name="target"/> immediately.</summary>
    public void Jump(Point target)
    {
        Target = target;
        _to = target;
        _springX.Jump(target.X);
        _springY.Jump(target.Y);
        _progress.Jump(1.0);
        Place(target);
    }

    /// <summary>Comes out of (or returns into) its avatar: scale + fade over 200ms.</summary>
    public void SetShown(bool shown, ArcMotionLevel motion)
    {
        double target = shown ? 1.0 : 0.0;
        if (Math.Abs(_presence.Target - target) < 0.001 && !_presence.IsAnimating && Math.Abs(_presence.Value - target) < 0.001)
        {
            return;
        }
        if (motion == ArcMotionLevel.Off)
        {
            _presence.Jump(target);
            Pointer.SetPresence(target, scales: false);
            return;
        }
        _presence.AnimateTo(target, AgentCursorTokens.PresenceSeconds, shown ? AgentCursorEase.Enter : AgentCursorEase.Exit, animate: true);
    }

    /// <summary>Re-anchors a resting cursor after card resize.</summary>
    public void Reanchor()
    {
        if (IsMoving || Anchor?.Invoke() is not { } point)
        {
            return;
        }
        Jump(point);
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        bool dirty = false;
        if (_presence.Step(dt))
        {
            Pointer.SetPresence(_presence.Value, scales: motion == ArcMotionLevel.Full);
            dirty = true;
        }

        if (_progress.Step(dt))
        {
            double t = _progress.Value;
            if (t >= 1.0)
            {
                Place(_to);
            }
            else
            {
                double u = 1.0 - t;
                float x = (float)(u * u * _from.X + 2.0 * u * t * _control.X + t * t * _to.X);
                float y = (float)(u * u * _from.Y + 2.0 * u * t * _control.Y + t * t * _to.Y);
                Place(new Point(x, y));
            }
            dirty = true;
        }
        else if (_springX.IsAnimating || _springY.IsAnimating)
        {
            bool sx = _springX.Step(dt, restDelta: 0.1, restVelocity: 0.2);
            bool sy = _springY.Step(dt, restDelta: 0.1, restVelocity: 0.2);
            if (sx || sy)
            {
                Place(new Point((float)_springX.Value, (float)_springY.Value));
                dirty = true;
            }
        }
        return dirty;
    }

    private void Place(Point point)
    {
        _position = point;
        Pointer.Position = point;
        float tagW = Pointer.MeasureTagWidth(TextEngine);
        Pointer.TagOnLeft = point.X + AgentCursorTokens.TagLeft + tagW + 8f > StageWidth;
        Moved?.Invoke(point);
    }

    private static double Distance(Point a, Point b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}

/// <summary>Retained overlay surface painting both teammate and agent multiplayer cursors over the full card.</summary>
internal sealed class AgentCursorOverlayEngine
{
    public AgentCursorFlight AgentFlight { get; }
    public AgentCursorFlight TeammateFlight { get; }

    public AgentCursorOverlayEngine()
    {
        AgentFlight = new AgentCursorFlight(new AgentCursorPointerVisual());
        TeammateFlight = new AgentCursorFlight(new AgentCursorPointerVisual());
    }

    public bool IsAnimating => AgentFlight.IsAnimating || TeammateFlight.IsAnimating;

    public void SetStageWidth(float width)
    {
        AgentFlight.StageWidth = width;
        TeammateFlight.StageWidth = width;
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        bool a = AgentFlight.Step(dt, motion);
        bool t = TeammateFlight.Step(dt, motion);
        return a || t;
    }

    public void Paint(DrawingContext dc, TextEngine engine, in AgentCursorPalette palette)
    {
        AgentFlight.TextEngine = engine;
        TeammateFlight.TextEngine = engine;
        TeammateFlight.Pointer.Paint(dc, engine, palette);
        AgentFlight.Pointer.Paint(dc, engine, palette);
    }
}
