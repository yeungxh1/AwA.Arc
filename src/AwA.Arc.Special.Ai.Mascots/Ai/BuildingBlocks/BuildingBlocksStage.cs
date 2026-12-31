using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained vector stage renderer of <see cref="BuildingBlocks"/>, ported 1:1 from official
/// <c>TKCode.Arc.BuildingBlocksStage</c>: a tiny six-block app (nav bar, hero card with generated gradient photo,
/// sparkline chart, avatar row with generated portraits, settings row with sliding switch, and pill CTA button) drawn
/// on a single retained <see cref="AwAUI.UI.DrawingSurface"/> clock with zero per-frame heap allocations.
/// </summary>
internal sealed class BuildingBlocksStage
{
    /// <summary>How many blocks the mini app has.</summary>
    public const int BlockCount = 6;

    /// <summary>The blocks leave 40 ms apart, so the whole layout lands within 200 ms of the first one.</summary>
    public const double FlyStagger = 0.04;

    /// <summary>A block fades in over 160 ms as it starts to fly.</summary>
    public const double AppearDuration = 0.16;

    /// <summary>Placeholders cross to content over 320 ms, 60 ms apart; bars and the chart line draw over 600 ms, 80 ms later.</summary>
    public const double ContentDuration = 0.32;
    public const double ContentStagger = 0.06;
    public const double DrawDuration = 0.6;
    public const double DrawDelay = 0.08;

    /// <summary>The styling pass fades in over 400 ms, 50 ms apart.</summary>
    public const double StyleDuration = 0.4;
    public const double StyleStagger = 0.05;

    /// <summary>Reduced motion: every step is one 240 ms crossfade with no travel and no stagger.</summary>
    public const double ReducedDuration = 0.24;

    /// <summary>
    /// The fly-in: 520 ms, critically damped (expo-out landing with zero overshoot), from just outside the slot
    /// and slightly smaller into the slot.
    /// </summary>
    public static readonly SpringSpec FlySpring = SpringSpec.FromVisual(0.52, 0);

    /// <summary>The scale a block starts its flight at.</summary>
    public const double FlyScale = 0.92;

    private static readonly double s_flySettle = FlySpring.EstimateSettle(0.001, 0.01).TotalSeconds;
    private static readonly Stroke s_edgeStroke = new(1f);
    private static readonly Stroke s_slotStroke = new(1f, dashes: [3f, 3f]);

    // The slots in units of the width (the frame is 1 wide and 0.7 high; heights scale with the actual aspect).
    private static readonly Rect[] s_slots =
    [
        new(0.04f, 0.04f, 0.92f, 0.09f),      // 0: nav bar
        new(0.04f, 0.165f, 0.555f, 0.25f),    // 1: hero card
        new(0.625f, 0.165f, 0.335f, 0.335f),  // 2: chart
        new(0.04f, 0.445f, 0.555f, 0.1f),     // 3: avatar row
        new(0.04f, 0.575f, 0.555f, 0.085f),   // 4: settings row
        new(0.625f, 0.545f, 0.335f, 0.115f),  // 5: button
    ];

    // Where each block flies in from, in units of the width: just outside its slot.
    private static readonly Vector2[] s_origins =
    [
        new(0f, -0.05f),
        new(-0.05f, 0.01f),
        new(0.05f, -0.01f),
        new(-0.05f, 0.02f),
        new(0f, 0.05f),
        new(0.04f, 0.05f),
    ];

    // The chart's line, x and y in 0..1 of the plot (y down).
    private static readonly Point[] s_chart =
    [
        new(0f, 0.74f), new(0.17f, 0.56f), new(0.33f, 0.64f), new(0.5f, 0.36f),
        new(0.67f, 0.46f), new(0.83f, 0.18f), new(1f, 0.26f),
    ];

    private readonly Block[] _blocks = new Block[BlockCount];
    private readonly Rect[] _rects = new Rect[BlockCount];
    private readonly Paint[] _portraitPaints = new Paint[3];
    private readonly Rect[] _avatarRects = new Rect[3];

    private double _now;
    private bool _laid;
    private bool _filled;
    private bool _styled;
    private bool _full = true;
    private bool _wasMoving;

    // Cached palette & geometry (rebuilt only on theme/tone/tint/size change -> 0 B/frame during Paint).
    private bool _paletteDirty = true;
    private float _geometryWidth = -1f;
    private float _geometryHeight = -1f;
    private bool _cachedDark;
    private BuildingBlocksTone _cachedTone;
    private Color? _cachedExplicitTint;
    private Color _cachedAccent;
    private Color _cachedSurface;
    private Color _cachedForeground;
    private Color _cachedSeries1;

