using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Computed visual tokens for <see cref="SpoilerDust"/> mirroring <c>TKCode.Arc.SpoilerDustToken</c> 1:1.
/// </summary>
internal readonly struct SpoilerDustVisualTokens
{
    public readonly Color TextMaskTint;
    public readonly Color TextFocusedMaskTint;
    public readonly Color MediaMaskTint;
    public readonly Color MediaFocusedMaskTint;
    public readonly Color MediaVeilBorder;
    public readonly Color MediaParticleColor;
    public readonly Color HintBackground;
    public readonly Color HintBorder;
    public readonly Color HintForeground;
    public readonly Color MediaHintBackground;
    public readonly Color MediaHintBorder;
    public readonly Color MediaHintForeground;
    public readonly float HintFontSize;

    private SpoilerDustVisualTokens(ArcDesignTokens tokens)
    {
        bool dark = tokens.IsDark;
        TextMaskTint = Oklch.WithAlpha(tokens.Foreground, dark ? 0.11 : 0.065);
        TextFocusedMaskTint = Oklch.WithAlpha(tokens.Foreground, dark ? 0.19 : 0.13);
        MediaMaskTint = dark
            ? Oklch.WithAlpha(Oklch.MixOklab(tokens.Background, tokens.SurfaceMuted, 0.35), 0.50)
            : Oklch.WithAlpha(Oklch.MixOklab(tokens.Foreground, tokens.Background, 0.25), 0.38);
        MediaFocusedMaskTint = dark
            ? Oklch.WithAlpha(tokens.Background, 0.62)
            : Oklch.WithAlpha(Oklch.MixOklab(tokens.Foreground, tokens.Background, 0.18), 0.48);
        MediaVeilBorder = Oklch.WithAlpha(Color.White, dark ? 0.14 : 0.22);
        MediaParticleColor = dark
            ? Color.FromRgb(0xF5, 0xF5, 0xF5)
            : Color.White;
        HintBackground = Oklch.WithAlpha(tokens.Background, dark ? 0.84 : 0.92);
        HintBorder = Oklch.WithAlpha(tokens.BorderStrong, dark ? 0.48 : 0.38);
        HintForeground = tokens.Foreground;
        MediaHintBackground = Oklch.WithAlpha(Color.FromRgb(0x0D, 0x13, 0x1C), dark ? 0.84 : 0.78);
        MediaHintBorder = Oklch.WithAlpha(Color.White, dark ? 0.24 : 0.28);
        MediaHintForeground = Color.White;
        HintFontSize = 12f;
    }

    public static SpoilerDustVisualTokens From(ArcDesignTokens tokens) => new(tokens);
}

/// <summary>
/// Zero-allocation per-frame vector painter for <see cref="SpoilerDust"/>'s veil, radial reveal/hide aperture,
/// 3-tone x 8-alpha-bucket shimmering dust grains, and optional frosted hint pill.
/// </summary>
internal sealed class SpoilerDustRenderer
{
    /// <summary>Unclipped bleed margin around the spoiler box so bursting grains can scatter past rounded corners.</summary>
    public const float SurfaceBleed = 48f;

    private const int AlphaBuckets = 8;
    private const int ToneCount = 3;
    private const float HintPadX = 8f;
    private const float HintPadY = 3f;

    private static readonly string[] s_hintFontFamilies = ["Geist", "Inter", "SF Pro Text", "sans-serif"];
    private static readonly Color s_mediaDepthTarget = Color.FromRgb(0x9A, 0xA2, 0xB2);
    private static readonly Stroke s_stroke1 = new(1f);

    private readonly Color[] _palette = new Color[ToneCount * AlphaBuckets];
    private readonly Paint[] _palettePaints = new Paint[ToneCount * AlphaBuckets];
    private readonly int[] _bucketCounts = new int[ToneCount * AlphaBuckets];
    private readonly int[] _bucketOffsets = new int[ToneCount * AlphaBuckets];
    private readonly GradientStop[] _radialMaskStops = new GradientStop[3];
    private Rect[] _bucketRects = [];
    private byte[] _grainBuckets = [];

    private bool _paletteValid;
    private Color _lastBase;
    private Color _lastSparkle;
    private Color _lastDepth;
    private ArcDesignTokens? _lastTokens;
    private SpoilerDustVisualTokens _cachedVisualTokens;

    private TextLayout? _hintLayout;
    private TextEngine? _hintTextEngine;
    private string? _hintText;
    private Color _hintColor;
    private float _hintFontSize;

