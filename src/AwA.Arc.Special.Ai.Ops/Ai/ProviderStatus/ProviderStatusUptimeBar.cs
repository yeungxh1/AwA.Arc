using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the 30-day or 90-day segmented uptime bar (1:1 port of official
/// <c>TKCode.Arc.ProviderStatusUptimeBar</c>):
/// <list type="bullet">
///   <item>All 30 or 90 ticks drawn in a single <see cref="DrawingSurface"/> (zero child elements per tick).</item>
///   <item>Smooth 240 ms OKLab color transition (<see cref="Oklch.MixOklab"/> + Arc standard easing) when a day's health changes; <see cref="ArcMotionLevel.Off"/> and theme changes snap immediately.</item>
///   <item>Hovered / keyboard-selected day tick lifts by <c>TickLift</c> (2 px top &amp; bottom) with zero DOM rebuilds.</item>
///   <item>Full keyboard model (<c>ArrowLeft</c>, <c>ArrowRight</c>, <c>Home</c>, <c>End</c>, <c>Escape</c>) + focus ring.</item>
/// </list>
/// </summary>
internal sealed class ProviderStatusUptimeBarEngine
{
    /// <summary>Seconds a tick takes to recolor in OKLab.</summary>
    public const double ColorDuration = 0.24;

    /// <summary>How far a touch moves before it counts as a sideways scrub.</summary>
    public const float DragSlop = 6f;

    private struct TickState
    {
        public Color From;
        public double Start;
        public bool Moving;
    }

    private ProviderStatusDayCell[] _cells;
    private TickState[] _ticks;
    private double _now;
    private bool _hasDays;
    internal bool Dashboard { get; set; }
    private int _active = -1;
    private int _keyboard;
    private bool _keyboardFocus;
    private bool _isFocused;
    private bool _isPointerOver;
    private bool _isNarrow;
    private uint _lastThemeSignature;
    private float _lastWidth = 180f;

    // Touch/pointer drag scrub tracking
    private Point? _dragStart;
    private bool _scrubbing;

    public ProviderStatusUptimeBarEngine(int windowDays = ProviderStatusFormat.WindowDays)
    {
        int count = Math.Clamp(windowDays, 7, 180);
        _cells = new ProviderStatusDayCell[count];
        _ticks = new TickState[count];
        _keyboard = count - 1;
    }

    /// <summary>Number of day ticks shown (30 or 90).</summary>
    public int Count => _cells.Length;

    /// <summary>Currently active day index (hover or keyboard), or -1.</summary>
    public int ActiveIndex => _active;

    /// <summary>Day index the keyboard moves from (defaults to Today = Count - 1).</summary>
    public int KeyboardIndex => _keyboard;

    /// <summary>The days drawn, oldest first.</summary>
    public ProviderStatusDayCell[] Cells => _cells;

    /// <summary>True while any tick is recoloring in OKLab.</summary>
    public bool IsRecoloring => AnyMoving();

    /// <summary>Whether the bar is currently keyboard-focused.</summary>
    public bool IsFocused => _isFocused;

    /// <summary>Whether the bar is rendered in narrow mode (22 px tick height vs 24 px).</summary>
    public bool IsNarrow
    {
        get => _isNarrow;
        set => _isNarrow = value;
    }

    /// <summary>Last painted/measured width of the bar.</summary>
    public float LastWidth => _lastWidth;

    /// <summary>Raised when the active day changes: (engine, index or -1, fromKeyboard).</summary>
    public event Action<ProviderStatusUptimeBarEngine, int, bool>? ActiveChanged;

    /// <summary>Updates the window of days; ticks whose health changed recolor over 240 ms in OKLab.</summary>
    public bool SetDays(ProviderStatusDayCell[] cells, ArcDesignTokens tokens, ArcMotionLevel motionLevel, bool isMounted)
    {
        if (cells.Length != _cells.Length)
        {
            _cells = new ProviderStatusDayCell[cells.Length];
            _ticks = new TickState[cells.Length];
            _hasDays = false;
            _active = Math.Min(_active, cells.Length - 1);
            _keyboard = cells.Length - 1;
        }

        bool animate = _hasDays && isMounted && motionLevel != ArcMotionLevel.Off;
        bool moving = false;
        for (int i = 0; i < cells.Length; i++)
        {
            var nextHealth = cells[i].Health;
            ref var tick = ref _ticks[i];
            if (animate && _cells[i].Health != nextHealth)
            {
                tick.From = ColorAt(i, _now, tokens);
                tick.Start = _now;
                tick.Moving = true;
                moving = true;
            }
            else if (!animate)
            {
                tick.Moving = false;
            }
            _cells[i] = cells[i];
        }

        _hasDays = true;
        return moving;
    }

    /// <summary>Cancels any in-flight tick recolor transitions (used when theme changes or motion switches to Off).</summary>
    public void SnapColors()
    {
        for (int i = 0; i < _ticks.Length; i++)
        {
            _ticks[i].Moving = false;
        }
    }

    /// <summary>Activates day <paramref name="index"/> (or clears with -1) and notifies the card.</summary>
    public bool SetActive(int index, bool fromKeyboard)
    {
        int clamped = index < 0 ? -1 : Math.Min(index, _cells.Length - 1);
        if (clamped >= 0)
        {
            _keyboard = clamped;
        }
        if (_active == clamped && !fromKeyboard)
        {
            return false;
        }
        _active = clamped;
        ActiveChanged?.Invoke(this, clamped, fromKeyboard);
        return true;
    }

    /// <summary>Clears active state silently on unmount.</summary>
    public void Reset()
    {
        SnapColors();
        _active = -1;
        _isFocused = false;
        _keyboardFocus = false;
        _isPointerOver = false;
        _dragStart = null;
        _scrubbing = false;
    }

    /// <summary>Advances the recolor clock by <paramref name="dt"/> seconds; returns true while still recoloring.</summary>
    public bool Step(double dt)
    {
        if (!AnyMoving())
        {
            return false;
        }
        _now += Math.Max(0.0, dt);
        bool still = false;
        for (int i = 0; i < _ticks.Length; i++)
        {
            if (_ticks[i].Moving)
            {
                if (_now >= _ticks[i].Start + ColorDuration)
                {
                    _ticks[i].Moving = false;
                }
                else
                {
                    still = true;
                }
            }
        }
        return still;
    }

    /// <summary>Advances the recolor clock manually for deterministic unit tests.</summary>
    public void Advance(double seconds)
    {
        _now += Math.Max(0.0, seconds);
        for (int i = 0; i < _ticks.Length; i++)
        {
            if (_ticks[i].Moving && _now >= _ticks[i].Start + ColorDuration)
            {
                _ticks[i].Moving = false;
            }
        }
    }

    /// <summary>Tick rectangle of day <paramref name="index"/> in bar-local coordinates (at rest).</summary>
    public Rect TickRect(int index, float? widthOverride = null)
    {
        float w = widthOverride ?? _lastWidth;
        if (w <= 0f) w = 180f;
        int count = Math.Max(1, _cells.Length);
        int clamped = Math.Clamp(index, 0, count - 1);
        float gap = GapForCount(count, w);
        float tickW = TickWidth(w, count, gap);
        float tickH = _isNarrow ? Dashboard ? 20f : ProviderStatusTokens.NarrowTickHeight : ProviderStatusTokens.TickHeight;
        return new Rect(clamped * (tickW + gap), ProviderStatusTokens.TickLift, tickW, tickH);
    }

    /// <summary>Maps bar-local <paramref name="x"/> to the nearest day index (gaps included).</summary>
    public int IndexAt(double x, float? widthOverride = null)
    {
        float w = widthOverride ?? _lastWidth;
        int count = _cells.Length;
        if (w <= 0f || count <= 0)
        {
            return -1;
        }
        double step = w / (double)count;
        return Math.Clamp((int)Math.Floor(x / step), 0, count - 1);
    }

    /// <summary>Resting color of a day's health.</summary>
    public static Color RestColor(ProviderStatusHealth? health, ArcDesignTokens tokens)
        => ProviderStatusTokens.ResolveHealthColor(tokens, health);

    /// <summary>Current interpolated color of tick <paramref name="index"/>.</summary>
    public Color ColorAt(int index, ArcDesignTokens tokens) => ColorAt(index, _now, tokens);

    private Color ColorAt(int index, double now, ArcDesignTokens tokens)
    {
        ref var tick = ref _ticks[index];
        Color target = RestColor(_cells[index].Health, tokens);
        if (!tick.Moving)
        {
            return target;
        }
        double t = now - tick.Start;
        if (t >= ColorDuration)
        {
            return target;
        }
        if (t <= 0.0)
        {
            return tick.From;
        }
        return Oklch.MixOklab(tick.From, target, ProviderStatusTokens.StandardEase(t / ColorDuration));
    }

    private bool AnyMoving()
    {
        for (int i = 0; i < _ticks.Length; i++)
        {
            if (_ticks[i].Moving && _now < _ticks[i].Start + ColorDuration)
            {
                return true;
            }
        }
        return false;
    }

    // ---- Input handling ----

    public bool OnPointerMove(Point localPoint, float width, bool isPressed)
    {
        _isPointerOver = true;
        if (width > 0f) _lastWidth = width;
        if (_dragStart is { } start && !_scrubbing && isPressed)
        {
            float dx = MathF.Abs(localPoint.X - start.X);
            float dy = MathF.Abs(localPoint.Y - start.Y);
            if (dx > DragSlop && dx > dy)
            {
                _scrubbing = true;
            }
            else if (dy > DragSlop)
            {
                _dragStart = null;
            }
        }
        return SetActive(IndexAt(localPoint.X, width), fromKeyboard: false);
    }

    public bool OnPointerDown(Point localPoint, float width)
    {
        _isPointerOver = true;
        if (width > 0f) _lastWidth = width;
        _dragStart = localPoint;
        _scrubbing = false;
        return SetActive(IndexAt(localPoint.X, width), fromKeyboard: false);
    }

    public void OnPointerUp()
    {
        _dragStart = null;
        _scrubbing = false;
    }

    public bool OnPointerLeave()
    {
        _isPointerOver = false;
        _dragStart = null;
        _scrubbing = false;
        if (_keyboardFocus && _isFocused)
        {
            return SetActive(_keyboard, fromKeyboard: false);
        }
        return SetActive(-1, fromKeyboard: false);
    }

    public bool OnFocus()
    {
        _isFocused = true;
        _keyboardFocus = true;
        return SetActive(_keyboard, fromKeyboard: true);
    }

    public bool OnBlur()
    {
        _isFocused = false;
        _keyboardFocus = false;
        if (!_isPointerOver)
        {
            return SetActive(-1, fromKeyboard: false);
        }
        return false;
    }

    public bool OnKeyDown(string key)
    {
        int count = _cells.Length;
        if (count <= 0)
        {
            return false;
        }
        int from = _active >= 0 ? _active : _keyboard;
        int? next = key switch
        {
            "ArrowLeft" => Math.Max(0, from - 1),
            "ArrowRight" => Math.Min(count - 1, from + 1),
            "Home" => 0,
            "End" => count - 1,
            _ => null,
        };
        if (next is { } idx)
        {
            _keyboardFocus = true;
            SetActive(idx, fromKeyboard: true);
            return true;
        }
        if (string.Equals(key, "Escape", StringComparison.Ordinal) && _active >= 0)
        {
            SetActive(-1, fromKeyboard: true);
            return true;
        }
        return false;
    }

    // ---- Measure & Paint ----

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 180f;
        float h = (_isNarrow ? Dashboard ? 20f : ProviderStatusTokens.NarrowTickHeight : ProviderStatusTokens.TickHeight) + 2f * ProviderStatusTokens.TickLift;
        return new Size(w, h);
    }

    public void Paint(DrawingContext dc, Size size, ArcDesignTokens tokens)
    {
        if (size.Width <= 0.5f || size.Height <= 0.5f)
        {
            return;
        }
        _lastWidth = size.Width;

        // Snap ongoing recolors if theme palette switched
        uint sig = ProviderStatusTokens.PackRgba(tokens.Success)
            ^ (ProviderStatusTokens.PackRgba(tokens.Warning) * 31u)
            ^ (ProviderStatusTokens.PackRgba(tokens.Danger) * 131u)
            ^ (ProviderStatusTokens.PackRgba(tokens.Border) * 997u);
        if (_lastThemeSignature != 0u && _lastThemeSignature != sig)
        {
            SnapColors();
        }
        _lastThemeSignature = sig;

        int count = _cells.Length;
        if (count <= 0)
        {
            return;
        }

        float gap = GapForCount(count, size.Width);
        float tickW = TickWidth(size.Width, count, gap);
        float lift = ProviderStatusTokens.TickLift;
        float restH = MathF.Max(4f, size.Height - 2f * lift);
        float radius = MathF.Min(ProviderStatusTokens.TickCornerRadius, tickW * 0.5f);

        for (int i = 0; i < count; i++)
        {
            float x = i * (tickW + gap);
            bool active = i == _active;
            var rect = active
                ? new Rect(x, 0f, tickW, restH + 2f * lift)
                : new Rect(x, lift, tickW, restH);

            Color fill = ColorAt(i, _now, tokens);
            if (Dashboard)
            {
                if (_cells[i].Health == ProviderStatusHealth.Operational)
                    fill = Oklch.MixOklab(fill, tokens.Surface, .18);
                if (_active >= 0 && !active) fill = ArcSpecialAiParts.WithAlpha(fill, .46f);
            }
            if (active && _cells[i].IsEmpty)
            {
                fill = Oklch.MixOklab(fill, tokens.Foreground, 0.22);
            }
            dc.FillRoundRect(new RoundRect(rect, radius), fill);
        }

        if (_keyboardFocus && _isFocused)
        {
            var ringRect = new Rect(-3f, -3f, size.Width + 6f, size.Height + 6f);
            dc.StrokeRoundRect(new RoundRect(ringRect, 6f), tokens.FocusRing, new Stroke(2f));
        }
    }

    private static float GapForCount(int count, float width)
    {
        if (count <= 45)
        {
            return ProviderStatusTokens.TickGap;
        }
        return width < 220f ? 0.75f : ProviderStatusTokens.TickGapDense;
    }

    private static float TickWidth(float width, int count, float gap)
        => MathF.Max(1f, (width - (count - 1) * gap) / count);
}
