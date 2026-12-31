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
/// Retained header status indicator renderer (1:1 port of <c>LiveVisitorsStatusDot</c> + <c>ArcContentSwap</c>):
/// draws an 8 px status dot with a 1.6 s expanding pulse ring (0.75 active share, 2.6× scale, quadratic ease-out,
/// Full motion only while live and unpaused) and a 160 ms crossfading status word in a fixed reserved width.
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class LiveVisitorsHeaderEngine
{
    internal const double PulsePeriod = 1.6;
    internal const double PulseShare = 0.75;
    internal const double CrossfadeDuration = 0.16;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    private double _pulsePhase;
    private bool _isPulsing;

    private string _currentWord = string.Empty;
    private string? _previousWord;
    private double _fadeProgress = 1.0;

    private TextEngine? _lastEngine;
    private readonly Dictionary<string, TextLayout> _wordLayouts = new(8, StringComparer.Ordinal);
    private float _reservedTextWidth = 84f;

    internal bool Analytics { get; set; }

    public bool IsPulsing => _isPulsing;

    public string CurrentWord => _currentWord;

    public bool IsAnimating(ArcMotionLevel motionLevel)
        => (_isPulsing && motionLevel == ArcMotionLevel.Full) || _fadeProgress < 1.0;

    public void SetPulsing(bool pulsing, ArcMotionLevel motionLevel)
    {
        if (_isPulsing == pulsing)
        {
            return;
        }
        _isPulsing = pulsing;
        if (pulsing)
        {
            _pulsePhase = 0.0;
        }
        if (motionLevel != ArcMotionLevel.Full)
        {
            _pulsePhase = 0.0;
        }
    }

    public void SetStatusWord(string word, ArcMotionLevel motionLevel, bool instant)
    {
        word ??= string.Empty;
        if (string.Equals(_currentWord, word, StringComparison.Ordinal))
        {
            return;
        }

        if (instant || string.IsNullOrEmpty(_currentWord) || motionLevel == ArcMotionLevel.Off)
        {
            _previousWord = null;
            _currentWord = word;
            _fadeProgress = 1.0;
        }
        else
        {
            _previousWord = _currentWord;
            _currentWord = word;
            _fadeProgress = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool moving = false;
        if (_isPulsing && motionLevel == ArcMotionLevel.Full)
        {
            _pulsePhase = (_pulsePhase + dt) % PulsePeriod;
            moving = true;
        }

        if (_fadeProgress < 1.0)
        {
            if (motionLevel == ArcMotionLevel.Off)
            {
                _fadeProgress = 1.0;
                _previousWord = null;
            }
            else
            {
                _fadeProgress = Math.Min(1.0, _fadeProgress + dt / CrossfadeDuration);
                if (_fadeProgress >= 1.0)
                {
                    _previousWord = null;
                }
                else
                {
                    moving = true;
                }
            }
        }

        return moving;
    }

    public Size Measure(TextEngine textEngine, LiveVisitorsLabels labels)
    {
        EnsureReservedWidth(textEngine, labels);
        float w = LiveVisitorsTokens.StatusDotSize + LiveVisitorsTokens.StatusGap + _reservedTextWidth + 4f;
        return new Size(w, Analytics ? 20f : LiveVisitorsTokens.HeaderHeight);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        Size size,
        ArcDesignTokens tokens,
        LiveVisitorsConnection connection,
        bool isPaused,
        bool isEmpty,
        LiveVisitorsLabels labels,
        ArcMotionLevel motionLevel)
    {
        EnsureReservedWidth(textEngine, labels);

        Color dotColor = LiveVisitorsTokens.ResolveStatusColor(tokens, connection, isPaused, isEmpty);
        float cy = size.Height * 0.5f;
        if (Analytics)
        {
            if (_previousWord is { Length: > 0 } previous && _fadeProgress < .625)
                PaintBadge(dc, textEngine, cy, previous, labels, tokens, (float)(1 - _fadeProgress / .625));
            PaintBadge(dc, textEngine, cy, _currentWord, labels, tokens, (float)LiveVisitorsTokens.StandardEase(_fadeProgress));
            return;
        }
        float dotR = LiveVisitorsTokens.StatusDotSize * 0.5f;
        float dotCx = dotR;

        // Expanding pulse ring (Full motion only, during first 75% of the 1.6s period)
        if (_isPulsing && motionLevel == ArcMotionLevel.Full && _pulsePhase < PulsePeriod * PulseShare)
        {
            double t = _pulsePhase / (PulsePeriod * PulseShare);
            double inv = 1.0 - t;
            double eased = 1.0 - inv * inv;
            float reach = dotR * (1f + (LiveVisitorsTokens.StatusPulseScale - 1f) * (float)eased);
            float alpha = (float)(0.45 * (1.0 - t));
            if (alpha > 0.005f)
            {
                dc.FillCircle(new Point(dotCx, cy), reach, ArcSpecialAiParts.WithAlpha(dotColor, dotColor.A * alpha));
            }
        }

        dc.FillCircle(new Point(dotCx, cy), dotR, dotColor);

        // Status word with 160ms crossfade
        float textX = LiveVisitorsTokens.StatusDotSize + LiveVisitorsTokens.StatusGap;
        float tFade = (float)LiveVisitorsTokens.StandardEase(_fadeProgress);
        if (_previousWord is { Length: > 0 } prev && tFade < 0.999f)
        {
            var prevLayout = GetWordLayout(textEngine, prev);
            float prevY = cy - prevLayout.Height * 0.5f;
            prevLayout.Paint(dc, new Point(textX, prevY), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * (1f - tFade))));
        }

        if (_currentWord.Length > 0)
        {
            var currLayout = GetWordLayout(textEngine, _currentWord);
            float currY = cy - currLayout.Height * 0.5f;
            currLayout.Paint(dc, new Point(textX, currY), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * tFade)));
        }
    }

    private void PaintBadge(DrawingContext dc, TextEngine engine, float cy, string word,
        LiveVisitorsLabels labels, ArcDesignTokens tokens, float opacity)
    {
        if (opacity <= .001f || word.Length == 0) return;
        var layout = GetWordLayout(engine, word);
        var color = word == labels.Live ? tokens.Success : word == labels.Offline ? tokens.Danger :
            word == labels.Reconnecting ? tokens.Warning : tokens.TextSecondary;
        var rect = new RoundRect(new Rect(.5f, cy - 10.5f, layout.Width + 17f, 21), 10.5f);
        dc.FillRoundRect(rect, ArcSpecialAiParts.WithAlpha(color, opacity * (tokens.IsDark ? .12f : .07f)));
        dc.StrokeRoundRect(rect, ArcSpecialAiParts.WithAlpha(color, opacity * .14f), new Stroke(1f));
        layout.Paint(dc, new Point(9, cy - layout.Height / 2f), new Paint(ArcSpecialAiParts.WithAlpha(color, opacity)));
    }

    private void EnsureReservedWidth(TextEngine engine, LiveVisitorsLabels labels)
    {
        if (!ReferenceEquals(_lastEngine, engine))
        {
            _lastEngine = engine;
            _wordLayouts.Clear();
        }

        float maxW = 0f;
        maxW = MathF.Max(maxW, GetWordLayout(engine, labels.Live).Width);
        maxW = MathF.Max(maxW, GetWordLayout(engine, labels.Paused).Width);
        maxW = MathF.Max(maxW, GetWordLayout(engine, labels.Connecting).Width);
        maxW = MathF.Max(maxW, GetWordLayout(engine, labels.Reconnecting).Width);
        maxW = MathF.Max(maxW, GetWordLayout(engine, labels.Offline).Width);
        maxW = MathF.Max(maxW, GetWordLayout(engine, labels.NoData).Width);
        _reservedTextWidth = MathF.Ceiling(maxW);
    }

    private TextLayout GetWordLayout(TextEngine engine, string word)
    {
        if (!ReferenceEquals(_lastEngine, engine))
        {
            _lastEngine = engine;
            _wordLayouts.Clear();
        }
        if (_wordLayouts.TryGetValue(word, out var cached))
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = LiveVisitorsTokens.StatusFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };
        var layout = engine.CreateLayout(word, para, float.PositiveInfinity);
        if (_wordLayouts.Count > 24)
        {
            _wordLayouts.Clear();
        }
        _wordLayouts[word] = layout;
        return layout;
    }
}

