using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained row-list animation and rendering engine for <see cref="LiveVisitors"/> (1:1 port of official
/// <c>TKCode.Arc.LiveVisitorsRowList</c>, <c>LiveVisitorsPageRow</c>, and <c>LiveVisitorsEventRow</c>):
/// <list type="bullet">
///   <item>Keyed rows kept in place across snapshots — reordering slides each row on a bounce-free 0.28 s spring (<see cref="SlideSpring"/>), keeping velocity when interrupted.</item>
///   <item>New rows fade in over 160 ms; rows dropping out slide one row down and fade out below the strict <c>Capacity × RowHeight</c> clip.</item>
///   <item>Page bars ease width smoothly over 280 ms on Arc standard easing with subtle hover highlight.</item>
///   <item>Event rows draw a 24×16 rounded country code chip (or custom flag bitmap), label + city (ellipsized), and right-aligned tabular relative time that ages once a second without DOM rebuilds.</item>
/// </list>
/// </summary>
internal sealed class LiveVisitorsPageListEngine
{
    internal static readonly SpringSpec SlideSpring = SpringSpec.FromVisual(0.28, 0.0);
    internal const double FadeDuration = 0.16;
    internal const double BarDuration = 0.28;

    internal bool Analytics { get; set; }
    private float RowPitch => Analytics ? 36f : LiveVisitorsTokens.RowHeight;

    private static readonly float[] s_placeholderWidths = [0.92f, 0.74f, 0.58f, 0.46f, 0.38f, 0.30f];
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    internal sealed class PageSlot
    {
        public required string Key { get; init; }
        public string Path { get; set; } = string.Empty;
        public int Visitors { get; set; }
        public string CountText { get; set; } = "0";
        public LiveVisitorsCountEngine? Counter;
        public int Index { get; set; }
        public bool Leaving { get; set; }

        // Bounce-free 0.28s slide spring
        public double Y { get; set; }
        public double YVel { get; set; }
        public double YTarget { get; set; }
        public double YX0 { get; set; }
        public double YV0 { get; set; }
        public double YElapsed { get; set; }
        public bool YAnimating { get; set; }

        // 160ms fade tween
        public double Opacity { get; set; } = 1.0;
        public double OpacityStart { get; set; } = 1.0;
        public double OpacityTarget { get; set; } = 1.0;
        public double OpacityElapsed { get; set; }
        public bool OpacityAnimating { get; set; }

        // 280ms bar fraction ease
        public double BarFraction { get; set; }
        public double BarStart { get; set; }
        public double BarTarget { get; set; }
        public double BarElapsed { get; set; }
        public bool BarAnimating { get; set; }

        // Cached TextLayouts
        public TextLayout? PathLayout;
        public TextEngine? PathEngine;
        public string? PathLayoutText;
        public float PathMaxWidth = -1f;

        public TextLayout? CountLayout;
        public TextEngine? CountEngine;
        public string? CountLayoutText;
    }

    private readonly List<PageSlot> _slots = new(8);
    private readonly Dictionary<string, int> _wantedScratch = new(8, StringComparer.Ordinal);
    private int _capacity = 4;
    private bool _isPlaceholder;
    private string _emptyText = LiveVisitorsLabels.Default.NoPages;
    private string? _hoveredKey;

    private TextLayout? _emptyLayout;
    private TextEngine? _emptyEngine;
    private string? _emptyLayoutText;

    public int Capacity
    {
        get => _capacity;
        set => _capacity = Math.Clamp(value, 1, 12);
    }

    public bool IsPlaceholder
    {
        get => _isPlaceholder;
        set => _isPlaceholder = value;
    }

    public string EmptyText
    {
        get => _emptyText;
        set => _emptyText = value ?? string.Empty;
    }

    public string? HoveredKey => _hoveredKey;

    public bool IsAnimating
    {
        get
        {
            if (_isPlaceholder) return false;
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                if (s.YAnimating || s.OpacityAnimating || s.BarAnimating || s.Counter?.IsAnimating == true)
                {
                    return true;
                }
            }
            return false;
        }
    }

    internal IReadOnlyList<string> Keys
    {
        get
        {
            var active = new List<PageSlot>(_slots.Count);
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].Leaving) active.Add(_slots[i]);
            }
            active.Sort(static (a, b) => a.Index.CompareTo(b.Index));
            var result = new string[active.Count];
            for (int i = 0; i < active.Count; i++) result[i] = active[i].Key;
            return result;
        }
    }

    internal IReadOnlyList<string> LeavingKeys
    {
        get
        {
            List<string>? res = null;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Leaving)
                {
                    res ??= [];
                    res.Add(_slots[i].Key);
                }
            }
            return res ?? (IReadOnlyList<string>)[];
        }
    }

    internal PageSlot? SlotOf(string key)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (string.Equals(_slots[i].Key, key, StringComparison.Ordinal))
            {
                return _slots[i];
            }
        }
        return null;
    }

    internal double OffsetOf(string key) => SlotOf(key)?.Y ?? double.NaN;

    internal double BarFractionOf(string key) => SlotOf(key)?.BarFraction ?? double.NaN;

    public void Sync(IReadOnlyList<LiveVisitorsPage> pages, ArcMotionLevel motionLevel, bool instant)
    {
        float rowHeight = RowPitch;
        bool animateSlides = !instant && motionLevel == ArcMotionLevel.Full;
        bool animateFades = !instant && motionLevel != ArcMotionLevel.Off;
        bool animateBars = !instant && motionLevel != ArcMotionLevel.Off;

        int busiest = pages.Count > 0 ? Math.Max(1, pages[0].Visitors) : 1;
        _wantedScratch.Clear();
        int cap = Math.Max(1, _capacity);
        for (int i = 0; i < pages.Count && _wantedScratch.Count < cap; i++)
        {
            string key = pages[i].Path ?? string.Empty;
            _wantedScratch.TryAdd(key, _wantedScratch.Count);
        }

        // Mark dropped rows as leaving
        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            var slot = _slots[i];
            if (_wantedScratch.ContainsKey(slot.Key) || slot.Leaving)
            {
                continue;
            }
            if (!animateFades)
            {
                _slots.RemoveAt(i);
                continue;
            }
            slot.Leaving = true;
            StartY(slot, (slot.Index + 1) * rowHeight, animateSlides);
            StartOpacity(slot, 0.0, animateFades);
        }

        // Update or add wanted rows
        int seenIdx = 0;
        for (int i = 0; i < pages.Count && seenIdx < cap; i++)
        {
            var page = pages[i];
            string key = page.Path ?? string.Empty;
            if (!_wantedScratch.TryGetValue(key, out int targetIdx) || targetIdx != seenIdx)
            {
                continue;
            }
            seenIdx++;

            var slot = SlotOf(key);
            if (slot is null)
            {
                slot = new PageSlot
                {
                    Key = key,
                    Path = key,
                    Visitors = page.Visitors,
                    CountText = page.Visitors.ToString("N0", CultureInfo.InvariantCulture),
                    Index = targetIdx,
                    Y = targetIdx * rowHeight,
                    YTarget = targetIdx * rowHeight,
                    Opacity = animateFades ? 0.0 : 1.0,
                    OpacityTarget = 1.0,
                };
                _slots.Add(slot);
            }
            else if (slot.Leaving)
            {
                slot.Leaving = false;
            }

            slot.Index = targetIdx;
            slot.Path = key;
            slot.Visitors = page.Visitors;
            if (Analytics)
            {
                slot.Counter ??= new LiveVisitorsCountEngine { Analytics = true, PageCount = true };
                slot.Counter.SetState(page.Visitors, string.Empty, false, motionLevel, instant);
            }
            else slot.CountText = page.Visitors.ToString("N0", CultureInfo.InvariantCulture);

            double fraction = Math.Clamp((double)page.Visitors / busiest, 0.0, 1.0);
            StartBar(slot, fraction, animateBars);
            StartY(slot, targetIdx * rowHeight, animateSlides);
            StartOpacity(slot, 1.0, animateFades);
        }
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            Snap();
            return false;
        }
        if (dt <= 0.0)
        {
            return IsAnimating;
        }

        bool allowSlide = motionLevel == ArcMotionLevel.Full;
        bool moving = false;

        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            var slot = _slots[i];

            if (slot.YAnimating)
            {
                if (!allowSlide)
                {
                    slot.Y = slot.YTarget;
                    slot.YVel = 0.0;
                    slot.YAnimating = false;
                }
                else
                {
                    slot.YElapsed += dt;
                    var (dx, v) = SpringSolver.Evaluate(SlideSpring, slot.YX0, slot.YV0, slot.YElapsed);
                    slot.Y = slot.YTarget + dx;
                    slot.YVel = v;
                    if ((Math.Abs(dx) < 0.05 && Math.Abs(v) < 0.2) || slot.YElapsed > 3.0)
                    {
                        slot.Y = slot.YTarget;
                        slot.YVel = 0.0;
                        slot.YAnimating = false;
                    }
                    else
                    {
                        moving = true;
                    }
                }
            }

            if (slot.OpacityAnimating)
            {
                slot.OpacityElapsed += dt;
                double t = slot.OpacityElapsed / FadeDuration;
                if (t >= 1.0 - 1e-9)
                {
                    slot.Opacity = slot.OpacityTarget;
                    slot.OpacityAnimating = false;
                }
                else
                {
                    slot.Opacity = slot.OpacityStart + (slot.OpacityTarget - slot.OpacityStart) * LiveVisitorsTokens.StandardEase(t);
                    moving = true;
                }
            }

            if (slot.Counter?.Step(dt, motionLevel) == true) moving = true;
            if (slot.BarAnimating)
            {
                slot.BarElapsed += dt;
                double t = slot.BarElapsed / BarDuration;
                if (t >= 1.0 - 1e-9)
                {
                    slot.BarFraction = slot.BarTarget;
                    slot.BarAnimating = false;
                }
                else
                {
                    slot.BarFraction = slot.BarStart + (slot.BarTarget - slot.BarStart) * LiveVisitorsTokens.StandardEase(t);
                    moving = true;
                }
            }

            if (slot.Leaving && !slot.OpacityAnimating && slot.Opacity <= 0.005)
            {
                if (string.Equals(_hoveredKey, slot.Key, StringComparison.Ordinal))
                {
                    _hoveredKey = null;
                }
                _slots.RemoveAt(i);
            }
        }

        return moving;
    }

    public void Snap()
    {
        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            var s = _slots[i];
            if (s.Leaving)
            {
                _slots.RemoveAt(i);
                continue;
            }
            s.Y = s.YTarget;
            s.YVel = 0.0;
            s.YAnimating = false;
            s.Opacity = 1.0;
            s.OpacityAnimating = false;
            s.Counter?.Snap();
            s.BarFraction = s.BarTarget;
            s.BarAnimating = false;
        }
    }

    public bool UpdateHover(Point? localPoint)
    {
        string? next = null;
        if (!_isPlaceholder && localPoint is { } pt && pt.Y >= 0f)
        {
            int idx = (int)(pt.Y / RowPitch);
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].Leaving && _slots[i].Index == idx)
                {
                    next = _slots[i].Key;
                    break;
                }
            }
        }
        if (string.Equals(_hoveredKey, next, StringComparison.Ordinal))
        {
            return false;
        }
        _hoveredKey = next;
        return true;
    }

    public Size Measure(Size available)
    {
        float width = float.IsFinite(available.Width) && available.Width > 0f ? available.Width : 280f;
        return new Size(width, (Math.Max(1, _capacity) - 1) * RowPitch + LiveVisitorsTokens.RowHeight);
    }

    public void Paint(DrawingContext dc, TextEngine textEngine, Size size, ArcDesignTokens tokens)
    {
        if (size.Width <= 0f || size.Height <= 0f)
        {
            return;
        }

        float rowH = LiveVisitorsTokens.RowHeight;
        float barH = Analytics ? rowH : MathF.Min(LiveVisitorsTokens.BarHeight, rowH);
        float barYOffset = (rowH - barH) * 0.5f;

        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, size.Width, size.Height));

        if (_isPlaceholder)
        {
            int count = Math.Max(1, _capacity);
            for (int i = 0; i < count; i++)
            {
                float w = size.Width * s_placeholderWidths[Math.Min(i, s_placeholderWidths.Length - 1)];
                var rect = new Rect(0f, i * RowPitch + barYOffset, w, barH);
                dc.FillRoundRect(new RoundRect(rect, Analytics ? 8 : LiveVisitorsTokens.BarCornerRadius), tokens.SurfaceMuted);
            }
            dc.Restore();
            return;
        }

        bool hasActive = false;
        Color barHoverColor = LiveVisitorsTokens.ResolveBarHoverColor(tokens);

        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            if (!slot.Leaving) hasActive = true;
            float alpha = (float)Math.Clamp(slot.Opacity, 0.0, 1.0);
            if (alpha <= 0.005f)
            {
                continue;
            }

            float y = (float)slot.Y;
            if (y > size.Height + rowH || y < -rowH)
            {
                continue;
            }

            bool isHovered = !slot.Leaving && string.Equals(slot.Key, _hoveredKey, StringComparison.Ordinal);

            // Proportional width bar
            if (slot.BarFraction > 0.0005)
            {
                float barW = MathF.Max(barH * 0.5f, size.Width * (float)slot.BarFraction);
                var barRect = new Rect(0f, y + barYOffset, barW, barH);
                Color barFill = Analytics
                    ? ArcSpecialAiParts.WithAlpha(tokens.Accent, (tokens.IsDark ? .22f : .12f) + (isHovered ? .06f : 0))
                    : isHovered ? barHoverColor : tokens.AccentSubtle;
                dc.FillRoundRect(new RoundRect(barRect, Analytics ? 8 : LiveVisitorsTokens.BarCornerRadius), ArcSpecialAiParts.WithAlpha(barFill, barFill.A * alpha));
            }

            // Path text (left inset, character-ellipsized)
            float inset = LiveVisitorsTokens.RowInset;
            float countColW = LiveVisitorsTokens.CountColumnWidth;
            float pathMaxW = MathF.Max(20f, size.Width - inset * 2f - countColW - 4f);
            var pathLayout = EnsurePathLayout(slot, textEngine, pathMaxW);
            float pathY = y + (rowH - pathLayout.Height) * 0.5f;
            pathLayout.Paint(dc, new Point(inset, pathY), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha)));

            // Count text (right-aligned tabular)
            if (Analytics && slot.Counter is { } counter)
            {
                counter.PaintPageCount(dc, textEngine, size.Width - inset, y + rowH * .5f,
                    ArcSpecialAiParts.WithAlpha(isHovered ? tokens.Foreground : tokens.TextSecondary, alpha));
                continue;
            }
            var countLayout = EnsureCountLayout(slot, textEngine);
            float countX = MathF.Max(inset + pathMaxW, size.Width - inset - countLayout.Width);
            float countY = y + (rowH - countLayout.Height) * 0.5f;
            Color countColor = isHovered ? tokens.Foreground : tokens.TextSecondary;
            countLayout.Paint(dc, new Point(countX, countY), new Paint(ArcSpecialAiParts.WithAlpha(countColor, countColor.A * alpha)));
        }

        if (!hasActive && _emptyText.Length > 0)
        {
            var emptyLayout = EnsureEmptyLayout(textEngine, _emptyText, size.Width);
            float ey = (rowH - emptyLayout.Height) * 0.5f;
            emptyLayout.Paint(dc, new Point(0f, ey), new Paint(tokens.TextMuted));
        }

        dc.Restore();
    }

    private static void StartY(PageSlot slot, double target, bool animate)
    {
        slot.YTarget = target;
        if (!animate || (Math.Abs(slot.Y - target) < 0.05 && Math.Abs(slot.YVel) < 0.2))
        {
            slot.Y = target;
            slot.YVel = 0.0;
            slot.YAnimating = false;
            return;
        }
        slot.YX0 = slot.Y - target;
        slot.YV0 = slot.YVel;
        slot.YElapsed = 0.0;
        slot.YAnimating = true;
    }

    private static void StartOpacity(PageSlot slot, double target, bool animate)
    {
        slot.OpacityTarget = target;
        if (!animate || Math.Abs(slot.Opacity - target) < 0.001)
        {
            slot.Opacity = target;
            slot.OpacityAnimating = false;
            return;
        }
        slot.OpacityStart = slot.Opacity;
        slot.OpacityElapsed = 0.0;
        slot.OpacityAnimating = true;
    }

    private static void StartBar(PageSlot slot, double target, bool animate)
    {
        slot.BarTarget = target;
        if (!animate || Math.Abs(slot.BarFraction - target) < 0.0005)
        {
            slot.BarFraction = target;
            slot.BarAnimating = false;
            return;
        }
        slot.BarStart = slot.BarFraction;
        slot.BarElapsed = 0.0;
        slot.BarAnimating = true;
    }

    private static TextLayout EnsurePathLayout(PageSlot slot, TextEngine engine, float maxWidth)
    {
        float qw = MathF.Floor(maxWidth);
        if (slot.PathLayout is not null
            && ReferenceEquals(slot.PathEngine, engine)
            && string.Equals(slot.PathLayoutText, slot.Path, StringComparison.Ordinal)
            && MathF.Abs(slot.PathMaxWidth - qw) <= 1f)
        {
            return slot.PathLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = LiveVisitorsTokens.RowFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis };
        slot.PathLayout = engine.CreateLayout(slot.Path, para, MathF.Max(16f, qw));
        slot.PathEngine = engine;
        slot.PathLayoutText = slot.Path;
        slot.PathMaxWidth = qw;
        return slot.PathLayout;
    }

    private static TextLayout EnsureCountLayout(PageSlot slot, TextEngine engine)
    {
        if (slot.CountLayout is not null
            && ReferenceEquals(slot.CountEngine, engine)
            && string.Equals(slot.CountLayoutText, slot.CountText, StringComparison.Ordinal))
        {
            return slot.CountLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = LiveVisitorsTokens.RowFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };
        slot.CountLayout = engine.CreateLayout(slot.CountText, para, float.PositiveInfinity);
        slot.CountEngine = engine;
        slot.CountLayoutText = slot.CountText;
        return slot.CountLayout;
    }

    private TextLayout EnsureEmptyLayout(TextEngine engine, string text, float maxWidth)
    {
        if (_emptyLayout is not null
            && ReferenceEquals(_emptyEngine, engine)
            && string.Equals(_emptyLayoutText, text, StringComparison.Ordinal))
        {
            return _emptyLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = LiveVisitorsTokens.RowFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis };
        _emptyLayout = engine.CreateLayout(text, para, MathF.Max(20f, maxWidth));
        _emptyEngine = engine;
        _emptyLayoutText = text;
        return _emptyLayout;
    }
}

