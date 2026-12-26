using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>One newly typed character fading in out of a slight blur.</summary>
internal struct KeycapTextArrival
{
    public int FromEnd;
    public double Start;
}

/// <summary>Computed board layout metrics for a given width and board.</summary>
internal readonly record struct KeycapBoardMetrics(
    double Width,
    double Unit,
    double Padding,
    double RowsWidth,
    double PlateWidth,
    double PlateHeight,
    double FontSize,
    double TextHeight,
    double TextGap)
{
    public double PlateX => (Width - PlateWidth) * 0.5;
    public double PlateY => TextHeight + TextGap;
    public double TotalHeight => TextHeight + TextGap + PlateHeight;
    public Rect PlateRect => new((float)PlateX, (float)PlateY, (float)PlateWidth, (float)PlateHeight);
}

/// <summary>Snapshot of dynamic animation &amp; interaction state passed into <see cref="KeycapKeyboardPainter.Paint"/>.</summary>
internal readonly struct KeycapPaintState
{
    public required KeycapBoard Board { get; init; }
    public required KeycapBoardMetrics Metrics { get; init; }
    public required Rect[] KeyRects { get; init; }
    public required KeycapTween[] Offsets { get; init; }
    public required KeycapTween[] Tints { get; init; }
    public required KeycapTween[] Legends { get; init; }
    public required KeycapTween[] Glows { get; init; }
    public required bool[] Lit { get; init; }
    public required KeycapBinding?[] Bindings { get; init; }
    public required bool HasLitShortcut { get; init; }
    public required bool ShowsText { get; init; }
    public required string Text { get; init; }
    public required string Placeholder { get; init; }
    public required IReadOnlyList<KeycapTextArrival> Arrivals { get; init; }
    public required double Clock { get; init; }
    public required double TextScroll { get; init; }
    public required bool CaretVisible { get; init; }
    public required bool TextFocused { get; init; }
    public required int FocusedKeyIndex { get; init; }
    public required bool Morphing { get; init; }
    public required Size PlateShown { get; init; }
    public required float RowOpacity { get; init; }
    public required bool IsDisabled { get; init; }
}

/// <summary>
/// High-performance single-surface renderer for <see cref="KeycapKeyboard"/>: text area (with centered wrapping, scroll,
/// blinking accent caret, and blur-fade character arrivals), morphing plate, under-key glow layer, sculpted 3D mechanical
/// keycaps (housing skirt, cap wall + inset ring/lip, dished face + top shade / bottom specular light, press tint,
/// centered/corner legends, Lucide vector icons, shortcut bindings, and focus rings).
/// </summary>
internal sealed class KeycapKeyboardPainter
{
    private static readonly string[] s_legendFonts =
    [
        "Geist", "Inter", "SF Pro Text", "SF Pro Display", "-apple-system", "Segoe UI", "Helvetica Neue", "Arial", "sans-serif",
    ];

    private static readonly string[] s_displayFonts =
    [
        "Geist", "Inter", "SF Pro Display", "SF Pro Text", "-apple-system", "Segoe UI", "Helvetica Neue", "Arial", "sans-serif",
    ];

    private readonly Dictionary<LegendCacheKey, TextLayout> _legendCache = new();
    private KeycapKeyboardSkin? _skin;
    private double _skinUnit;
    private KeycapKeyboardColors _skinColors;

    // Text area layout caches
    private TextEngine? _lastTextEngine;
    private TextLayout? _textLayout;
    private string _cachedText = string.Empty;
    private float _cachedTextWidth;
    private float _cachedTextSize;
    private Color _cachedTextColor;

    private TextLayout? _placeholderLayout;
    private string _cachedPlaceholder = string.Empty;
    private float _cachedPlaceholderWidth;
    private float _cachedPlaceholderSize;
    private Color _cachedPlaceholderColor;

    // Cached static DisplayLists so hover/caret frames avoid re-encoding all 60+ sculpted keycaps
    private DisplayList? _plateCache;
    private KeycapKeyboardSkin? _plateCacheSkin;
    private Rect _plateCacheRect;
    private double _plateCachePadding;

    private KeycapKeyboardSkin? _keyCacheSkin;
    private KeycapBoard? _keyCacheBoard;
    private Rect[]? _keyCacheRects;
    private bool[] _keyCacheAccent = [];
    private DisplayList?[] _keyBodyRestCache = [];
    private DisplayList?[] _keyFullRestCache = [];