/// <summary>
/// Retained place-value-keyed rolling odometer count renderer for <see cref="LiveVisitors"/> (1:1 port of official
/// <c>TKCode.Arc.Primitives.RollingDigits</c> configured with <c>CountRoll = Tween(280ms, CSS ease-out)</c>,
/// <c>IsShortestTurn = false</c>, <c>36px</c> display medium, <c>-1px</c> letter spacing, plus trailing
/// <c>labels.People(count)</c> text and connecting placeholder bar). Zero DOM rebuilds per frame.
/// </summary>
internal sealed class LiveVisitorsCountEngine
{
    internal const double CountRollDuration = 0.28;

    private static readonly string[] s_displayFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly record struct ColumnKey(char Kind, int Index);

    private sealed class Column
    {
        public required ColumnKey Key { get; init; }
        public bool IsDigit { get; init; }
        public int Digit { get; set; }
        public double Target { get; set; }

        // 280ms CSS ease-out wheel tween
        public double Position { get; set; }
        public double TweenStart { get; set; }
        public double TweenElapsed { get; set; }
        public bool PositionAnimating { get; set; }

        // Column width presence morph spring (ArcMotionPresets.Morph)
        public double Presence { get; set; } = 1.0;
        public double PresenceVel { get; set; }
        public double PresenceTarget { get; set; } = 1.0;
        public double PresenceX0 { get; set; }
        public double PresenceV0 { get; set; }
        public double PresenceElapsed { get; set; }
        public bool PresenceAnimating { get; set; }