/// <summary>
/// Retained conversions ticker renderer for <see cref="LiveVisitors"/> (1:1 port of official
/// <c>TKCode.Arc.LiveVisitorsRowList</c> + <c>LiveVisitorsEventRow</c>): 24×16 country code chip (or custom flag
/// bitmap), label + " · " + city (ellipsized), right-aligned tabular relative time, bounce-free 0.28 s slide spring,
/// 160 ms fade in/out, and hover location highlight. Zero DOM rebuilds per frame.
/// </summary>
internal sealed class LiveVisitorsEventListEngine
{
    internal bool Analytics { get; set; }
    private float RowPitch => Analytics ? 36f : LiveVisitorsTokens.RowHeight;

    private static readonly float[] s_placeholderWidths = [0.92f, 0.74f, 0.58f, 0.46f, 0.38f, 0.30f];
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_monoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "Menlo", "Consolas", "monospace"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    internal sealed class EventSlot
    {
        public required string Key { get; init; }
        public string Label { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string TimeText { get; set; } = string.Empty;
        public string AccessibleSentence { get; set; } = string.Empty;
        public DateTimeOffset At { get; set; }
        public string StaticAgo { get; set; } = string.Empty;
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public Bitmap? Flag { get; set; }
        public int Index { get; set; }
        public bool Leaving { get; set; }

        // Bounce-free 0.28s slide spring
        public double Y { get; set; }
        public double YVel { get; set; }
        public double YTarget { get; set; }
        public double YX0 { get; set; }
        public double YV0 { get; set; }
        public double YElapsed { get; set; }
        public bool YAnimating { get; set; }

        // 160ms fade tween
        public double Opacity { get; set; } = 1.0;
        public double OpacityStart { get; set; } = 1.0;
        public double OpacityTarget { get; set; } = 1.0;
        public double OpacityElapsed { get; set; }
        public bool OpacityAnimating { get; set; }

        // Cached TextLayouts
        public TextLayout? CodeLayout;
        public TextEngine? CodeEngine;
        public string? CodeLayoutText;

        public TextLayout? LabelLayout;
        public TextEngine? LabelEngine;
        public string? LabelLayoutText;
        public float LabelMaxWidth = -1f;

        public TextLayout? CityLayout;
        public TextEngine? CityEngine;
        public string? CityLayoutText;
        public float CityMaxWidth = -1f;

        public TextLayout? TimeLayout;
        public TextEngine? TimeEngine;
        public string? TimeLayoutText;
    }

    private readonly List<EventSlot> _slots = new(8);
    private readonly Dictionary<string, int> _wantedScratch = new(8, StringComparer.Ordinal);
    private int _capacity = 4;
    private bool _isPlaceholder;
    private string _emptyText = LiveVisitorsLabels.Default.NoEvents;
    private string? _hoveredKey;

    private TextLayout? _emptyLayout;
    private TextEngine? _emptyEngine;
    private string? _emptyLayoutText;

    public int Capacity
    {
        get => _capacity;
        set => _capacity = Math.Clamp(value, 1, 12);
    }

    public bool IsPlaceholder
    {
        get => _isPlaceholder;
        set => _isPlaceholder = value;
    }

    public string EmptyText
    {
        get => _emptyText;
        set => _emptyText = value ?? string.Empty;
    }

    public string? HoveredKey => _hoveredKey;

    public (double? Lat, double? Lon, string? City) HoveredLocation
    {
        get
        {
            if (_hoveredKey is null) return (null, null, null);
            var slot = SlotOf(_hoveredKey);
            return slot is { Leaving: false } ? (slot.Latitude, slot.Longitude, slot.City) : (null, null, null);
        }
    }

    public bool IsAnimating
    {
        get
        {
            if (_isPlaceholder) return false;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].YAnimating || _slots[i].OpacityAnimating)
                {
                    return true;
                }
            }
            return false;
        }
    }

    internal IReadOnlyList<string> Keys
    {
        get
        {
            var active = new List<EventSlot>(_slots.Count);
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].Leaving) active.Add(_slots[i]);
            }
            active.Sort(static (a, b) => a.Index.CompareTo(b.Index));
            var result = new string[active.Count];
            for (int i = 0; i < active.Count; i++) result[i] = active[i].Key;
            return result;
        }
    }

    internal IReadOnlyList<string> LeavingKeys
    {
        get
        {
            List<string>? res = null;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Leaving)
                {
                    res ??= [];
                    res.Add(_slots[i].Key);
                }
            }
            return res ?? (IReadOnlyList<string>)[];
        }
    }

    internal EventSlot? SlotOf(string key)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (string.Equals(_slots[i].Key, key, StringComparison.Ordinal))
            {
                return _slots[i];
            }
        }
        return null;
    }

    internal double OffsetOf(string key) => SlotOf(key)?.Y ?? double.NaN;

    internal double OpacityOf(string key) => SlotOf(key)?.Opacity ?? double.NaN;

    internal string? TimeTextOf(string key) => SlotOf(key)?.TimeText;

    internal string? SentenceOf(string key) => SlotOf(key)?.AccessibleSentence;

    public void Sync(
        IReadOnlyList<LiveVisitorsEvent> events,
        DateTimeOffset now,
        LiveVisitorsLabels labels,
        ArcMotionLevel motionLevel,
        bool instant)
    {
        float rowHeight = RowPitch;
        bool animateSlides = !instant && motionLevel == ArcMotionLevel.Full;
        bool animateFades = !instant && motionLevel != ArcMotionLevel.Off;

        _wantedScratch.Clear();
        int cap = Math.Max(1, _capacity);
        for (int i = 0; i < events.Count && _wantedScratch.Count < cap; i++)
        {
            string key = events[i].Id ?? string.Empty;
            _wantedScratch.TryAdd(key, _wantedScratch.Count);
        }

        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            var slot = _slots[i];
            if (_wantedScratch.ContainsKey(slot.Key) || slot.Leaving)
            {
                continue;
            }
            if (!animateFades)
            {
                _slots.RemoveAt(i);
                continue;
            }
            slot.Leaving = true;
            StartY(slot, (slot.Index + 1) * rowHeight, animateSlides);
            StartOpacity(slot, 0.0, animateFades);
        }

        int seenIdx = 0;
        for (int i = 0; i < events.Count && seenIdx < cap; i++)
        {
            var ev = events[i];
            string key = ev.Id ?? string.Empty;
            if (!_wantedScratch.TryGetValue(key, out int targetIdx) || targetIdx != seenIdx)
            {
                continue;
            }
            seenIdx++;

            var slot = SlotOf(key);
            if (slot is null)
            {
                slot = new EventSlot
                {
                    Key = key,
                    Index = targetIdx,
                    Y = targetIdx * rowHeight,
                    YTarget = targetIdx * rowHeight,
                    Opacity = animateFades ? 0.0 : 1.0,
                    OpacityTarget = 1.0,
                };
                _slots.Add(slot);
            }
            else if (slot.Leaving)
            {
                slot.Leaving = false;
            }

            slot.Index = targetIdx;
            slot.Label = ev.Label ?? string.Empty;
            slot.City = ev.City ?? string.Empty;
            slot.Code = (ev.Country ?? string.Empty).ToUpperInvariant();
            slot.At = ev.At;
            slot.StaticAgo = ev.Ago ?? string.Empty;
            slot.Latitude = ev.Latitude;
            slot.Longitude = ev.Longitude;
            slot.Flag = ev.Flag;
            UpdateSlotTime(slot, now, labels);

            StartY(slot, targetIdx * rowHeight, animateSlides);
            StartOpacity(slot, 1.0, animateFades);
        }
    }

    /// <summary>Ages relative times once per second; returns true if any displayed time text changed.</summary>
    public bool RefreshTimes(DateTimeOffset now, LiveVisitorsLabels labels)
    {
        bool changed = false;
        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            if (slot.Leaving || slot.At == default)
            {
                continue;
            }
            string prev = slot.TimeText;
            UpdateSlotTime(slot, now, labels);
            if (!string.Equals(prev, slot.TimeText, StringComparison.Ordinal))
            {
                changed = true;
            }
        }
        return changed;
    }

    public bool HasLiveTimestamps
    {
        get
        {
            if (_isPlaceholder) return false;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].Leaving && _slots[i].At != default)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            Snap();
            return false;
        }
        if (dt <= 0.0)
        {
            return IsAnimating;
        }

        bool allowSlide = motionLevel == ArcMotionLevel.Full;
        bool moving = false;

        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            var slot = _slots[i];

            if (slot.YAnimating)
            {
                if (!allowSlide)
                {
                    slot.Y = slot.YTarget;
                    slot.YVel = 0.0;
                    slot.YAnimating = false;
                }
                else
                {
                    slot.YElapsed += dt;
                    var (dx, v) = SpringSolver.Evaluate(LiveVisitorsPageListEngine.SlideSpring, slot.YX0, slot.YV0, slot.YElapsed);
                    slot.Y = slot.YTarget + dx;
                    slot.YVel = v;
                    if ((Math.Abs(dx) < 0.05 && Math.Abs(v) < 0.2) || slot.YElapsed > 3.0)
                    {
                        slot.Y = slot.YTarget;
                        slot.YVel = 0.0;
                        slot.YAnimating = false;
                    }
                    else
                    {
                        moving = true;
                    }
                }
            }

            if (slot.OpacityAnimating)
            {
                slot.OpacityElapsed += dt;
                double t = slot.OpacityElapsed / LiveVisitorsPageListEngine.FadeDuration;
                if (t >= 1.0 - 1e-9)
                {
                    slot.Opacity = slot.OpacityTarget;
                    slot.OpacityAnimating = false;
                }
                else
                {
                    slot.Opacity = slot.OpacityStart + (slot.OpacityTarget - slot.OpacityStart) * LiveVisitorsTokens.StandardEase(t);
                    moving = true;
                }
            }

            if (slot.Leaving && !slot.OpacityAnimating && slot.Opacity <= 0.005)
            {
                if (string.Equals(_hoveredKey, slot.Key, StringComparison.Ordinal))
                {
                    _hoveredKey = null;
                }
                _slots.RemoveAt(i);
            }
        }

        return moving;
    }

    public void Snap()
    {
        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            var s = _slots[i];
            if (s.Leaving)
            {
                _slots.RemoveAt(i);
                continue;
            }
            s.Y = s.YTarget;
            s.YVel = 0.0;
            s.YAnimating = false;
            s.Opacity = 1.0;
            s.OpacityAnimating = false;
        }
    }

    public bool UpdateHover(Point? localPoint)
    {
        string? next = null;
        if (!_isPlaceholder && localPoint is { } pt && pt.Y >= 0f)
        {
            int idx = (int)(pt.Y / RowPitch);
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].Leaving && _slots[i].Index == idx)
                {
                    next = _slots[i].Key;
                    break;
                }
            }
        }
        if (string.Equals(_hoveredKey, next, StringComparison.Ordinal))
        {
            return false;
        }
        _hoveredKey = next;
        return true;
    }

    public Size Measure(Size available)
    {
        float width = float.IsFinite(available.Width) && available.Width > 0f ? available.Width : 280f;
        return new Size(width, (Math.Max(1, _capacity) - 1) * RowPitch + LiveVisitorsTokens.RowHeight);
    }

    public void Paint(DrawingContext dc, TextEngine textEngine, Size size, ArcDesignTokens tokens)
    {
        if (size.Width <= 0f || size.Height <= 0f)
        {
            return;
        }

        float rowH = LiveVisitorsTokens.RowHeight;
        float barH = Analytics ? rowH : MathF.Min(LiveVisitorsTokens.BarHeight, rowH);
        float barYOffset = (rowH - barH) * 0.5f;

        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, size.Width, size.Height));

        if (_isPlaceholder)
        {
            int count = Math.Max(1, _capacity);
            for (int i = 0; i < count; i++)
            {
                float w = size.Width * s_placeholderWidths[Math.Min(i, s_placeholderWidths.Length - 1)];
                var rect = new Rect(0f, i * RowPitch + barYOffset, w, barH);
                dc.FillRoundRect(new RoundRect(rect, Analytics ? 8 : LiveVisitorsTokens.BarCornerRadius), tokens.SurfaceMuted);
            }
            dc.Restore();
            return;
        }

        bool hasActive = false;
        float inset = Analytics ? LiveVisitorsTokens.RowInset : 0;
        float chipW = Analytics ? 16 : LiveVisitorsTokens.CodeChipWidth;
        float chipH = Analytics ? 12 : LiveVisitorsTokens.CodeChipHeight;
        float gap = LiveVisitorsTokens.EventGap;
        float timeColW = Analytics ? 28 : LiveVisitorsTokens.TimeColumnWidth;

        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            if (!slot.Leaving) hasActive = true;
            float alpha = (float)Math.Clamp(slot.Opacity, 0.0, 1.0);
            if (alpha <= 0.005f)
            {
                continue;
            }

            float y = (float)slot.Y;
            if (y > size.Height + rowH || y < -rowH)
            {
                continue;
            }

            bool isHovered = !slot.Leaving && string.Equals(slot.Key, _hoveredKey, StringComparison.Ordinal);
            if (isHovered)
            {
                var hiRect = new Rect(0f, y + barYOffset, size.Width, barH);
                dc.FillRoundRect(
                    new RoundRect(hiRect, Analytics ? 8 : LiveVisitorsTokens.BarCornerRadius),
                    ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * 0.65f * alpha));
            }

            // 1. Country code chip (or custom decorative Flag bitmap)
            var chipRect = new Rect(inset, y + (rowH - chipH) * 0.5f, chipW, chipH);
            if (slot.Flag is { } flagBmp)
            {
                dc.Save();
                dc.ClipRoundRect(new RoundRect(chipRect, LiveVisitorsTokens.CodeChipCornerRadius));
                dc.DrawImage(flagBmp, chipRect, ImageSampling.Linear, alpha);
                dc.Restore();
            }
            else if (!Analytics || !LiveVisitorsFlags.Paint(dc, slot.Code, chipRect, alpha))
            {
                dc.FillRoundRect(
                    new RoundRect(chipRect, LiveVisitorsTokens.CodeChipCornerRadius),
                    ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * alpha));
                if (slot.Code.Length > 0)
                {
                    var codeLayout = EnsureCodeLayout(slot, textEngine);
                    float cx = chipRect.X + (chipRect.Width - codeLayout.Width) * 0.5f;
                    float cy = chipRect.Y + (chipRect.Height - codeLayout.Height) * 0.5f;
                    codeLayout.Paint(dc, new Point(cx, cy), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha)));
                }
            }

            // 2. Label + " · " + City (ellipsized within available width)
            float textX = inset + chipW + gap;
            float textMaxW = MathF.Max(20f, size.Width - inset - textX - gap - timeColW);
            var labelLayout = EnsureLabelLayout(slot, textEngine, textMaxW);
            float labelY = y + (rowH - labelLayout.Height) * 0.5f;
            labelLayout.Paint(dc, new Point(textX, labelY), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha)));

            if (slot.City.Length > 0)
            {
                float cityGap = Analytics ? 6 : 0;
                float remainW = textMaxW - labelLayout.Width - cityGap;
                if (remainW > 14f)
                {
                    var cityLayout = EnsureCityLayout(slot, textEngine, remainW);
                    float cityY = y + (rowH - cityLayout.Height) * 0.5f;
                    cityLayout.Paint(dc, new Point(textX + labelLayout.Width + cityGap, cityY), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha)));
                }
            }

            // 3. Right-aligned tabular time column ("now", "12s", "3m")
            if (slot.TimeText.Length > 0)
            {
                var timeLayout = EnsureTimeLayout(slot, textEngine);
                float timeX = MathF.Max(textX + textMaxW, size.Width - inset - timeLayout.Width);
                float timeY = y + (rowH - timeLayout.Height) * 0.5f;
                timeLayout.Paint(dc, new Point(timeX, timeY), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha)));
            }
        }

        if (!hasActive && _emptyText.Length > 0)
        {
            var emptyLayout = EnsureEmptyLayout(textEngine, _emptyText, size.Width);
            float ey = (rowH - emptyLayout.Height) * 0.5f;
            emptyLayout.Paint(dc, new Point(0f, ey), new Paint(tokens.TextMuted));
        }

        dc.Restore();
    }

    private static void UpdateSlotTime(EventSlot slot, DateTimeOffset now, LiveVisitorsLabels labels)
    {
        if (slot.At != default)
        {
            var ago = now - slot.At;
            slot.TimeText = labels.Ago(ago);
            slot.AccessibleSentence = labels.EventSentence(
                slot.Label,
                slot.City,
                labels.CountryName(slot.Code),
                labels.AgoSpoken(ago));
        }
        else
        {
            slot.TimeText = slot.StaticAgo;
            slot.AccessibleSentence = labels.EventSentence(
                slot.Label,
                slot.City,
                labels.CountryName(slot.Code),
                slot.StaticAgo);
        }
    }

    private static void StartY(EventSlot slot, double target, bool animate)
    {
        slot.YTarget = target;
        if (!animate || (Math.Abs(slot.Y - target) < 0.05 && Math.Abs(slot.YVel) < 0.2))
        {
            slot.Y = target;
            slot.YVel = 0.0;
            slot.YAnimating = false;
            return;
        }
        slot.YX0 = slot.Y - target;
        slot.YV0 = slot.YVel;
        slot.YElapsed = 0.0;
        slot.YAnimating = true;
    }

    private static void StartOpacity(EventSlot slot, double target, bool animate)
    {
        slot.OpacityTarget = target;
        if (!animate || Math.Abs(slot.Opacity - target) < 0.001)
        {
            slot.Opacity = target;
            slot.OpacityAnimating = false;
            return;
        }
        slot.OpacityStart = slot.Opacity;
        slot.OpacityElapsed = 0.0;
        slot.OpacityAnimating = true;
    }

    private static TextLayout EnsureCodeLayout(EventSlot slot, TextEngine engine)
    {
        if (slot.CodeLayout is not null
            && ReferenceEquals(slot.CodeEngine, engine)
            && string.Equals(slot.CodeLayoutText, slot.Code, StringComparison.Ordinal))
        {
            return slot.CodeLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = s_monoFonts,
            FontSize = LiveVisitorsTokens.CodeChipFontSize,
            FontWeight = FontWeight.SemiBold,
            Color = Color.Black,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };
        slot.CodeLayout = engine.CreateLayout(slot.Code, para, float.PositiveInfinity);
        slot.CodeEngine = engine;
        slot.CodeLayoutText = slot.Code;
        return slot.CodeLayout;
    }

    private TextLayout EnsureLabelLayout(EventSlot slot, TextEngine engine, float maxWidth)
    {
        float qw = MathF.Floor(maxWidth);
        if (slot.LabelLayout is not null
            && ReferenceEquals(slot.LabelEngine, engine)
            && string.Equals(slot.LabelLayoutText, slot.Label, StringComparison.Ordinal)
            && MathF.Abs(slot.LabelMaxWidth - qw) <= 1f)
        {
            return slot.LabelLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = LiveVisitorsTokens.RowFontSize,
            FontWeight = Analytics ? FontWeight.Normal : FontWeight.Medium,
            Color = Color.Black,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis };
        slot.LabelLayout = engine.CreateLayout(slot.Label, para, MathF.Max(16f, qw));
        slot.LabelEngine = engine;
        slot.LabelLayoutText = slot.Label;
        slot.LabelMaxWidth = qw;
        return slot.LabelLayout;
    }

    private TextLayout EnsureCityLayout(EventSlot slot, TextEngine engine, float maxWidth)
    {
        string text = Analytics ? slot.City : " · " + slot.City;
        float qw = MathF.Floor(maxWidth);
        if (slot.CityLayout is not null
            && ReferenceEquals(slot.CityEngine, engine)
            && string.Equals(slot.CityLayoutText, text, StringComparison.Ordinal)
            && MathF.Abs(slot.CityMaxWidth - qw) <= 1f)
        {
            return slot.CityLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = LiveVisitorsTokens.RowFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis };
        slot.CityLayout = engine.CreateLayout(text, para, MathF.Max(14f, qw));
        slot.CityEngine = engine;
        slot.CityLayoutText = text;
        slot.CityMaxWidth = qw;
        return slot.CityLayout;
    }

    private TextLayout EnsureTimeLayout(EventSlot slot, TextEngine engine)
    {
        if (slot.TimeLayout is not null
            && ReferenceEquals(slot.TimeEngine, engine)
            && string.Equals(slot.TimeLayoutText, slot.TimeText, StringComparison.Ordinal))
        {
            return slot.TimeLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = Analytics ? 12 : LiveVisitorsTokens.RowFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };
        slot.TimeLayout = engine.CreateLayout(slot.TimeText, para, float.PositiveInfinity);
        slot.TimeEngine = engine;
        slot.TimeLayoutText = slot.TimeText;
        return slot.TimeLayout;
    }

    private TextLayout EnsureEmptyLayout(TextEngine engine, string text, float maxWidth)
    {
        if (_emptyLayout is not null
            && ReferenceEquals(_emptyEngine, engine)
            && string.Equals(_emptyLayoutText, text, StringComparison.Ordinal))
        {
            return _emptyLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = LiveVisitorsTokens.RowFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = ParagraphStyle.HorizontalEllipsis };
        _emptyLayout = engine.CreateLayout(text, para, MathF.Max(20f, maxWidth));
        _emptyEngine = engine;
        _emptyLayoutText = text;
        return _emptyLayout;
    }
}