    // Scratch arrays for arrival split painting
    private int[] _arrivalBreaks = [];
    private int[] _arrivalLabels = [];
    private readonly List<(int Index, int Length, double Start)> _sortedArrivals = new(8);

    private readonly record struct LegendCacheKey(string Text, int SizeTenths, int MaxWidthInt, uint ColorArgb, bool Truncate);

    public KeycapKeyboardSkin? CurrentSkin => _skin;

    public double LastTextContentHeight { get; private set; }

    public static KeycapBoardMetrics ComputeMetrics(
        KeycapBoard board,
        double availableWidth,
        double? explicitKeySize,
        bool showsText)
    {
        double units = Math.Max(1.0, board.Units);
        int rows = Math.Max(1, board.Rows);
        double maxUnit = Math.Max(1.0, explicitKeySize ?? KeycapKeyboardSkin.DefaultMaxKeyUnit);
        double unitSpan = units * (1.0 + KeycapKeyboardSkin.GapRatio) - KeycapKeyboardSkin.GapRatio;
        double width = double.IsFinite(availableWidth) && availableWidth > 0.0
            ? availableWidth
            : maxUnit * unitSpan + 2.0 * 16.0 + 2.0;

        double padding = Math.Clamp(width * 0.022, 6.0, 16.0);
        double unit = Math.Min(maxUnit, (width - 2.0 * padding - 2.0) / unitSpan);
        unit = Math.Max(1.0, unit);
        double gap = unit * KeycapKeyboardSkin.GapRatio;
        double rowsWidth = units * (unit + gap) - gap;
        double keyHeight = unit * (1.0 + KeycapKeyboardSkin.TravelRatio);
        double plateW = rowsWidth + 2.0 * padding + 2.0;
        double plateH = rows * keyHeight + (rows - 1) * gap + 2.0 * padding + 2.0;
        double fontSize = Math.Clamp(width * 0.044, 20.0, 32.0);
        double textHeight = showsText ? KeycapKeyboardSkin.TextHeightFor(fontSize) : 0.0;
        double textGap = showsText ? KeycapKeyboardSkin.DefaultTextGap : 0.0;

        return new KeycapBoardMetrics(width, unit, padding, rowsWidth, plateW, plateH, fontSize, textHeight, textGap);
    }

    public static Rect[] ComputeKeyRects(KeycapBoard board, in KeycapBoardMetrics m)
    {
        var keys = board.Keys;
        var rects = new Rect[keys.Length];
        if (keys.Length == 0)
        {
            return rects;
        }

        double gap = m.Unit * KeycapKeyboardSkin.GapRatio;
        double pitch = m.Unit + gap;
        double keyHeight = m.Unit * (1.0 + KeycapKeyboardSkin.TravelRatio);
        double rowStep = keyHeight + gap;

        var rowWidths = new double[Math.Max(1, board.Rows)];
        for (int i = 0; i < keys.Length; i++)
        {
            var k = keys[i];
            if (k.Row < rowWidths.Length)
            {
                rowWidths[k.Row] = Math.Max(rowWidths[k.Row], (k.X + k.Width) * pitch - gap);
            }
        }

        double plateX = m.PlateX;
        double plateY = m.PlateY;
        for (int i = 0; i < keys.Length; i++)
        {
            var k = keys[i];
            double rowW = k.Row < rowWidths.Length ? rowWidths[k.Row] : m.RowsWidth;
            double x = plateX + 1.0 + m.Padding + (m.RowsWidth - rowW) * 0.5 + k.X * pitch;
            double y = plateY + 1.0 + m.Padding + k.Row * rowStep;
            double w = k.Width * pitch - gap;
            rects[i] = new Rect((float)x, (float)y, (float)w, (float)keyHeight);
        }
        return rects;
    }