    internal readonly struct PaintArgs
    {
        public required SpoilerDustField Field { get; init; }
        public required ArcDesignTokens Tokens { get; init; }
        public required bool IsMedia { get; init; }
        public required bool IsFocused { get; init; }
        public required float CornerRadius { get; init; }
        public required Color? ParticleColor { get; init; }
        public required Color? ParticleSparkleColor { get; init; }
        public required Color? ParticleDepthColor { get; init; }
        public required Color? MaskTint { get; init; }
        public required string? Hint { get; init; }
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect box, in PaintArgs args)
    {
        if (box.Width < 1f || box.Height < 1f)
        {
            return;
        }

        var field = args.Field;
        if (!ReferenceEquals(_lastTokens, args.Tokens))
        {
            _lastTokens = args.Tokens;
            _cachedVisualTokens = SpoilerDustVisualTokens.From(args.Tokens);
        }
        var visualTokens = _cachedVisualTokens;
        EnsurePalette(args.ParticleColor, args.ParticleSparkleColor, args.ParticleDepthColor, args.Tokens, visualTokens, args.IsMedia);

        float radius = Math.Clamp(args.CornerRadius, 0f, MathF.Min(box.Width, box.Height) * 0.5f);
        var localRect = new Rect(0f, 0f, box.Width, box.Height);
        var localRoundRect = new RoundRect(localRect, radius);

        dc.Save();
        dc.Translate(box.Left, box.Top);

        // 1. Tinted backdrop (Text) or frosted translucent veil + hairline inner border (Media),
        //    with soft-edged circular radial aperture during Reveal/Hide waves.
        PaintVeil(dc, localRect, localRoundRect, radius, field, visualTokens, args.IsMedia, args.IsFocused, args.MaskTint);

        // 2. Crisp square shimmering dust motes in 3 luminance tones x 8 alpha buckets.
        //    Resting dust stays clipped inside rounded corners; bursting/settling dust scatters past edges.
        var grains = field.Grains;
        if (grains.Length > 0)
        {
            bool clipResting = field.Phase == SpoilerDustPhase.Concealed;
            if (clipResting)
            {
                dc.Save();
                dc.ClipRoundRect(localRoundRect);
            }

            int n = grains.Length;
            if (_grainBuckets.Length < n)
            {
                _grainBuckets = new byte[n];
            }

            int[] counts = _bucketCounts;
            Array.Clear(counts);
            int totalVisible = 0;

            for (int i = 0; i < n; i++)
            {
                ref readonly var g = ref grains[i];
                if (g.State == DustGrain.Gone || g.CurrentAlpha < 0.03f)
                {
                    _grainBuckets[i] = byte.MaxValue;
                    continue;
                }
                int bucket = Math.Clamp((int)(g.CurrentAlpha * AlphaBuckets), 0, AlphaBuckets - 1);
                int idx = g.Tone * AlphaBuckets + bucket;
                _grainBuckets[i] = (byte)idx;
                counts[idx]++;
                totalVisible++;
            }

            if (totalVisible > 0)
            {
                if (_bucketRects.Length < totalVisible)
                {
                    _bucketRects = new Rect[totalVisible];
                }

                int[] offsets = _bucketOffsets;
                int cursor = 0;
                for (int b = 0; b < counts.Length; b++)
                {
                    offsets[b] = cursor;
                    cursor += counts[b];
                }

                Rect[] rects = _bucketRects;
                byte[] grainBuckets = _grainBuckets;
                for (int i = 0; i < n; i++)
                {
                    byte b = grainBuckets[i];
                    if (b == byte.MaxValue)
                    {
                        continue;
                    }
                    ref readonly var g = ref grains[i];
                    float half = g.Size * 0.5f;
                    rects[offsets[b]++] = new Rect(g.X - half, g.Y - half, g.Size, g.Size);
                }

                Paint[] paints = _palettePaints;
                int start = 0;
                for (int b = 0; b < counts.Length; b++)
                {
                    int c = counts[b];
                    if (c > 0)
                    {
                        dc.FillRects(rects.AsSpan(start, c), paints[b]);
                        start += c;
                    }
                }
            }

            if (clipResting)
            {
                dc.Restore();
            }
        }

        // 3. Optional frosted hint caption pill centered inside the spoiler bounds.
        float hintAlpha = ComputeHintAlpha(field);
        if (!string.IsNullOrWhiteSpace(args.Hint) && hintAlpha > 0.02f)
        {
            PaintHintPill(dc, textEngine, localRect, radius, args.Hint!, visualTokens, args.IsMedia, hintAlpha);
        }

        dc.Restore();
    }

