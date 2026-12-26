using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Full 1:1 renderer for <see cref="GestureOnboarding"/>'s 10:9 interactive practice stage (400×360 design space),
/// progress ring, and animated summary checkmark, matching official Arc <c>GestureOnboarding.Stages.Render.cs</c>.
/// </summary>
internal sealed class GestureOnboardingStageRenderer
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];

    // Pre-built decorative vector paths matching GestureOnboarding.Stages.Render.cs 1:1.
    private static readonly VectorPath s_postMountainBack = BuildPolygon(
        (0f, 112f), (58f, 64f), (116f, 98f), (178f, 46f), (256f, 108f), (256f, 146f), (0f, 146f));

    private static readonly VectorPath s_postMountainFront = BuildPolygon(
        (0f, 128f), (76f, 86f), (146f, 116f), (210f, 76f), (256f, 118f), (256f, 146f), (0f, 146f));

    private static readonly VectorPath s_albumWaveA = BuildAlbumWaveA();

    private static readonly VectorPath s_albumWaveB = BuildPolygon(
        (0f, 60f), (28f, 36f), (58f, 54f), (80f, 30f), (94f, 44f), (94f, 74f), (0f, 74f));

    // Pre-parsed Lucide 24×24 SVG glyphs with exact official stroke widths & filled heart.
    private static readonly SvgDocument s_iconArchive = BuildStrokeSvg(
        "M3 3h18a1 1 0 0 1 1 1v3a1 1 0 0 1 -1 1h-18a1 1 0 0 1 -1 -1v-3a1 1 0 0 1 1 -1z M4 8v11a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8 M10 12h4",
        "2.1");

    private static readonly SvgDocument s_iconArchiveSummary = BuildStrokeSvg(
        "M3 3h18a1 1 0 0 1 1 1v3a1 1 0 0 1 -1 1h-18a1 1 0 0 1 -1 -1v-3a1 1 0 0 1 1 -1z M4 8v11a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8 M10 12h4",
        "1.9");

    private static readonly SvgDocument s_iconCheckOnAccent = BuildStrokeSvg("M20 6 9 17l-5-5", "2.1");
    private static readonly SvgDocument s_iconCheckSummary = BuildStrokeSvg("M20 6 9 17l-5-5", "2.8");
    private static readonly SvgDocument s_iconShare = BuildStrokeSvg("M12 2v13 M16 6l-4-4-4 4 M4 12v8a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-8", "1.85");
    private static readonly SvgDocument s_iconHeartMenu = BuildStrokeSvg("M2 9.5a5.5 5.5 0 0 1 9.591-3.676.56.56 0 0 0 .818 0A5.49 5.49 0 0 1 22 9.5c0 2.29-1.5 4-3 5.5l-5.492 5.313a2 2 0 0 1-3 .019L5 15c-1.5-1.5-3-3.2-3-5.5", "1.85");
    private static readonly SvgDocument s_iconHeartFooter = BuildStrokeSvg("M2 9.5a5.5 5.5 0 0 1 9.591-3.676.56.56 0 0 0 .818 0A5.49 5.49 0 0 1 22 9.5c0 2.29-1.5 4-3 5.5l-5.492 5.313a2 2 0 0 1-3 .019L5 15c-1.5-1.5-3-3.2-3-5.5", "1.9");
    private static readonly SvgDocument s_iconHeartFilled = BuildFillSvg("M2 9.5a5.5 5.5 0 0 1 9.591-3.676.56.56 0 0 0 .818 0A5.49 5.49 0 0 1 22 9.5c0 2.29-1.5 4-3 5.5l-5.492 5.313a2 2 0 0 1-3 .019L5 15c-1.5-1.5-3-3.2-3-5.5");
    private static readonly SvgDocument s_iconCopy = BuildStrokeSvg("M10 8h10a2 2 0 0 1 2 2v10a2 2 0 0 1 -2 2h-10a2 2 0 0 1 -2 -2v-10a2 2 0 0 1 2 -2z M4 16c-1.1 0-2-.9-2-2V4c0-1.1.9-2 2-2h10c1.1 0 2 .9 2 2", "1.85");
    private static readonly SvgDocument s_iconEllipsis = BuildStrokeSvg("M11 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0z M18 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0z M4 12a1 1 0 1 0 2 0a1 1 0 1 0 -2 0z", "1.85");
    private static readonly SvgDocument s_iconMessageCircle = BuildStrokeSvg("M2.992 16.342a2 2 0 0 1 .094 1.167l-1.065 3.29a1 1 0 0 0 1.236 1.168l3.413-.998a2 2 0 0 1 1.099.092 10 10 0 1 0-4.777-4.719", "1.85");
    private static readonly SvgDocument s_iconBookmark = BuildStrokeSvg("M17 3a2 2 0 0 1 2 2v15a1 1 0 0 1-1.496.868l-4.512-2.578a2 2 0 0 0-1.984 0l-4.512 2.578A1 1 0 0 1 5 20V5a2 2 0 0 1 2-2z", "1.85");
    private static readonly SvgDocument s_iconEye = BuildStrokeSvg("M2.062 12.348a1 1 0 0 1 0-.696 10.75 10.75 0 0 1 19.876 0 1 1 0 0 1 0 .696 10.75 10.75 0 0 1-19.876 0 M9 12a3 3 0 1 0 6 0a3 3 0 1 0 -6 0z", "1.9");
    private static readonly SvgDocument s_iconRefreshCw = BuildStrokeSvg("M3 12a9 9 0 0 1 9-9 9.75 9.75 0 0 1 6.74 2.74L21 8 M21 3v5h-5 M21 12a9 9 0 0 1-9 9 9.75 9.75 0 0 1-6.74-2.74L3 16 M8 16H3v5", "1.9");

    // Reusable strokes
    private static readonly Stroke s_stroke1 = new(1f);
    private static readonly Stroke s_ringTrackStroke = new(2.6f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_holdArcStroke = new(3.2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_pullArcAccentStroke = new(2.4f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_pullArcMutedStroke = new(2.2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_whiteRippleStroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);

    // Exact official light & dark album tile gradients
    private static readonly (Color From, Color To)[] s_albumGradientsLight =
    [
        (Color.FromRgb(0x7E, 0x9C, 0xC6), Color.FromRgb(0xC9, 0xA8, 0xCE)),
        (Color.FromRgb(0x4E, 0x89, 0xB8), Color.FromRgb(0xE4, 0xA8, 0x8B)),
        (Color.FromRgb(0x6A, 0xA8, 0x96), Color.FromRgb(0xA6, 0xCB, 0xE0)),
        (Color.FromRgb(0xD6, 0x8A, 0x6E), Color.FromRgb(0x8E, 0x7B, 0xB3)),
        (Color.FromRgb(0x6D, 0x9E, 0xB3), Color.FromRgb(0xB5, 0xCB, 0xD4)),
        (Color.FromRgb(0xC9, 0xAE, 0x86), Color.FromRgb(0xB8, 0x8C, 0x9E)),
    ];

    private static readonly (Color From, Color To)[] s_albumGradientsDark =
    [
        (Color.FromRgb(0x2A, 0x36, 0x4F), Color.FromRgb(0x4D, 0x3B, 0x5E)),
        (Color.FromRgb(0x23, 0x46, 0x63), Color.FromRgb(0x6B, 0x4E, 0x5C)),
        (Color.FromRgb(0x22, 0x46, 0x3E), Color.FromRgb(0x38, 0x52, 0x66)),
        (Color.FromRgb(0x5A, 0x38, 0x32), Color.FromRgb(0x35, 0x2C, 0x4E)),
        (Color.FromRgb(0x2C, 0x45, 0x52), Color.FromRgb(0x2D, 0x3D, 0x4A)),
        (Color.FromRgb(0x4A, 0x3F, 0x32), Color.FromRgb(0x3E, 0x32, 0x3D)),
    ];

    private static readonly Paint[] s_albumPaintsLight = BuildAlbumPaints(s_albumGradientsLight);
    private static readonly Paint[] s_albumPaintsDark = BuildAlbumPaints(s_albumGradientsDark);
    private static readonly Paint s_postMediaPaintLight = new(new LinearGradientBrush(
        new Point(68f, 86f),
        new Point(68f + 264f, 86f + 178f),
        [new GradientStop(0f, Color.FromRgb(0x5D, 0x78, 0xB8)), new GradientStop(1f, Color.FromRgb(0xE8, 0x9F, 0x7B))]));
    private static readonly Paint s_postMediaPaintDark = new(new LinearGradientBrush(
        new Point(68f, 86f),
        new Point(68f + 264f, 86f + 178f),
        [new GradientStop(0f, Color.FromRgb(0x2B, 0x32, 0x58)), new GradientStop(1f, Color.FromRgb(0x7A, 0x45, 0x54))]));

    private static readonly BoxShadow s_cardShadowDark = new(0f, 12f, 28f, 0f, Color.FromRgba(0, 0, 0, 92));
    private static readonly BoxShadow s_cardShadowLight1 = new(0f, 10f, 26f, 0f, Color.FromRgba(0, 0, 0, 24));
    private static readonly BoxShadow s_cardShadowLight2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 14));

    private static Paint[] BuildAlbumPaints((Color From, Color To)[] stops)
    {
        var paints = new Paint[stops.Length];
        for (int i = 0; i < stops.Length; i++)
        {
            var r = AlbumTileRect(i % 3, i / 3);
            paints[i] = new Paint(new LinearGradientBrush(
                new Point(r.Left, r.Top),
                new Point(r.Right, r.Bottom),
                [new GradientStop(0f, stops[i].From), new GradientStop(1f, stops[i].To)]));
        }
        return paints;
    }

    private TextEngine? _cachedEngine;
    private StageTexts? _texts;
    private readonly Dictionary<Color, SvgRenderOptions> _svgOptions = new();
    private Rect _cachedPeekTileRect;
    private bool _cachedPeekTileDark;
    private Paint _cachedPeekTilePaint;
    private bool _hasCachedPeekTilePaint;

    private readonly struct Palette
    {
        public readonly bool IsDark;
        public readonly float CornerFactor;
        public readonly Color Card;
        public readonly Color SurfaceMuted;
        public readonly Color AvatarNeutral;
        public readonly Color Accent;
        public readonly Color AccentSubtle;
        public readonly Color AccentSoftFill;
        public readonly Color OnAccent;
        public readonly Color Foreground;
        public readonly Color TextSecondary;
        public readonly Color TextMuted;
        public readonly Color Border;
        public readonly Color BorderSubtle;
        public readonly Color AccentBorder;
        public readonly Color Scrim;
        public readonly Color PhotoChip;
        public readonly Color PhotoOrb;
        public readonly Color PhotoHorizon;
        public readonly Color RingBackdrop;
        public readonly Color RingTrack;
        public readonly Color PostMediaFrom;
        public readonly Color PostMediaTo;
        public readonly Color PostSunHalo;
        public readonly Color PostMountainBack;
        public readonly Color PostMountainFront;
        public readonly Color CoachFill;
        public readonly Color CoachBorder;
        public readonly Color CoachShadow;
        public readonly Color CoachHighlight;

        public Palette(ArcDesignTokens t, Color? accentOverride)
        {
            IsDark = t.IsDark;
            CornerFactor = t.RadiusSurface <= 0.01 ? 0f : 1f;
            Accent = GestureOnboardingTokens.ResolveAccent(t, accentOverride);
            OnAccent = GestureOnboardingTokens.ResolveOnAccent(t, accentOverride);
            Card = GestureOnboardingTokens.StageCardBackground(t);
            SurfaceMuted = t.SurfaceMuted;
            Foreground = t.Foreground;
            TextSecondary = t.TextSecondary;
            TextMuted = t.TextMuted;
            Border = t.Border;
            BorderSubtle = t.BorderSubtle;
            AvatarNeutral = Oklch.WithAlpha(Foreground, IsDark ? 0.14 : 0.08);
            AccentSubtle = Oklch.WithAlpha(Accent, IsDark ? 0.22 : 0.13);
            AccentSoftFill = Oklch.MixOklab(SurfaceMuted, Accent, 0.72);
            AccentBorder = Oklch.WithAlpha(Accent, 0.35);
            Scrim = IsDark ? Color.Black : ArcSpecialParts.LerpColor(Color.Black, Foreground, 0.2f);
            PhotoChip = Color.FromRgba(16, 18, 24, 165);
            PhotoOrb = Color.FromRgba(255, 250, 240, 228);
            PhotoHorizon = Color.FromRgba(15, 23, 42, IsDark ? (byte)96 : (byte)76);
            RingBackdrop = Color.FromRgba(14, 16, 22, 148);
            RingTrack = Oklch.WithAlpha(Color.White, 0.34);
            PostMediaFrom = IsDark ? Color.FromRgb(0x2B, 0x32, 0x58) : Color.FromRgb(0x5D, 0x78, 0xB8);
            PostMediaTo = IsDark ? Color.FromRgb(0x7A, 0x45, 0x54) : Color.FromRgb(0xE8, 0x9F, 0x7B);
            PostSunHalo = Color.FromRgba(255, 224, 182, 62);
            PostMountainBack = Color.FromRgba(28, 36, 66, IsDark ? (byte)135 : (byte)112);
            PostMountainFront = Color.FromRgba(18, 24, 44, IsDark ? (byte)185 : (byte)150);
            CoachFill = GestureOnboardingTokens.CoachSurface(t);
            CoachBorder = GestureOnboardingTokens.CoachBorder(t);
            CoachShadow = Color.FromRgba(0, 0, 0, IsDark ? (byte)110 : (byte)42);
            CoachHighlight = Color.FromRgba(255, 255, 255, IsDark ? (byte)80 : (byte)155);
        }
    }

    public void RenderStage(
        DrawingContext dc,
        Rect contentBox,
        TextEngine textEngine,
        GestureOnboardingSimulation sim,
        ArcDesignTokens tokens,
        Color? accentOverride)
    {
        if (contentBox.Width <= 1f || contentBox.Height <= 1f)
        {
            return;
        }

        var palette = new Palette(tokens, accentOverride);
        var texts = EnsureTexts(textEngine);
        var (scale, ox, oy) = GestureOnboardingSimulation.ViewportTransform(contentBox);

        dc.Save();
        dc.ClipRect(contentBox);
        dc.Transform(Matrix3x2.CreateScale(scale, scale) * Matrix3x2.CreateTranslation(ox, oy));

        var slides = sim.Slides;
        double carouselPos = sim.CarouselPosition;

        // Render visible slides within 1.08 positions of carouselPos.
        for (int i = 0; i < slides.Count; i++)
        {
            double dist = i - carouselPos;
            double absDist = Math.Abs(dist);
            if (absDist > 1.08)
            {
                continue;
            }
            if (absDist < 1e-4)
            {
                RenderSlide(dc, slides[i], i == sim.TargetSlideIndex, sim, in palette, texts);
                continue;
            }

            float slideOpacity = Math.Clamp((float)(1.0 - (absDist * 0.65)), 0f, 1f);
            float slideScale = (float)(1.0 - (0.045 * Math.Min(1.0, absDist)));
            float tx = (float)(dist * GestureOnboardingTokens.DesignWidth);
            var m = Matrix3x2.CreateTranslation(-(float)(GestureOnboardingTokens.DesignWidth * 0.5), -(float)(GestureOnboardingTokens.DesignHeight * 0.5)) *
                    Matrix3x2.CreateScale(slideScale, slideScale) *
                    Matrix3x2.CreateTranslation((float)(GestureOnboardingTokens.DesignWidth * 0.5) + tx, (float)(GestureOnboardingTokens.DesignHeight * 0.5));

            bool useLayer = slideOpacity < 0.999f;
            if (useLayer) dc.PushLayer(new LayerOptions(slideOpacity));
            dc.Save();
            dc.Transform(m);
            RenderSlide(dc, slides[i], i == sim.TargetSlideIndex, sim, in palette, texts);
            dc.Restore();
            if (useLayer) dc.PopLayer();
        }

        // Render summary slide at index slides.Count when near it.
        double summaryDist = slides.Count - carouselPos;
        double absSummaryDist = Math.Abs(summaryDist);
        if (absSummaryDist <= 1.08)
        {
            if (absSummaryDist < 1e-4)
            {
                RenderSummaryStage(dc, sim.SummaryReveal, sim.SummaryCheck, in palette, texts);
            }
            else
            {
                float summaryOpacity = Math.Clamp((float)(1.0 - (absSummaryDist * 0.65)), 0f, 1f);
                float summaryScale = (float)(1.0 - (0.045 * Math.Min(1.0, absSummaryDist)));
                float tx = (float)(summaryDist * GestureOnboardingTokens.DesignWidth);
                var m = Matrix3x2.CreateTranslation(-(float)(GestureOnboardingTokens.DesignWidth * 0.5), -(float)(GestureOnboardingTokens.DesignHeight * 0.5)) *
                        Matrix3x2.CreateScale(summaryScale, summaryScale) *
                        Matrix3x2.CreateTranslation((float)(GestureOnboardingTokens.DesignWidth * 0.5) + tx, (float)(GestureOnboardingTokens.DesignHeight * 0.5));

                bool useLayer = summaryOpacity < 0.999f;
                if (useLayer) dc.PushLayer(new LayerOptions(summaryOpacity));
                dc.Save();
                dc.Transform(m);
                RenderSummaryStage(dc, sim.SummaryReveal, sim.SummaryCheck, in palette, texts);
                dc.Restore();
                if (useLayer) dc.PopLayer();
            }
        }

        // Translucent animated coach overlay on the active slide.
        if (!sim.IsCompleted && sim.CoachVisibility > 0.005 && Math.Abs(sim.TargetSlideIndex - carouselPos) < 0.35)
        {
            double settleFade = 1.0 - (Math.Abs(sim.TargetSlideIndex - carouselPos) / 0.35);
            var pose = sim.ActiveCoachPose;
            GestureOnboardingCoach.Render(
                dc,
                in pose,
                sim.CoachVisibility * settleFade,
                palette.Accent,
                palette.CoachFill,
                palette.CoachBorder,
                palette.CoachShadow,
                palette.CoachHighlight);
        }

        dc.Restore();
    }

    public static void RenderProgressRing(DrawingContext dc, Rect box, double value, ArcDesignTokens tokens, Color? accentOverride)
    {
        if (box.Width <= 1f || box.Height <= 1f) return;
        float cx = box.Center.X;
        float cy = box.Center.Y;
        float thickness = 2.2f;
        float r = MathF.Max(2f, MathF.Min(box.Width, box.Height) * 0.5f - thickness * 0.5f);
        var stroke = new Stroke(thickness, StrokeCap.Round, StrokeJoin.Round);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, tokens.Border, stroke);

        double clamped = Math.Clamp(value, 0.0, 1.0);
        if (clamped > 0.005)
        {
            Color accent = GestureOnboardingTokens.ResolveAccent(tokens, accentOverride);
            if (clamped >= 0.995)
            {
                ArcSpecialParts.StrokeCircle(dc, cx, cy, r, accent, stroke);
            }
            else
            {
                var arc = ArcSpecialParts.BuildArcPath(cx, cy, r, -Math.PI * 0.5, clamped * Math.PI * 2.0, 40);
                dc.StrokePath(arc, accent, stroke);
            }
        }
    }

    public static void RenderSummaryCheckGlyph(DrawingContext dc, Rect box, double progress, ArcDesignTokens tokens, Color? accentOverride)
    {
        if (box.Width <= 1f || box.Height <= 1f) return;
        double p = Math.Clamp(progress, 0.0, 1.0);
        if (p <= 0.005) return;

        // Animated stroke-draw Lucide Check: (4, 12) -> (9, 17) -> (20, 6) in 24×24 coordinates.
        float size = MathF.Min(box.Width, box.Height);
        float s = size / 24f;
        float ox = box.Center.X - 12f * s;
        float oy = box.Center.Y - 12f * s;

        var p0 = new Point(ox + 4f * s, oy + 12f * s);
        var p1 = new Point(ox + 9f * s, oy + 17f * s);
        var p2 = new Point(ox + 20f * s, oy + 6f * s);

        float dx1 = p1.X - p0.X, dy1 = p1.Y - p0.Y;
        float dx2 = p2.X - p1.X, dy2 = p2.Y - p1.Y;
        float len1 = MathF.Sqrt((dx1 * dx1) + (dy1 * dy1));
        float len2 = MathF.Sqrt((dx2 * dx2) + (dy2 * dy2));
        float total = len1 + len2;
        float drawn = (float)(p * total);

        var pb = new PathBuilder();
        pb.MoveTo(p0);
        if (drawn <= len1)
        {
            float t = len1 > 0f ? drawn / len1 : 1f;
            pb.LineTo(p0.X + (p1.X - p0.X) * t, p0.Y + (p1.Y - p0.Y) * t);
        }
        else
        {
            pb.LineTo(p1);
            float t = len2 > 0f ? Math.Clamp((drawn - len1) / len2, 0f, 1f) : 1f;
            pb.LineTo(p1.X + (p2.X - p1.X) * t, p1.Y + (p2.Y - p1.Y) * t);
        }

        Color accent = GestureOnboardingTokens.ResolveAccent(tokens, accentOverride);
        dc.StrokePath(pb.ToPath(), accent, new Stroke(2.25f, StrokeCap.Round, StrokeJoin.Round));
    }

    private void RenderSlide(DrawingContext dc, GestureOnboardingSimulation.SlideState slide, bool isTarget, GestureOnboardingSimulation sim, in Palette p, StageTexts texts)
    {
        switch (slide.Gesture)
        {
            case GestureKind.Swipe:
                RenderSwipeStage(dc, slide, in p, texts);
                break;
            case GestureKind.PressAndHold:
                RenderPressAndHoldStage(dc, slide, in p, texts);
                break;
            case GestureKind.DoubleTap:
                RenderDoubleTapStage(dc, slide, isTarget ? sim.CoachVisibility : 0.0, sim.ActiveCoachPose, in p, texts);
                break;
            case GestureKind.PullToRefresh:
                RenderPullToRefreshStage(dc, slide, in p, texts);
                break;
        }
    }

    // --- Stage 1: Swipe to Archive (Inbox) -------------------------------------------------------------------------

    private void RenderSwipeStage(DrawingContext dc, GestureOnboardingSimulation.SlideState slide, in Palette p, StageTexts texts)
    {
        var cardRect = new Rect(36f, 36f, 328f, 288f);
        float cardR = 18f * p.CornerFactor;
        DrawStageCardFrame(dc, cardRect, cardR, in p);

        dc.Save();
        dc.ClipRoundRect(new RoundRect(cardRect, cardR));

        DrawText(dc, texts.InboxTitle, 56f, 54f, p.Foreground);
        var badgeText = slide.SwipeArchived ? texts.InboxTwoUnread : texts.InboxThreeUnread;
        float badgeW = badgeText.Width + 16f;
        var badgeRect = new Rect(344f - badgeW, 53f, badgeW, 22f);
        dc.FillRoundRect(new RoundRect(badgeRect, 11f * p.CornerFactor), p.AccentSubtle);
        DrawText(dc, badgeText, badgeRect.Left + 8f, badgeRect.Top + ((22f - badgeText.Height) * 0.5f), p.Accent);

        dc.DrawLine(new Point(52f, 86f), new Point(348f, 86f), p.BorderSubtle, s_stroke1);

        const float rowH = 68f;
        const float rowGap = 8f;
        const float topY = 98f;
        float collapse = (float)Math.Clamp(slide.SwipeGap, 0, 1);
        var row0Slot = new Rect(50f, topY, 300f, rowH * (1f - collapse));
        float rowR = 12f * p.CornerFactor;

        if (row0Slot.Height > 1f)
        {
            dc.Save();
            dc.ClipRoundRect(new RoundRect(row0Slot, rowR));

            float reveal = (float)Math.Clamp(-slide.SwipeX / GestureOnboardingSimulation.SwipeThreshold, 0, 1);
            if (reveal > 0.01f)
            {
                Color trayColor = slide.SwipeX <= -GestureOnboardingSimulation.SwipeThreshold ? p.Accent : p.AccentSoftFill;
                dc.FillRoundRect(new RoundRect(new Rect(50f, topY, 300f, rowH), rowR), trayColor);

                float iconScale = (float)(0.85 + (0.15 * reveal) + (0.16 * slide.SwipeIconPop));
                const float iconCenterX = 312f;
                float iconCenterY = topY + 24f;
                float iconOpacity = Math.Clamp(reveal * 1.4f, 0f, 1f);

                bool iconLayer = iconOpacity < 0.995f;
                if (iconLayer) dc.PushLayer(new LayerOptions(iconOpacity));
                DrawCenteredSvg(dc, s_iconArchive, iconCenterX, iconCenterY, 18f * iconScale, p.OnAccent);
                DrawText(dc, texts.ArchiveLabel, iconCenterX - (texts.ArchiveLabel.Width * 0.5f), topY + 41f, p.OnAccent);
                if (iconLayer) dc.PopLayer();
            }

            var row0Rect = new Rect(50f + (float)slide.SwipeX, topY, 300f, rowH);
            float row0Opacity = slide.SwipeArchived ? Math.Clamp((float)(1.0 - (Math.Abs(slide.SwipeX) / 360.0)), 0f, 1f) : 1f;
            bool rowLayer = row0Opacity < 0.999f;
            if (rowLayer) dc.PushLayer(new LayerOptions(row0Opacity));

            var row0RR = new RoundRect(row0Rect, rowR);
            dc.FillRoundRect(row0RR, p.Card);
            dc.StrokeRoundRect(row0RR, p.BorderSubtle, s_stroke1);
            dc.FillCircle(new Point(row0Rect.Left + 12f, row0Rect.Top + 34f), 3.5f, p.Accent);
            dc.FillCircle(new Point(row0Rect.Left + 36f, row0Rect.Top + 34f), 14f, p.AccentSubtle);
            DrawText(dc, texts.AvatarEl, row0Rect.Left + 36f - (texts.AvatarEl.Width * 0.5f), row0Rect.Top + 34f - (texts.AvatarEl.Height * 0.5f), p.Accent);
            DrawText(dc, texts.Msg0Sender, row0Rect.Left + 58f, row0Rect.Top + 11f, p.Foreground);
            DrawText(dc, texts.Msg0Time, row0Rect.Right - 14f - texts.Msg0Time.Width, row0Rect.Top + 12f, p.TextMuted);
            DrawText(dc, texts.Msg0Subject, row0Rect.Left + 58f, row0Rect.Top + 28f, p.Foreground);
            DrawText(dc, texts.Msg0Preview, row0Rect.Left + 58f, row0Rect.Top + 45f, p.TextMuted);

            if (rowLayer) dc.PopLayer();
            dc.Restore();
        }

        float shiftY = topY + ((rowH + rowGap) * (1f - collapse));
        DrawStaticInboxRow(dc, new Rect(50f, shiftY, 300f, rowH), rowR, in p, texts.AvatarDp, texts.Msg1Sender, texts.Msg1Time, texts.Msg1Subject, texts.Msg1Preview);
        DrawStaticInboxRow(dc, new Rect(50f, shiftY + rowH + rowGap, 300f, rowH), rowR, in p, texts.AvatarMp, texts.Msg2Sender, texts.Msg2Time, texts.Msg2Subject, texts.Msg2Preview);

        dc.Restore();
    }

    private static void DrawStaticInboxRow(
        DrawingContext dc,
        Rect rect,
        float r,
        in Palette p,
        TextLayout avatar,
        TextLayout sender,
        TextLayout time,
        TextLayout subject,
        TextLayout preview)
    {
        var rr = new RoundRect(rect, r);
        dc.FillRoundRect(rr, p.SurfaceMuted);
        dc.StrokeRoundRect(rr, p.BorderSubtle, s_stroke1);
        dc.FillCircle(new Point(rect.Left + 26f, rect.Top + 34f), 14f, p.AvatarNeutral);
        DrawText(dc, avatar, rect.Left + 26f - (avatar.Width * 0.5f), rect.Top + 34f - (avatar.Height * 0.5f), p.TextSecondary);
        DrawText(dc, sender, rect.Left + 48f, rect.Top + 11f, p.Foreground);
        DrawText(dc, time, rect.Right - 14f - time.Width, rect.Top + 12f, p.TextMuted);
        DrawText(dc, subject, rect.Left + 48f, rect.Top + 28f, p.TextSecondary);
        DrawText(dc, preview, rect.Left + 48f, rect.Top + 45f, p.TextMuted);
    }

    // --- Stage 2: Press and Hold (Photo Album Peek & Quick Menu) ---------------------------------------------------

    private void RenderPressAndHoldStage(DrawingContext dc, GestureOnboardingSimulation.SlideState slide, in Palette p, StageTexts texts)
    {
        var cardRect = new Rect(36f, 32f, 328f, 296f);
        float cardR = 18f * p.CornerFactor;
        DrawStageCardFrame(dc, cardRect, cardR, in p);

        dc.Save();
        dc.ClipRoundRect(new RoundRect(cardRect, cardR));

        float peek = (float)Math.Clamp(slide.HoldPeek, 0, 1);
        float bgOpacity = 1f - (0.64f * peek);
        float bgScale = 1f - (0.03f * peek);
        bool hasBgTransform = peek > 0.001f;

        bool bgLayer = bgOpacity < 0.999f;
        if (bgLayer) dc.PushLayer(new LayerOptions(bgOpacity));
        if (hasBgTransform)
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateTranslation(-200f, -180f) * Matrix3x2.CreateScale(bgScale, bgScale) * Matrix3x2.CreateTranslation(200f, 180f));
        }

        DrawText(dc, texts.AlbumTitle, 56f, 48f, p.Foreground);
        DrawText(dc, texts.AlbumCount, 344f - texts.AlbumCount.Width, 50f, p.TextMuted);

        for (int row = 0; row < 2; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                int idx = (row * 3) + col;
                if (idx == 1) continue;
                DrawAlbumTile(dc, AlbumTileRect(col, row), idx, 10f * p.CornerFactor, in p);
            }
        }

        if (hasBgTransform) dc.Restore();
        if (bgLayer) dc.PopLayer();

        if (peek > 0.01f)
        {
            dc.FillRect(cardRect, ArcSpecialParts.WithAlpha(p.Scrim, 0.28f * peek));
        }

        var baseRect = AlbumTileRect(1, 0);
        var peekRect = new Rect(78f, 56f, 244f, 152f);
        var curRect = new Rect(
            baseRect.Left + ((peekRect.Left - baseRect.Left) * peek),
            baseRect.Top + ((peekRect.Top - baseRect.Top) * peek),
            baseRect.Width + ((peekRect.Width - baseRect.Width) * peek),
            baseRect.Height + ((peekRect.Height - baseRect.Height) * peek));

        float pressSink = (float)(1.0 - (0.06 * slide.HoldPress * (1.0 - peek)));
        float tileCx = curRect.Center.X;
        float tileCy = curRect.Center.Y;

        dc.Save();
        dc.Transform(Matrix3x2.CreateTranslation(-tileCx, -tileCy) * Matrix3x2.CreateScale(pressSink, pressSink) * Matrix3x2.CreateTranslation(tileCx, tileCy));

        float tileR = (10f + (6f * peek)) * p.CornerFactor;
        if (peek > 0.05f)
        {
            DrawCardShadows(dc, new RoundRect(curRect, tileR), in p);
        }
        DrawAlbumTile(dc, curRect, 1, tileR, in p);

        var capText = peek > 0.4f ? texts.AlpineTitle : texts.HoldPromptChip;
        float capW = capText.Width + 14f;
        var capRect = new Rect(curRect.Left + ((curRect.Width - capW) * 0.5f), curRect.Bottom - 26f, capW, 19f);
        dc.FillRoundRect(new RoundRect(capRect, 9.5f * p.CornerFactor), p.PhotoChip);
        DrawText(dc, capText, capRect.Left + 7f, capRect.Top + ((19f - capText.Height) * 0.5f), Color.White);

        if (slide.HoldProgress > 0.01 && peek < 0.85f)
        {
            float ringOpacity = Math.Clamp(1f - (peek * 1.4f), 0f, 1f);
            bool ringLayer = ringOpacity < 0.995f;
            if (ringLayer) dc.PushLayer(new LayerOptions(ringOpacity));

            float rcx = tileCx;
            float rcy = tileCy - 6f;
            dc.FillCircle(new Point(rcx, rcy), 27f, p.RingBackdrop);
            ArcSpecialParts.StrokeCircle(dc, rcx, rcy, 23f, p.RingTrack, s_ringTrackStroke);

            double clamped = Math.Clamp(slide.HoldProgress, 0.0, 0.999);
            if (clamped > 0.005)
            {
                var holdArc = ArcSpecialParts.BuildArcPath(rcx, rcy, 23f, -Math.PI * 0.5, clamped * Math.PI * 2.0, 40);
                dc.StrokePath(holdArc, p.Accent, s_holdArcStroke);
            }

            if (ringLayer) dc.PopLayer();
        }

        if (slide.HoldCheckPop > 0.01)
        {
            float badgeS = MathF.Max(0.01f, (float)slide.HoldCheckPop);
            float badgeAlpha = Math.Clamp((float)slide.HoldCheckPop, 0f, 1f);
            bool badgeLayer = badgeAlpha < 0.995f;
            if (badgeLayer) dc.PushLayer(new LayerOptions(badgeAlpha));
            dc.Save();
            dc.Transform(Matrix3x2.CreateScale(badgeS, badgeS) * Matrix3x2.CreateTranslation(curRect.Right - 18f, curRect.Top + 18f));
            dc.FillCircle(default, 12f, p.Accent);
            DrawCenteredSvg(dc, s_iconCheckOnAccent, 0f, 0f, 13f, p.OnAccent);
            dc.Restore();
            if (badgeLayer) dc.PopLayer();
        }

        dc.Restore();

        if (peek > 0.02f)
        {
            float menuY = 220f + ((1f - peek) * 18f);
            var menuRect = new Rect(92f, menuY, 216f, 84f);
            float menuR = 14f * p.CornerFactor;
            bool menuLayer = peek < 0.995f;
            if (menuLayer) dc.PushLayer(new LayerOptions(peek));

            DrawStageCardFrame(dc, menuRect, menuR, in p);
            DrawPeekMenuItem(dc, menuRect.Left + 12f, menuRect.Top + 6f, menuRect.Width - 24f, s_iconShare, texts.MenuShare, drawDivider: true, in p);
            DrawPeekMenuItem(dc, menuRect.Left + 12f, menuRect.Top + 32f, menuRect.Width - 24f, s_iconHeartMenu, texts.MenuFavorite, drawDivider: true, in p);
            DrawPeekMenuItem(dc, menuRect.Left + 12f, menuRect.Top + 58f, menuRect.Width - 24f, s_iconCopy, texts.MenuCopy, drawDivider: false, in p);

            if (menuLayer) dc.PopLayer();
        }

        dc.Restore();
    }

    private static Rect AlbumTileRect(int col, int row)
    {
        const float startX = 52f;
        const float startY = 82f;
        const float tileW = 94f;
        const float tileH = 104f;
        const float gap = 7f;
        return new Rect(startX + (col * (tileW + gap)), startY + (row * (tileH + gap)), tileW, tileH);
    }

    private void DrawAlbumTile(DrawingContext dc, Rect rect, int tileIndex, float radius, in Palette p)
    {
        var rr = new RoundRect(rect, radius);
        Paint gradPaint;
        Rect baseRect = AlbumTileRect(tileIndex % 3, tileIndex / 3);
        if (rect == baseRect)
        {
            gradPaint = (p.IsDark ? s_albumPaintsDark : s_albumPaintsLight)[tileIndex];
        }
        else if (tileIndex == 1 && _hasCachedPeekTilePaint && _cachedPeekTileRect == rect && _cachedPeekTileDark == p.IsDark)
        {
            gradPaint = _cachedPeekTilePaint;
        }
        else
        {
            var (from, to) = p.IsDark ? s_albumGradientsDark[tileIndex] : s_albumGradientsLight[tileIndex];
            gradPaint = new Paint(new LinearGradientBrush(
                new Point(rect.Left, rect.Top),
                new Point(rect.Right, rect.Bottom),
                [new GradientStop(0f, from), new GradientStop(1f, to)]));
            if (tileIndex == 1)
            {
                _cachedPeekTileRect = rect;
                _cachedPeekTileDark = p.IsDark;
                _cachedPeekTilePaint = gradPaint;
                _hasCachedPeekTilePaint = true;
            }
        }
        dc.FillRoundRect(rr, gradPaint);

        dc.Save();
        dc.ClipRoundRect(rr);
        float sx = rect.Width / 94f;
        float sy = rect.Height / 74f;
        float orbR = 11f * MathF.Min(sx, sy);
        dc.FillCircle(
            new Point(rect.Left + (rect.Width * (0.28f + ((tileIndex % 3) * 0.22f))), rect.Top + (rect.Height * 0.30f)),
            orbR,
            p.PhotoOrb);

        var wave = tileIndex % 2 == 0 ? s_albumWaveA : s_albumWaveB;
        dc.Save();
        dc.Transform(Matrix3x2.CreateScale(sx, sy) * Matrix3x2.CreateTranslation(rect.Left, rect.Top));
        dc.FillPath(wave, p.PhotoHorizon);
        dc.Restore();

        dc.Restore();
        dc.StrokeRoundRect(rr, p.BorderSubtle, s_stroke1);
    }

    private void DrawPeekMenuItem(DrawingContext dc, float x, float y, float w, SvgDocument icon, TextLayout label, bool drawDivider, in Palette p)
    {
        DrawCenteredSvg(dc, icon, x + 10f, y + 11f, 13f, p.TextSecondary);
        DrawText(dc, label, x + 26f, y + ((22f - label.Height) * 0.5f), p.Foreground);
        if (drawDivider)
        {
            dc.DrawLine(new Point(x, y + 24f), new Point(x + w, y + 24f), p.BorderSubtle, s_stroke1);
        }
    }

    // --- Stage 3: Double Tap to Like (Post Card) -------------------------------------------------------------------

    private void RenderDoubleTapStage(
        DrawingContext dc,
        GestureOnboardingSimulation.SlideState slide,
        double coachVis,
        in GestureOnboardingCoachPose coachPose,
        in Palette p,
        StageTexts texts)
    {
        var cardRect = new Rect(52f, 28f, 296f, 304f);
        float cardR = 18f * p.CornerFactor;
        DrawStageCardFrame(dc, cardRect, cardR, in p);

        dc.Save();
        dc.ClipRoundRect(new RoundRect(cardRect, cardR));

        dc.FillCircle(new Point(80f, 58f), 14f, p.AccentSubtle);
        DrawText(dc, texts.AvatarMk, 80f - (texts.AvatarMk.Width * 0.5f), 58f - (texts.AvatarMk.Height * 0.5f), p.Accent);
        DrawText(dc, texts.PostAuthor, 102f, 44f, p.Foreground);
        DrawText(dc, texts.PostMeta, 102f, 60f, p.TextMuted);
        DrawCenteredSvg(dc, s_iconEllipsis, 322f, 58f, 16f, p.TextMuted);

        var mediaRect = new Rect(68f, 86f, 264f, 178f);
        float mediaR = 14f * p.CornerFactor;
        var mediaRR = new RoundRect(mediaRect, mediaR);
        dc.FillRoundRect(mediaRR, p.IsDark ? s_postMediaPaintDark : s_postMediaPaintLight);

        dc.Save();
        dc.ClipRoundRect(mediaRR);

        dc.FillCircle(new Point(mediaRect.Left + 186f, mediaRect.Top + 54f), 38f, p.PostSunHalo);
        dc.FillCircle(new Point(mediaRect.Left + 186f, mediaRect.Top + 54f), 17f, p.PhotoOrb);

        dc.Save();
        dc.Transform(Matrix3x2.CreateScale(mediaRect.Width / 256f, mediaRect.Height / 146f) * Matrix3x2.CreateTranslation(mediaRect.Left, mediaRect.Top));
        dc.FillPath(s_postMountainBack, p.PostMountainBack);
        dc.FillPath(s_postMountainFront, p.PostMountainFront);
        dc.Restore();

        if (slide.TapRippleClock >= 0 && slide.TapRipple > 0.001)
        {
            float r = (float)(8.0 + (34.0 * (1.0 - Math.Pow(1.0 - slide.TapRipple, 2))));
            float alpha = (float)((1.0 - slide.TapRipple) * 0.6);
            if (alpha > 0.01f)
            {
                ArcSpecialParts.StrokeCircle(dc, slide.TapPoint.X, slide.TapPoint.Y, r, ArcSpecialParts.WithAlpha(Color.White, alpha), s_whiteRippleStroke);
            }
        }

        if (!slide.TapLiked && coachVis > 0.05 && coachPose.PreviewHeart > 0.01)
        {
            float ps = (float)(0.65 + (0.35 * coachPose.PreviewHeart));
            float previewAlpha = (float)(0.45 * coachPose.PreviewHeart * coachVis);
            if (previewAlpha > 0.01f)
            {
                DrawCenteredSvg(dc, s_iconHeartFilled, (float)coachPose.X, (float)coachPose.Y - 12f, 34f * ps, ArcSpecialParts.WithAlpha(Color.White, previewAlpha));
            }
        }

        if (slide.TapHeartOpacity > 0.005 && slide.TapHeartScale > 0.01)
        {
            float hx = slide.TapPoint.X;
            float hy = slide.TapPoint.Y - (float)slide.TapHeartFloat;
            if (slide.TapRippleClock >= 0)
            {
                float burstDist = (float)(18.0 + (28.0 * slide.TapRipple));
                float dotAlpha = (float)(Math.Max(0, 1.0 - (slide.TapRipple * 1.25)) * slide.TapHeartOpacity);
                if (dotAlpha > 0.01f)
                {
                    Color dotColor = ArcSpecialParts.WithAlpha(Color.White, dotAlpha);
                    for (int k = 0; k < 6; k++)
                    {
                        double ang = (k * Math.PI / 3.0) + 0.3;
                        dc.FillCircle(new Point(hx + (float)(Math.Cos(ang) * burstDist), hy + (float)(Math.Sin(ang) * burstDist)), 2.8f, dotColor);
                    }
                }
            }
            float heartAlpha = Math.Clamp((float)slide.TapHeartOpacity, 0f, 1f);
            DrawCenteredSvg(dc, s_iconHeartFilled, hx, hy, (float)(54.0 * slide.TapHeartScale), ArcSpecialParts.WithAlpha(Color.White, heartAlpha));
        }

        dc.Restore();
        dc.StrokeRoundRect(mediaRR, p.BorderSubtle, s_stroke1);

        const float footerY = 294f;
        float smallHeartScale = (float)(1.0 + (0.28 * slide.TapPulse));
        if (slide.TapLiked)
        {
            DrawCenteredSvg(dc, s_iconHeartFilled, 84f, footerY, 19f * smallHeartScale, p.Accent);
        }
        else
        {
            DrawCenteredSvg(dc, s_iconHeartFooter, 84f, footerY, 19f * smallHeartScale, p.Foreground);
        }

        var likeCount = slide.TapLiked ? texts.LikeCount129 : texts.LikeCount128;
        DrawText(dc, likeCount, 99f, footerY - (likeCount.Height * 0.5f), slide.TapLiked ? p.Accent : p.Foreground);

        DrawCenteredSvg(dc, s_iconMessageCircle, 146f, footerY, 18f, p.TextSecondary);
        DrawText(dc, texts.CommentCount, 160f, footerY - (texts.CommentCount.Height * 0.5f), p.TextSecondary);
        DrawCenteredSvg(dc, s_iconBookmark, 318f, footerY, 18f, p.TextSecondary);

        dc.Restore();
    }

    // --- Stage 4: Pull to Refresh (Activity Feed) ------------------------------------------------------------------

    private static void RenderPullToRefreshStage(DrawingContext dc, GestureOnboardingSimulation.SlideState slide, in Palette p, StageTexts texts)
    {
        var cardRect = new Rect(36f, 32f, 328f, 296f);
        float cardR = 18f * p.CornerFactor;
        DrawStageCardFrame(dc, cardRect, cardR, in p);

        dc.Save();
        dc.ClipRoundRect(new RoundRect(cardRect, cardR));

        DrawText(dc, texts.FeedTitle, 56f, 48f, p.Foreground);
        var sub = slide.PullRefreshed ? texts.FeedJustNow : texts.FeedUpdatedAgo;
        DrawText(dc, sub, 344f - sub.Width, 51f, slide.PullRefreshed ? p.Accent : p.TextMuted);
        dc.DrawLine(new Point(52f, 80f), new Point(348f, 80f), p.BorderSubtle, s_stroke1);

        dc.Save();
        dc.ClipRect(new Rect(46f, 82f, 308f, 236f));

        float pull = (float)Math.Max(0, slide.PullY);
        if (pull > 3f)
        {
            float indicatorY = 86f + (MathF.Min(pull, 60f) * 0.45f);
            float wellOpacity = Math.Clamp((pull - 4f) / 28f, 0f, 1f);
            bool armed = slide.PullRefreshing || pull >= (float)GestureOnboardingSimulation.PullThreshold;
            float ringScale = (float)(1.0 + (0.14 * slide.PullArmedPop));
            var caption = slide.PullRefreshing
                ? texts.PullRefreshingLabel
                : (armed ? texts.PullReleaseLabel : texts.PullHintLabel);
            Color captionColor = (slide.PullRefreshing || armed) ? p.Accent : p.TextSecondary;

            bool wellLayer = wellOpacity < 0.995f;
            if (wellLayer) dc.PushLayer(new LayerOptions(wellOpacity));

            float totalW = 24f + 8f + caption.Width;
            float startX = 200f - (totalW * 0.5f);

            dc.Save();
            dc.Transform(Matrix3x2.CreateScale(ringScale, ringScale) * Matrix3x2.CreateTranslation(startX + 12f, indicatorY));
            ArcSpecialParts.StrokeCircle(dc, 0f, 0f, 10f, p.Border, s_pullArcMutedStroke);

            double pullVal;
            double pullStartDeg;
            if (slide.PullRefreshing)
            {
                pullVal = 0.72;
                pullStartDeg = -90.0 + slide.PullSpinAngle;
            }
            else
            {
                pullVal = Math.Clamp(slide.PullY / GestureOnboardingSimulation.PullThreshold, 0.0, 1.0);
                pullStartDeg = -90.0 + (pullVal * 90.0);
            }

            if (pullVal > 0.01)
            {
                var pullArc = ArcSpecialParts.BuildArcPath(
                    0f, 0f, 10f,
                    pullStartDeg * Math.PI / 180.0,
                    Math.Min(0.999, pullVal) * Math.PI * 2.0,
                    32);
                dc.StrokePath(pullArc, armed ? p.Accent : p.TextSecondary, armed ? s_pullArcAccentStroke : s_pullArcMutedStroke);
            }
            dc.Restore();

            DrawText(dc, caption, startX + 28f, indicatorY - (caption.Height * 0.5f), captionColor);

            if (wellLayer) dc.PopLayer();
        }

        float listTop = 92f + pull;
        float rowR = 11f * p.CornerFactor;
        const float rowH = 54f;
        const float gap = 8f;

        float newRowP = (float)Math.Clamp(slide.PullNewRow, 0, 1);
        if (newRowP > 0.01f)
        {
            var newRect = new Rect(54f, listTop - ((1f - newRowP) * 26f), 292f, rowH);
            bool newLayer = newRowP < 0.995f;
            if (newLayer) dc.PushLayer(new LayerOptions(newRowP));

            var newRR = new RoundRect(newRect, rowR);
            dc.FillRoundRect(newRR, p.AccentSubtle);
            dc.StrokeRoundRect(newRR, p.AccentBorder, s_stroke1);
            dc.FillCircle(new Point(newRect.Left + 16f, newRect.Top + 27f), 4f, p.Accent);
            DrawText(dc, texts.FeedNewTitle, newRect.Left + 30f, newRect.Top + 11f, p.Foreground);
            DrawText(dc, texts.FeedJustNow, newRect.Left + 30f, newRect.Top + 30f, p.Accent);

            float pillW = texts.NewBadge.Width + 14f;
            var pillRect = new Rect(newRect.Right - 12f - pillW, newRect.Top + 17f, pillW, 20f);
            dc.FillRoundRect(new RoundRect(pillRect, 10f * p.CornerFactor), p.Accent);
            DrawText(dc, texts.NewBadge, pillRect.Left + 7f, pillRect.Top + ((20f - texts.NewBadge.Height) * 0.5f), p.OnAccent);

            if (newLayer) dc.PopLayer();
        }

        float baseOffset = listTop + (newRowP * (rowH + gap));
        DrawActivityRow(dc, new Rect(54f, baseOffset, 292f, rowH), rowR, in p, texts.FeedRow0Title, texts.FeedRow0Time);
        DrawActivityRow(dc, new Rect(54f, baseOffset + rowH + gap, 292f, rowH), rowR, in p, texts.FeedRow1Title, texts.FeedRow1Time);
        DrawActivityRow(dc, new Rect(54f, baseOffset + ((rowH + gap) * 2f), 292f, rowH), rowR, in p, texts.FeedRow2Title, texts.FeedRow2Time);

        dc.Restore();
        dc.Restore();
    }

    private static void DrawActivityRow(DrawingContext dc, Rect rect, float r, in Palette p, TextLayout title, TextLayout time)
    {
        var rr = new RoundRect(rect, r);
        dc.FillRoundRect(rr, p.SurfaceMuted);
        dc.StrokeRoundRect(rr, p.BorderSubtle, s_stroke1);
        dc.FillCircle(new Point(rect.Left + 16f, rect.Top + 27f), 3.5f, p.AvatarNeutral);
        DrawText(dc, title, rect.Left + 30f, rect.Top + 11f, p.Foreground);
        DrawText(dc, time, rect.Left + 30f, rect.Top + 30f, p.TextMuted);
    }

    // --- Summary Celebration Stage (Slide N) -----------------------------------------------------------------------

    private void RenderSummaryStage(DrawingContext dc, double summaryReveal, double summaryCheck, in Palette p, StageTexts texts)
    {
        float reveal = (float)Math.Clamp(summaryReveal, 0, 1);
        var center = new Point(200f, 152f);

        float a1 = 0.14f * reveal;
        if (a1 > 0.01f)
        {
            float r1 = 72f * (0.8f + (0.2f * reveal));
            dc.FillCircle(center, r1, ArcSpecialParts.WithAlpha(p.Accent, p.Accent.A * a1));
        }
        float a2 = 0.22f * reveal;
        if (a2 > 0.01f)
        {
            float r2 = 50f * (0.8f + (0.2f * reveal));
            dc.FillCircle(center, r2, ArcSpecialParts.WithAlpha(p.Accent, p.Accent.A * a2));
        }

        float badgeScale = 0.65f + (0.35f * reveal);
        dc.Save();
        dc.Transform(Matrix3x2.CreateScale(badgeScale, badgeScale) * Matrix3x2.CreateTranslation(center.X, center.Y));
        dc.FillCircle(default, 34f, p.Accent);
        float checkAlpha = Math.Clamp((float)summaryCheck, 0f, 1f);
        if (checkAlpha > 0.01f)
        {
            DrawCenteredSvg(dc, s_iconCheckSummary, 0f, 0f, 32f, ArcSpecialParts.WithAlpha(p.OnAccent, p.OnAccent.A * checkAlpha));
        }
        dc.Restore();

        float chipY = 236f + ((1f - reveal) * 14f);
        bool chipLayer = reveal < 0.995f;
        if (chipLayer) dc.PushLayer(new LayerOptions(reveal));

        DrawText(dc, texts.SummaryHeading, 200f - (texts.SummaryHeading.Width * 0.5f), chipY, p.Foreground);
        DrawText(dc, texts.SummarySub, 200f - (texts.SummarySub.Width * 0.5f), chipY + 26f, p.TextSecondary);

        const float pillW = 36f;
        const float pillGap = 10f;
        const float total = (4f * pillW) + (3f * pillGap);
        const float startX = 200f - (total * 0.5f);
        DrawSummaryIconChip(dc, startX + (0f * (pillW + pillGap)), chipY + 54f, pillW, 28f, 14f * p.CornerFactor, s_iconArchiveSummary, in p);
        DrawSummaryIconChip(dc, startX + (1f * (pillW + pillGap)), chipY + 54f, pillW, 28f, 14f * p.CornerFactor, s_iconEye, in p);
        DrawSummaryIconChip(dc, startX + (2f * (pillW + pillGap)), chipY + 54f, pillW, 28f, 14f * p.CornerFactor, s_iconHeartFooter, in p);
        DrawSummaryIconChip(dc, startX + (3f * (pillW + pillGap)), chipY + 54f, pillW, 28f, 14f * p.CornerFactor, s_iconRefreshCw, in p);

        if (chipLayer) dc.PopLayer();
    }

    private void DrawSummaryIconChip(DrawingContext dc, float x, float y, float w, float h, float r, SvgDocument icon, in Palette p)
    {
        var rr = new RoundRect(new Rect(x, y, w, h), r);
        dc.FillRoundRect(rr, p.Card);
        dc.StrokeRoundRect(rr, p.Border, s_stroke1);
        DrawCenteredSvg(dc, icon, x + (w * 0.5f), y + (h * 0.5f), 14f, p.Accent);
    }

    // --- Shared Stage Drawing Primitives ---------------------------------------------------------------------------

    private static void DrawStageCardFrame(DrawingContext dc, Rect cardRect, float cardR, in Palette p)
    {
        var rr = new RoundRect(cardRect, cardR);
        DrawCardShadows(dc, rr, in p);
        dc.FillRoundRect(rr, p.Card);
        dc.StrokeRoundRect(rr, p.Border, s_stroke1);
    }

    private static void DrawCardShadows(DrawingContext dc, in RoundRect rr, in Palette p)
    {
        if (p.IsDark)
        {
            dc.DrawBoxShadow(rr, s_cardShadowDark);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_cardShadowLight1);
            dc.DrawBoxShadow(rr, s_cardShadowLight2);
        }
    }

    private void DrawCenteredSvg(DrawingContext dc, SvgDocument svg, float cx, float cy, float size, Color color)
    {
        if (size <= 0.5f || color.IsTransparent) return;
        float half = size * 0.5f;
        svg.Draw(dc, new Rect(cx - half, cy - half, size, size), GetSvgOptions(color));
    }

    private SvgRenderOptions GetSvgOptions(Color color)
    {
        if (_svgOptions.TryGetValue(color, out var opts))
        {
            return opts;
        }
        if (_svgOptions.Count >= 64)
        {
            _svgOptions.Clear();
        }
        opts = new SvgRenderOptions { CurrentColor = color, ClipToViewport = false };
        _svgOptions[color] = opts;
        return opts;
    }

    private static void DrawText(DrawingContext dc, TextLayout layout, float x, float y, Color color)
    {
        if (color.IsTransparent) return;
        layout.Paint(dc, new Point(x, y), new Paint(color));
    }

    private StageTexts EnsureTexts(TextEngine engine)
    {
        if (_texts is not null && ReferenceEquals(_cachedEngine, engine))
        {
            return _texts;
        }
        _cachedEngine = engine;
        _texts = new StageTexts(engine);
        return _texts;
    }

    private static SvgDocument BuildStrokeSvg(string pathData, string strokeWidth) =>
        SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"" + strokeWidth + "\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>");

    private static SvgDocument BuildFillSvg(string pathData) =>
        SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"currentColor\" stroke=\"none\"><path d=\"" + pathData + "\"/></svg>");

    private static VectorPath BuildPolygon(params (float X, float Y)[] pts)
    {
        var pb = new PathBuilder();
        for (int i = 0; i < pts.Length; i++)
        {
            if (i == 0) pb.MoveTo(pts[i].X, pts[i].Y);
            else pb.LineTo(pts[i].X, pts[i].Y);
        }
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildAlbumWaveA()
    {
        // M 0 54 Q 26 32 52 46 T 94 42 L 94 74 L 0 74 Z
        // Reflected control point for T after Q(26,32 -> 52,46) is (2*52 - 26, 2*46 - 32) = (78, 60).
        var pb = new PathBuilder();
        pb.MoveTo(0f, 54f);
        pb.QuadTo(new Point(26f, 32f), new Point(52f, 46f));
        pb.QuadTo(new Point(78f, 60f), new Point(94f, 42f));
        pb.LineTo(94f, 74f);
        pb.LineTo(0f, 74f);
        pb.Close();
        return pb.ToPath();
    }

    private sealed class StageTexts
    {
        public StageTexts(TextEngine engine)
        {
            InboxTitle = Make(engine, "Inbox", FontWeight.SemiBold, 14f);
            InboxThreeUnread = Make(engine, "3 unread", FontWeight.Medium, 11f);
            InboxTwoUnread = Make(engine, "2 unread", FontWeight.Medium, 11f);
            ArchiveLabel = Make(engine, "Archive", FontWeight.Medium, 11f);
            AvatarEl = Make(engine, "EL", FontWeight.SemiBold, 11f);
            AvatarDp = Make(engine, "DP", FontWeight.SemiBold, 11f);
            AvatarMp = Make(engine, "MP", FontWeight.SemiBold, 11f);
            Msg0Sender = Make(engine, "Elena Lin", FontWeight.SemiBold, 12f);
            Msg0Time = Make(engine, "2m", FontWeight.Normal, 11f);
            Msg0Subject = Make(engine, "Release 2.4 notes", FontWeight.Medium, 11.5f);
            Msg0Preview = Make(engine, "Ready for final QA pass before ship", FontWeight.Normal, 11f);
            Msg1Sender = Make(engine, "David Park", FontWeight.Medium, 12f);
            Msg1Time = Make(engine, "18m", FontWeight.Normal, 11f);
            Msg1Subject = Make(engine, "Design tokens sync", FontWeight.Normal, 11.5f);
            Msg1Preview = Make(engine, "Updated the spacing scale for cards", FontWeight.Normal, 11f);
            Msg2Sender = Make(engine, "Maya Patel", FontWeight.Medium, 12f);
            Msg2Time = Make(engine, "1h", FontWeight.Normal, 11f);
            Msg2Subject = Make(engine, "Weekly metrics", FontWeight.Normal, 11.5f);
            Msg2Preview = Make(engine, "Retention climbed 4.2% this sprint", FontWeight.Normal, 11f);

            AlbumTitle = Make(engine, "Photos", FontWeight.SemiBold, 14f);
            AlbumCount = Make(engine, "6 items", FontWeight.Normal, 11f);
            AlpineTitle = Make(engine, "Alpine dawn", FontWeight.Medium, 11f);
            HoldPromptChip = Make(engine, "Hold", FontWeight.Medium, 10.5f);
            MenuShare = Make(engine, "Share photo", FontWeight.Medium, 12f);
            MenuFavorite = Make(engine, "Add to favorites", FontWeight.Medium, 12f);
            MenuCopy = Make(engine, "Copy link", FontWeight.Medium, 12f);

            AvatarMk = Make(engine, "MK", FontWeight.SemiBold, 11f);
            PostAuthor = Make(engine, "Mina Kim", FontWeight.SemiBold, 12.5f);
            PostMeta = Make(engine, "Kyoto · 12m", FontWeight.Normal, 11f);
            LikeCount128 = Make(engine, "128", FontWeight.Medium, 12.5f);
            LikeCount129 = Make(engine, "129", FontWeight.SemiBold, 12.5f);
            CommentCount = Make(engine, "14", FontWeight.Normal, 12f);

            FeedTitle = Make(engine, "Activity", FontWeight.SemiBold, 14f);
            FeedUpdatedAgo = Make(engine, "Updated 4m ago", FontWeight.Normal, 11f);
            FeedJustNow = Make(engine, "Just now", FontWeight.Medium, 11f);
            PullHintLabel = Make(engine, "Pull to refresh", FontWeight.Medium, 11.5f);
            PullReleaseLabel = Make(engine, "Release to refresh", FontWeight.Medium, 11.5f);
            PullRefreshingLabel = Make(engine, "Refreshing…", FontWeight.Medium, 11.5f);
            NewBadge = Make(engine, "New", FontWeight.SemiBold, 10.5f);
            FeedNewTitle = Make(engine, "Deploy #412 succeeded", FontWeight.SemiBold, 12f);
            FeedRow0Title = Make(engine, "API latency dropped 18%", FontWeight.Medium, 12f);
            FeedRow0Time = Make(engine, "4m ago", FontWeight.Normal, 11f);
            FeedRow1Title = Make(engine, "PR #209 merged to main", FontWeight.Medium, 12f);
            FeedRow1Time = Make(engine, "21m ago", FontWeight.Normal, 11f);
            FeedRow2Title = Make(engine, "Nightly backup verified", FontWeight.Medium, 12f);
            FeedRow2Time = Make(engine, "1h ago", FontWeight.Normal, 11f);

            SummaryHeading = Make(engine, "All set", FontWeight.SemiBold, 16f);
            SummarySub = Make(engine, "Every gesture ready to use", FontWeight.Normal, 12.5f);
        }

        public TextLayout InboxTitle { get; }
        public TextLayout InboxThreeUnread { get; }
        public TextLayout InboxTwoUnread { get; }
        public TextLayout ArchiveLabel { get; }
        public TextLayout AvatarEl { get; }
        public TextLayout AvatarDp { get; }
        public TextLayout AvatarMp { get; }
        public TextLayout Msg0Sender { get; }
        public TextLayout Msg0Time { get; }
        public TextLayout Msg0Subject { get; }
        public TextLayout Msg0Preview { get; }
        public TextLayout Msg1Sender { get; }
        public TextLayout Msg1Time { get; }
        public TextLayout Msg1Subject { get; }
        public TextLayout Msg1Preview { get; }
        public TextLayout Msg2Sender { get; }
        public TextLayout Msg2Time { get; }
        public TextLayout Msg2Subject { get; }
        public TextLayout Msg2Preview { get; }
        public TextLayout AlbumTitle { get; }
        public TextLayout AlbumCount { get; }
        public TextLayout AlpineTitle { get; }
        public TextLayout HoldPromptChip { get; }
        public TextLayout MenuShare { get; }
        public TextLayout MenuFavorite { get; }
        public TextLayout MenuCopy { get; }
        public TextLayout AvatarMk { get; }
        public TextLayout PostAuthor { get; }
        public TextLayout PostMeta { get; }
        public TextLayout LikeCount128 { get; }
        public TextLayout LikeCount129 { get; }
        public TextLayout CommentCount { get; }
        public TextLayout FeedTitle { get; }
        public TextLayout FeedUpdatedAgo { get; }
        public TextLayout FeedJustNow { get; }
        public TextLayout PullHintLabel { get; }
        public TextLayout PullReleaseLabel { get; }
        public TextLayout PullRefreshingLabel { get; }
        public TextLayout NewBadge { get; }
        public TextLayout FeedNewTitle { get; }
        public TextLayout FeedRow0Title { get; }
        public TextLayout FeedRow0Time { get; }
        public TextLayout FeedRow1Title { get; }
        public TextLayout FeedRow1Time { get; }
        public TextLayout FeedRow2Title { get; }
        public TextLayout FeedRow2Time { get; }
        public TextLayout SummaryHeading { get; }
        public TextLayout SummarySub { get; }

        private static TextLayout Make(TextEngine engine, string text, FontWeight weight, float size)
        {
            var style = new TextStyle
            {
                FontFamilies = s_bodyFonts,
                FontSize = size,
                FontWeight = weight,
                Color = Color.Black,
                LetterSpacing = -0.01f * size,
            };
            var para = new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
            };
            return engine.CreateLayout(text, para, float.PositiveInfinity);
        }
    }
}