    public KeycapKeyboardSkin EnsureSkin(double unit, ArcDesignTokens tokens, Color? accentOverride)
    {
        var colors = KeycapKeyboardSkin.ResolveColors(tokens, accentOverride);
        if (_skin is not null && Math.Abs(_skinUnit - unit) < 0.001 && _skinColors.Equals(colors))
        {
            return _skin;
        }
        _skinUnit = unit;
        _skinColors = colors;
        _skin = new KeycapKeyboardSkin(unit, colors);
        if (_legendCache.Count > 256)
        {
            _legendCache.Clear();
        }
        return _skin;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        Color? accentOverride,
        in KeycapPaintState state)
    {
        var m = state.Metrics;
        if (m.Width <= 0.5 || m.PlateWidth <= 0.5)
        {
            return;
        }

        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _legendCache.Clear();
            Array.Clear(_keyFullRestCache);
            _textLayout = null;
            _placeholderLayout = null;
        }

        var skin = EnsureSkin(m.Unit, tokens, accentOverride);

        if (state.IsDisabled)
        {
            dc.PushLayer(new LayerOptions(opacity: 0.5f));
        }

        // 1. Text area above the plate
        if (state.ShowsText && m.TextHeight > 1.0)
        {
            PaintTextArea(dc, engine, skin, state);
        }

        // 2. Keyboard plate (morphing size on board switch)
        PaintPlate(dc, skin, state);

        // 3. Under-key glow layer (drawn underneath ALL keycaps so fading glow never covers adjacent keys)
        PaintGlowLayer(dc, skin, state);

        // 4. Sculpted 3D mechanical keycaps
        bool fadeRows = state.RowOpacity < 0.999f;
        if (fadeRows && state.RowOpacity > 0.001f)
        {
            dc.PushLayer(new LayerOptions(opacity: state.RowOpacity));
        }
        if (state.RowOpacity > 0.001f)
        {
            PaintKeys(dc, engine, skin, state);
        }
        if (fadeRows && state.RowOpacity > 0.001f)
        {
            dc.PopLayer();
        }