    private void PaintVeil(
        DrawingContext dc,
        Rect localRect,
        RoundRect localRoundRect,
        float radius,
        SpoilerDustField field,
        in SpoilerDustVisualTokens vt,
        bool isMedia,
        bool isFocused,
        Color? maskTintOverride)
    {
        double veilOpacity = field.VeilOpacity;
        if (veilOpacity <= 0.001)
        {
            return;
        }

        Color fill;
        if (maskTintOverride.HasValue)
        {
            fill = maskTintOverride.Value;
        }
        else if (isMedia)
        {
            fill = isFocused ? vt.MediaFocusedMaskTint : vt.MediaMaskTint;
        }
        else
        {
            fill = isFocused ? vt.TextFocusedMaskTint : vt.TextMaskTint;
        }

        float opacity = (float)Math.Clamp(veilOpacity, 0.0, 1.0);

        if (field.HasRadialVeilMask)
        {
            bool openingHole = field.Phase == SpoilerDustPhase.Revealing;
            float safeRadius = MathF.Max(1f, field.WaveRadius);
            float innerStop = Math.Clamp((safeRadius - field.WaveFeather) / safeRadius, 0f, 0.99f);
            Color innerColor = openingHole ? Color.Transparent : Color.Black;
            Color outerColor = openingHole ? Color.Black : Color.Transparent;

            _radialMaskStops[0] = new GradientStop(0f, innerColor);
            _radialMaskStops[1] = new GradientStop(innerStop, innerColor);
            _radialMaskStops[2] = new GradientStop(1f, outerColor);

            dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, localRect));
            DrawVeilShapes(dc, localRect, localRoundRect, radius, fill, vt.MediaVeilBorder, isMedia);

