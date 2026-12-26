using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Zero-allocation audio waveform ring buffer and renderer mirroring official <c>TKCode.Arc.DictationWaveform</c> 1:1.
/// Fits as many 3 px rounded bars with 2 px gaps as the rect width holds, centered so no bar is ever clipped.
/// <list type="bullet">
/// <item><see cref="ArcMotionLevel.Full"/>: samples enter on the right every 60 ms and travel leftward; each bar eases
/// toward its ring sample with a 70 ms time constant.</item>
/// <item><see cref="ArcMotionLevel.Reduced"/>: bars stop travelling and pulse in place along <see cref="Profile"/>.</item>
/// <item><see cref="ArcMotionLevel.Off"/>: static row of 3 px dots.</item>
/// </list>
/// When <see cref="IsLive"/> turns off, bars smoothly settle back to dots and <see cref="Step"/> returns <see langword="false"/>.
/// </summary>
internal sealed class DictationWaveformEngine
{
    /// <summary>Ring holds more samples than any bar count the pill draws.</summary>
    internal const int Capacity = 192;

    /// <summary>A level sample enters on the right every 60 ms.</summary>
    internal const double SampleInterval = 0.06;

    /// <summary>Exponential bar easing time constant (seconds).</summary>
    private const double EaseTime = 0.07;

    private double[]? _samples;
    private double[]? _shown;
    private int _head;
    private double _clock;
    private double _smoothed;

    /// <summary>Width of one bar in px (default 3).</summary>
    public float BarWidth { get; set; } = DictationTokens.BarWidth;

    /// <summary>Gap between adjacent bars in px (default 2).</summary>
    public float BarGap { get; set; } = DictationTokens.BarGap;

    /// <summary>Minimum height of a silent bar — a circular dot (default 3).</summary>
    public float BarMinHeight { get; set; } = DictationTokens.BarMinHeight;

    /// <summary>True while audio is flowing; when false, bars settle cleanly to dots.</summary>
    public bool IsLive { get; set; }

    /// <summary>Returns the current audio level (0..1), read once per frame.</summary>
    public Func<double>? LevelSource { get; set; }

    /// <summary>Last measured or configured waveform width in px.</summary>
    public double Width { get; set; } = 94.0;

    /// <summary>Number of whole bars that fit inside <see cref="Width"/>.</summary>
    public int BarCount => Count(Width);

    /// <summary>Height fraction (0..1) bar <paramref name="fromRight"/> shows (0 = newest at the right).</summary>
    public double Shown(int fromRight) =>
        _shown is not null && (uint)fromRight < Capacity ? _shown[fromRight] : 0.0;

    /// <summary>True when every bar rests as a dot.</summary>
    public bool IsSettled
    {
        get
        {
            if (_shown is null) return true;
            for (int i = 0; i < Capacity; i++)
            {
                if (_shown[i] > 0.002)
                {
                    return false;
                }
            }
            return true;
        }
    }

    /// <summary>True when the waveform still needs animation frames.</summary>
    public bool NeedsFrames(ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            return false;
        }
        return IsLive || !IsSettled;
    }

    /// <summary>Immediately resets all samples and bar heights to dots.</summary>
    public void Reset()
    {
        if (_samples is not null) Array.Clear(_samples);
        if (_shown is not null) Array.Clear(_shown);
        _head = 0;
        _clock = 0.0;
        _smoothed = 0.0;
    }

    /// <summary>Advances the waveform by <paramref name="dt"/> seconds. Returns true while more frames are needed.</summary>
    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            if (!IsSettled)
            {
                Reset();
            }
            return false;
        }

        var samples = _samples ??= new double[Capacity];
        var shown = _shown ??= new double[Capacity];

        double clampedDt = Math.Clamp(dt, 0.0, 0.1);
        bool live = IsLive;
        double level = live ? Shape(LevelSource?.Invoke() ?? 0.0) : 0.0;
        bool travels = motionLevel == ArcMotionLevel.Full;
        int count = Math.Min(Capacity, BarCount);

        if (live && travels)
        {
            _clock += clampedDt;
            while (_clock >= SampleInterval)
            {
                _clock -= SampleInterval;
                _smoothed += (level - _smoothed) * 0.65;
                _head = (_head + 1) % Capacity;
                samples[_head] = _smoothed;
            }
        }
        else
        {
            _smoothed += (level - _smoothed) * Math.Min(1.0, clampedDt / 0.05);
        }

        double k = 1.0 - Math.Exp(-clampedDt / EaseTime);
        bool settled = true;
        for (int r = 0; r < Capacity; r++)
        {
            double target;
            if (!live || r >= count)
            {
                target = 0.0;
            }
            else if (travels)
            {
                target = samples[(_head - r + Capacity) % Capacity];
            }
            else
            {
                target = _smoothed * Profile(r, count);
            }

            shown[r] += (target - shown[r]) * k;
            if (Math.Abs(shown[r] - target) > 0.002 || shown[r] > 0.002)
            {
                settled = false;
            }
        }

        if (!live && settled)
        {
            Reset();
            return false;
        }
        return true;
    }

    /// <summary>Paints all centered rounded bars directly onto <paramref name="dc"/> with zero allocations.</summary>
    public void Paint(DrawingContext dc, Rect bounds, Color foreground, float opacity = 1f)
    {
        if (opacity <= 0.001f || bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return;
        }
        Width = bounds.Width;
        float bar = BarWidth;
        float gap = BarGap;
        float pitch = bar + gap;
        int count = Math.Min(Capacity, Count(bounds.Width));
        if (count <= 0)
        {
            return;
        }

        float used = count * pitch - gap;
        float x0 = bounds.X + MathF.Round((bounds.Width - used) * 0.5f);
        float minH = MathF.Min(BarMinHeight, bounds.Height);
        float radius = bar * 0.5f;
        Color paintColor = opacity >= 0.999f ? foreground : ArcSpecialAiParts.WithAlpha(foreground, foreground.A * opacity);

        for (int i = 0; i < count; i++)
        {
            double value = _shown is not null ? _shown[count - 1 - i] : 0.0;
            float h = MathF.Max(minH, (float)Math.Min(1.0, value) * bounds.Height);
            float y = bounds.Y + (bounds.Height - h) * 0.5f;
            var rr = new RoundRect(new Rect(x0 + i * pitch, y, bar, h), radius);
            dc.FillRoundRect(in rr, paintColor);
        }
    }

    /// <summary>How many whole bars fit in <paramref name="width"/> without clipping.</summary>
    public int Count(double width)
    {
        double pitch = BarWidth + BarGap;
        if (pitch <= 0.0 || width <= 0.0)
        {
            return 0;
        }
        return Math.Max(0, (int)Math.Floor((width + BarGap) / pitch));
    }

    /// <summary>Speech sits low on a linear scale; lift quiet levels so the bars read crisply.</summary>
    internal static double Shape(double level) => Math.Clamp(Math.Pow(Math.Clamp(level, 0.0, 1.0), 0.8) * 1.1, 0.0, 1.0);

    /// <summary>In-place reduced-motion pulse profile: a soft hump across the bars with a fixed ripple.</summary>
    internal static double Profile(int fromRight, int count)
    {
        if (count <= 1)
        {
            return 1.0;
        }
        double x = fromRight / (double)(count - 1);
        double hump = 0.45 + 0.55 * Math.Sin(Math.PI * x);
        double ripple = 0.8 + 0.2 * Math.Sin(fromRight * 2.3);
        return hump * ripple;
    }
}