        public bool Leaving { get; set; }
        public bool Claimed { get; set; }
    }

    private List<Column> _columns = new(8);
    private List<Column> _nextColumns = new(8);

    private readonly TextLayout?[] _digitLayouts = new TextLayout?[10];
    private TextLayout? _commaLayout;
    private TextEngine? _lastGlyphEngine;
    private float _digitCellWidth = 20f;
    private float _commaWidth = 9f;
    private float _digitLineHeight = 38f;

    private TextLayout? _peopleLayout;
    private TextEngine? _lastPeopleEngine;
    private string? _lastPeopleText;
    private float _lastPeopleMaxWidth = -1f;

    private int _value;
    private bool _hasValue;
    private bool _isPlaceholder;
    private string _peopleText = "people on the site now";

    internal bool Analytics { get; set; }

    public int Value => _value;

    public bool IsPlaceholder => _isPlaceholder;

    public string PeopleText => _peopleText;

    /// <summary>Wheel targets of the active digit columns, most significant first (1:1 test parity).</summary>
    internal double[] WheelTargets
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsDigit && !_columns[i].Leaving) count++;
            }
            var res = new double[count];
            int idx = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsDigit && !_columns[i].Leaving) res[idx++] = _columns[i].Target;
            }
            return res;
        }
    }

    /// <summary>Current fractional wheel positions of the active digit columns, most significant first (1:1 test parity).</summary>
    internal double[] WheelPositions
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsDigit && !_columns[i].Leaving) count++;
            }
            var res = new double[count];
            int idx = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsDigit && !_columns[i].Leaving) res[idx++] = _columns[i].Position;
            }
            return res;
        }
    }

    public bool IsAnimating
    {
        get
        {
            if (_isPlaceholder) return false;
            for (int i = 0; i < _columns.Count; i++)
            {
                var c = _columns[i];
                if (c.PositionAnimating || c.PresenceAnimating)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public void SetState(int count, string peopleText, bool isPlaceholder, ArcMotionLevel motionLevel, bool instant)
    {
        count = Math.Max(0, count);
        _isPlaceholder = isPlaceholder;
        _peopleText = peopleText ?? string.Empty;

        bool animate = !instant && _hasValue && motionLevel == ArcMotionLevel.Full && !isPlaceholder;
        int direction = !_hasValue ? 1 : (count >= _value ? 1 : -1);
        bool valueChanged = !_hasValue || count != _value;
        _value = count;
        _hasValue = true;

        if (!valueChanged && _columns.Count > 0)
        {
            if (!animate && IsAnimating)
            {
                Snap();
            }
            return;
        }

        RebuildColumns(count, direction, animate);
    }

    public void Snap()
    {
        for (int i = _columns.Count - 1; i >= 0; i--)
        {
            var col = _columns[i];
            if (col.Leaving)
            {
                _columns.RemoveAt(i);
                continue;
            }
            col.Position = col.Target;
            col.PositionAnimating = false;
            col.Presence = 1.0;
            col.PresenceVel = 0.0;
            col.PresenceTarget = 1.0;
            col.PresenceAnimating = false;
        }
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (motionLevel != ArcMotionLevel.Full)
        {
            if (IsAnimating)
            {
                Snap();
            }
            return false;
        }

        if (dt <= 0.0)
        {
            return IsAnimating;
        }

        bool moving = false;
        var morphSpec = ArcMotionPresets.Morph;

        for (int i = _columns.Count - 1; i >= 0; i--)
        {
            var col = _columns[i];

            if (col.PositionAnimating)
            {
                col.TweenElapsed += dt;
                double t = col.TweenElapsed / CountRollDuration;
                if (t >= 1.0 - 1e-9)
                {
                    col.Position = col.Target;
                    col.PositionAnimating = false;
                }
                else
                {
                    double eased = LiveVisitorsTokens.CssEaseOut(t);
                    col.Position = col.TweenStart + (col.Target - col.TweenStart) * eased;
                    moving = true;
                }
            }

            if (col.PresenceAnimating)
            {
                col.PresenceElapsed += dt;
                var (dx, v) = SpringSolver.Evaluate(morphSpec, col.PresenceX0, col.PresenceV0, col.PresenceElapsed);
                col.Presence = col.PresenceTarget + dx;
                col.PresenceVel = v;
                if ((Math.Abs(dx) < 0.001 && Math.Abs(v) < 0.005) || col.PresenceElapsed > 4.0)
                {
                    col.Presence = col.PresenceTarget;
                    col.PresenceVel = 0.0;
                    col.PresenceAnimating = false;
                }
                else
                {
                    moving = true;
                }
            }

            if (col.Leaving && !col.PresenceAnimating && col.Presence <= 0.01)
            {
                _columns.RemoveAt(i);
            }
        }

        return moving;
    }

    public static Size Measure(Size available)
    {
        float width = float.IsFinite(available.Width) && available.Width > 0f ? available.Width : 360f;
        return new Size(width, LiveVisitorsTokens.CountLineHeight);
    }

    public void Paint(DrawingContext dc, TextEngine textEngine, Size size, ArcDesignTokens tokens)
    {
        if (size.Width <= 0f || size.Height <= 0f)
        {
            return;
        }

        EnsureGlyphs(textEngine);
        float centerY = size.Height * 0.5f;
        float rightX;

        if (_isPlaceholder)
        {
            float barH = LiveVisitorsTokens.BarHeight;
            var rect = new Rect(0f, (size.Height - barH) * 0.5f, LiveVisitorsTokens.CountPlaceholderWidth, barH);
            dc.FillRoundRect(new RoundRect(rect, LiveVisitorsTokens.BarCornerRadius), tokens.SurfaceMuted);
            rightX = LiveVisitorsTokens.CountPlaceholderWidth;
        }
        else
        {
            dc.Save();
            dc.ClipRect(new Rect(0f, 0f, size.Width, size.Height));

            rightX = DrawColumns(dc, 0f, centerY, tokens.Foreground);
            dc.Restore();
        }

        // Trailing people label ("people on the site now") with 8 px gap and ellipsis
        float labelX = rightX + LiveVisitorsTokens.CountLabelGap;
        float labelAvail = size.Width - labelX;
        if (labelAvail > 8f && _peopleText.Length > 0)
        {
            var peopleLayout = EnsurePeopleLayout(textEngine, _peopleText, labelAvail);
            float ly = centerY - peopleLayout.Height * 0.5f + 2f;
            peopleLayout.Paint(dc, new Point(labelX, ly), new Paint(tokens.TextSecondary));
        }
    }

    internal bool PageCount { get; init; }

    internal void PaintPageCount(DrawingContext dc, TextEngine engine, float right, float center, Color color)
    {
        EnsureGlyphs(engine);
        float x = right;
        foreach (var col in _columns)
            x -= (col.IsDigit ? _digitCellWidth : _commaWidth) * (float)Math.Clamp(col.Presence, 0, 1);
        dc.Save();
        dc.ClipRect(new Rect(x - 1, center - 10, right - x + 2, 20));
        DrawColumns(dc, x, center, color);
        dc.Restore();
    }

    private float DrawColumns(DrawingContext dc, float x, float centerY, Color color)
    {
        double pitch = PageCount ? 20 : Analytics ? 25 : LiveVisitorsTokens.CountFontSize;
        for (int i = 0; i < _columns.Count; i++)
        {
            var col = _columns[i];
            float presence = (float)Math.Clamp(col.Presence, 0.0, 1.0);
            if (presence <= 0.005f)
            {
                continue;
            }

            if (col.IsDigit)
            {
                float colW = _digitCellWidth * presence;
                DrawDigitWheel(dc, x, colW, centerY, col.Position, pitch, color, presence);
                x += colW;
            }
            else if (_commaLayout is { } comma)
            {
                float colW = _commaWidth * presence;
                float lx = x + (colW - comma.Width) * 0.5f;
                float ly = centerY - comma.Height * 0.5f;
                comma.Paint(dc, new Point(lx, ly), new Paint(ArcSpecialAiParts.WithAlpha(color, color.A * presence)));
                x += colW;
            }
        }
        return x;
    }

    private void DrawDigitWheel(
        DrawingContext dc,
        float x,
        float colWidth,
        float centerY,
        double position,
        double pitch,
        Color fg,
        float presence)
    {
        int centerIndex = (int)Math.Floor(position);
        for (int offset = -1; offset <= 2; offset++)
        {
            int slot = centerIndex + offset;
            double dist = slot - position;
            double falloff = 1.0 - Math.Abs(dist);
            if (falloff <= 0.01)
            {
                continue;
            }
            int digit = ((slot % 10) + 10) % 10;
            if (_digitLayouts[digit] is not { } layout)
            {
                continue;
            }
            float alpha = (float)Math.Clamp(falloff * presence, 0.0, 1.0);
            float dy = (float)(dist * pitch);
            float lx = x + (colWidth - layout.Width) * 0.5f;
            float ly = centerY - layout.Height * 0.5f + dy;
            layout.Paint(dc, new Point(lx, ly), new Paint(ArcSpecialAiParts.WithAlpha(fg, fg.A * alpha)));
        }
    }

    private void RebuildColumns(int count, int direction, bool animate)
    {
        string formatted = count.ToString("N0", CultureInfo.InvariantCulture);

        // Count total integer digits to assign place values (ones = 0, tens = 1, ...).
        int totalDigits = 0;
        for (int i = 0; i < formatted.Length; i++)
        {
            if (formatted[i] is >= '0' and <= '9') totalDigits++;
        }

        for (int i = 0; i < _columns.Count; i++)
        {
            _columns[i].Claimed = false;
        }

        _nextColumns.Clear();
        int place = totalDigits - 1;
        for (int i = 0; i < formatted.Length; i++)
        {
            char ch = formatted[i];
            if (ch is >= '0' and <= '9')
            {
                int digit = ch - '0';
                var key = new ColumnKey('i', place);
                var existing = FindUnclaimed(key);
                if (existing is not null)
                {
                    existing.Claimed = true;
                    existing.Leaving = false;
                    existing.Digit = digit;
                    UpdateDigitTarget(existing, digit, direction, animate);
                    StartPresence(existing, 1.0, animate);
                    _nextColumns.Add(existing);
                }
                else
                {
                    var fresh = new Column
                    {
                        Key = key,
                        IsDigit = true,
                        Digit = digit,
                        Target = digit,
                        Position = digit,
                        Presence = animate ? 0.0 : 1.0,
                        PresenceTarget = 1.0,
                    };
                    if (animate)
                    {
                        StartPresence(fresh, 1.0, true);
                    }
                    _nextColumns.Add(fresh);
                }
                place--;
            }
            else if (ch == ',')
            {
                var key = new ColumnKey('g', place + 1);
                var existing = FindUnclaimed(key);
                if (existing is not null)
                {
                    existing.Claimed = true;
                    existing.Leaving = false;
                    StartPresence(existing, 1.0, animate);
                    _nextColumns.Add(existing);
                }
                else
                {
                    var fresh = new Column
                    {
                        Key = key,
                        IsDigit = false,
                        Presence = animate ? 0.0 : 1.0,
                        PresenceTarget = 1.0,
                    };
                    if (animate)
                    {
                        StartPresence(fresh, 1.0, true);
                    }
                    _nextColumns.Add(fresh);
                }
            }
        }

        // Any unclaimed columns are leaving (shrink out smoothly on Morph spring if animating, else drop).
        if (animate)
        {
            for (int i = 0; i < _columns.Count; i++)
            {
                var old = _columns[i];
                if (!old.Claimed)
                {
                    old.Leaving = true;
                    StartPresence(old, 0.0, true);
                    _nextColumns.Insert(0, old);
                }
            }
        }

        (_columns, _nextColumns) = (_nextColumns, _columns);
    }

    private Column? FindUnclaimed(ColumnKey key)
    {
        for (int i = 0; i < _columns.Count; i++)
        {
            var c = _columns[i];
            if (!c.Claimed && c.Key == key)
            {
                return c;
            }
        }
        return null;
    }

    private static void UpdateDigitTarget(Column col, int nextDigit, int direction, bool animate)
    {
        int currentMod = (((int)Math.Round(col.Target) % 10) + 10) % 10;
        if (currentMod == nextDigit)
        {
            if (!animate)
            {
                col.Position = col.Target;
                col.PositionAnimating = false;
            }
            return;
        }

        double nextTarget;
        if (direction >= 0)
        {
            int delta = (nextDigit - currentMod + 10) % 10;
            nextTarget = col.Target + delta;
        }
        else
        {
            int delta = (currentMod - nextDigit + 10) % 10;
            nextTarget = col.Target - delta;
        }

        col.Target = nextTarget;
        if (animate)
        {
            col.TweenStart = col.Position;
            col.TweenElapsed = 0.0;
            col.PositionAnimating = true;
        }
        else
        {
            col.Position = nextTarget;
            col.PositionAnimating = false;
        }
    }

    private static void StartPresence(Column col, double target, bool animate)
    {
        col.PresenceTarget = target;
        if (!animate || (Math.Abs(col.Presence - target) < 0.001 && Math.Abs(col.PresenceVel) < 0.005))
        {
            col.Presence = target;
            col.PresenceVel = 0.0;
            col.PresenceAnimating = false;
            return;
        }
        col.PresenceX0 = col.Presence - target;
        col.PresenceV0 = col.PresenceVel;
        col.PresenceElapsed = 0.0;
        col.PresenceAnimating = true;
    }

    private void EnsureGlyphs(TextEngine engine)
    {
        if (ReferenceEquals(_lastGlyphEngine, engine) && _digitLayouts[0] is not null)
        {
            return;
        }
        _lastGlyphEngine = engine;
        var style = new TextStyle
        {
            FontFamilies = s_displayFonts,
            FontSize = PageCount ? 13 : Analytics ? 20 : LiveVisitorsTokens.CountFontSize,
            FontWeight = PageCount ? FontWeight.Normal : FontWeight.Medium,
            LetterSpacing = Analytics ? 0 : LiveVisitorsTokens.CountLetterSpacing,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };

        float maxW = 0f;
        float maxH = 0f;
        for (int d = 0; d < 10; d++)
        {
            var layout = engine.CreateLayout(d.ToString(CultureInfo.InvariantCulture), para, float.PositiveInfinity);
            _digitLayouts[d] = layout;
            if (layout.Width > maxW) maxW = layout.Width;
            if (layout.Height > maxH) maxH = layout.Height;
        }
        _commaLayout = engine.CreateLayout(",", para, float.PositiveInfinity);
        _digitCellWidth = PageCount ? 8.25f : Analytics ? 12.75f : MathF.Max(14f, MathF.Ceiling(maxW));
        _commaWidth = MathF.Max(6f, MathF.Ceiling(_commaLayout.Width));
        _digitLineHeight = Analytics ? 25 : MathF.Max(28f, maxH);
    }

    private TextLayout EnsurePeopleLayout(TextEngine engine, string text, float maxWidth)
    {
        float quantW = MathF.Floor(maxWidth);
        if (_peopleLayout is not null
            && ReferenceEquals(_lastPeopleEngine, engine)
            && string.Equals(_lastPeopleText, text, StringComparison.Ordinal)
            && MathF.Abs(_lastPeopleMaxWidth - quantW) <= 1f)
        {
            return _peopleLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = s_displayFonts,
            FontSize = Analytics ? 13 : 14,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = ParagraphStyle.HorizontalEllipsis,
        };
        _peopleLayout = engine.CreateLayout(text, para, MathF.Max(16f, quantW));
        _lastPeopleEngine = engine;
        _lastPeopleText = text;
        _lastPeopleMaxWidth = quantW;
        return _peopleLayout;
    }
}
