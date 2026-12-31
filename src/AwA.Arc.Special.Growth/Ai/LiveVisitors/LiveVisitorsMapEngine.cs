using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained high-performance dotted world map renderer for <see cref="LiveVisitors"/> (1:1 port of official
/// <c>TKCode.Arc.LiveVisitorsMap</c>):
/// <list type="bullet">
///   <item>Pre-bakes the ~1,040-dot Natural Earth 90×34 land matrix into a cached <see cref="DisplayList"/>, rebuilt ONLY on resize or theme change — zero loops and zero allocations per frame.</item>
///   <item>Animates visitor and conversion arrival pings with 160 ms fade-in, 400 ms fade-out, and 900 ms cubic-out expanding rings (zero <see cref="VectorPath"/> allocations via <see cref="DrawingContext.StrokeRoundRect"/>).</item>
///   <item>Displays a 2 s floating city pill label on the newest conversion with coordinates (160 ms fade in/out, once per unique event ID) and supports optional pointer hover inspection.</item>
/// </list>
/// </summary>
internal sealed class LiveVisitorsMapEngine
{
    internal const double RingDuration = 0.9;
    internal const double EnterDuration = 0.16;
    internal const double ExitDuration = 0.4;
    internal const double LabelDuration = 2.0;
    internal const double LabelFade = 0.16;
    internal const double ReferenceWidth = 600.0;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    private sealed class PingState(string id, double gx, double gy, LiveVisitorsPingKind kind, double born, string city)
    {
        public string Id { get; } = id;
        public double Gx { get; set; } = gx;
        public double Gy { get; set; } = gy;
        public LiveVisitorsPingKind Kind { get; set; } = kind;
        public string City { get; set; } = city;
        public double Born { get; } = born;
        public double? Left { get; set; }
    }

    private readonly List<PingState> _pings = new(32);
    private readonly Dictionary<string, PingState> _byId = new(32, StringComparer.Ordinal);
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);
    private readonly HashSet<string> _wantedScratch = new(32, StringComparer.Ordinal);

    // Pre-baked static land dot-matrix DisplayList cache (rebuilt ONLY on resize or land-color change).
    private DisplayList? _landDisplayList;
    private (int WidthHalfPx, int HeightHalfPx, uint LandRgba) _landCacheKey;
    private float _lastScale = 1f;
    private float _lastOffsetX;
    private float _lastOffsetY;
    private float _lastWidth;
    private float _lastHeight;

    // Conversion city label state + cached TextLayout.
    internal bool Analytics { get; set; }
    private string? _labelCity;
    private string? _country;
    private string? _labelId;
    private double _labelGx;
    private double _labelGy;
    private double _labelBorn = double.NegativeInfinity;
    private TextLayout? _labelLayout;
    private TextEngine? _labelLayoutEngine;
    private string? _labelLayoutText;

    // Pointer hover state (optional interactive enhancement; zero DOM rebuilds).
    private string? _hoveredPingId;
    private TextLayout? _hoverLayout;
    private TextEngine? _hoverLayoutEngine;
    private string? _hoverLayoutText;

    // External highlight from hovering an event row with coordinates.
    private (double Gx, double Gy, string City)? _highlightedLocation;

    private double _time;
    private bool _synced;

    /// <summary>How many times the static land dot-matrix <see cref="DisplayList"/> was baked (for perf verification).</summary>
    internal int LandCacheBuildCount { get; private set; }

    /// <summary>The ids of the dots currently on the map, leaving ones included.</summary>
    internal IReadOnlyList<string> PingIds
    {
        get
        {
            if (_pings.Count == 0) return [];
            var result = new string[_pings.Count];
            for (int i = 0; i < _pings.Count; i++) result[i] = _pings[i].Id;
            return result;
        }
    }

    /// <summary>The ids of the dots currently fading out.</summary>
    internal IReadOnlyList<string> LeavingIds
    {
        get
        {
            List<string>? leaving = null;
            for (int i = 0; i < _pings.Count; i++)
            {
                if (_pings[i].Left is not null)
                {
                    leaving ??= [];
                    leaving.Add(_pings[i].Id);
                }
            }
            return leaving ?? (IReadOnlyList<string>)[];
        }
    }

    /// <summary>The city currently labelled on the map, or <see langword="null"/>.</summary>
    internal string? LabelText => _labelCity is not null && _time - _labelBorn < LabelDuration ? _labelCity : null;

    /// <summary>Currently hovered ping id on the map, or <see langword="null"/>.</summary>
    internal string? HoveredPingId => _hoveredPingId;

    /// <summary>Whether any ping is fading in/out, ringing, or a city label is still visible.</summary>
    public bool IsBusy
    {
        get
        {
            if (_labelCity is not null && _time - _labelBorn < LabelDuration)
            {
                return true;
            }
            for (int i = 0; i < _pings.Count; i++)
            {
                var p = _pings[i];
                if (p.Left is not null || _time - p.Born < RingDuration)
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Brings map dots in line with <paramref name="pings"/>: new ids ping in, missing ids fade out. With
    /// <paramref name="label"/> (newest conversion with coordinates), labels its city for 2 s once per unique id.
    /// </summary>
    public void Sync(
        IReadOnlyList<LiveVisitorsPing> pings,
        (string Id, string City, double Lat, double Lon)? label,
        ArcMotionLevel motionLevel,
        bool isMounted,
        string? country = null)
    {
        bool instant = !_synced || !isMounted || motionLevel == ArcMotionLevel.Off;
        _wantedScratch.Clear();

        for (int i = 0; i < pings.Count; i++)
        {
            var ping = pings[i];
            if (ping is null || string.IsNullOrEmpty(ping.Id) || !_wantedScratch.Add(ping.Id))
            {
                continue;
            }

            var (gx, gy) = Project(ping.Lat, ping.Lon);
            if (_byId.TryGetValue(ping.Id, out var known))
            {
                known.Gx = gx;
                known.Gy = gy;
                known.Kind = ping.Kind;
                if (!string.IsNullOrEmpty(ping.City))
                {
                    known.City = ping.City;
                }
                known.Left = null;
                continue;
            }

            double born = instant
                ? double.NegativeInfinity
                : (ping.Age > 0f && ping.Age < 1f ? _time - ping.Age * RingDuration : _time);
            var fresh = new PingState(ping.Id, gx, gy, ping.Kind, born, ping.City ?? string.Empty);
            _pings.Add(fresh);
            _byId[ping.Id] = fresh;
        }

        for (int i = _pings.Count - 1; i >= 0; i--)
        {
            var ping = _pings[i];
            if (_wantedScratch.Contains(ping.Id) || ping.Left is not null)
            {
                continue;
            }
            if (instant)
            {
                _pings.RemoveAt(i);
                _byId.Remove(ping.Id);
            }
            else
            {
                ping.Left = _time;
            }
        }

        if (label is { } l && !string.IsNullOrEmpty(l.Id) && _seen.Add(l.Id))
        {
            if (_synced && !string.IsNullOrEmpty(l.City))
            {
                var (lx, ly) = Project(l.Lat, l.Lon);
                _labelCity = l.City;
                _country = country;
                _labelId = l.Id;
                _labelGx = lx;
                _labelGy = ly;
                _labelBorn = _time;
            }
            if (_seen.Count > 256)
            {
                _seen.Clear();
                _seen.Add(l.Id);
            }
        }

        _synced = true;
    }

    /// <summary>Clears all dots and labels (used while Connecting or Empty).</summary>
    public void Clear()
    {
        _pings.Clear();
        _byId.Clear();
        _seen.Clear();
        _labelCity = null;
        _labelId = null;
        _labelBorn = double.NegativeInfinity;
        _hoveredPingId = null;
        _synced = false;
    }

    /// <summary>Advances the map animation clock by <paramref name="dt"/> seconds; returns whether still busy.</summary>
    public bool Step(double dt)
    {
        if (dt <= 0.0)
        {
            return IsBusy;
        }

        _time += dt;
        for (int i = _pings.Count - 1; i >= 0; i--)
        {
            if (_pings[i].Left is { } left && _time - left >= ExitDuration)
            {
                string id = _pings[i].Id;
                _byId.Remove(id);
                _pings.RemoveAt(i);
                if (string.Equals(_hoveredPingId, id, StringComparison.Ordinal))
                {
                    _hoveredPingId = null;
                }
            }
        }

        if (_labelCity is not null && _time - _labelBorn >= LabelDuration)
        {
            _labelCity = null;
            _labelId = null;
        }

        return IsBusy;
    }

    /// <summary>Updates hovered ping from a map-local pointer coordinate; returns true if hover state changed.</summary>
    public bool UpdateHover(Point? localPoint)
    {
        string? next = null;
        if (localPoint is { } pt && _lastWidth > 0f && _lastHeight > 0f)
        {
            float bestDistSq = 12f * 12f;
            for (int i = _pings.Count - 1; i >= 0; i--)
            {
                var p = _pings[i];
                if (p.Left is not null) continue;
                float cx = _lastOffsetX + (float)(p.Gx * _lastScale);
                float cy = _lastOffsetY + (float)(p.Gy * _lastScale);
                float dx = pt.X - cx;
                float dy = pt.Y - cy;
                float d2 = dx * dx + dy * dy;
                if (d2 <= bestDistSq)
                {
                    bestDistSq = d2;
                    next = p.Id;
                }
            }
        }

        if (string.Equals(_hoveredPingId, next, StringComparison.Ordinal))
        {
            return false;
        }
        _hoveredPingId = next;
        return true;
    }

    /// <summary>Sets or clears an externally highlighted coordinate (e.g. from hovering an event row).</summary>
    public bool SetHighlightedLocation(double? lat, double? lon, string? city)
    {
        (double Gx, double Gy, string City)? next = null;
        if (lat is { } la && lon is { } lo)
        {
            var (gx, gy) = Project(la, lo);
            next = (gx, gy, city ?? string.Empty);
        }

        if (_highlightedLocation == next)
        {
            return false;
        }
        _highlightedLocation = next;
        return true;
    }

    private (double X, double Y) Project(double latitude, double longitude) => Analytics
        ? LiveVisitorsLand.ProjectDashboard(latitude, longitude)
        : LiveVisitorsLand.Project(latitude, longitude);

    internal static Size MeasureAnalytics(DrawingSurfaceMeasureContext context)
    {
        float width = float.IsFinite(context.AvailableWidth) && context.AvailableWidth > 0
            ? context.AvailableWidth : (float)ReferenceWidth;
        return new Size(width, MathF.Floor(width * .36f + .4f));
    }

    public static Size Measure(Size available)
    {
        float width = float.IsFinite(available.Width) && available.Width > 0f
            ? available.Width
            : (float)ReferenceWidth;
        return new Size(width, (float)(width * LiveVisitorsLand.Aspect));
    }

    public void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        Size size,
        ArcDesignTokens tokens,
        ArcMotionLevel motionLevel)
    {
        if (size.Width <= 0f || size.Height <= 0f)
        {
            return;
        }

        float cols = Analytics ? LiveVisitorsLand.DashboardWidth : LiveVisitorsLand.Columns;
        float rows = Analytics ? LiveVisitorsLand.DashboardHeight : LiveVisitorsLand.RowCount;
        float scale = MathF.Min(size.Width / cols, size.Height / rows);
        float offsetX = (size.Width - scale * cols) * 0.5f;
        float offsetY = (size.Height - scale * rows) * 0.5f;
        _lastScale = scale;
        _lastOffsetX = offsetX;
        _lastOffsetY = offsetY;
        _lastWidth = size.Width;
        _lastHeight = size.Height;

        // 1. Replay pre-baked static Natural Earth land dot matrix DisplayList (zero loops, zero allocations per frame!)
        Color landColor = Analytics
            ? ArcSpecialAiParts.WithAlpha(tokens.Foreground, .30f)
            : LiveVisitorsTokens.ResolveLandColor(tokens);
        var landList = EnsureLandDisplayList(size.Width, size.Height, scale, offsetX, offsetY, landColor);
        dc.DrawDisplayList(landList);

        // 2. Dynamic arrival pings & expanding rings
        Color pingColor = tokens.Accent;
        float sizeScale = Math.Clamp(size.Width / (float)ReferenceWidth, 0.55f, 1.2f);
        PingState? hoveredPing = null;

        for (int i = 0; i < _pings.Count; i++)
        {
            var ping = _pings[i];
            double age = _time - ping.Born;
            bool isEvent = ping.Kind != LiveVisitorsPingKind.Visit;

            double opacity = motionLevel == ArcMotionLevel.Off
                ? 1.0
                : Math.Clamp(age / EnterDuration, 0.0, 1.0);
            if (ping.Left is { } left)
            {
                opacity *= motionLevel == ArcMotionLevel.Off
                    ? 0.0
                    : 1.0 - Math.Clamp((_time - left) / ExitDuration, 0.0, 1.0);
            }
            if (opacity <= 0.001)
            {
                continue;
            }

            float cx = offsetX + (float)(ping.Gx * scale);
            float cy = offsetY + (float)(ping.Gy * scale);
            float dotR = (Analytics ? (isEvent ? 3.4f : 2.6f)
                : (isEvent ? LiveVisitorsTokens.EventPingDot : LiveVisitorsTokens.PingDot)) * sizeScale;
            bool isHovered = string.Equals(ping.Id, _hoveredPingId, StringComparison.Ordinal);
            if (isHovered)
            {
                hoveredPing = ping;
                dc.FillCircle(new Point(cx, cy), dotR + 4.5f * sizeScale, ArcSpecialAiParts.WithAlpha(pingColor, 0.22f * (float)opacity));
                dotR *= 1.25f;
            }

            dc.FillCircle(
                new Point(cx, cy),
                dotR,
                ArcSpecialAiParts.WithAlpha(pingColor, pingColor.A * (float)opacity));

            if (motionLevel == ArcMotionLevel.Full && age >= 0.0 && age < RingDuration)
            {
                double t = age / RingDuration;
                double inv = 1.0 - t;
                double eased = 1.0 - inv * inv * inv;
                float reachMax = (Analytics ? (isEvent ? 18.7f : 10.4f)
                    : (isEvent ? LiveVisitorsTokens.EventRingReach : LiveVisitorsTokens.RingReach)) * sizeScale;
                float reach = dotR + (reachMax - dotR) * (float)eased;
                double ringOpacity = (isEvent ? 0.85 : 0.55) * (1.0 - t) * opacity;
                if (ringOpacity > 0.001 && reach > 0.2f)
                {
                    float strokeWidth = isEvent ? LiveVisitorsTokens.EventRingThickness : LiveVisitorsTokens.RingThickness;
                    var ringColor = ArcSpecialAiParts.WithAlpha(pingColor, pingColor.A * (float)ringOpacity);
                    var ringRect = new Rect(cx - reach, cy - reach, reach * 2f, reach * 2f);
                    dc.StrokeRoundRect(new RoundRect(ringRect, reach), ringColor, new Stroke(strokeWidth));
                }
            }
        }

        // 3. External row-hover city highlight ring
        if (_highlightedLocation is { } hl)
        {
            float hx = offsetX + (float)(hl.Gx * scale);
            float hy = offsetY + (float)(hl.Gy * scale);
            float hr = LiveVisitorsTokens.EventPingDot * sizeScale + 5f * sizeScale;
            dc.FillCircle(new Point(hx, hy), hr, ArcSpecialAiParts.WithAlpha(pingColor, 0.20f));
            dc.FillCircle(new Point(hx, hy), LiveVisitorsTokens.EventPingDot * sizeScale, pingColor);
        }

        // 4. Conversion city label pill (2 s lifetime, 160 ms fade in/out)
        bool drewConversionLabel = false;
        if (_labelCity is { Length: > 0 } city)
        {
            double age = _time - _labelBorn;
            if (age < LabelDuration)
            {
                double labelOpacity = motionLevel == ArcMotionLevel.Off
                    ? 1.0
                    : Math.Clamp(Math.Min(age / LabelFade, (LabelDuration - age) / LabelFade), 0.0, 1.0);
                if (labelOpacity > 0.005)
                {
                    var layout = EnsureLabelLayout(textEngine, city, ref _labelLayout, ref _labelLayoutEngine, ref _labelLayoutText);
                    DrawCityPill(dc, layout, offsetX + (float)(_labelGx * scale), offsetY + (float)(_labelGy * scale), sizeScale, (float)labelOpacity, size, tokens, _country);
                    drewConversionLabel = true;
                }
            }
        }

        // 5. Optional hover pill for hovered ping or hovered event row (when conversion label is not active)
        if (!drewConversionLabel)
        {
            if (hoveredPing is { City.Length: > 0 })
            {
                var layout = EnsureLabelLayout(textEngine, hoveredPing.City, ref _hoverLayout, ref _hoverLayoutEngine, ref _hoverLayoutText);
                DrawCityPill(dc, layout, offsetX + (float)(hoveredPing.Gx * scale), offsetY + (float)(hoveredPing.Gy * scale), sizeScale, 1f, size, tokens);
            }
            else if (_highlightedLocation is { City.Length: > 0 } hlCity)
            {
                var layout = EnsureLabelLayout(textEngine, hlCity.City, ref _hoverLayout, ref _hoverLayoutEngine, ref _hoverLayoutText);
                DrawCityPill(dc, layout, offsetX + (float)(hlCity.Gx * scale), offsetY + (float)(hlCity.Gy * scale), sizeScale, 1f, size, tokens);
            }
        }
    }

    private DisplayList EnsureLandDisplayList(float width, float height, float scale, float offsetX, float offsetY, Color landColor)
    {
        var key = (
            (int)MathF.Round(width * 2f),
            (int)MathF.Round(height * 2f),
            LiveVisitorsTokens.PackRgba(landColor));

        if (_landDisplayList is not null && _landCacheKey == key)
        {
            return _landDisplayList;
        }

        var cells = Analytics ? LiveVisitorsLand.DashboardCells : LiveVisitorsLand.Cells;
        float dotR = Analytics ? .19f * scale : MathF.Max(0.75f, (float)(LiveVisitorsLand.DotRadius * scale));
        using var rec = new DrawingContext(cells.Length + 8);
        for (int i = 0; i < cells.Length; i++)
        {
            var cell = cells[i];
            rec.FillCircle(new Point(offsetX + cell.Cx * scale, offsetY + cell.Cy * scale), dotR, landColor);
        }

        _landDisplayList = rec.Finish();
        _landCacheKey = key;
        LandCacheBuildCount++;
        return _landDisplayList;
    }

    private TextLayout EnsureLabelLayout(
        TextEngine textEngine,
        string city,
        ref TextLayout? cached,
        ref TextEngine? cachedEngine,
        ref string? cachedText)
    {
        if (cached is not null && ReferenceEquals(cachedEngine, textEngine) && string.Equals(cachedText, city, StringComparison.Ordinal))
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = Analytics ? 12 : LiveVisitorsTokens.MapLabelFontSize,
            FontWeight = Analytics ? FontWeight.Normal : FontWeight.Medium,
            Color = Color.Black,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };
        cached = textEngine.CreateLayout(city, para, float.PositiveInfinity);
        cachedEngine = textEngine;
        cachedText = city;
        return cached;
    }

    private void DrawCityPill(
        DrawingContext dc,
        TextLayout text,
        float anchorX,
        float anchorY,
        float sizeScale,
        float opacity,
        Size bounds,
        ArcDesignTokens tokens,
        string? country = null)
    {
        if (Analytics)
        {
            float width = text.Width + (country is null ? 18 : 40);
            float left = Math.Clamp(anchorX, bounds.Width * .22f, bounds.Width * .78f) - width / 2f;
            float top = Math.Max(8, anchorY - 34);
            var label = new RoundRect(new Rect(left + .5f, top + .5f, width - 1, 23), 8);
            dc.DrawBoxShadow(label, new BoxShadow(0, 2, 5, -1, ArcSpecialAiParts.WithAlpha(Color.Black, .07f * opacity)));
            dc.FillRoundRect(label, ArcSpecialAiParts.WithAlpha(tokens.Surface, opacity));
            dc.StrokeRoundRect(label, ArcSpecialAiParts.WithAlpha(tokens.Border, opacity), new Stroke(1));
            if (country is not null) LiveVisitorsFlags.Paint(dc, country, new Rect(left + 9, top + 6, 16, 12), opacity);
            text.Paint(dc, new Point(left + width - 9 - text.Width, top + (24 - text.Height) / 2),
                new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, opacity)));
            return;
        }

        const float padX = 6f;
        const float padY = 2f;
        float pillW = text.Width + padX * 2f;
        float pillH = text.Height + padY * 2f;
        float gap = LiveVisitorsTokens.EventPingDot * sizeScale + 6f;
        float x = Math.Clamp(anchorX - pillW * 0.5f, 0f, MathF.Max(0f, bounds.Width - pillW));
        float y = anchorY - gap - pillH;
        if (y < 0f)
        {
            y = anchorY + gap;
        }

        var rect = new Rect(x, y, pillW, pillH);
        var rrect = new RoundRect(rect, pillH * 0.5f);
        dc.FillRoundRect(rrect, ArcSpecialAiParts.WithAlpha(tokens.SurfaceRaised, tokens.SurfaceRaised.A * opacity));
        dc.StrokeRoundRect(rrect, ArcSpecialAiParts.WithAlpha(tokens.Border, tokens.Border.A * opacity), new Stroke(1f));
        text.Paint(dc, new Point(x + padX, y + padY), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * opacity)));
    }
}