            var maskBrush = new RadialGradientBrush(
                new Point(field.WaveOriginX, field.WaveOriginY),
                safeRadius,
                _radialMaskStops,
                SpreadMode.Pad);
            dc.FillRect(localRect, new Paint(maskBrush, BlendMode.DstIn));
            dc.PopLayer();
            return;
        }

        Color effectiveFill = opacity < 0.999f ? ArcColor.WithOpacity(fill, opacity) : fill;
        Color effectiveBorder = opacity < 0.999f ? ArcColor.WithOpacity(vt.MediaVeilBorder, opacity) : vt.MediaVeilBorder;
        DrawVeilShapes(dc, localRect, localRoundRect, radius, effectiveFill, effectiveBorder, isMedia);
    }

    private static void DrawVeilShapes(
        DrawingContext dc,
        Rect localRect,
        RoundRect localRoundRect,
        float radius,
        Color fill,
        Color mediaBorder,
        bool isMedia)
    {
        dc.FillRoundRect(localRoundRect, fill);
        if (isMedia)
        {
            var insetRect = localRect.Inflate(-0.5f);
            if (insetRect.Width > 1f && insetRect.Height > 1f)
            {
                dc.StrokeRoundRect(
                    new RoundRect(insetRect, MathF.Max(0f, radius - 0.5f)),
                    mediaBorder,
                    s_stroke1);
            }
        }
    }

    private void PaintHintPill(
        DrawingContext dc,
        TextEngine textEngine,
        Rect localRect,
        float spoilerRadius,
        string hint,
        in SpoilerDustVisualTokens vt,
        bool isMedia,
        float alpha)
    {
        string trimmed = hint.Trim();
        if (trimmed.Length == 0)
        {
            return;
        }

        Color fill = isMedia ? vt.MediaHintBackground : vt.HintBackground;
        Color border = isMedia ? vt.MediaHintBorder : vt.HintBorder;
        Color fg = isMedia ? vt.MediaHintForeground : vt.HintForeground;

        var layout = EnsureHintLayout(textEngine, trimmed, fg, vt.HintFontSize);
        float pillWidth = layout.Width + HintPadX * 2f;
        float pillHeight = layout.Height + HintPadY * 2f;
        if (pillWidth > localRect.Width - 6f || pillHeight > localRect.Height - 4f)
        {
            return;
        }

        var pillRect = new Rect(
            (localRect.Width - pillWidth) * 0.5f,
            (localRect.Height - pillHeight) * 0.5f,
            pillWidth,
            pillHeight);
        float pillRadius = spoilerRadius <= 0.01f ? 0f : pillHeight * 0.5f;
        var pillRR = new RoundRect(pillRect, pillRadius);

        bool useLayer = alpha < 0.999f;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions(alpha, BlendMode.SrcOver, pillRect.Inflate(2f)));
        }

        dc.FillRoundRect(pillRR, fill);
        dc.StrokeRoundRect(new RoundRect(pillRect.Inflate(-0.5f), MathF.Max(0f, pillRadius - 0.5f)), border, s_stroke1);
        layout.Paint(dc, new Point(pillRect.Left + HintPadX, pillRect.Top + HintPadY), new Paint(fg));

        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    private TextLayout EnsureHintLayout(TextEngine textEngine, string text, Color fg, float fontSize)
    {
        if (_hintLayout is not null
            && ReferenceEquals(_hintTextEngine, textEngine)
            && string.Equals(_hintText, text, StringComparison.Ordinal)
            && _hintColor == fg
            && MathF.Abs(_hintFontSize - fontSize) < 0.01f)
        {
            return _hintLayout;
        }

        _hintTextEngine = textEngine;
        _hintText = text;
        _hintColor = fg;
        _hintFontSize = fontSize;

        var style = new TextStyle
        {
            FontFamilies = s_hintFontFamilies,
            FontSize = fontSize,
            FontWeight = FontWeight.Medium,
            Color = fg,
        };
        _hintLayout = textEngine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        return _hintLayout;
    }

    private static float ComputeHintAlpha(SpoilerDustField field)
    {
        if (field.Phase == SpoilerDustPhase.Revealed || field.VeilOpacity <= 0.02)
        {
            return 0f;
        }
        if (field.Phase == SpoilerDustPhase.Revealing)
        {
            return Math.Clamp((float)(field.VeilOpacity * (1.0 - field.WaveProgress)), 0f, 1f);
        }
        if (field.Phase == SpoilerDustPhase.Hiding)
        {
            return Math.Clamp((float)(field.VeilOpacity * (1.0 - field.WaveProgress)), 0f, 1f);
        }
        return (float)Math.Clamp(field.VeilOpacity, 0.0, 1.0);
    }

    private void EnsurePalette(
        Color? customBase,
        Color? customSparkle,
        Color? customDepth,
        ArcDesignTokens tokens,
        in SpoilerDustVisualTokens vt,
        bool isMedia)
    {
        Color baseColor = customBase ?? (isMedia ? vt.MediaParticleColor : tokens.Foreground);
        Color sparkleColor;
        Color depthColor;

        if (customSparkle.HasValue && customDepth.HasValue)
        {
            sparkleColor = customSparkle.Value;
            depthColor = customDepth.Value;
        }
        else if (isMedia)
        {
            sparkleColor = customSparkle ?? ArcColor.Lerp(baseColor, Color.White, 0.45);
            depthColor = customDepth ?? ArcColor.Lerp(baseColor, s_mediaDepthTarget, 0.38);
        }
        else if (tokens.IsDark)
        {
            sparkleColor = customSparkle ?? ArcColor.Lerp(baseColor, Color.White, 0.35);
            depthColor = customDepth ?? ArcColor.Lerp(baseColor, Color.Black, 0.25);
        }
        else
        {
            sparkleColor = customSparkle ?? ArcColor.Lerp(baseColor, Color.Black, 0.20);
            depthColor = customDepth ?? ArcColor.Lerp(baseColor, Color.White, 0.34);
        }

        if (_paletteValid && _lastBase == baseColor && _lastSparkle == sparkleColor && _lastDepth == depthColor)
        {
            return;
        }

        _paletteValid = true;
        _lastBase = baseColor;
        _lastSparkle = sparkleColor;
        _lastDepth = depthColor;

        FillToneRow(0, baseColor);
        FillToneRow(1, sparkleColor);
        FillToneRow(2, depthColor);
    }

    private void FillToneRow(int row, Color color)
    {
        int offset = row * AlphaBuckets;
        for (int b = 0; b < AlphaBuckets; b++)
        {
            double alpha = (b + 1) / (double)AlphaBuckets;
            Color c = ArcColor.WithOpacity(color, alpha);
            _palette[offset + b] = c;
            _palettePaints[offset + b] = new Paint(c);
        }
    }
}
