using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-allocation tile engine for one cell of <see cref="ImageGeneration"/>'s 2 × 2 grid.
/// Drives the 5-level pixel mosaic, diagonal stepped shimmer, 2× upscale sweep, progress ring &amp; percentage,
/// hover zoom (1.02×), press scale (0.985×), selection ring &amp; check badge, and failed/stopped retry overlay.
/// Mirrors official <c>TKCode.Arc.ImageGenerationTile</c> + <c>ImageGenerationCanvas</c> 1:1.
/// </summary>
internal sealed class ImageGenerationTileEngine
{
    public const double ShimmerPeriod = 1.6;
    public const double ShimmerWidth = 0.18;
    public const double ShimmerStrength = 0.24;
    public const double ChaseSeconds = 0.14;
    public const double RevealDuration = 0.24;
    public const double FinishBeatSeconds = 0.14;
    public const double UpscaleDuration = 1.9;

    private static readonly string[] s_percentStrings = BuildPercents();
    private static readonly Color[] s_shimmerColors = BuildShimmerColors();
    private static readonly Stroke s_ringStroke = new(ImageGenerationTokens.RingThickness, StrokeCap.Round);
    private static readonly Stroke s_selectStroke = new(ImageGenerationTokens.SelectionThickness);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly Stroke s_checkStroke = new(2.2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_statusStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    private ImageGenerationTileState _state;
    private double _target;
    private double _shown;
    private bool _reported;
    private double _elapsed;
    private double _phase;
    private double _reveal = 1.0;
    private double _revealElapsed;
    private bool _revealing;
    private double _sweepTarget = -1.0;
    private double _sweep = -1.0;

    // Interactive micro-motion states (Full motion only; zero DOM rebuilds)
    private double _hoverScale = 1.0;
    private double _pressScale = 1.0;
    private double _selectAlpha;
    private double _pillAlpha;

    // Deterministic built-in simulation state driven on UIClock
    private bool _simActive;
    private bool _simFailure;
    private uint _simSeed;
    private double _simDuration;
    private double _simElapsed;
    private bool _simBeat;
    private Bitmap? _simPreview;
    private ImageGenerationSimulation? _simOwner;

    private bool _simUpscaleActive;
    private double _simUpscaleElapsed;
    private ImageGenerationImage? _simUpscaleSource;
    private ImageGenerationSimulation? _simUpscaleOwner;

    public ImageGenerationTileEngine(int index)
    {
        Index = index;
    }

    public int Index { get; }
    public ImageGenerationTileState State => _state;
    public ImageGenerationImage? Image { get; private set; }
    public ImageGenerationRequest? Request { get; set; }
    public int Run { get; set; }
    public bool IsUpscaled { get; private set; }
    public double Aspect { get; private set; } = 1.0;
    public double Shown => _shown;
    public double SweepShown => _sweep;
    public string PercentText => s_percentStrings[Math.Clamp((int)Math.Floor(_shown * 100.0), 0, 100)];
    public ImageGenerationMosaic? Mosaic { get; private set; }
    public Bitmap? ActiveBitmap { get; private set; }
    public Bitmap? SweepBitmap { get; private set; }
    public bool IsWorking => _state == ImageGenerationTileState.Running || _sweepTarget >= 0.0;
    public double HoverScale => _hoverScale;
    public double PressScale => _pressScale;
    public double ShimmerPhase => _state == ImageGenerationTileState.Running ? _phase : -1.0;

    public void Reset(double aspect)
    {
        Aspect = double.IsFinite(aspect) && aspect > 0.0 ? aspect : 1.0;
        Image = null;
        Request = null;
        IsUpscaled = false;
        _reported = false;
        _target = 0.0;
        _shown = 0.0;
        _elapsed = 0.0;
        _phase = 0.0;
        _reveal = 1.0;
        _revealing = false;
        _sweepTarget = -1.0;
        _sweep = -1.0;
        _simActive = false;
        _simBeat = false;
        _simPreview = null;
        _simOwner = null;
        _simUpscaleActive = false;
        _simUpscaleSource = null;
        _simUpscaleOwner = null;
        Mosaic = null;
        ActiveBitmap = null;
        SweepBitmap = null;
        _state = ImageGenerationTileState.Idle;
        _pillAlpha = 0.0;
        _selectAlpha = 0.0;
        _hoverScale = 1.0;
        _pressScale = 1.0;
    }

    public void Begin(int run, ImageGenerationRequest request, double aspect)
    {
        Reset(aspect);
        Run = run;
        Request = request;
        _state = ImageGenerationTileState.Running;
        _pillAlpha = 1.0;
    }

    public void BeginSimulated(int run, ImageGenerationRequest request, double aspect, ImageGenerationSimulation simulation, bool retry = false)
    {
        Begin(run, request, aspect);
        var (seed, duration, preview) = simulation.PrepareSimulatedTile(request);
        _simActive = true;
        _simFailure = !retry && simulation.FailIndex == request.Index;
        _simBeat = false;
        _simSeed = seed;
        _simDuration = duration;
        _simElapsed = 0.0;
        _simPreview = preview;
        _simOwner = simulation;
        Report(0.0, preview, instant: false);
    }

    public void Report(double progress, Bitmap? preview, bool instant)
    {
        if (_state != ImageGenerationTileState.Running)
        {
            return;
        }
        _reported = true;
        double clean = double.IsFinite(progress) ? Math.Clamp(progress, 0.0, 1.0) : 0.0;
        _target = Math.Max(_target, clean);
        if (preview is not null && Mosaic is null)
        {
            Mosaic = ImageGenerationMosaic.For(preview, Aspect);
            if (ActiveBitmap is null && Mosaic is not null)
            {
                ActiveBitmap = preview;
            }
        }
        if (instant)
        {
            _shown = _target;
        }
    }

    public void Finish(ImageGenerationImage image, bool animates)
    {
        _simActive = false;
        _simBeat = false;
        _simOwner = null;
        Image = image;
        bool hadMosaic = Mosaic is not null;
        if (image.Source is { IsDisposed: false } source)
        {
            Mosaic ??= ImageGenerationMosaic.For(source, Aspect);
            ActiveBitmap = source;
            if (!hadMosaic && animates)
            {
                _reveal = 0.0;
                _revealElapsed = 0.0;
                _revealing = true;
            }
            else
            {
                _reveal = 1.0;
                _revealing = false;
            }
        }
        else
        {
            ActiveBitmap = null;
            _reveal = 1.0;
            _revealing = false;
        }
        _target = 1.0;
        _shown = 1.0;
        _state = ImageGenerationTileState.Done;
    }

    public void Fail()
    {
        if (_state != ImageGenerationTileState.Running)
        {
            return;
        }
        _simActive = false;
        _simBeat = false;
        _simOwner = null;
        _state = ImageGenerationTileState.Failed;
    }

    public void Halt()
    {
        if (_state != ImageGenerationTileState.Running)
        {
            return;
        }
        _simActive = false;
        _simBeat = false;
        _simOwner = null;
        _state = ImageGenerationTileState.Stopped;
    }

    public void BeginUpscale()
    {
        _sweepTarget = 0.0;
        _sweep = 0.0;
        _target = 0.0;
        _shown = 0.0;
        SweepBitmap = null;
        _pillAlpha = 1.0;
    }

    public void BeginSimulatedUpscale(ImageGenerationImage image, ImageGenerationSimulation simulation)
    {
        BeginUpscale();
        _simUpscaleActive = true;
        _simUpscaleElapsed = 0.0;
        _simUpscaleSource = image;
        _simUpscaleOwner = simulation;
    }

    public void ReportUpscale(double progress, bool instant)
    {
        if (_sweepTarget < 0.0)
        {
            return;
        }
        double clean = double.IsFinite(progress) ? Math.Clamp(progress, 0.0, 1.0) : 0.0;
        _target = Math.Max(_target, clean);
        _sweepTarget = _target;
        if (instant)
        {
            _shown = _target;
            _sweep = _sweepTarget;
        }
    }

    public void FinishUpscale(ImageGenerationImage image, bool animates)
    {
        _simUpscaleActive = false;
        _simUpscaleOwner = null;
        _simUpscaleSource = null;
        Image = image;
        IsUpscaled = true;
        if (image.Source is { IsDisposed: false } source)
        {
            SweepBitmap = source;
            Mosaic = ImageGenerationMosaic.For(source, Aspect) ?? Mosaic;
        }
        _target = 1.0;
        _sweepTarget = 1.0;
        if (!animates)
        {
            EndSweep();
        }
    }

    public void CancelUpscale()
    {
        _simUpscaleActive = false;
        _simUpscaleOwner = null;
        _simUpscaleSource = null;
        _sweepTarget = -1.0;
        _sweep = -1.0;
        _target = 1.0;
        _shown = 1.0;
        SweepBitmap = null;
    }

    private void EndSweep()
    {
        _sweepTarget = -1.0;
        _sweep = -1.0;
        _shown = 1.0;
        _target = 1.0;
        if (Image?.Source is { IsDisposed: false } source)
        {
            ActiveBitmap = source;
        }
        SweepBitmap = null;
    }

    public bool NeedsFrames(ArcMotionLevel motionLevel, bool isSelected, bool isHovered, bool isPressed)
    {
        if (IsWorking || _simActive || _simUpscaleActive || _revealing)
        {
            return true;
        }
        double selTarget = isSelected ? 1.0 : 0.0;
        double pillTarget = IsWorking ? 1.0 : 0.0;
        if (motionLevel != ArcMotionLevel.Off)
        {
            if (Math.Abs(_selectAlpha - selTarget) > 0.005 || Math.Abs(_pillAlpha - pillTarget) > 0.005)
            {
                return true;
            }
        }
        if (motionLevel == ArcMotionLevel.Full)
        {
            double hoverTarget = _state == ImageGenerationTileState.Done && isHovered ? 1.02 : 1.0;
            double pressTarget = _state == ImageGenerationTileState.Done && isPressed ? 0.985 : 1.0;
            if (Math.Abs(_hoverScale - hoverTarget) > 0.0005 || Math.Abs(_pressScale - pressTarget) > 0.0005)
            {
                return true;
            }
        }
        return false;
    }

    public bool Advance(
        double dt,
        ArcMotionLevel motionLevel,
        bool isSelected,
        bool isHovered,
        bool isPressed,
        out bool justFinishedTile,
        out ImageGenerationImage? justFinishedUpscale)
    {
        justFinishedTile = false;
        justFinishedUpscale = null;
        bool animates = motionLevel != ArcMotionLevel.Off;

        // 1. Built-in deterministic tile simulation
        if (_simActive && _state == ImageGenerationTileState.Running && _simOwner is not null && Request is not null)
        {
            _simElapsed += dt;
            if (!_simBeat)
            {
                double t = _simDuration > 0.0 ? _simElapsed / _simDuration : 1.0;
                if (t >= 1.0)
                {
                    _simBeat = true;
                    _simElapsed = 0.0;
                    Report(1.0, _simPreview, instant: !animates);
                }
                else
                {
                    Report(ImageGenerationSimulation.Curve(t, _simSeed), _simPreview, instant: !animates);
                }
            }
            else if (_simElapsed >= FinishBeatSeconds)
            {
                if (_simFailure)
                {
                    Fail();
                }
                else
                {
                    var finished = _simOwner.CreateResultImage(Request, _simSeed, _simPreview, _simOwner.Painter);
                    Finish(finished, animates);
                }
                justFinishedTile = true;
            }
        }

        // 2. Built-in deterministic upscale simulation
        if (_simUpscaleActive && _simUpscaleOwner is not null && _simUpscaleSource is not null)
        {
            _simUpscaleElapsed += dt;
            double t = _simUpscaleElapsed / UpscaleDuration;
            if (t >= 1.0)
            {
                var upscaled = _simUpscaleOwner.PaintUpscaledSync(_simUpscaleSource);
                FinishUpscale(upscaled, animates: motionLevel == ArcMotionLevel.Full);
                justFinishedUpscale = upscaled;
            }
            else
            {
                ReportUpscale(ImageGenerationSimulation.UpscaleCurve(t), instant: !animates);
            }
        }

        // 3. Progress chase / un-reported estimate & shimmer phase
        if (IsWorking)
        {
            _elapsed += dt;
            if (_state == ImageGenerationTileState.Running && !_reported)
            {
                _target = Math.Max(_target, 0.9 * (1.0 - Math.Exp(-_elapsed / 6.0)));
            }

            if (!animates)
            {
                _shown = _target;
                if (_sweepTarget >= 0.0)
                {
                    _sweep = _sweepTarget;
                }
            }
            else
            {
                double k = 1.0 - Math.Exp(-dt / ChaseSeconds);
                _shown += (_target - _shown) * k;
                if (Math.Abs(_target - _shown) < 0.002)
                {
                    _shown = _target;
                }
                if (_sweepTarget >= 0.0)
                {
                    _sweep += (_sweepTarget - _sweep) * k;
                    if (Math.Abs(_sweepTarget - _sweep) < 0.002)
                    {
                        _sweep = _sweepTarget;
                    }
                }
            }

            if (_state == ImageGenerationTileState.Running && motionLevel == ArcMotionLevel.Full)
            {
                _phase = (_phase + dt / ShimmerPeriod) % 1.0;
            }

            if (_sweepTarget >= 1.0 && _sweep >= 0.999)
            {
                EndSweep();
            }
        }

        // 4. Reveal fade when custom generator omits preview
        if (_revealing)
        {
            if (!animates)
            {
                _reveal = 1.0;
                _revealing = false;
            }
            else
            {
                _revealElapsed += dt;
                double p = Math.Clamp(_revealElapsed / RevealDuration, 0.0, 1.0);
                _reveal = Smooth(0.0, 1.0, p);
                if (p >= 1.0)
                {
                    _reveal = 1.0;
                    _revealing = false;
                }
            }
        }

        // 5. Micro-motion: selection ring/badge fade, pill fade, hover 1.02x zoom, press 0.985x scale
        double selTarget = isSelected ? 1.0 : 0.0;
        double pillTarget = IsWorking ? 1.0 : 0.0;
        double hoverTarget = motionLevel == ArcMotionLevel.Full && _state == ImageGenerationTileState.Done && isHovered ? 1.02 : 1.0;
        double pressTarget = motionLevel == ArcMotionLevel.Full && _state == ImageGenerationTileState.Done && isPressed ? 0.985 : 1.0;

        if (motionLevel == ArcMotionLevel.Off)
        {
            _selectAlpha = selTarget;
            _pillAlpha = pillTarget;
            _hoverScale = 1.0;
            _pressScale = 1.0;
        }
        else
        {
            double fadeTau = motionLevel == ArcMotionLevel.Full ? 0.065 : 0.045;
            double fk = 1.0 - Math.Exp(-dt / fadeTau);
            _selectAlpha = Approach(_selectAlpha, selTarget, fk, 0.004);
            _pillAlpha = Approach(_pillAlpha, pillTarget, fk, 0.004);

            if (motionLevel == ArcMotionLevel.Full)
            {
                double hk = 1.0 - Math.Exp(-dt / 0.09);
                double pk = 1.0 - Math.Exp(-dt / 0.055);
                _hoverScale = Approach(_hoverScale, hoverTarget, hk, 0.0004);
                _pressScale = Approach(_pressScale, pressTarget, pk, 0.0004);
            }
            else
            {
                _hoverScale = 1.0;
                _pressScale = 1.0;
            }
        }

        return NeedsFrames(motionLevel, isSelected, isHovered, isPressed);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        ImageGenerationTextCache textCache,
        Rect tileRect,
        float tileOpacity,
        ArcDesignTokens tokens,
        ArcMotionLevel motionLevel,
        bool isSelected,
        bool isFocused,
        ImageGenerationLabels labels)
    {
        if (tileRect.Width <= 0.5f || tileRect.Height <= 0.5f || tileOpacity <= 0.004f)
        {
            return;
        }

        bool pushedOpacity = tileOpacity < 0.996f;
        if (pushedOpacity)
        {
            dc.PushLayer(new LayerOptions(Math.Clamp(tileOpacity, 0f, 1f)));
        }

        dc.Save();
        // Press scale (0.985 in Full motion) around tile center
        if (Math.Abs(_pressScale - 1.0) > 0.0005)
        {
            float cx = tileRect.X + tileRect.Width * 0.5f;
            float cy = tileRect.Y + tileRect.Height * 0.5f;
            float s = (float)_pressScale;
            dc.Transform(Matrix3x2.CreateScale(s, s, new Vector2(cx, cy)));
        }

        float corner = ImageGenerationTokens.TileCornerRadius;
        var frameRr = new RoundRect(tileRect, corner);

        // Clipped artwork + overlay region
        dc.Save();
        dc.ClipRoundRect(in frameRr);

        // Background fill
        dc.FillRect(tileRect, tokens.SurfaceMuted);

        // Artwork with optional 1.02x hover zoom
        dc.Save();
        if (Math.Abs(_hoverScale - 1.0) > 0.0005)
        {
            float cx = tileRect.X + tileRect.Width * 0.5f;
            float cy = tileRect.Y + tileRect.Height * 0.5f;
            float hs = (float)_hoverScale;
            dc.Transform(Matrix3x2.CreateScale(hs, hs, new Vector2(cx, cy)));
        }
        PaintPicture(dc, tileRect, tokens, motionLevel);
        dc.Restore();

        // Failed / Stopped centered status panel
        if (_state is ImageGenerationTileState.Failed or ImageGenerationTileState.Stopped)
        {
            PaintStatusOverlay(dc, textEngine, textCache, tileRect, tokens, labels);
        }

        // Bottom-left progress pill while working (running or upscaling)
        if (_pillAlpha > 0.01)
        {
            PaintProgressPill(dc, textEngine, textCache, tileRect, (float)_pillAlpha);
        }

        dc.Restore(); // End ClipRoundRect

        // Selection ring + top-right check badge
        if (_selectAlpha > 0.01)
        {
            float sa = (float)_selectAlpha;
            Color ringColor = ArcSpecialAiParts.WithAlpha(tokens.Accent, sa);
            var ringRr = new RoundRect(tileRect.Inflate(-1f), MathF.Max(0f, corner - 1f));
            dc.StrokeRoundRect(in ringRr, ringColor, s_selectStroke);

            float badgeSize = ImageGenerationTokens.BadgeSize;
            float bx = tileRect.Right - ImageGenerationTokens.BadgeMargin - badgeSize;
            float by = tileRect.Y + ImageGenerationTokens.BadgeMargin;
            float bcx = bx + badgeSize * 0.5f;
            float bcy = by + badgeSize * 0.5f;
            dc.FillCircle(new Point(bcx, bcy), badgeSize * 0.5f, ringColor);

            // Checkmark glyph inside badge
            var checkPath = textCache.CheckPath;
            dc.Save();
            dc.Translate(bcx - 7f, bcy - 7f);
            dc.StrokePath(checkPath, ArcSpecialAiParts.WithAlpha(tokens.AccentForeground, sa), s_checkStroke);
            dc.Restore();
        }

        // Keyboard focus ring (3 px outside tile, 15 px corner radius)
        if (isFocused)
        {
            var focusRect = tileRect.Inflate(ImageGenerationTokens.TileFocusOutset);
            var focusRr = new RoundRect(focusRect, ImageGenerationTokens.TileFocusCornerRadius);
            dc.StrokeRoundRect(in focusRr, tokens.FocusRing, s_focusStroke);
        }

        dc.Restore(); // End press transform
        if (pushedOpacity)
        {
            dc.PopLayer();
        }
    }

    /// <summary>Retained photo preview. Only the dots and percentage change while the job is running.</summary>
    internal void PaintFilm(DrawingContext dc, Rect rect, ArcDesignTokens tokens, ArcMotionLevel motion, bool thumbnail)
    {
        if (rect.IsEmpty) return;
        dc.Save();
        dc.ClipRoundRect(new RoundRect(rect, thumbnail ? 11f : 12f));
        dc.FillRect(rect, tokens.Surface);
        if (_state == ImageGenerationTileState.Done)
        {
            PaintPicture(dc, rect, tokens, motion);
        }
        else if (Mosaic is not { } mosaic)
        {
            DrawPlaceholderGrid(dc, rect, tokens.BorderSubtle);
        }
        else
        {
            bool running = _state == ImageGenerationTileState.Running;
            double progress = running ? Math.Clamp(_shown, 0, 1) : 0;
            int columns = Math.Max(1, (int)Math.Round(rect.Width / (thumbnail ? 4 : 8)));
            int rows = Math.Max(1, (int)Math.Round(rect.Height / (thumbnail ? 4 : 8)));
            float dx = rect.Width / columns;
            float dy = rect.Height / rows;
            var level = mosaic.Levels[thumbnail ? 1 : 4];
            level.BuildColorTable();
            var colors = level.ColorTable!;
            float alpha = running ? (float)Smooth(0, .55, progress) : .16f;
            float blend = (float)Smooth(.68, .99, progress);
            for (int y = 0; y < rows; y++)
            {
                float v = (y + .5f) / rows;
                int sy = Math.Min(level.Rows - 1, (int)(v * level.Rows));
                for (int x = 0; x < columns; x++)
                {
                    float u = (x + .5f) / columns;
                    int sx = Math.Min(level.Columns - 1, (int)(u * level.Columns));
                    var color = colors[sy * level.Columns + sx];
                    float pulse = 0;
                    if (running && motion == ArcMotionLevel.Full)
                    {
                        double d = Math.Abs((u + v) * .5 - _phase * 1.5 + .25);
                        pulse = (float)(1 - Smooth(.01, .23, d));
                    }
                    float radius = Math.Min(dx, dy) * (.32f + .10f * alpha + .28f * blend - .13f * pulse);
                    dc.FillCircle(new Point(rect.X + (x + .5f) * dx, rect.Y + (y + .5f) * dy), radius,
                        ArcSpecialAiParts.WithAlpha(color, (.12f + .88f * alpha) * (1 - .5f * pulse)));
                }
            }
            if (blend > 0 && ActiveBitmap is { IsDisposed: false } source) DrawCover(dc, source, rect, blend);
        }
        dc.Restore();
    }

    private void PaintPicture(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        double progress = _state == ImageGenerationTileState.Done ? 1.0 : Math.Clamp(_shown, 0.0, 1.0);
        double sweep = motionLevel == ArcMotionLevel.Full ? _sweep : -1.0;
        double shimmerPhase = _state == ImageGenerationTileState.Running && motionLevel == ArcMotionLevel.Full ? _phase : -1.0;

        var mosaic = Mosaic;
        var image = ActiveBitmap;
        var (stage, local) = ImageGenerationMosaic.Phase(progress);

        if (image is { IsDisposed: false } && (mosaic is null || progress >= 1.0))
        {
            if (_reveal < 0.999)
            {
                DrawPlaceholderGrid(dc, bounds, tokens.BorderSubtle);
                DrawCover(dc, image, bounds, (float)Math.Clamp(_reveal, 0.0, 1.0));
            }
            else if (sweep >= 0.0 && sweep < 1.0 && mosaic is not null)
            {
                DrawSweep(dc, image, mosaic, bounds, sweep);
            }
            else
            {
                DrawCover(dc, image, bounds, 1f);
            }
            return;
        }

        if (mosaic is null)
        {
            DrawPlaceholderGrid(dc, bounds, tokens.BorderSubtle);
            if (shimmerPhase >= 0.0)
            {
                DrawShimmer(dc, bounds, ImageGenerationMosaic.CoarseColumns, ImageGenerationMosaic.CoarseRows(Aspect), shimmerPhase, 1.0);
            }
            return;
        }

        DrawMosaic(dc, mosaic, image, bounds, stage, local);

        if (shimmerPhase >= 0.0)
        {
            var level = mosaic.Levels[Math.Min(stage, ImageGenerationMosaic.LevelCount - 1)];
            double strength = 1.0 - Smooth(0.55, 1.0, progress);
            if (strength > 0.01)
            {
                DrawShimmer(dc, bounds, level.Columns, level.Rows, shimmerPhase, strength);
            }
        }
    }

    private static void DrawMosaic(
        DrawingContext dc,
        ImageGenerationMosaic mosaic,
        Bitmap? image,
        Rect bounds,
        int stage,
        double local)
    {
        if (stage == 0)
        {
            var coarse = mosaic.Levels[0];
            coarse.BuildColorTable();
            Color[] colors = coarse.ColorTable!;
            int count = colors.Length;
            float cellW = bounds.Width / coarse.Columns;
            float cellH = bounds.Height / coarse.Rows;
            for (int i = 0; i < count; i++)
            {
                double appear = (double)mosaic.CoarseRank[i] / count * 0.75;
                double alpha = Math.Clamp((local - appear) / 0.25, 0.0, 1.0);
                if (alpha <= 0.004)
                {
                    continue;
                }
                int col = i % coarse.Columns;
                int row = i / coarse.Columns;
                var cell = new Rect(
                    bounds.X + MathF.Floor(col * cellW),
                    bounds.Y + MathF.Floor(row * cellH),
                    MathF.Ceiling(cellW) + 1f,
                    MathF.Ceiling(cellH) + 1f);
                Color c = alpha >= 0.996 ? colors[i] : ArcSpecialAiParts.WithAlpha(colors[i], (float)alpha);
                dc.FillRect(cell, c);
            }
            return;
        }

        DrawLevel(dc, mosaic.Levels[stage - 1], bounds, smooth: false, opacity: 1f);
        if (stage < ImageGenerationMosaic.LevelCount)
        {
            float alpha = (float)Smooth(0.0, 0.55, local);
            if (alpha > 0.004f)
            {
                DrawLevel(dc, mosaic.Levels[stage], bounds, smooth: false, opacity: alpha);
            }
        }
        else if (image is { IsDisposed: false })
        {
            float alpha = (float)Smooth(0.0, 0.85, local);
            if (alpha > 0.004f)
            {
                DrawCover(dc, image, bounds, alpha);
            }
        }
    }

    private static void DrawLevel(DrawingContext dc, ImageGenerationMosaicLevel level, Rect bounds, bool smooth, float opacity)
    {
        if (level.Bitmap is { IsDisposed: false } bmp)
        {
            dc.DrawImage(
                bmp,
                new Rect(0f, 0f, level.Columns, level.Rows),
                bounds,
                smooth ? ImageSampling.Linear : ImageSampling.Nearest,
                opacity);
        }
    }

    private void DrawPlaceholderGrid(DrawingContext dc, Rect bounds, Color lineColor)
    {
        if (lineColor.IsTransparent)
        {
            return;
        }
        int cols = ImageGenerationMosaic.CoarseColumns;
        int rows = ImageGenerationMosaic.CoarseRows(Aspect);
        for (int col = 1; col < cols; col++)
        {
            float x = bounds.X + MathF.Round(bounds.Width * col / cols);
            dc.FillRect(new Rect(x, bounds.Y, 1f, bounds.Height), lineColor);
        }
        for (int row = 1; row < rows; row++)
        {
            float y = bounds.Y + MathF.Round(bounds.Height * row / rows);
            dc.FillRect(new Rect(bounds.X, y, bounds.Width, 1f), lineColor);
        }
    }

    private static void DrawShimmer(DrawingContext dc, Rect bounds, int cols, int rows, double phase, double strength)
    {
        double center = -ShimmerWidth + phase * (1.0 + 2.0 * ShimmerWidth);
        float cellW = bounds.Width / cols;
        float cellH = bounds.Height / rows;
        int maxIdx = s_shimmerColors.Length - 1;
        for (int row = 0; row < rows; row++)
        {
            double v = (row + 0.5) / rows;
            int first = Math.Max(0, (int)Math.Floor(((center - ShimmerWidth) * 2.0 - v) * cols));
            int last = Math.Min(cols - 1, (int)Math.Ceiling(((center + ShimmerWidth) * 2.0 - v) * cols));
            for (int col = first; col <= last; col++)
            {
                double u = (col + 0.5) / cols;
                double distance = Math.Abs((u + v) * 0.5 - center) / ShimmerWidth;
                if (distance >= 1.0)
                {
                    continue;
                }
                double falloff = 1.0 - distance;
                double alpha = ShimmerStrength * strength * falloff * falloff;
                int step = (int)Math.Round(alpha / ShimmerStrength * maxIdx);
                if (step <= 0)
                {
                    continue;
                }
                dc.FillRect(
                    new Rect(
                        bounds.X + MathF.Floor(col * cellW),
                        bounds.Y + MathF.Floor(row * cellH),
                        MathF.Ceiling(cellW) + 1f,
                        MathF.Ceiling(cellH) + 1f),
                    s_shimmerColors[Math.Min(step, maxIdx)]);
            }
        }
    }

    private void DrawSweep(DrawingContext dc, Bitmap image, ImageGenerationMosaic mosaic, Rect bounds, double sweep)
    {
        float band = MathF.Max(14f, bounds.Width * 0.07f);
        float x = -band + (float)Math.Clamp(sweep, 0.0, 1.0) * (bounds.Width + 2f * band);
        float left = Math.Clamp(x - band * 0.5f, 0f, bounds.Width);
        float right = Math.Clamp(x + band * 0.5f, 0f, bounds.Width);
        var finest = mosaic.Levels[ImageGenerationMosaic.LevelCount - 1];

        if (left > 0.5f)
        {
            dc.Save();
            dc.ClipRect(new Rect(bounds.X, bounds.Y, left, bounds.Height));
            DrawCover(dc, SweepBitmap is { IsDisposed: false } sw ? sw : image, bounds, 1f);
            dc.Restore();
        }
        if (right > left + 0.5f)
        {
            dc.Save();
            dc.ClipRect(new Rect(bounds.X + left, bounds.Y, right - left, bounds.Height));
            DrawLevel(dc, finest, bounds, smooth: false, opacity: 1f);
            dc.FillRect(bounds, s_shimmerColors[3]);
            dc.Restore();
        }
        if (right < bounds.Width - 0.5f)
        {
            dc.Save();
            dc.ClipRect(new Rect(bounds.X + right, bounds.Y, bounds.Width - right, bounds.Height));
            DrawLevel(dc, finest, bounds, smooth: true, opacity: 1f);
            dc.Restore();
        }
    }

    private static void DrawCover(DrawingContext dc, Bitmap image, Rect bounds, float opacity)
    {
        if (image.Width <= 0 || image.Height <= 0 || bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return;
        }
        float srcW = image.Width;
        float srcH = srcW * bounds.Height / bounds.Width;
        if (srcH > image.Height)
        {
            srcH = image.Height;
            srcW = srcH * bounds.Width / bounds.Height;
        }
        var source = new Rect((image.Width - srcW) * 0.5f, (image.Height - srcH) * 0.5f, srcW, srcH);
        dc.DrawImage(image, source, bounds, ImageSampling.Linear, opacity);
    }

    private void PaintProgressPill(
        DrawingContext dc,
        TextEngine textEngine,
        ImageGenerationTextCache textCache,
        Rect tileRect,
        float alpha)
    {
        int pct = Math.Clamp((int)Math.Floor(_shown * 100.0), 0, 100);
        TextLayout pctLayout = textCache.GetPercentLayout(textEngine, pct);
        float pillW = ImageGenerationTokens.PillPadLeft
            + ImageGenerationTokens.RingSize
            + ImageGenerationTokens.PillGap
            + MathF.Ceiling(pctLayout.Width)
            + ImageGenerationTokens.PillPadRight;
        float pillH = MathF.Max(ImageGenerationTokens.RingSize, pctLayout.Height)
            + ImageGenerationTokens.PillPadTop + ImageGenerationTokens.PillPadBottom;

        var pillRect = new Rect(
            tileRect.X + ImageGenerationTokens.PillMargin,
            tileRect.Bottom - ImageGenerationTokens.PillMargin - pillH,
            pillW,
            pillH);
        var pillRr = new RoundRect(pillRect, pillH * 0.5f);
        dc.FillRoundRect(in pillRr, ArcSpecialAiParts.WithAlpha(ImageGenerationTokens.ScrimColor, ImageGenerationTokens.ScrimColor.A * alpha));

        // 14px circular progress ring
        float r = (ImageGenerationTokens.RingSize - ImageGenerationTokens.RingThickness) * 0.5f;
        float rcx = pillRect.X + ImageGenerationTokens.PillPadLeft + ImageGenerationTokens.RingSize * 0.5f;
        float rcy = pillRect.Y + pillH * 0.5f;
        ArcSpecialAiParts.StrokeCircle(
            dc,
            rcx,
            rcy,
            r,
            ArcSpecialAiParts.WithAlpha(ImageGenerationTokens.ScrimTrack, ImageGenerationTokens.ScrimTrack.A * alpha),
            s_ringStroke);

        float arcFrac = (float)Math.Clamp(_shown, 0.0, 1.0);
        if (arcFrac > 0.005f)
        {
            VectorPath arcPath = BuildArcPath(rcx, rcy, r, -MathF.PI * 0.5f, arcFrac * MathF.Tau);
            dc.StrokePath(arcPath, ArcSpecialAiParts.WithAlpha(ImageGenerationTokens.ScrimForeground, alpha), s_ringStroke);
        }

        // Percentage text
        float tx = pillRect.X + ImageGenerationTokens.PillPadLeft + ImageGenerationTokens.RingSize + ImageGenerationTokens.PillGap;
        float ty = pillRect.Y + (pillH - pctLayout.Height) * 0.5f;
        pctLayout.Paint(dc, new Point(tx, ty), new Paint(ArcSpecialAiParts.WithAlpha(ImageGenerationTokens.ScrimForeground, alpha)));
    }

    private void PaintStatusOverlay(
        DrawingContext dc,
        TextEngine textEngine,
        ImageGenerationTextCache textCache,
        Rect tileRect,
        ArcDesignTokens tokens,
        ImageGenerationLabels labels)
    {
        bool failed = _state == ImageGenerationTileState.Failed;
        string statusWord = failed ? labels.Failed : labels.Stopped;
        string retryWord = labels.Retry;
        TextLayout statusLayout = textCache.GetStatusLayout(textEngine, statusWord, FontWeight.Medium);
        TextLayout retryLayout = textCache.GetStatusLayout(textEngine, retryWord, FontWeight.Normal);

        float glyphSize = ImageGenerationTokens.StatusGlyphSize;
        float totalH = glyphSize + 4f + statusLayout.Height + 2f + retryLayout.Height;
        float startY = tileRect.Y + (tileRect.Height - totalH) * 0.5f;
        float cx = tileRect.X + tileRect.Width * 0.5f;

        Color glyphColor = failed ? tokens.Danger : tokens.TextSecondary;
        dc.Save();
        dc.Translate(cx - glyphSize * 0.5f, startY);
        if (failed)
        {
            dc.StrokePath(textCache.AlertPath, glyphColor, s_statusStroke);
        }
        else
        {
            dc.StrokePath(textCache.StopSquarePath, glyphColor, s_statusStroke);
        }
        dc.Restore();

        float sy = startY + glyphSize + 4f;
        statusLayout.Paint(dc, new Point(cx - statusLayout.Width * 0.5f, sy), new Paint(tokens.Foreground));
        retryLayout.Paint(dc, new Point(cx - retryLayout.Width * 0.5f, sy + statusLayout.Height + 2f), new Paint(tokens.TextMuted));
    }

    private static VectorPath BuildArcPath(float cx, float cy, float r, float startAngle, float sweepAngle)
    {
        int segments = Math.Clamp((int)MathF.Ceiling(MathF.Abs(sweepAngle) / (MathF.PI / 10f)), 4, 24);
        var pb = new PathBuilder();
        for (int i = 0; i <= segments; i++)
        {
            float a = startAngle + sweepAngle * (i / (float)segments);
            float x = cx + MathF.Cos(a) * r;
            float y = cy + MathF.Sin(a) * r;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }

    public static double Smooth(double edge0, double edge1, double x)
    {
        double t = Math.Clamp((x - edge0) / (edge1 - edge0), 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }

    private static double Approach(double current, double target, double factor, double snap)
    {
        double next = current + (target - current) * factor;
        return Math.Abs(target - next) <= snap ? target : next;
    }

    private static string[] BuildPercents()
    {
        var arr = new string[101];
        for (int i = 0; i <= 100; i++)
        {
            arr[i] = i + "%";
        }
        return arr;
    }

    private static Color[] BuildShimmerColors()
    {
        var arr = new Color[16];
        for (int i = 0; i < arr.Length; i++)
        {
            float alpha = (float)(ShimmerStrength * i / (arr.Length - 1));
            arr[i] = new Color(1f, 1f, 1f, alpha);
        }
        return arr;
    }

    internal static string[] UiFonts => s_uiFonts;
    internal static string[] PercentStrings => s_percentStrings;
}

/// <summary>Shared cached <see cref="TextLayout"/>s and glyph <see cref="VectorPath"/>s for the grid surface.</summary>
internal sealed class ImageGenerationTextCache
{
    private TextEngine? _engine;
    private readonly TextLayout?[] _percents = new TextLayout?[101];
    private readonly Dictionary<(string Text, FontWeight Weight), TextLayout> _status = new(16);

    public VectorPath CheckPath { get; } = BuildCheckPath();
    public VectorPath AlertPath { get; } = BuildAlertPath();
    public VectorPath StopSquarePath { get; } = BuildStopSquarePath();

    public TextLayout GetPercentLayout(TextEngine engine, int percent)
    {
        EnsureEngine(engine);
        int idx = Math.Clamp(percent, 0, 100);
        if (_percents[idx] is { } cached)
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = ImageGenerationTileEngine.UiFonts,
            FontSize = ImageGenerationTokens.PercentFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.White,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Start,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(ImageGenerationTileEngine.PercentStrings[idx], para, float.PositiveInfinity);
        _percents[idx] = layout;
        return layout;
    }

    public TextLayout GetStatusLayout(TextEngine engine, string text, FontWeight weight)
    {
        EnsureEngine(engine);
        var key = (text, weight);
        if (_status.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_status.Count > 32)
        {
            _status.Clear();
        }
        var style = new TextStyle
        {
            FontFamilies = ImageGenerationTileEngine.UiFonts,
            FontSize = ImageGenerationTokens.StatusFontSize,
            FontWeight = weight,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Center,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        _status[key] = layout;
        return layout;
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            Array.Clear(_percents);
            _status.Clear();
        }
    }

    private static VectorPath BuildCheckPath()
    {
        // 14x14 coordinate box check mark
        var pb = new PathBuilder();
        pb.MoveTo(3.2f, 7.2f);
        pb.LineTo(5.9f, 9.9f);
        pb.LineTo(11.0f, 4.4f);
        return pb.ToPath();
    }

    private static VectorPath BuildAlertPath()
    {
        // 18x18 coordinate box circle-alert glyph
        var pb = new PathBuilder();
        const float cx = 9f;
        const float cy = 9f;
        const float r = 7.5f;
        const int segs = 24;
        for (int i = 0; i <= segs; i++)
        {
            float a = i / (float)segs * MathF.Tau;
            float x = cx + MathF.Cos(a) * r;
            float y = cy + MathF.Sin(a) * r;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        pb.Close();
        pb.MoveTo(9f, 5.4f);
        pb.LineTo(9f, 9.6f);
        pb.MoveTo(9f, 12.2f);
        pb.LineTo(9.05f, 12.2f);
        return pb.ToPath();
    }

    private static VectorPath BuildStopSquarePath()
    {
        // 18x18 coordinate box rounded square
        var pb = new PathBuilder();
        pb.MoveTo(4f, 4f);
        pb.LineTo(14f, 4f);
        pb.LineTo(14f, 14f);
        pb.LineTo(4f, 14f);
        pb.Close();
        return pb.ToPath();
    }
}

/// <summary>
/// Retained 2 × 2 grid engine managing shape spring (0.30 s), bounce-free expand/collapse spring (0.24 s),
/// layout capping (<see cref="ImageGenerationTokens.GridMaxHeight"/> = 420 px), tile hit-testing, and painting.
/// Mirrors official <c>TKCode.Arc.ImageGenerationGrid</c> 1:1.
/// </summary>
internal sealed class ImageGenerationGridEngine
{
    /// <summary>Expand/collapse spring: 240 ms visual duration, zero bounce.</summary>
    public static readonly SpringSpec ExpandSpring = SpringSpec.FromVisual(0.24, 0.0);

    /// <summary>Aspect-ratio shape change spring: 300 ms visual duration, zero bounce.</summary>
    public static readonly SpringSpec ShapeSpring = SpringSpec.FromVisual(0.30, 0.0);

    private static readonly double s_expandSettle = ExpandSpring.EstimateSettle(0.005, 0.02).TotalSeconds;
    private static readonly double s_shapeSettle = ShapeSpring.EstimateSettle(0.005, 0.02).TotalSeconds;

    private readonly ImageGenerationTileEngine[] _tiles;
    private readonly ImageGenerationTextCache _textCache = new();
    private readonly Rect[] _lastTileRects = new Rect[ImageGeneration.BatchSize];

    // Shape spring
    private double _ratio = 1.0;
    private double _ratioTarget = 1.0;
    private double _ratioOffset;
    private double _ratioVelocity;
    private double _ratioElapsed;
    private bool _ratioSpringing;

    // Expand spring
    private int _expanded = -1;
    private double _expand;
    private double _expandTarget;
    private double _expandOffset;
    private double _expandVelocity;
    private double _expandElapsed;
    private bool _expandSpringing;

    public ImageGenerationGridEngine()
    {
        _tiles = new ImageGenerationTileEngine[ImageGeneration.BatchSize];
        for (int i = 0; i < _tiles.Length; i++)
        {
            _tiles[i] = new ImageGenerationTileEngine(i);
        }
    }

    public IReadOnlyList<ImageGenerationTileEngine> Tiles => _tiles;
    public double Ratio => _ratio;
    public int ExpandedIndex => _expanded;
    public double ExpandProgress => _expand;
    public Rect GridRect { get; private set; }
    public int HoveredTile { get; set; } = -1;
    public int PressedTile { get; set; } = -1;
    public int FocusedTile { get; set; } = -1;

    /// <summary>Exact 1:1 port of official <c>ImageGenerationGrid.GridSize</c>.</summary>
    public static Size GridSize(double width, double ratio, double gap = ImageGenerationTokens.GridGap, double maxHeight = ImageGenerationTokens.GridMaxHeight)
    {
        width = Math.Max(0.0, width);
        ratio = double.IsFinite(ratio) && ratio > 0.0 ? ratio : 1.0;
        double tileWidth = Math.Max(0.0, (width - gap) / 2.0);
        double tileHeight = tileWidth * ratio;
        double height = tileHeight * 2.0 + gap;
        if (height > maxHeight && maxHeight > gap)
        {
            tileHeight = (maxHeight - gap) / 2.0;
            tileWidth = tileHeight / ratio;
            return new Size((float)(tileWidth * 2.0 + gap), (float)maxHeight);
        }
        return new Size((float)width, (float)height);
    }

    public void SetRatio(double ratio, bool animate, ArcMotionLevel motionLevel)
    {
        ratio = double.IsFinite(ratio) && ratio > 0.0 ? ratio : 1.0;
        if (!animate || motionLevel != ArcMotionLevel.Full)
        {
            _ratio = ratio;
            _ratioTarget = ratio;
            _ratioOffset = 0.0;
            _ratioVelocity = 0.0;
            _ratioSpringing = false;
            return;
        }
        if (Math.Abs(_ratioTarget - ratio) <= 1e-6 && Math.Abs(_ratio - ratio) <= 1e-6)
        {
            return;
        }
        double currentVal = _ratio;
        double currentVel = 0.0;
        if (_ratioSpringing)
        {
            var (x, v) = SpringSolver.Evaluate(ShapeSpring, _ratioOffset, _ratioVelocity, _ratioElapsed);
            currentVal = _ratioTarget + x;
            currentVel = v;
        }
        _ratioTarget = ratio;
        _ratioOffset = currentVal - ratio;
        _ratioVelocity = currentVel;
        _ratioElapsed = 0.0;
        _ratioSpringing = Math.Abs(_ratioOffset) > 1e-4;
        if (!_ratioSpringing)
        {
            _ratio = ratio;
        }
    }

    public void Expand(int index, ArcMotionLevel motionLevel)
    {
        if (index < 0 || index >= _tiles.Length)
        {
            return;
        }
        if (_expanded != index && _expanded >= 0)
        {
            SettleCollapse();
        }
        _expanded = index;
        StartExpandSpring(1.0, motionLevel);
    }

    public void Collapse(ArcMotionLevel motionLevel)
    {
        if (_expanded < 0)
        {
            return;
        }
        StartExpandSpring(0.0, motionLevel);
    }

    private void StartExpandSpring(double target, ArcMotionLevel motionLevel)
    {
        if (motionLevel != ArcMotionLevel.Full)
        {
            _expand = target;
            _expandTarget = target;
            _expandOffset = 0.0;
            _expandVelocity = 0.0;
            _expandSpringing = false;
            if (target <= 0.0)
            {
                SettleCollapse();
            }
            return;
        }
        double currentVal = _expand;
        double currentVel = 0.0;
        if (_expandSpringing)
        {
            var (x, v) = SpringSolver.Evaluate(ExpandSpring, _expandOffset, _expandVelocity, _expandElapsed);
            currentVal = _expandTarget + x;
            currentVel = v;
        }
        _expandTarget = target;
        _expandOffset = currentVal - target;
        _expandVelocity = currentVel;
        _expandElapsed = 0.0;
        _expandSpringing = Math.Abs(_expandOffset) > 1e-4;
        if (!_expandSpringing)
        {
            _expand = target;
            if (target <= 0.0)
            {
                SettleCollapse();
            }
        }
    }

    private void SettleCollapse()
    {
        _expand = 0.0;
        _expandTarget = 0.0;
        _expandOffset = 0.0;
        _expandVelocity = 0.0;
        _expandSpringing = false;
        _expanded = -1;
    }

    public bool NeedsFrames(ArcMotionLevel motionLevel, int selectedIndex)
    {
        if (_ratioSpringing || _expandSpringing)
        {
            return true;
        }
        for (int i = 0; i < _tiles.Length; i++)
        {
            if (_tiles[i].NeedsFrames(motionLevel, i == selectedIndex, i == HoveredTile, i == PressedTile))
            {
                return true;
            }
        }
        return false;
    }

    public bool Advance(
        double dt,
        ArcMotionLevel motionLevel,
        int selectedIndex,
        out bool layoutChanged,
        out int finishedTileMask,
        out int upscaledTileIndex,
        out ImageGenerationImage? upscaledImage)
    {
        layoutChanged = false;
        finishedTileMask = 0;
        upscaledTileIndex = -1;
        upscaledImage = null;

        if (_ratioSpringing)
        {
            double prev = _ratio;
            _ratioElapsed += dt;
            if (_ratioElapsed >= s_shapeSettle || motionLevel != ArcMotionLevel.Full)
            {
                _ratio = _ratioTarget;
                _ratioSpringing = false;
                _ratioOffset = 0.0;
                _ratioVelocity = 0.0;
            }
            else
            {
                var (x, _) = SpringSolver.Evaluate(ShapeSpring, _ratioOffset, _ratioVelocity, _ratioElapsed);
                _ratio = Math.Max(0.2, _ratioTarget + x);
            }
            if (Math.Abs(_ratio - prev) > 0.0005)
            {
                layoutChanged = true;
            }
        }

        if (_expandSpringing)
        {
            _expandElapsed += dt;
            if (_expandElapsed >= s_expandSettle || motionLevel != ArcMotionLevel.Full)
            {
                _expand = _expandTarget;
                _expandSpringing = false;
                _expandOffset = 0.0;
                _expandVelocity = 0.0;
                if (_expandTarget <= 0.0)
                {
                    SettleCollapse();
                }
            }
            else
            {
                var (x, _) = SpringSolver.Evaluate(ExpandSpring, _expandOffset, _expandVelocity, _expandElapsed);
                _expand = Math.Clamp(_expandTarget + x, 0.0, 1.0);
            }
        }

        bool any = _ratioSpringing || _expandSpringing;
        for (int i = 0; i < _tiles.Length; i++)
        {
            bool needs = _tiles[i].Advance(
                dt,
                motionLevel,
                isSelected: i == selectedIndex,
                isHovered: i == HoveredTile,
                isPressed: i == PressedTile,
                out bool finished,
                out ImageGenerationImage? upscaled);
            if (finished)
            {
                finishedTileMask |= 1 << i;
            }
            if (upscaled is not null)
            {
                upscaledTileIndex = i;
                upscaledImage = upscaled;
            }
            any |= needs;
        }
        return any;
    }

    public int HitTestTile(Point local)
    {
        if (_expanded >= 0 && _expand > 0.1)
        {
            return _lastTileRects[_expanded].Contains(local) ? _expanded : -1;
        }
        for (int i = 0; i < _lastTileRects.Length; i++)
        {
            if (_lastTileRects[i].Contains(local))
            {
                return i;
            }
        }
        return -1;
    }

    public Rect GetTileRect(int index) => (uint)index < (uint)_lastTileRects.Length ? _lastTileRects[index] : Rect.Empty;

    public void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        Rect contentBox,
        ArcDesignTokens tokens,
        ArcMotionLevel motionLevel,
        int selectedIndex,
        bool gridFocused,
        ImageGenerationLabels labels)
    {
        if (contentBox.Width <= 0f || contentBox.Height <= 0f)
        {
            return;
        }

        const float gap = ImageGenerationTokens.GridGap;
        Size size = GridSize(contentBox.Width, _ratio, gap, ImageGenerationTokens.GridMaxHeight);
        var grid = new Rect(
            contentBox.X + (contentBox.Width - size.Width) * 0.5f,
            contentBox.Y,
            size.Width,
            size.Height);
        GridRect = grid;

        float tileW = MathF.Max(0f, (size.Width - gap) * 0.5f);
        float tileH = MathF.Max(0f, (size.Height - gap) * 0.5f);
        float expandT = (float)_expand;

        for (int i = 0; i < _tiles.Length; i++)
        {
            var cell = new Rect(
                grid.X + (i % 2) * (tileW + gap),
                grid.Y + (i / 2) * (tileH + gap),
                tileW,
                tileH);
            if (i == _expanded)
            {
                cell = new Rect(
                    cell.X + (grid.X - cell.X) * expandT,
                    cell.Y + (grid.Y - cell.Y) * expandT,
                    cell.Width + (grid.Width - cell.Width) * expandT,
                    cell.Height + (grid.Height - cell.Height) * expandT);
            }
            _lastTileRects[i] = cell;
        }

        // Draw non-expanded tiles first
        for (int i = 0; i < _tiles.Length; i++)
        {
            if (i == _expanded)
            {
                continue;
            }
            float opacity = _expanded >= 0 ? Math.Clamp(1f - expandT, 0f, 1f) : 1f;
            _tiles[i].Paint(
                dc,
                textEngine,
                _textCache,
                _lastTileRects[i],
                opacity,
                tokens,
                motionLevel,
                isSelected: i == selectedIndex,
                isFocused: gridFocused && i == FocusedTile,
                labels);
        }

        // Draw expanded tile on top (ZIndex = 1)
        if (_expanded >= 0 && _expanded < _tiles.Length)
        {
            _tiles[_expanded].Paint(
                dc,
                textEngine,
                _textCache,
                _lastTileRects[_expanded],
                1f,
                tokens,
                motionLevel,
                isSelected: _expanded == selectedIndex,
                isFocused: gridFocused && _expanded == FocusedTile,
                labels);
        }
    }
}

/// <summary>
/// Crossfading footer status label engine (100 ms out, 160 ms in + 2 px rise), matching official
/// <c>ArcContentSwap Mode="Label"</c> with zero DOM rebuilds.
/// </summary>
internal sealed class ImageGenerationStatusEngine
{
    private const double ExitDuration = 0.10;
    private const double EnterDuration = 0.16;
    private const double ReducedDuration = 0.12;
    private const float RisePx = 2f;

    private string _current = string.Empty;
    private string? _exiting;
    private double _elapsed = 1.0;
    private bool _animating;
    private TextEngine? _engine;
    private readonly Dictionary<(string Text, int MaxW), TextLayout> _cache = new(16);

    public string CurrentText => _current;
    public bool IsAnimating => _animating;

    public bool SetText(string text, ArcMotionLevel motionLevel)
    {
        if (string.Equals(_current, text, StringComparison.Ordinal))
        {
            return false;
        }
        if (motionLevel == ArcMotionLevel.Off || string.IsNullOrEmpty(_current))
        {
            _current = text;
            _exiting = null;
            _animating = false;
            _elapsed = 1.0;
            return true;
        }
        _exiting = _current;
        _current = text;
        _elapsed = 0.0;
        _animating = true;
        return true;
    }

    public bool Advance(double dt, ArcMotionLevel motionLevel)
    {
        if (!_animating)
        {
            return false;
        }
        if (motionLevel == ArcMotionLevel.Off)
        {
            _exiting = null;
            _animating = false;
            return false;
        }
        _elapsed += dt;
        double limit = motionLevel == ArcMotionLevel.Full ? EnterDuration : ReducedDuration;
        if (_elapsed >= (motionLevel == ArcMotionLevel.Full ? ExitDuration : ReducedDuration))
        {
            _exiting = null;
        }
        if (_elapsed >= limit)
        {
            _animating = false;
            _exiting = null;
            return false;
        }
        return true;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect box, Color color, ArcMotionLevel motionLevel)
    {
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }
        dc.Save();
        dc.ClipRect(new Rect(box.X, box.Y - 3f, box.Width, box.Height + 6f));

        if (!string.IsNullOrEmpty(_exiting) && _animating)
        {
            double exitDur = motionLevel == ArcMotionLevel.Full ? ExitDuration : ReducedDuration;
            double p = Math.Clamp(_elapsed / exitDur, 0.0, 1.0);
            float alpha = (float)(1.0 - EaseOut(p));
            if (alpha > 0.01f)
            {
                TextLayout layout = GetLayout(engine, _exiting, box.Width);
                float y = box.Y + (box.Height - layout.Height) * 0.5f;
                layout.Paint(dc, new Point(box.X, y), new Paint(ArcSpecialAiParts.WithAlpha(color, color.A * alpha)));
            }
        }

        if (!string.IsNullOrEmpty(_current))
        {
            float alpha = 1f;
            float rise = 0f;
            if (_animating && motionLevel != ArcMotionLevel.Off)
            {
                double enterDur = motionLevel == ArcMotionLevel.Full ? EnterDuration : ReducedDuration;
                double p = Math.Clamp(_elapsed / enterDur, 0.0, 1.0);
                double eased = EaseOut(p);
                alpha = (float)eased;
                if (motionLevel == ArcMotionLevel.Full)
                {
                    rise = RisePx * (float)(1.0 - eased);
                }
            }
            if (alpha > 0.01f)
            {
                TextLayout layout = GetLayout(engine, _current, box.Width);
                float y = box.Y + (box.Height - layout.Height) * 0.5f + rise;
                layout.Paint(dc, new Point(box.X, y), new Paint(ArcSpecialAiParts.WithAlpha(color, color.A * alpha)));
            }
        }

        dc.Restore();
    }

    private TextLayout GetLayout(TextEngine engine, string text, float maxWidth)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _cache.Clear();
        }
        if (_cache.Count > 32)
        {
            _cache.Clear();
        }
        int bucketW = Math.Max(40, (int)MathF.Floor(maxWidth / 4f) * 4);
        var key = (text, bucketW);
        if (_cache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = ImageGenerationTileEngine.UiFonts,
            FontSize = ImageGenerationTokens.FooterFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Start,
            MaxLines = 1,
            Ellipsis = "\u2026",
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, bucketW);
        _cache[key] = layout;
        return layout;
    }

    private static double EaseOut(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }
}