        if (state.IsDisabled)
        {
            dc.PopLayer();
        }
    }

    private void PaintTextArea(DrawingContext dc, TextEngine engine, KeycapKeyboardSkin skin, in KeycapPaintState state)
    {
        var m = state.Metrics;
        float boxW = (float)m.Width;
        float boxH = (float)m.TextHeight;
        float fontSize = (float)m.FontSize;
        float lineHeight = fontSize * 1.3f;
        float sidePad = (float)KeycapKeyboardSkin.TextSidePadding;
        float innerW = MathF.Max(1f, boxW - 2f * sidePad);
        var bounds = new Rect(0f, 0f, boxW, boxH);

        EnsureTextLayouts(engine, skin, state.Text, state.Placeholder, innerW, fontSize, lineHeight);

        double contentHeight = _textLayout is not null ? Math.Max(lineHeight, _textLayout.Height) : lineHeight;
        LastTextContentHeight = contentHeight;
        double maxScroll = Math.Max(0.0, contentHeight - boxH);
        double clampedScroll = Math.Clamp(state.TextScroll, 0.0, maxScroll);
        float textTop = (float)(boxH - contentHeight + clampedScroll);

        dc.Save();
        dc.ClipRect(bounds);

        Rect caret;
        if (_textLayout is not null && state.Text.Length > 0)
        {
            var origin = new Point(sidePad, textTop);
            if (state.Arrivals.Count > 0)
            {
                PaintTextWithArrivals(dc, _textLayout, origin, state.Text, state.Arrivals, state.Clock);
            }
            else
            {
                _textLayout.Paint(dc, origin);
            }

            Rect endPos = _textLayout.GetCaretRect(new TextPosition(state.Text.Length));
            caret = new Rect(sidePad + endPos.X + 2f, textTop + endPos.Y + fontSize * 0.078f, 2f, fontSize * 1.08f);
        }
        else
        {
            float phWidth = _placeholderLayout?.Width ?? 0f;
            float start = sidePad + MathF.Max(0f, (innerW - (5f + phWidth)) * 0.5f);
            float lineTop = boxH - lineHeight;
            _placeholderLayout?.Paint(dc, new Point(start + 5f, lineTop));
            caret = new Rect(start + 2f, lineTop + fontSize * 0.078f, 2f, fontSize * 1.08f);
        }

        if (state.CaretVisible)
        {
            dc.FillRoundRect(new RoundRect(caret, 1f), skin.Colors.Accent);
        }

        dc.Restore();

        if (state.TextFocused)
        {
            dc.StrokeRect(bounds.Inflate(3f), skin.Colors.Focus, KeycapKeyboardSkin.FocusStroke);
        }
    }

    private void PaintTextWithArrivals(
        DrawingContext dc,
        TextLayout layout,
        Point origin,
        string text,
        IReadOnlyList<KeycapTextArrival> arrivals,
        double now)
    {
        _sortedArrivals.Clear();
        for (int i = 0; i < arrivals.Count; i++)
        {
            var a = arrivals[i];
            int idx = text.Length - a.FromEnd;
            if (idx < 0 || idx >= text.Length) continue;
            int len = char.IsHighSurrogate(text[idx]) && idx + 1 < text.Length ? 2 : 1;
            _sortedArrivals.Add((idx, len, a.Start));
        }

        if (_sortedArrivals.Count == 0)
        {
            layout.Paint(dc, origin);
            return;
        }

        _sortedArrivals.Sort(static (a, b) => a.Index.CompareTo(b.Index));

        // Build strictly increasing breakpoints and segment labels:
        // label 0 = settled characters; label (k + 1) = arriving character k.
        var breakList = new List<int>(_sortedArrivals.Count * 2);
        var labelList = new List<int>(_sortedArrivals.Count * 2 + 1);
        int cursor = 0;
        for (int k = 0; k < _sortedArrivals.Count; k++)
        {
            var (idx, len, _) = _sortedArrivals[k];
            if (idx < cursor) continue;
            if (idx > cursor)
            {
                if (cursor > 0) breakList.Add(cursor);
                labelList.Add(0);
            }
            if (idx > 0) breakList.Add(idx);
            labelList.Add(k + 1);
            cursor = idx + len;
        }
        if (cursor < text.Length)
        {
            if (cursor > 0) breakList.Add(cursor);
            labelList.Add(0);
        }

        if (breakList.Count == 0)
        {
            // Single character covering entire string
            var (_, _, start) = _sortedArrivals[0];
            double progress = Math.Clamp((now - start) / KeycapKeyboardSkin.ArrivalSeconds, 0.0, 1.0);
            double eased = KeycapKeyboardSkin.Ease(KeycapEaseKind.Fade, progress);
            float blur = (float)(KeycapKeyboardSkin.ArrivalBlur * (1.0 - eased));
            dc.PushLayer(new LayerOptions(
                (float)eased,
                BlendMode.SrcOver,
                null,
                blur > 0.05f ? new Filter(FilterOperation.Blur(blur)) : null));
            layout.Paint(dc, origin);
            dc.PopLayer();
            return;
        }

        _arrivalBreaks = breakList.ToArray();
        _arrivalLabels = labelList.ToArray();

        // Draw settled characters first
        layout.Paint(dc, origin, _arrivalBreaks, _arrivalLabels, 0);

        // Draw each arriving character with eased opacity and Gaussian blur
        for (int k = 0; k < _sortedArrivals.Count; k++)
        {
            double progress = Math.Clamp((now - _sortedArrivals[k].Start) / KeycapKeyboardSkin.ArrivalSeconds, 0.0, 1.0);
            double eased = KeycapKeyboardSkin.Ease(KeycapEaseKind.Fade, progress);
            if (eased <= 0.002) continue;
            float blur = (float)(KeycapKeyboardSkin.ArrivalBlur * (1.0 - eased));
            dc.PushLayer(new LayerOptions(
                (float)eased,
                BlendMode.SrcOver,
                null,
                blur > 0.05f ? new Filter(FilterOperation.Blur(blur)) : null));
            layout.Paint(dc, origin, _arrivalBreaks, _arrivalLabels, k + 1);
            dc.PopLayer();
        }
    }

    private void EnsureTextLayouts(
        TextEngine engine,
        KeycapKeyboardSkin skin,
        string text,
        string placeholder,
        float innerW,
        float fontSize,
        float lineHeight)
    {
        if (text.Length > 0)
        {
            if (_textLayout is null ||
                !string.Equals(_cachedText, text, StringComparison.Ordinal) ||
                MathF.Abs(_cachedTextWidth - innerW) > 0.25f ||
                MathF.Abs(_cachedTextSize - fontSize) > 0.05f ||
                !_cachedTextColor.Equals(skin.Colors.Text))
            {
                _cachedText = text;
                _cachedTextWidth = innerW;
                _cachedTextSize = fontSize;
                _cachedTextColor = skin.Colors.Text;
                var style = new ParagraphStyle
                {
                    TextStyle = new TextStyle
                    {
                        FontFamilies = s_displayFonts,
                        FontSize = fontSize,
                        Color = skin.Colors.Text,
                        LetterSpacing = -0.03f * fontSize,
                    },
                    TextAlign = TextAlign.Center,
                    LineHeight = new LineHeight(new PixelLineHeight(lineHeight)),
                    WhiteSpace = WhiteSpace.PreWrap,
                    OverflowWrap = OverflowWrap.BreakWord,
                };
                _textLayout = engine.CreateLayout(text, style, innerW);
            }
        }
        else
        {
            _textLayout = null;
            _cachedText = string.Empty;
            if (placeholder.Length > 0)
            {
                float phMaxW = MathF.Max(1f, innerW - 5f);
                if (_placeholderLayout is null ||
                    !string.Equals(_cachedPlaceholder, placeholder, StringComparison.Ordinal) ||
                    MathF.Abs(_cachedPlaceholderWidth - phMaxW) > 0.25f ||
                    MathF.Abs(_cachedPlaceholderSize - fontSize) > 0.05f ||
                    !_cachedPlaceholderColor.Equals(skin.Colors.Placeholder))
                {
                    _cachedPlaceholder = placeholder;
                    _cachedPlaceholderWidth = phMaxW;
                    _cachedPlaceholderSize = fontSize;
                    _cachedPlaceholderColor = skin.Colors.Placeholder;
                    var phStyle = new ParagraphStyle
                    {
                        TextStyle = new TextStyle
                        {
                            FontFamilies = s_displayFonts,
                            FontSize = fontSize,
                            Color = skin.Colors.Placeholder,
                            LetterSpacing = -0.03f * fontSize,
                        },
                        TextAlign = TextAlign.Left,
                        LineHeight = new LineHeight(new PixelLineHeight(lineHeight)),
                        WhiteSpace = WhiteSpace.NoWrap,
                        MaxLines = 1,
                        Ellipsis = ParagraphStyle.HorizontalEllipsis,
                    };
                    _placeholderLayout = engine.CreateLayout(placeholder, phStyle, phMaxW);
                }
            }
            else
            {
                _placeholderLayout = null;
                _cachedPlaceholder = string.Empty;
            }
        }
    }

    private void PaintPlate(DrawingContext dc, KeycapKeyboardSkin skin, in KeycapPaintState state)
    {
        var m = state.Metrics;
        Size shown = state.Morphing ? state.PlateShown : new Size((float)m.PlateWidth, (float)m.PlateHeight);
        float rx = (float)(m.PlateX + (m.PlateWidth - shown.Width) * 0.5);
        var rect = new Rect(rx, (float)m.PlateY, shown.Width, shown.Height);

        if (!state.Morphing)
        {
            if (_plateCache is null
                || !ReferenceEquals(_plateCacheSkin, skin)
                || _plateCacheRect != rect
                || Math.Abs(_plateCachePadding - m.Padding) > 1e-4)
            {
                using var rec = new DrawingContext(256);
                RecordPlate(rec, skin, rect, m.Padding);
                _plateCache = rec.Finish();
                _plateCacheSkin = skin;
                _plateCacheRect = rect;
                _plateCachePadding = m.Padding;
            }
            dc.DrawDisplayList(_plateCache);
            return;
        }

        RecordPlate(dc, skin, rect, m.Padding);
    }

    private static void RecordPlate(DrawingContext dc, KeycapKeyboardSkin skin, Rect rect, double padding)
    {
        float radius = (float)(padding + skin.Radius);
        var rr = new RoundRect(rect, radius);

        dc.DrawBoxShadow(rr, skin.PlateShadow);
        dc.FillRoundRect(rr, skin.Colors.Plate);

        var borderRect = rect.Inflate(-0.5f);
        if (borderRect.Width > 0f && borderRect.Height > 0f)
        {
            dc.StrokeRoundRect(new RoundRect(borderRect, MathF.Max(0f, radius - 0.5f)), skin.Colors.PlateBorder, KeycapKeyboardSkin.PlateBorderStroke);
        }
    }

    private static void PaintGlowLayer(DrawingContext dc, KeycapKeyboardSkin skin, in KeycapPaintState state)
    {
        var rects = state.KeyRects;
        var glows = state.Glows;
        int count = Math.Min(rects.Length, glows.Length);
        float inset = (float)skin.GlowInset;
        float radius = (float)skin.GlowRadius;
        Color accent = skin.Colors.Accent;
        double baseOpacity = skin.Colors.GlowOpacity * state.RowOpacity;

        for (int i = 0; i < count; i++)
        {
            double g = glows[i].Value;
            if (g <= 0.001) continue;

            var box = rects[i].Inflate(inset);
            float cx = box.Center.X;
            float cy = box.Center.Y;
            float rx = MathF.Max(1f, box.Width * 0.5f);
            float ry = MathF.Max(1f, box.Height * 0.5f);

            // Elliptical radial gradient matching Avalonia RelativePoint(0.5, 0.5), RadiusX = 0.5, RadiusY = 0.5
            var xform = Matrix3x2.CreateScale(rx, ry) * Matrix3x2.CreateTranslation(cx, cy);
            var stops = new GradientStop[]
            {
                new(0f, Oklch.WithAlpha(accent, baseOpacity * g)),
                new(1f, Oklch.WithAlpha(accent, 0.0)),
            };
            var brush = new RadialGradientBrush(Point.Zero, 1f, stops, SpreadMode.Pad, xform);
            dc.FillRoundRect(new RoundRect(box, radius), new Paint(brush));
        }
    }

    private void PaintKeys(DrawingContext dc, TextEngine engine, KeycapKeyboardSkin skin, in KeycapPaintState state)
    {
        var keys = state.Board.Keys;
        var rects = state.KeyRects;
        int count = Math.Min(keys.Length, rects.Length);
        float unit = (float)skin.Unit;
        float travel = (float)skin.Travel;
        float radius = (float)skin.Radius;
        float faceRadius = (float)skin.FaceRadius;
        float fiL = (float)skin.FaceInsetLeft;
        float fiT = (float)skin.FaceInsetTop;
        float fiR = (float)skin.FaceInsetRight;
        float fiB = (float)skin.FaceInsetBottom;
        int accentIndex = state.Board.AccentIndex;

        if (!ReferenceEquals(_keyCacheSkin, skin)
            || !ReferenceEquals(_keyCacheBoard, state.Board)
            || !ReferenceEquals(_keyCacheRects, rects)
            || _keyBodyRestCache.Length != count)
        {
            _keyCacheSkin = skin;
            _keyCacheBoard = state.Board;
            _keyCacheRects = rects;
            _keyCacheAccent = new bool[count];
            _keyBodyRestCache = new DisplayList?[count];
            _keyFullRestCache = new DisplayList?[count];
        }

        for (int i = 0; i < count; i++)
        {
            var entry = keys[i];
            var box = rects[i];
            bool accent = state.Lit[i] || (i == accentIndex && !state.HasLitShortcut);
            float offset = (float)(state.Offsets[i].Value * skin.Travel);
            double tint = state.Tints[i].Value;
            double lit = state.Legends[i].Value;
            string? bindingLabel = state.Bindings[i]?.Label;
            bool hasBinding = !string.IsNullOrEmpty(bindingLabel);

            if (_keyCacheAccent[i] != accent)
            {
                _keyCacheAccent[i] = accent;
                _keyBodyRestCache[i] = null;
                _keyFullRestCache[i] = null;
            }

            if (offset == 0f && tint <= 0.001 && !hasBinding)
            {
                if (lit <= 0.001)
                {
                    var fullCached = _keyFullRestCache[i];
                    if (fullCached is null)
                    {
                        using var rec = new DrawingContext(512);
                        var faceRect = PaintKeyBody(rec, skin, box, accent, 0f, unit, travel, radius, faceRadius, fiL, fiT, fiR, fiB);
                        PaintLegendAndBinding(rec, engine, skin, entry, faceRect, accent, 0.0, null);
                        fullCached = rec.Finish();
                        _keyFullRestCache[i] = fullCached;
                    }
                    dc.DrawDisplayList(fullCached);
                }
                else
                {
                    var bodyCached = _keyBodyRestCache[i];
                    if (bodyCached is null)
                    {
                        using var rec = new DrawingContext(384);
                        PaintKeyBody(rec, skin, box, accent, 0f, unit, travel, radius, faceRadius, fiL, fiT, fiR, fiB);
                        bodyCached = rec.Finish();
                        _keyBodyRestCache[i] = bodyCached;
                    }
                    dc.DrawDisplayList(bodyCached);

                    var faceRect = new Rect(
                        box.X + fiL,
                        box.Y + fiT,
                        MathF.Max(1f, box.Width - fiL - fiR),
                        MathF.Max(1f, unit - fiT - fiB));
                    PaintLegendAndBinding(dc, engine, skin, entry, faceRect, accent, lit, null);
                }
            }
            else
            {
                var faceRect = PaintKeyBody(dc, skin, box, accent, offset, unit, travel, radius, faceRadius, fiL, fiT, fiR, fiB, tint);
                if (hasBinding)
                {
                    dc.FillRoundRect(new RoundRect(faceRect, faceRadius), skin.BindingFaceColor);
                }
                PaintLegendAndBinding(dc, engine, skin, entry, faceRect, accent, lit, bindingLabel);
            }

            // 5. Keyboard focus ring (square 2px ring 3px outside key box)
            if (i == state.FocusedKeyIndex)
            {
                dc.StrokeRect(new Rect(box.X - 3f, box.Y - 3f, box.Width + 6f, box.Height + 6f), skin.Colors.Focus, KeycapKeyboardSkin.FocusStroke);
            }
        }
    }

    private static Rect PaintKeyBody(
        DrawingContext dc,
        KeycapKeyboardSkin skin,
        Rect box,
        bool accent,
        float offset,
        float unit,
        float travel,
        float radius,
        float faceRadius,
        float fiL,
        float fiT,
        float fiR,
        float fiB,
        double tint = 0.0)
    {
        // 1. Housing (skirt) with dual outer drop shadows
        var housingRect = new Rect(box.X, box.Y + travel, box.Width, unit);
        var housingRR = new RoundRect(housingRect, radius);
        dc.DrawBoxShadow(housingRR, skin.HousingShadow1);
        dc.DrawBoxShadow(housingRR, skin.HousingShadow2);
        dc.FillRoundRect(housingRR, skin.Colors.Housing);

        // 2. Cap (side wall gradient + 1px inner ring + darker lower lip + press tint)
        var capRect = new Rect(box.X, box.Y + offset, box.Width, unit);
        var capRR = new RoundRect(capRect, radius);
        var capGrad = new LinearGradientBrush(
            new Point(capRect.Center.X, capRect.Top),
            new Point(capRect.Center.X, capRect.Bottom),
            accent ? skin.CapAccentStops : skin.CapNeutralStops);
        dc.FillRoundRect(capRR, new Paint(capGrad));
        dc.DrawBoxShadow(capRR, skin.CapShadowRing);
        dc.DrawBoxShadow(capRR, skin.CapShadowLip);

        if (tint > 0.001)
        {
            Color tintBase = accent ? skin.TintAccentColor : skin.TintNeutralColor;
            dc.FillRoundRect(capRR, ArcSpecialParts.WithAlpha(tintBase, (float)(tintBase.A * tint)));
        }

        // 3. Dished Face (vertical gradient + top inner shade + bottom inner specular highlight)
        var faceRect = new Rect(
            capRect.X + fiL,
            capRect.Y + fiT,
            MathF.Max(1f, capRect.Width - fiL - fiR),
            MathF.Max(1f, capRect.Height - fiT - fiB));
        var faceRR = new RoundRect(faceRect, faceRadius);
        var faceGrad = new LinearGradientBrush(
            new Point(faceRect.Center.X, faceRect.Top),
            new Point(faceRect.Center.X, faceRect.Bottom),
            accent ? skin.FaceAccentStops : skin.FaceNeutralStops);
        dc.FillRoundRect(faceRR, new Paint(faceGrad));
        dc.DrawBoxShadow(faceRR, skin.FaceShadowTop);
        dc.DrawBoxShadow(faceRR, skin.FaceShadowBottom);
        return faceRect;
    }

    private void PaintLegendAndBinding(
        DrawingContext dc,
        TextEngine engine,
        KeycapKeyboardSkin skin,
        KeycapKeyboardKey entry,
        Rect face,
        bool accent,
        double lit,
        string? bindingLabel)
    {
        float cornerPadX = (float)skin.CornerPadX;
        float cornerPadY = (float)skin.CornerPadY;
        bool hasBinding = !string.IsNullOrEmpty(bindingLabel);

        if (entry.Icon != KeycapIcon.None)
        {
            float size = (float)skin.IconSize;
            float atX = face.X + cornerPadX;
            float atY = face.Bottom - cornerPadY - size;
            float scale = size / 24f;
            VectorPath path = entry.Icon switch
            {
                KeycapIcon.Backspace => KeycapKeyboardSkin.BackspaceIcon,
                KeycapIcon.Enter => KeycapKeyboardSkin.EnterIcon,
                _ => KeycapKeyboardSkin.ShiftIcon,
            };
            Color iconColor = accent
                ? skin.Colors.AccentLegend
                : ArcSpecialParts.LerpColor(skin.Colors.CornerLegend, skin.Colors.ActiveLegend, (float)lit);

            dc.Save();
            dc.Translate(atX, atY);
            dc.Transform(Matrix3x2.CreateScale(scale, scale));
            dc.StrokePath(path, iconColor, KeycapKeyboardSkin.IconStroke);
            dc.Restore();
        }
        else if (entry.Label.Length > 0)
        {
            float size = (float)(entry.IsCorner ? skin.CornerSize : skin.LegendSize);
            Color restColor = accent
                ? skin.Colors.AccentLegend
                : entry.IsCorner
                    ? skin.Colors.CornerLegend
                    : skin.Colors.Legend;
            Color color = accent
                ? restColor
                : ArcSpecialParts.LerpColor(restColor, skin.Colors.ActiveLegend, (float)lit);

            TextLayout layout = GetCachedLegend(engine, entry.Label, size, float.PositiveInfinity, color, truncate: false);
            float originX;
            float originY;
            if (entry.IsCorner)
            {
                originX = face.X + cornerPadX;
                originY = face.Bottom - cornerPadY - layout.Height;
            }
            else
            {
                originX = face.X + (face.Width - layout.Width) * 0.5f;
                originY = hasBinding
                    ? face.Y + cornerPadY
                    : face.Y + (face.Height - layout.Height) * 0.5f;
            }
            layout.Paint(dc, new Point(originX, originY));
        }

        if (hasBinding)
        {
            float maxW = MathF.Max(1f, face.Width - cornerPadX * 2f);
            TextLayout bindingLayout = GetCachedLegend(engine, bindingLabel!, (float)skin.CornerSize, maxW, skin.Colors.BindingText, truncate: true);
            float bx = entry.IsCorner
                ? face.X + cornerPadX
                : face.X + (face.Width - bindingLayout.Width) * 0.5f;
            float by = entry.IsCorner
                ? face.Y + cornerPadY
                : face.Bottom - cornerPadY - bindingLayout.Height;
            bindingLayout.Paint(dc, new Point(bx, by));
        }
    }

    private TextLayout GetCachedLegend(TextEngine engine, string text, float size, float maxWidth, Color color, bool truncate)
    {
        int sizeTenths = (int)MathF.Round(size * 10f);
        int maxWInt = float.IsFinite(maxWidth) ? (int)MathF.Round(maxWidth * 2f) : -1;
        uint argb = ((uint)(byte)Math.Clamp((int)MathF.Round(color.A * 255f), 0, 255) << 24)
            | ((uint)(byte)Math.Clamp((int)MathF.Round(color.R * 255f), 0, 255) << 16)
            | ((uint)(byte)Math.Clamp((int)MathF.Round(color.G * 255f), 0, 255) << 8)
            | (uint)(byte)Math.Clamp((int)MathF.Round(color.B * 255f), 0, 255);

        var key = new LegendCacheKey(text, sizeTenths, maxWInt, argb, truncate);
        if (_legendCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (_legendCache.Count > 512)
        {
            _legendCache.Clear();
        }

        var style = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_legendFonts,
                FontSize = size,
                Color = color,
            },
            TextAlign = TextAlign.Left,
            LineHeight = new LineHeight(new PixelLineHeight(size)),
            WhiteSpace = WhiteSpace.NoWrap,
            MaxLines = 1,
            Ellipsis = truncate ? ParagraphStyle.HorizontalEllipsis : null,
        };
        var layout = engine.CreateLayout(text, style, maxWidth);
        _legendCache[key] = layout;
        return layout;
    }
}