    private Color _canvas;
    private Color _surface;
    private Color _edge;
    private Color _slot;
    private Color _tint;
    private Color _tintSoft;
    private Color _tintFill;
    private Color _onTint;
    private Color _title;
    private Color _line;
    private Color _hill;
    private Color _sun;
    private Color _photoFrom;
    private Color _photoTo;
    private Color _portrait0From;
    private Color _portrait0To;
    private Color _portrait1From;
    private Color _portrait1To;
    private Color _portrait2From;
    private Color _portrait2To;

    internal Bitmap? ProductImage { get; set; }
    internal IReadOnlyList<Bitmap>? Portraits { get; set; }

    private Paint _photoPaint;
    private Paint _navPortraitPaint;
    private Rect _navAvatarRect;
    private Rect _photoRect;
    private Rect _plotRect;
    private Stroke _inkStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private Stroke _tintStroke = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private VectorPath? _chartLine;
    private VectorPath? _chartArea;
    private VectorPath? _hills;

    public BuildingBlocksStage()
    {
        for (int i = 0; i < BlockCount; i++)
        {
            _blocks[i].Show.Jump(0);
            _blocks[i].Content.Jump(0);
            _blocks[i].Draw.Jump(0);
            _blocks[i].Style.Jump(0);
        }
    }

    /// <summary>The stage's clock in seconds (advances only through <see cref="Advance"/>).</summary>
    public double Now => _now;

