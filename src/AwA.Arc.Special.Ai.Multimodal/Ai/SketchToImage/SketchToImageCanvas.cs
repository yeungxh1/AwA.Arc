using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-DOM-rebuild canvas renderer for <see cref="SketchToImage"/> (1:1 port of official
/// <c>TKCode.Arc.SketchToImageCanvas</c> + luminous diffusion scan sweep, before/after compare curtain,
/// and interactive freehand sketch overlay):
/// blank paper at a fixed 3:2 ratio with six composited layers — ink (brush blocks, pencil lines, pen &amp; brush tips),
/// two blurred passes (σ = 10 &amp; σ = 4 with bleed so blur never pulls blank paper in), static 4,800-speck film grain,
/// warm radial light, and sharp finished photo. Reuses cached strokes, filters, paints, and pre-baked display lists for
/// 0 B steady-state per-frame allocations.
/// </summary>
internal sealed class SketchToImageCanvasEngine
{
    private static readonly Filter s_softBlurFilter = new(FilterOperation.Blur(SketchToImageToken.SoftBlur));
    private static readonly Filter s_detailBlurFilter = new(FilterOperation.Blur(SketchToImageToken.DetailBlur));
    private static readonly Stroke s_compareLineStroke = new(1.5f, StrokeCap.Butt, StrokeJoin.Miter);
    private static readonly Stroke s_compareChevronStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly VectorPath s_compareChevrons = SketchToImageSvgPath.ParseVectorPath("M-5 -3.5 L-8.5 0 L-5 3.5 M5 -3.5 L8.5 0 L5 3.5");
    private static readonly Rect s_canvasRect = new(0f, 0f, (float)SketchToImageScene.CanvasWidth, (float)SketchToImageScene.CanvasHeight);
    private static readonly Rect s_softBleedRect = s_canvasRect.Inflate(SketchToImageToken.SoftBlur * 2f);
    private static readonly Rect s_detailBleedRect = s_canvasRect.Inflate(SketchToImageToken.DetailBlur * 2f);

    // Cached ink strokes (rebuilt only when canvas width or pencil size changes)
    private Stroke? _pencilStroke;
    private Stroke? _outlineStroke;
    private Stroke? _freehandStroke;
    private float _cachedStrokeWidth = float.NaN;

    // Cached luminous scan gradient brush (rebuilt only when scan color changes)
    private Color _cachedScanColor;
    private bool _hasScanPaint;
    private Paint _scanPaint;
    private Paint _scanCorePaint;

    private double _t = -1.0;
    private double _fade = -1.0;

    /// <summary>The scene ready to draw.</summary>
    public SketchToImagePrepared? Prepared { get; private set; }

    /// <summary>The finished picture that overrides the scene's own.</summary>
    public Bitmap? Image { get; private set; }
    internal bool ShowScanSweep { get; set; } = true;
    internal Bitmap? SoftPass { get; private set; }
    internal Bitmap? DetailPass { get; private set; }
    private long _sourceVersion;

    internal void ReleasePasses()
    {
        SoftPass?.Dispose();
        DetailPass?.Dispose();
        SoftPass = DetailPass = null;
    }

    // Filter once per image and resolution, then animate opacity. The clamped box filter
    // samples edge pixels, so the two blurs keep the same crop as the sharp frame.
    private static Bitmap BuildPass(Bitmap image, int width, int radius)
    {
        int height = width * 2 / 3;
        var crop = ImageRevealChain.CoverCrop(new Size(image.Width, image.Height), 1.5);
        var pass = ImageRevealChain.ResampleArea(image, crop, width, height);
        try
        {
            ImageRevealChain.ApplyFastBoxBlur(pass, radius, passes: 3);
            return pass;
        }
        catch
        {
            pass.Dispose();
            throw;
        }
    }

    /// <summary>The position drawn (0 blank, 1 the photo).</summary>
    public double T => _t;

    /// <summary>The fade applied (0 blank paper, 1 full opacity).</summary>
    public double Fade => _fade;

    /// <summary>The layer opacities last applied (tests read them).</summary>
    public SketchToImageLayers Layers { get; private set; }

    /// <summary>Where the pen tip was last drawn and how far it was lifted (tests read it).</summary>
    public (Point Position, double Lift, double Alpha)? PenTip { get; private set; }

    /// <summary>Where the brush tip was last drawn (tests read it).</summary>
    public Point? BrushTip { get; private set; }

    /// <summary>Total number of paint invocations (tests verify zero wasted repaints when idle).</summary>
    public int PaintCount { get; private set; }

    /// <summary>Freehand user sketch strokes drawn on the 600 × 400 canvas coordinate space.</summary>
    public List<List<Point>> FreehandStrokes { get; } = [];

    public void SetScene(SketchToImagePrepared prepared, Bitmap? image)
    {
        Prepared = prepared;
        var next = image ?? prepared.Scene.Image;
        if (!ReferenceEquals(next, Image)) ReleasePasses();
        Image = next;
    }

    /// <summary>Updates timeline state without allocating. Returns true if the visual state changed.</summary>
    public bool Show(double t, double fade)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        fade = Math.Clamp(fade, 0.0, 1.0);
        if (Math.Abs(t - _t) < 1e-9 && Math.Abs(fade - _fade) < 1e-9)
        {
            return false;
        }
        _t = t;
        _fade = fade;
        Layers = SketchToImageTimeline.LayersAt(t);
        return true;
    }

    /// <summary>Paints the full 6-layer canvas (or before/after compare split) into <paramref name="dc"/>.</summary>
    public void Paint(
        DrawingContext dc,
        Rect contentBox,
        ArcDesignTokens tokens,
        SketchToImageTone tone,
        float pencilWidthPx,
        float tipSizePx,
        bool fullMotion,
        double? compareSplit)
    {
        PaintCount++;
        PenTip = null;
        BrushTip = null;

        if (contentBox.Width <= 0f || contentBox.Height <= 0f)
        {
            return;
        }

        Color paper = SketchToImageToken.ResolvePaperColor(tokens);
        Color ink = SketchToImageToken.ResolveInkColor(tokens, tone);

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);
        var localRect = new Rect(0f, 0f, contentBox.Width, contentBox.Height);
        var roundClip = new RoundRect(localRect, SketchToImageToken.CanvasCornerRadius);
        dc.ClipRoundRect(roundClip);

        // Blank paper background
        dc.FillRect(localRect, paper);

        var prepared = Prepared;
        if (prepared is null)
        {
            dc.Restore();
            return;
        }

        float scaleX = contentBox.Width / (float)SketchToImageScene.CanvasWidth;
        float scaleY = contentBox.Height / (float)SketchToImageScene.CanvasHeight;
        float invScale = scaleX > 1e-4f ? 1f / scaleX : 1f;
        EnsureStrokes(pencilWidthPx * invScale);

        if (compareSplit is { } split)
        {
            float clampedSplit = (float)Math.Clamp(split, 0.0, 1.0);
            float dividerX = contentBox.Width * clampedSplit;

            // Left half: crisp sketch wireframe (t = SketchEnd)
            if (dividerX > 0.5f)
            {
                dc.Save();
                dc.ClipRect(new Rect(0f, 0f, dividerX, contentBox.Height));
                PaintSceneAt(dc, scaleX, scaleY, prepared, SketchToImageTimeline.SketchEnd, 1.0,
                    SketchToImageTimeline.LayersAt(SketchToImageTimeline.SketchEnd),
                    tokens, tone, ink, tipSizePx, fullMotion: false, recordTips: false);
                dc.Restore();
            }

            // Right half: finished image (t = 1.0)
            if (dividerX < contentBox.Width - 0.5f)
            {
                dc.Save();
                dc.ClipRect(new Rect(dividerX, 0f, contentBox.Width - dividerX, contentBox.Height));
                PaintSceneAt(dc, scaleX, scaleY, prepared, 1.0, 1.0,
                    SketchToImageTimeline.LayersAt(1.0),
                    tokens, tone, ink, tipSizePx, fullMotion: false, recordTips: false);
                dc.Restore();
            }

            DrawCompareDivider(dc, dividerX, contentBox.Height, tokens, ink);
            dc.Restore();
            return;
        }

        double t = _t < 0.0 ? 0.0 : _t;
        double fade = _fade < 0.0 ? 1.0 : _fade;
        PaintSceneAt(dc, scaleX, scaleY, prepared, t, fade, Layers, tokens, tone, ink, tipSizePx, fullMotion, recordTips: true);

        dc.Restore();
    }

    private void PaintSceneAt(
        DrawingContext dc,
        float scaleX,
        float scaleY,
        SketchToImagePrepared prepared,
        double t,
        double fade,
        SketchToImageLayers layers,
        ArcDesignTokens tokens,
        SketchToImageTone tone,
        Color ink,
        float tipSizePx,
        bool fullMotion,
        bool recordTips)
    {
        if (fade <= 0.001)
        {
            return;
        }

        // Subtle draft paper dot pattern when blank or sketching, fading out as blocks/refining cover the paper.
        if (layers.SoftPass < 0.85 && FreehandStrokes.Count > 0)
        {
            DrawDraftDots(dc, scaleX, scaleY, tokens, (float)((1.0 - layers.SoftPass) * fade));
        }

        bool hasPhotoContent = Image is not null || !prepared.SharpPhotoList.IsEmpty;
        float photoOpacity = (float)(layers.Photo * fade);
        bool fullyCoveredBySharpPhoto = hasPhotoContent
            && photoOpacity >= 0.995f
            && (Image is not null || prepared.HasOpaqueBackdrop)
            && FreehandStrokes.Count == 0;

        dc.Save();
        dc.Transform(Matrix3x2.CreateScale(scaleX, scaleY));

        if (!fullyCoveredBySharpPhoto)
        {
            // 1. Ink layer (brush blocks + pencil lines + freehand strokes + pen/brush tips)
            if (t > 0.0 || FreehandStrokes.Count > 0)
            {
                bool pushInkFade = fade < 0.995;
                if (pushInkFade)
                {
                    dc.PushLayer(new LayerOptions((float)fade, BlendMode.SrcOver, s_canvasRect));
                }
                PaintInk(dc, prepared, t, layers.Lines, ink, tipSizePx * 0.5f / MathF.Max(scaleX, 1e-4f), recordTips);
                if (pushInkFade)
                {
                    dc.PopLayer();
                }
            }

            // 2–3. The bitmap path blends cached soft/detail copies. The vector fallback
            // retains its bleed to keep the edges covered throughout the blur.
            float softOpacity = (float)(layers.SoftPass * fade);
            float detailOpacity = (float)(layers.DetailPass * fade);
            if (Image is { IsDisposed: false, Width: > 0, Height: > 0 } source)
            {
                if (_sourceVersion != source.Version)
                {
                    ReleasePasses();
                    _sourceVersion = source.Version;
                }
                if (softOpacity > 0.001f)
                {
                    SoftPass ??= BuildPass(source, 180, 3);
                    dc.DrawImage(SoftPass, s_canvasRect, ImageSampling.Linear, softOpacity);
                }
                if (detailOpacity > 0.001f)
                {
                    DetailPass ??= BuildPass(source, 450, 3);
                    dc.DrawImage(DetailPass, s_canvasRect, ImageSampling.Linear, detailOpacity);
                }
            }
            else if (hasPhotoContent)
            {
                if (softOpacity > 0.001f)
                {
                    dc.PushLayer(new LayerOptions(softOpacity, BlendMode.SrcOver, s_softBleedRect, s_softBlurFilter));
                    DrawPhotoContent(dc, prepared, s_softBleedRect);
                    dc.PopLayer();
                }
                if (detailOpacity > 0.001f)
                {
                    dc.PushLayer(new LayerOptions(detailOpacity, BlendMode.SrcOver, s_detailBleedRect, s_detailBlurFilter));
                    DrawPhotoContent(dc, prepared, s_detailBleedRect);
                    dc.PopLayer();
                }
            }

            // 4. Luminous diffusion scan sweep during refining (Full motion only, zero-alloc CTM translation)
            if (ShowScanSweep && fullMotion && layers.ScanSweep > 0.01 && hasPhotoContent)
            {
                DrawDiffusionScanSweep(dc, t, (float)(layers.ScanSweep * fade), tokens, tone);
            }

            // 5. Static 4,800-speck film grain
            float grainOpacity = (float)(layers.Grain * fade);
            if (grainOpacity > 0.001f)
            {
                dc.PushLayer(new LayerOptions(grainOpacity, BlendMode.SrcOver, s_canvasRect));
                dc.DrawDisplayList(SketchToImagePrepared.GrainList);
                dc.PopLayer();
            }

            // 6. Warm radial light + atmospheric wash
            float lightOpacity = (float)(layers.Light * fade);
            if (lightOpacity > 0.001f && !prepared.LightList.IsEmpty)
            {
                dc.PushLayer(new LayerOptions(lightOpacity, BlendMode.SrcOver, s_canvasRect));
                dc.DrawDisplayList(prepared.LightList);
                dc.PopLayer();
            }
        }

        // 7. Sharp finished photo
        if (hasPhotoContent && photoOpacity > 0.001f)
        {
            if (photoOpacity >= 0.995f)
            {
                DrawPhotoContent(dc, prepared, s_canvasRect);
            }
            else
            {
                dc.PushLayer(new LayerOptions(photoOpacity, BlendMode.SrcOver, s_canvasRect));
                DrawPhotoContent(dc, prepared, s_canvasRect);
                dc.PopLayer();
            }
        }

        // Keep user freehand strokes subtly visible as luminous guide lines if drawn interactively
        if (FreehandStrokes.Count > 0 && photoOpacity > 0.001f)
        {
            float guideAlpha = (float)((1.0 - layers.Photo * 0.65) * fade);
            if (guideAlpha > 0.02f)
            {
                DrawFreehandOverlay(dc, Oklch.WithAlpha(ink, guideAlpha));
            }
        }

        dc.Restore();
    }

    private void DrawPhotoContent(DrawingContext dc, SketchToImagePrepared prepared, Rect target)
    {
        if (Image is { } bitmap && !bitmap.IsDisposed && bitmap.Width > 0 && bitmap.Height > 0)
        {
            // Uniform to fill: cover target, centered, clipped by canvas.
            float k = MathF.Max(target.Width / bitmap.Width, target.Height / bitmap.Height);
            float w = bitmap.Width * k;
            float h = bitmap.Height * k;
            var dest = new Rect(target.Center.X - w * 0.5f, target.Center.Y - h * 0.5f, w, h);
            dc.DrawImage(bitmap, dest, ImageSampling.Linear, 1f);
            return;
        }

        if (prepared.SharpPhotoList.IsEmpty)
        {
            return;
        }

        bool isBleed = MathF.Abs(target.X) > 0.01f || MathF.Abs(target.Width - (float)SketchToImageScene.CanvasWidth) > 0.01f;
        if (isBleed)
        {
            dc.Save();
            dc.Translate(target.X, target.Y);
            dc.Transform(Matrix3x2.CreateScale(
                target.Width / (float)SketchToImageScene.CanvasWidth,
                target.Height / (float)SketchToImageScene.CanvasHeight));
            dc.DrawDisplayList(prepared.SharpPhotoList);
            dc.Restore();
        }
        else
        {
            dc.DrawDisplayList(prepared.SharpPhotoList);
        }
    }

    private void PaintInk(
        DrawingContext dc,
        SketchToImagePrepared prepared,
        double t,
        double linesOpacity,
        Color ink,
        float tipRadiusCanvas,
        bool recordTips)
    {
        double sketch = SketchToImageTimeline.Local(t, 0.0, SketchToImageTimeline.SketchEnd);
        double block = SketchToImageTimeline.Local(t, SketchToImageTimeline.SketchEnd, SketchToImageTimeline.BlockEnd);

        if (block > 0.0)
        {
            DrawBlocks(dc, prepared, block);
        }

        if (linesOpacity > 0.003)
        {
            Color lineColor = Oklch.WithAlpha(ink, linesOpacity * ink.A);
            DrawLines(dc, prepared, sketch, lineColor);
            if (FreehandStrokes.Count > 0)
            {
                DrawFreehandOverlay(dc, lineColor);
            }
        }

        if (t > 0.0 && t < SketchToImageTimeline.SketchEnd)
        {
            DrawPenTip(dc, prepared, sketch, tipRadiusCanvas, ink, recordTips);
        }
        else if (block > 0.0 && t < SketchToImageTimeline.BlockEnd)
        {
            DrawBrushTip(dc, prepared, block, ink, recordTips);
        }
    }

    private static void DrawBlocks(DrawingContext dc, SketchToImagePrepared prepared, double block)
    {
        var regions = prepared.Regions;
        for (int r = 0; r < regions.Count; r++)
        {
            var region = regions[r];
            if (block >= region.End)
            {
                dc.Save();
                dc.ClipRect(region.Swept);
                var shapes = region.Shapes;
                for (int s = 0; s < shapes.Count; s++)
                {
                    var shape = shapes[s];
                    if (shape.Flat is { } flat)
                    {
                        dc.FillPath(shape.Geometry, flat);
                    }
                }
                dc.Restore();
                continue;
            }
            if (block <= region.Start)
            {
                return;
            }
            double reach = SketchToImageTimeline.InOut(SketchToImageTimeline.Local(block, region.Start, region.End)) * region.Sweep.Length;
            var activeShapes = region.Shapes;
            for (int s = 0; s < activeShapes.Count; s++)
            {
                var shape = activeShapes[s];
                if (shape.Flat is not { } flat || shape.BrushStroke is not { } brushStroke)
                {
                    continue;
                }
                dc.Save();
                dc.ClipPath(shape.Geometry);
                region.Sweep.Draw(dc, flat, brushStroke, reach);
                dc.Restore();
            }
            return;
        }
    }

    private void DrawLines(DrawingContext dc, SketchToImagePrepared prepared, double sketch, Color lineColor)
    {
        var pencil = _pencilStroke!;
        var strokes = prepared.Strokes;
        for (int i = 0; i < strokes.Count; i++)
        {
            var stroke = strokes[i];
            if (sketch >= stroke.End)
            {
                dc.StrokePath(stroke.Path.Full, lineColor, pencil);
                continue;
            }
            if (sketch > stroke.Start)
            {
                double reach = SketchToImageTimeline.InOut(SketchToImageTimeline.Local(sketch, stroke.Start, stroke.End)) * stroke.Path.Length;
                stroke.Path.Draw(dc, lineColor, pencil, reach);
            }
            return;
        }
    }

    /// <summary>
    /// The pen tip follows the stroke head; between strokes it lifts (shrinks to 60% and dims) while it travels to the next
    /// stroke's start, and after the last stroke it lifts away and fades.
    /// </summary>
    private void DrawPenTip(
        DrawingContext dc,
        SketchToImagePrepared prepared,
        double sketch,
        float radius,
        Color ink,
        bool recordTips)
    {
        var strokes = prepared.Strokes;
        if (strokes.Count == 0)
        {
            return;
        }
        Point position;
        double lift;
        double alpha = 1.0;
        var last = strokes[^1];
        if (sketch >= last.End)
        {
            double away = SketchToImageTimeline.Local(sketch, last.End, 1.0);
            position = last.Path.End;
            lift = away;
            alpha = 1.0 - away;
        }
        else
        {
            var stroke = strokes[0];
            for (int i = 0; i < strokes.Count; i++)
            {
                stroke = strokes[i];
                if (sketch < stroke.End)
                {
                    break;
                }
            }
            if (sketch < stroke.Start)
            {
                double u = SketchToImageTimeline.Local(sketch, stroke.TravelStart, stroke.Start);
                double eased = SketchToImageTimeline.InOut(u);
                position = new Point(
                    (float)(stroke.From.X + (stroke.Path.Start.X - stroke.From.X) * eased),
                    (float)(stroke.From.Y + (stroke.Path.Start.Y - stroke.From.Y) * eased));
                lift = Math.Sin(Math.PI * u);
            }
            else
            {
                double reach = SketchToImageTimeline.InOut(SketchToImageTimeline.Local(sketch, stroke.Start, stroke.End)) * stroke.Path.Length;
                position = stroke.Path.PointAt(reach);
                lift = 0.0;
            }
        }
        alpha *= 1.0 - 0.55 * lift;
        if (recordTips)
        {
            PenTip = (position, lift, alpha);
        }
        if (alpha <= 0.01)
        {
            return;
        }
        float r = (float)(radius * (1.0 - 0.4 * lift));
        dc.FillCircle(position, r, Oklch.WithAlpha(ink, alpha * ink.A));
    }

    /// <summary>The round brush head at the sweep's head in the region's color, travelling (and lifting) between regions.</summary>
    private void DrawBrushTip(
        DrawingContext dc,
        SketchToImagePrepared prepared,
        double block,
        Color ink,
        bool recordTips)
    {
        var regions = prepared.Regions;
        if (regions.Count == 0)
        {
            return;
        }
        var region = regions[^1];
        Point position;
        double lift;
        double alpha = 1.0;
        if (block >= region.End)
        {
            double away = SketchToImageTimeline.Local(block, region.End, 1.0);
            position = region.Sweep.End;
            lift = away;
            alpha = 1.0 - away;
        }
        else
        {
            for (int i = 0; i < regions.Count; i++)
            {
                region = regions[i];
                if (block < region.End)
                {
                    break;
                }
            }
            if (block < region.Start)
            {
                double u = SketchToImageTimeline.Local(block, region.TravelStart, region.Start);
                double eased = SketchToImageTimeline.InOut(u);
                position = new Point(
                    (float)(region.From.X + (region.Sweep.Start.X - region.From.X) * eased),
                    (float)(region.From.Y + (region.Sweep.Start.Y - region.From.Y) * eased));
                lift = Math.Sin(Math.PI * u);
            }
            else
            {
                double reach = SketchToImageTimeline.InOut(SketchToImageTimeline.Local(block, region.Start, region.End)) * region.Sweep.Length;
                position = region.Sweep.PointAt(reach);
                lift = 0.0;
            }
        }
        alpha *= 1.0 - 0.5 * lift;
        if (recordTips)
        {
            BrushTip = position;
        }
        if (alpha <= 0.01)
        {
            return;
        }
        float r = (float)(region.BrushWidth * 0.3 * (1.0 - 0.35 * lift));
        Color fill = Oklch.WithAlpha(region.Tip, alpha * region.Tip.A);
        Color ring = Oklch.WithAlpha(ink, alpha * ink.A);
        dc.FillCircle(position, r, fill);
        dc.StrokePath(VectorPath.FromEllipse(new Rect(position.X - r, position.Y - r, r * 2f, r * 2f)), ring, _outlineStroke!);
    }

    private void DrawDiffusionScanSweep(DrawingContext dc, double t, float intensity, ArcDesignTokens tokens, SketchToImageTone tone)
    {
        Color scanColor = SketchToImageToken.ResolveScanColor(tokens, tone);
        EnsureScanPaints(scanColor);

        double refine = SketchToImageTimeline.Local(t, SketchToImageTimeline.BlockEnd, SketchToImageTimeline.RefineEnd);
        float centerX = (float)(-90.0 + refine * (SketchToImageScene.CanvasWidth + 180.0));
        float alpha = intensity * 0.32f;
        if (alpha <= 0.005f) return;

        dc.PushLayer(new LayerOptions(alpha, BlendMode.Screen, s_canvasRect));
        dc.Save();
        dc.Translate(centerX, 0f);
        dc.FillRect(new Rect(-72f, 0f, 144f, (float)SketchToImageScene.CanvasHeight), _scanPaint);
        dc.FillRect(new Rect(-12f, 0f, 24f, (float)SketchToImageScene.CanvasHeight), _scanCorePaint);
        dc.Restore();
        dc.PopLayer();
    }

    private void DrawFreehandOverlay(DrawingContext dc, Color color)
    {
        var stroke = _freehandStroke!;
        for (int s = 0; s < FreehandStrokes.Count; s++)
        {
            var pts = FreehandStrokes[s];
            if (pts.Count == 1)
            {
                dc.FillCircle(pts[0], stroke.Width * 0.6f, color);
                continue;
            }
            for (int i = 1; i < pts.Count; i++)
            {
                dc.DrawLine(pts[i - 1], pts[i], color, stroke);
            }
        }
    }

    private static void DrawDraftDots(DrawingContext dc, float scaleX, float scaleY, ArcDesignTokens tokens, float alpha)
    {
        if (alpha <= 0.02f) return;
        Color dotColor = Oklch.WithAlpha(SketchToImageToken.ResolvePaperDotColor(tokens), alpha * 0.45);
        dc.Save();
        dc.Transform(Matrix3x2.CreateScale(scaleX, scaleY));
        for (float y = 24f; y < SketchToImageScene.CanvasHeight; y += 28f)
        {
            for (float x = 24f; x < SketchToImageScene.CanvasWidth; x += 28f)
            {
                dc.FillRect(new Rect(x - 0.75f, y - 0.75f, 1.5f, 1.5f), dotColor);
            }
        }
        dc.Restore();
    }

    private static void DrawCompareDivider(DrawingContext dc, float x, float height, ArcDesignTokens tokens, Color ink)
    {
        Color line = Color.FromRgba(255, 255, 255, 224);
        Color shadow = Color.FromRgba(0, 0, 0, 56);
        dc.DrawLine(new Point(x + 1f, 0f), new Point(x + 1f, height), shadow, s_compareLineStroke);
        dc.DrawLine(new Point(x, 0f), new Point(x, height), line, s_compareLineStroke);

        float cy = height * 0.5f;
        var pill = new RoundRect(new Rect(x - 14f, cy - 14f, 28f, 28f), 14f);
        dc.FillRoundRect(pill, tokens.Surface);
        dc.StrokeRoundRect(pill, ink, s_compareLineStroke);

        dc.Save();
        dc.Translate(x, cy);
        dc.StrokePath(s_compareChevrons, ink, s_compareChevronStroke);
        dc.Restore();
    }

    private void EnsureStrokes(float widthCanvas)
    {
        if (_pencilStroke is not null && MathF.Abs(_cachedStrokeWidth - widthCanvas) < 1e-4f)
        {
            return;
        }
        _cachedStrokeWidth = widthCanvas;
        _pencilStroke = new Stroke(widthCanvas, StrokeCap.Round, StrokeJoin.Round);
        _outlineStroke = new Stroke(widthCanvas * 0.8f, StrokeCap.Round, StrokeJoin.Round);
        _freehandStroke = new Stroke(widthCanvas * 1.45f, StrokeCap.Round, StrokeJoin.Round);
    }

    private void EnsureScanPaints(Color scanColor)
    {
        if (_hasScanPaint && _cachedScanColor.Equals(scanColor))
        {
            return;
        }
        _hasScanPaint = true;
        _cachedScanColor = scanColor;

        Span<GradientStop> outerStops =
        [
            new GradientStop(0f, Oklch.WithAlpha(scanColor, 0.0)),
            new GradientStop(0.5f, Oklch.WithAlpha(scanColor, 0.65)),
            new GradientStop(1f, Oklch.WithAlpha(scanColor, 0.0)),
        ];
        _scanPaint = new Paint(new LinearGradientBrush(new Point(-72f, 0f), new Point(72f, 0f), outerStops));

        Span<GradientStop> coreStops =
        [
            new GradientStop(0f, Oklch.WithAlpha(Color.White, 0.0)),
            new GradientStop(0.5f, Oklch.WithAlpha(Color.White, 0.85)),
            new GradientStop(1f, Oklch.WithAlpha(Color.White, 0.0)),
        ];
        _scanCorePaint = new Paint(new LinearGradientBrush(new Point(-12f, 0f), new Point(12f, 0f), coreStops));
    }
}