    /// <summary>Something still moves: a transition, a delay, or a flight.</summary>
    public bool IsMoving
    {
        get
        {
            for (int i = 0; i < BlockCount; i++)
            {
                ref var b = ref _blocks[i];
                if (b.Flying && _now - b.FlyStart < s_flySettle)
                {
                    return true;
                }
                if (b.Show.IsMoving(_now) || b.Content.IsMoving(_now) || b.Draw.IsMoving(_now) || b.Style.IsMoving(_now))
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>Some block is (still) visible, so a new build has to clear it first.</summary>
    public bool HasVisibleBlocks
    {
        get
        {
            for (int i = 0; i < BlockCount; i++)
            {
                if (_blocks[i].Show.Value(_now) > 0.001)
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>Block <paramref name="index"/>'s opacity now.</summary>
    public double ShownOf(int index) => _blocks[index].Show.Value(_now);

    /// <summary>How far block <paramref name="index"/> has crossed from placeholder to content (0..1).</summary>
    public double ContentOf(int index) => _blocks[index].Content.Value(_now);

    /// <summary>How far block <paramref name="index"/>'s bars and chart line have drawn in (0..1).</summary>
    public double DrawnOf(int index) => _blocks[index].Draw.Value(_now);

    /// <summary>How far block <paramref name="index"/> has taken the styling pass (0..1).</summary>
    public double StyledOf(int index) => _blocks[index].Style.Value(_now);

    /// <summary>How far block <paramref name="index"/> has flown into its slot (0..1, never past 1).</summary>
    public double FlightOf(int index) => FlightProgress(ref _blocks[index]);

    /// <summary>The switch knob's travel, 0 (off) to 1 (on).</summary>
    public double KnobOf() => KnobTravel(ref _blocks[4]);

    /// <summary>The resolved tint color currently used by the stage.</summary>
    public Color ResolveTint(ArcDesignTokens tokens, BuildingBlocksTone tone, Color? tint)
    {
        EnsurePalette(tokens, tone, tint);
        return _tint;
    }

    /// <summary>Marks cached brushes/colors dirty (e.g., on theme switch).</summary>
    public void InvalidatePalette()
    {
        _paletteDirty = true;
        _geometryWidth = -1f;
    }

    /// <summary>The slot of block <paramref name="index"/> for a frame of the given size.</summary>
    public static Rect SlotFor(int index, float width, float height)
    {
        var s = s_slots[index];
        float ys = height / BuildingBlocksToken.FrameAspect;
        return new Rect(s.X * width, s.Y * ys, s.Width * width, s.Height * ys);
    }

    /// <summary>Moves the stage clock on; returns true if the stage should repaint.</summary>
    public bool Advance(double seconds)
    {
        if (seconds <= 0)
        {
            return false;
        }
        _now += seconds;
        bool moving = IsMoving;
        bool redraw = moving || _wasMoving;
        _wasMoving = moving;
        return redraw;
    }

    /// <summary>
    /// Shows <paramref name="step"/>. Transitions start from whatever is on screen. Entering a build after an empty frame
    /// resets the blocks out of sight and flies them in; later steps only add their layer, so a Done that arrives mid-build
    /// fast forwards everything that is left.
    /// </summary>
    public void Show(BuildingBlocksStep step, ArcMotionLevel level)
    {
        _full = level == ArcMotionLevel.Full;
        bool off = level == ArcMotionLevel.Off;
        switch (step)
        {
            case BuildingBlocksStep.Empty:
            case BuildingBlocksStep.Clearing:
                for (int i = 0; i < BlockCount; i++)
                {
                    _blocks[i].Show.To(0, _now, Duration(BuildingBlocksSchedule.Fade, off));
                }
                _laid = _filled = _styled = false;
                break;
            default:
                Lay(off);
                if (step is BuildingBlocksStep.Components or BuildingBlocksStep.Styling or BuildingBlocksStep.Ready)
                {
                    Fill(off);
                }
                if (step is BuildingBlocksStep.Styling or BuildingBlocksStep.Ready)
                {
                    Style(off);
                }
                break;
        }
        _wasMoving = true;
    }

    /// <summary>Lands every transition and flight at once (motion turned down mid-way or initial Idle/Done open).</summary>
    public void Settle()
    {
        for (int i = 0; i < BlockCount; i++)
        {
            ref var b = ref _blocks[i];
            b.Flying = false;
            b.Show.Jump(b.Show.Target);
            b.Content.Jump(b.Content.Target);
            b.Draw.Jump(b.Draw.Target);
            b.Style.Jump(b.Style.Target);
        }
        _wasMoving = false;
    }

    /// <summary>Paints the stage into <paramref name="box"/> with zero per-frame heap allocations.</summary>
    public void Paint(DrawingContext dc, Rect box, ArcDesignTokens tokens, BuildingBlocksTone tone, Color? tint)
    {
        float w = box.Width;
        float h = box.Height;
        if (w <= 0f || h <= 0f)
        {
            return;
        }

        EnsureGeometry(w, h, tokens, tone, tint);

        float scale = w / BuildingBlocksToken.ReferenceWidth;
        float frameRadius = BuildingBlocksToken.FrameCornerRadius * scale;
        float blockRadius = BuildingBlocksToken.BlockCornerRadius * scale;

        dc.Save();
        if (box.X != 0f || box.Y != 0f)
        {
            dc.Translate(box.X, box.Y);
        }

        // Outer frame canvas + crisp 1px border
        var frameFill = new RoundRect(new Rect(0f, 0f, w, h), frameRadius);
        dc.FillRoundRect(in frameFill, _canvas);
        var frameStroke = new RoundRect(new Rect(0.5f, 0.5f, MathF.Max(0f, w - 1f), MathF.Max(0f, h - 1f)), MathF.Max(0f, frameRadius - 0.5f));
        dc.StrokeRoundRect(in frameStroke, _edge, s_edgeStroke);

        // Dashed empty slot guides
        for (int i = 0; i < BlockCount; i++)
        {
            var slot = _rects[i];
            float r = RadiusOf(i, slot, blockRadius);
            var rr = new RoundRect(slot.Inflate(-0.5f), MathF.Max(0f, r - 0.5f));
            dc.StrokeRoundRect(in rr, _slot, s_slotStroke);
        }

        // Six choreographed blocks
        for (int i = 0; i < BlockCount; i++)
        {
            DrawBlock(dc, i, w, blockRadius);
        }

        dc.Restore();
    }

    private double Duration(double full, bool off) => off ? 0.0 : _full ? full : ReducedDuration;

    private void Lay(bool off)
    {
        if (_laid)
        {
            return;
        }
        _laid = true;
        _filled = _styled = false;
        for (int i = 0; i < BlockCount; i++)
        {
            ref var b = ref _blocks[i];
            b.Show.Jump(0);
            b.Content.Jump(0);
            b.Draw.Jump(0);
            b.Style.Jump(0);
            double delay = _full ? i * FlyStagger : 0.0;
            b.Flying = _full;
            b.FlyStart = _now + delay;
            b.Show.To(1, _now, Duration(AppearDuration, off), delay);
        }
    }

    private void Fill(bool off)
    {
        if (_filled)
        {
            return;
        }
        _filled = true;
        for (int i = 0; i < BlockCount; i++)
        {
            ref var b = ref _blocks[i];
            double delay = _full ? i * ContentStagger : 0.0;
            b.Content.To(1, _now, Duration(ContentDuration, off), delay);
            if (_full)
            {
                b.Draw.To(1, _now, DrawDuration, delay + DrawDelay, BuildingBlocksEaseKind.Enter);
            }
            else
            {
                b.Draw.Jump(1);
            }
        }
    }

    private void Style(bool off)
    {
        if (_styled)
        {
            return;
        }
        _styled = true;
        for (int i = 0; i < BlockCount; i++)
        {
            double delay = _full ? i * StyleStagger : 0.0;
            _blocks[i].Style.To(1, _now, Duration(StyleDuration, off), delay);
        }
    }

    private double FlightProgress(ref Block b)
    {
        if (!b.Flying)
        {
            return 1.0;
        }
        double t = _now - b.FlyStart;
        if (t <= 0.0)
        {
            return 0.0;
        }
        if (t >= s_flySettle)
        {
            return 1.0;
        }
        double displacement = SpringSolver.Evaluate(FlySpring, 1.0, 0.0, t).Displacement;
        return Math.Clamp(1.0 - displacement, 0.0, 1.0);
    }

    private double KnobTravel(ref Block b)
    {
        double style = b.Style.Value(_now);
        // The switch's single slide rides the styling pass; without full motion it flips cleanly without travel.
        return _full ? style : style >= 0.5 ? 1.0 : 0.0;
    }

    private bool EnsurePalette(ArcDesignTokens tokens, BuildingBlocksTone tone, Color? explicitTint)
    {
        if (!_paletteDirty
            && _cachedDark == tokens.IsDark
            && _cachedTone == tone
            && _cachedExplicitTint == explicitTint
            && _cachedAccent.Equals(tokens.Accent)
            && _cachedSurface.Equals(tokens.Surface)
            && _cachedForeground.Equals(tokens.Foreground)
            && _cachedSeries1.Equals(tokens.Series1))
        {
            return false;
        }

        _paletteDirty = false;
        _cachedDark = tokens.IsDark;
        _cachedTone = tone;
        _cachedExplicitTint = explicitTint;
        _cachedAccent = tokens.Accent;
        _cachedSurface = tokens.Surface;
        _cachedForeground = tokens.Foreground;
        _cachedSeries1 = tokens.Series1;

        var st = BuildingBlocksToken.For(tokens.IsDark);
        _tint = BuildingBlocksPalette.Tint(explicitTint, tone, tokens.Accent, tokens.Foreground);
        _onTint = BuildingBlocksPalette.OnTint(explicitTint, tone, tokens.AccentForeground, tokens.Background);
        _surface = tokens.Surface;
        _canvas = tokens.SurfaceMuted;
        _edge = tokens.Border;
        _slot = tokens.BorderStrong;

        _tintSoft = Oklch.WithAlpha(_tint, st.PlaceholderOpacity);
        _tintFill = Oklch.WithAlpha(_tint, st.FillOpacity);
        _title = Oklch.WithAlpha(tokens.TextMuted, st.TitleInkOpacity);
        _line = Oklch.WithAlpha(tokens.TextMuted, st.LineInkOpacity);

        // Generated photo & portrait gradients softened in OKLab toward the surface for both Light & Dark themes.
        Color p1 = tokens.Series1;
        Color p2 = tokens.Series2;
        Color p3 = tokens.Series3;
        Color p4 = tokens.Series4;

        _photoFrom = Oklch.MixOklab(p1, _surface, 0.25);
        _photoTo = Oklch.MixOklab(p2, _surface, 0.35);
        _hill = Oklch.WithAlpha(Oklch.MixOklab(p2, tokens.Foreground, 0.35), 0.75);
        _sun = Oklch.WithAlpha(Oklch.MixOklab(p3, _surface, 0.2), 0.95);

        _portrait0From = Oklch.MixOklab(p3, _surface, 0.2);
        _portrait0To = Oklch.MixOklab(p2, _surface, 0.3);
        _portrait1From = Oklch.MixOklab(p4, _surface, 0.2);
        _portrait1To = Oklch.MixOklab(p1, _surface, 0.3);
        _portrait2From = Oklch.MixOklab(p2, _surface, 0.25);
        _portrait2To = Oklch.MixOklab(p3, _surface, 0.3);
        return true;
    }

    private void EnsureGeometry(float width, float height, ArcDesignTokens tokens, BuildingBlocksTone tone, Color? explicitTint)
    {
        bool paletteChanged = EnsurePalette(tokens, tone, explicitTint);
        if (!paletteChanged && MathF.Abs(width - _geometryWidth) < 0.01f && MathF.Abs(height - _geometryHeight) < 0.01f)
        {
            return;
        }

        _geometryWidth = width;
        _geometryHeight = height;

        for (int i = 0; i < BlockCount; i++)
        {
            _rects[i] = SlotFor(i, width, height);
        }

        float k = MathF.Max(0.75f, width / BuildingBlocksToken.ReferenceWidth);
        _inkStroke = new Stroke(1.5f * k, StrokeCap.Round, StrokeJoin.Round);
        _tintStroke = new Stroke(2f * k, StrokeCap.Round, StrokeJoin.Round);

        // Chart line & area paths
        _plotRect = PlotRect(_rects[2], width);
        var linePb = new PathBuilder();
        var areaPb = new PathBuilder();
        Point p0 = At(_plotRect, s_chart[0]);
        linePb.MoveTo(p0.X, p0.Y);
        areaPb.MoveTo(_plotRect.Left, _plotRect.Bottom);
        areaPb.LineTo(p0.X, p0.Y);
        for (int i = 1; i < s_chart.Length; i++)
        {
            Point pi = At(_plotRect, s_chart[i]);
            linePb.LineTo(pi.X, pi.Y);
            areaPb.LineTo(pi.X, pi.Y);
        }
        areaPb.LineTo(_plotRect.Right, _plotRect.Bottom);
        areaPb.Close();
        _chartLine = linePb.ToPath();
        _chartArea = areaPb.ToPath();

        // Hero photo rect, gradient paint, and hills path
        _photoRect = PhotoRect(_rects[1], width);
        _photoPaint = MakeDiagonalGradient(_photoRect, _photoFrom, _photoTo);

        var hillsPb = new PathBuilder();
        Point h0 = At(_photoRect, new Point(0f, 1f));
        hillsPb.MoveTo(h0.X, h0.Y);
        LineToAt(hillsPb, _photoRect, 0f, 0.72f);
        LineToAt(hillsPb, _photoRect, 0.30f, 0.50f);
        LineToAt(hillsPb, _photoRect, 0.52f, 0.72f);
        LineToAt(hillsPb, _photoRect, 0.74f, 0.42f);
        LineToAt(hillsPb, _photoRect, 1f, 0.74f);
        LineToAt(hillsPb, _photoRect, 1f, 1f);
        hillsPb.Close();
        _hills = hillsPb.ToPath();

        // Nav bar avatar rect & gradient paint
        Rect navSlot = _rects[0];
        float navD = navSlot.Height * 0.5f;
        float navCy = navSlot.Y + navSlot.Height * 0.5f;
        _navAvatarRect = new Rect(navSlot.Right - navSlot.Height * 0.27f - navD, navCy - navD * 0.5f, navD, navD);
        _navPortraitPaint = MakeDiagonalGradient(_navAvatarRect, _portrait0From, _portrait0To);

        // Avatar row portrait rects & gradient paints
        Rect avSlot = _rects[3];
        float avCy = avSlot.Y + avSlot.Height * 0.5f;
        float avD = avSlot.Height * 0.56f;
        float avStep = avD * 0.68f;
        float avX = avSlot.X + avSlot.Height * 0.24f;
        for (int idx = 0; idx < 3; idx++)
        {
            _avatarRects[idx] = new Rect(avX + idx * avStep, avCy - avD * 0.5f, avD, avD);
        }
        _portraitPaints[0] = MakeDiagonalGradient(_avatarRects[0], _portrait0From, _portrait0To);
        _portraitPaints[1] = MakeDiagonalGradient(_avatarRects[1], _portrait1From, _portrait1To);
        _portraitPaints[2] = MakeDiagonalGradient(_avatarRects[2], _portrait2From, _portrait2To);

        static Point At(Rect r, Point p) => new(r.X + p.X * r.Width, r.Y + p.Y * r.Height);
        static void LineToAt(PathBuilder pb, Rect r, float x, float y) => pb.LineTo(r.X + x * r.Width, r.Y + y * r.Height);
    }

    private static Paint MakeDiagonalGradient(Rect r, Color from, Color to)
    {
        Span<GradientStop> stops = [new GradientStop(0f, from), new GradientStop(1f, to)];
        return new Paint(new LinearGradientBrush(new Point(r.X, r.Y), new Point(r.Right, r.Bottom), stops));
    }

    private static Rect PlotRect(Rect s, float u)
    {
        float pad = u * 0.022f;
        float top = s.Y + s.Height * 0.42f;
        return new Rect(s.X + pad, top, MathF.Max(0f, s.Width - 2f * pad), MathF.Max(0f, s.Bottom - pad - top));
    }

    private static Rect PhotoRect(Rect s, float u)
    {
        float pad = u * 0.018f;
        return new Rect(s.X + pad, s.Y + pad, s.Width * 0.42f, MathF.Max(0f, s.Height - 2f * pad));
    }

    /// <summary>The CTA button is a pill; every other block uses the scaled block radius.</summary>
    private static float RadiusOf(int index, Rect slot, float blockRadius) =>
        index == 5 ? MathF.Min(slot.Height * 0.5f, blockRadius * 1.5f) : MathF.Min(blockRadius, slot.Height * 0.5f);

    private void DrawBlock(DrawingContext dc, int i, float u, float blockRadius)
    {
        ref var b = ref _blocks[i];
        double shown = b.Show.Value(_now);
        if (shown <= 0.001)
        {
            return;
        }

        Rect slot = _rects[i];
        float radius = RadiusOf(i, slot, blockRadius);
        double flight = FlightProgress(ref b);
        double content = b.Content.Value(_now);
        double drawn = b.Draw.Value(_now);
        double styled = b.Style.Value(_now);

        bool hasTransform = flight < 0.9999;
        bool hasShownLayer = shown < 0.999;

        if (hasTransform)
        {
            dc.Save();
            float rest = (float)(1.0 - flight);
            float s = (float)(FlyScale + (1.0 - FlyScale) * flight);
            float cx = slot.X + slot.Width * 0.5f;
            float cy = slot.Y + slot.Height * 0.5f;
            Vector2 o = s_origins[i];
            Matrix3x2 mat = Matrix3x2.CreateTranslation(-cx, -cy)
                          * Matrix3x2.CreateScale(s, s)
                          * Matrix3x2.CreateTranslation(cx + o.X * u * rest, cy + o.Y * u * rest);
            dc.Transform(in mat);
        }

        if (hasShownLayer)
        {
            dc.PushLayer(new LayerOptions((float)shown));
        }

        // Tinted placeholder layer (fades out as neutral content fades in)
        if (content < 0.999)
        {
            Color placeholder = Oklch.WithAlpha(_tintSoft, _tintSoft.A * (1.0 - content));
            var slotRr = new RoundRect(slot, radius);
            dc.FillRoundRect(in slotRr, placeholder);
        }

        // Neutral content + styling pass
        if (content > 0.001)
        {
            bool hasContentLayer = content < 0.999;
            if (hasContentLayer)
            {
                dc.PushLayer(new LayerOptions((float)content));
            }

            switch (i)
            {
                case 0:
                    DrawNav(dc, slot, u, radius, (float)drawn, (float)styled);
                    break;
                case 1:
                    DrawHero(dc, slot, u, radius, (float)drawn, (float)styled);
                    break;
                case 2:
                    DrawChart(dc, slot, u, radius, (float)drawn, (float)styled);
                    break;
                case 3:
                    DrawAvatars(dc, slot, u, radius, (float)drawn, (float)styled);
                    break;
                case 4:
                    DrawSettings(dc, slot, u, radius, (float)drawn, (float)styled, (float)KnobTravel(ref b));
                    break;
                default:
                    DrawButton(dc, slot, u, radius, (float)drawn, (float)styled);
                    break;
            }

            if (hasContentLayer)
            {
                dc.PopLayer();
            }
        }

        if (hasShownLayer)
        {
            dc.PopLayer();
        }

        if (hasTransform)
        {
            dc.Restore();
        }
    }

    private void DrawCard(DrawingContext dc, Rect slot, float radius)
    {
        var fillRr = new RoundRect(slot, radius);
        dc.FillRoundRect(in fillRr, _surface);
        var strokeRr = new RoundRect(slot.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));
        dc.StrokeRoundRect(in strokeRr, _edge, s_edgeStroke);
    }

    private static void DrawBar(DrawingContext dc, Color color, float x, float y, float width, float height)
    {
        if (width <= 0.25f || height <= 0.25f)
        {
            return;
        }
        float r = MathF.Min(height * 0.5f, width * 0.5f);
        var rr = new RoundRect(new Rect(x, y, width, height), r);
        dc.FillRoundRect(in rr, color);
    }

    private void DrawNav(DrawingContext dc, Rect s, float u, float radius, float drawn, float styled)
    {
        DrawCard(dc, s, radius);
        float h = s.Height;
        float cy = s.Y + h * 0.5f;
        float logo = h * 0.46f;
        var logoRect = new Rect(s.X + h * 0.27f, cy - logo * 0.5f, logo, logo);
        var logoRr = new RoundRect(logoRect, logo * 0.3f);
        dc.FillRoundRect(in logoRr, _title);

        float bh = u * 0.012f;
        float x = logoRect.Right + u * 0.032f;
        float first = u * 0.075f;
        DrawBar(dc, _line, x, cy - bh * 0.5f, first * drawn, bh);
        float x2 = x + first + u * 0.022f;
        DrawBar(dc, _line, x2, cy - bh * 0.5f, u * 0.058f * drawn, bh);
        float x3 = x2 + u * 0.058f + u * 0.022f;
        DrawBar(dc, _line, x3, cy - bh * 0.5f, u * 0.066f * drawn, bh);

        var avatarRr = new RoundRect(_navAvatarRect, _navAvatarRect.Width * 0.5f);
        dc.FillRoundRect(in avatarRr, _line);

        if (styled > 0.001f)
        {
            bool pushed = styled < 0.999f;
            if (pushed) dc.PushLayer(new LayerOptions(styled));
            dc.FillRoundRect(in logoRr, _tint);
            DrawBar(dc, _tint, x, cy - bh * 0.5f, first * drawn, bh);
            DrawPortrait(dc, _navAvatarRect, _navPortraitPaint, 0);
            if (pushed) dc.PopLayer();
        }
    }

    private void DrawHero(DrawingContext dc, Rect s, float u, float radius, float drawn, float styled)
    {
        DrawCard(dc, s, radius);
        float pad = u * 0.018f;
        Rect photo = _photoRect;
        float photoRadius = MathF.Max(0f, radius - pad * 0.5f);
        var photoRr = new RoundRect(photo, photoRadius);
        dc.FillRoundRect(in photoRr, _canvas);

        float x0 = photo.Right + u * 0.026f;
        float avail = MathF.Max(0f, s.Right - pad - x0);
        float y = s.Y + pad + u * 0.006f;
        DrawBar(dc, _title, x0, y, avail * 0.80f * drawn, u * 0.022f);
        y += u * 0.044f;
        DrawBar(dc, _line, x0, y, avail * 0.95f * drawn, u * 0.012f);
        y += u * 0.024f;
        DrawBar(dc, _line, x0, y, avail * 0.66f * drawn, u * 0.012f);

        float chipH = u * 0.036f;
        var chip = new Rect(x0, s.Bottom - pad - chipH, MathF.Min(avail * 0.60f, u * 0.11f), chipH);
        var chipFillRr = new RoundRect(chip, chipH * 0.5f);
        var chipStrokeRr = new RoundRect(chip.Inflate(-0.5f), MathF.Max(0f, chipH * 0.5f - 0.5f));
        dc.FillRoundRect(in chipFillRr, _canvas);
        dc.StrokeRoundRect(in chipStrokeRr, _edge, s_edgeStroke);

        if (styled > 0.001f)
        {
            bool pushed = styled < 0.999f;
            if (pushed) dc.PushLayer(new LayerOptions(styled));

            // Keep the vector fallback available when an application supplies no image.
            dc.Save();
            dc.ClipRoundRect(in photoRr);
            if (!DrawCover(dc, ProductImage, photo))
            {
                dc.FillRect(photo, _photoPaint);
                float sunR = photo.Height * 0.10f;
                FillCircle(dc, photo.X + photo.Width * 0.72f, photo.Y + photo.Height * 0.30f, sunR, _sun);
                if (_hills is not null)
                {
                    dc.FillPath(_hills, _hill);
                }
            }
            dc.Restore();

            dc.FillRoundRect(in chipFillRr, _tintFill);
            DrawBar(dc, _tint, chip.X + chip.Width * 0.20f, chip.Y + chip.Height * 0.5f - chipH * 0.15f, chip.Width * 0.60f, chipH * 0.30f);

            if (pushed) dc.PopLayer();
        }
    }

    private void DrawChart(DrawingContext dc, Rect s, float u, float radius, float drawn, float styled)
    {
        DrawCard(dc, s, radius);
        float pad = u * 0.022f;
        DrawBar(dc, _line, s.X + pad, s.Y + pad, s.Width * 0.36f * drawn, u * 0.012f);
        DrawBar(dc, _title, s.X + pad, s.Y + pad + u * 0.026f, s.Width * 0.50f * drawn, u * 0.024f);

        if (_chartLine is null || _chartArea is null || drawn <= 0.001f)
        {
            return;
        }

        // Line draws in from left to right via a widening clip rect.
        Rect plot = _plotRect;
        var reveal = new Rect(plot.X - u * 0.01f, s.Y, plot.Width * drawn + u * 0.02f, s.Height);
        dc.Save();
        dc.ClipRect(reveal);
        dc.StrokePath(_chartLine, _title, _inkStroke);
        if (styled > 0.001f)
        {
            bool pushed = styled < 0.999f;
            if (pushed) dc.PushLayer(new LayerOptions(styled));
            dc.FillPath(_chartArea, _tintFill);
            dc.StrokePath(_chartLine, _tint, _tintStroke);
            Point end = s_chart[^1];
            float dot = u * 0.009f;
            FillCircle(dc, plot.X + end.X * plot.Width, plot.Y + end.Y * plot.Height, dot, _tint);
            if (pushed) dc.PopLayer();
        }
        dc.Restore();
    }

    private void DrawAvatars(DrawingContext dc, Rect s, float u, float radius, float drawn, float styled)
    {
        DrawCard(dc, s, radius);
        float cy = s.Y + s.Height * 0.5f;
        float ring = MathF.Max(1f, u * 0.004f);

        for (int k = 0; k < 3; k++)
        {
            Rect rect = _avatarRects[k];
            Rect outer = rect.Inflate(ring);
            var outerRr = new RoundRect(outer, outer.Width * 0.5f);
            var innerRr = new RoundRect(rect, rect.Width * 0.5f);
            dc.FillRoundRect(in outerRr, _surface);
            dc.FillRoundRect(in innerRr, _line);
            if (styled > 0.001f)
            {
                bool pushed = styled < 0.999f;
                if (pushed) dc.PushLayer(new LayerOptions(styled));
                DrawPortrait(dc, rect, _portraitPaints[k], k);
                if (pushed) dc.PopLayer();
            }
        }

        Rect lastAvatar = _avatarRects[2];
        float tx = lastAvatar.Right + u * 0.03f;
        DrawBar(dc, _title, tx, cy - u * 0.016f, u * 0.11f * drawn, u * 0.014f);
        DrawBar(dc, _line, tx, cy + u * 0.006f, u * 0.075f * drawn, u * 0.01f);
    }

    private void DrawSettings(DrawingContext dc, Rect s, float u, float radius, float drawn, float styled, float knob)
    {
        DrawCard(dc, s, radius);
        float cy = s.Y + s.Height * 0.5f;
        float pad = s.Height * 0.32f;
        DrawBar(dc, _title, s.X + pad, cy - u * 0.014f, u * 0.13f * drawn, u * 0.013f);
        DrawBar(dc, _line, s.X + pad, cy + u * 0.006f, u * 0.09f * drawn, u * 0.01f);

        float th = s.Height * 0.46f;
        float tw = th * 1.8f;
        var track = new Rect(s.Right - pad - tw, cy - th * 0.5f, tw, th);
        var trackRr = new RoundRect(track, th * 0.5f);
        dc.FillRoundRect(in trackRr, _line);
        if (styled > 0.001f)
        {
            Color trackTint = styled >= 0.999f ? _tint : Oklch.WithAlpha(_tint, _tint.A * styled);
            dc.FillRoundRect(in trackRr, trackTint);
        }

        float inset = th * 0.14f;
        float kd = th - 2f * inset;
        float kx = track.X + inset + (tw - th) * knob;
        var knobRr = new RoundRect(new Rect(kx, track.Y + inset, kd, kd), kd * 0.5f);
        dc.FillRoundRect(in knobRr, _surface);
    }

    private void DrawButton(DrawingContext dc, Rect s, float u, float radius, float drawn, float styled)
    {
        var fillRr = new RoundRect(s, radius);
        var strokeRr = new RoundRect(s.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));
        dc.FillRoundRect(in fillRr, _canvas);
        dc.StrokeRoundRect(in strokeRr, _edge, s_edgeStroke);

        float bw = s.Width * 0.42f;
        float bh = u * 0.014f;
        float x = s.X + s.Width * 0.5f - bw * 0.5f;
        float y = s.Y + s.Height * 0.5f - bh * 0.5f;
        DrawBar(dc, _title, x, y, bw * drawn, bh);

        if (styled > 0.001f)
        {
            bool pushed = styled < 0.999f;
            if (pushed) dc.PushLayer(new LayerOptions(styled));
            dc.FillRoundRect(in fillRr, _tint);
            DrawBar(dc, _onTint, x, y, bw * drawn, bh);
            if (pushed) dc.PopLayer();
        }
    }

    /// <summary>A generated portrait: a gradient circle with a head and shoulders, zero allocations per frame.</summary>
    private static bool DrawCover(DrawingContext dc, Bitmap? image, Rect box)
    {
        if (image is not { IsDisposed: false, Width: > 0, Height: > 0 }) return false;
        float scale = MathF.Max(box.Width / image.Width, box.Height / image.Height);
        float w = image.Width * scale, h = image.Height * scale;
        dc.DrawImage(image, new Rect(box.Center.X - w / 2f, box.Center.Y - h / 2f, w, h), ImageSampling.Linear, 1f);
        return true;
    }

    private void DrawPortrait(DrawingContext dc, Rect rect, Paint brush, int index)
    {
        float d = rect.Width;
        var clipRr = new RoundRect(rect, d * 0.5f);
        dc.Save();
        dc.ClipRoundRect(in clipRr);
        if (!(Portraits is { } people && index < people.Count && DrawCover(dc, people[index], rect)))
        {
            dc.FillRect(rect, brush);
            float cx = rect.X + d * 0.5f;
            FillCircle(dc, cx, rect.Y + d * 0.40f, d * 0.18f, _sun);
            FillEllipse(dc, cx, rect.Bottom + d * 0.08f, d * 0.34f, d * 0.26f, _sun);
        }
        dc.Restore();
    }

    private static void FillCircle(DrawingContext dc, float cx, float cy, float r, Color color)
    {
        if (r <= 0.1f) return;
        var rr = new RoundRect(new Rect(cx - r, cy - r, r * 2f, r * 2f), r);
        dc.FillRoundRect(in rr, color);
    }

    private static void FillEllipse(DrawingContext dc, float cx, float cy, float rx, float ry, Color color)
    {
        if (rx <= 0.1f || ry <= 0.1f) return;
        var rad = new Size(rx, ry);
        var rr = new RoundRect(new Rect(cx - rx, cy - ry, rx * 2f, ry * 2f), rad, rad, rad, rad);
        dc.FillRoundRect(in rr, color);
    }

    private struct Block
    {
        public BuildingBlocksTween Show;
        public BuildingBlocksTween Content;
        public BuildingBlocksTween Draw;
        public BuildingBlocksTween Style;
        public double FlyStart;
        public bool Flying;
    }
}
