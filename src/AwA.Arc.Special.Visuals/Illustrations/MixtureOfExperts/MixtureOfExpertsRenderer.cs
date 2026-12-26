using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Allocation-light text layout cache keyed by string, size, weight, tabular figures, whitespace, and width bucket.
/// Resets cleanly if the active <see cref="TextEngine"/> instance changes.
/// </summary>
internal sealed class MixtureOfExpertsTextCache
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private readonly Dictionary<CacheKey, TextLayout> _cache = new(128);
    private TextEngine? _engine;

    private readonly record struct CacheKey(
        string Text,
        int SizeDeci,
        bool Medium,
        bool Tabular,
        bool PreserveSpaces,
        int MaxWidthPx);

    public TextLayout Get(
        TextEngine engine,
        string text,
        float size = 14f,
        bool medium = false,
        bool tabular = false,
        bool preserveSpaces = false,
        float maxWidth = float.PositiveInfinity)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _cache.Clear();
            _engine = engine;
        }
        if (_cache.Count > 768)
        {
            _cache.Clear();
        }
        int widthKey = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Round(maxWidth)) : -1;
        var key = new CacheKey(text, (int)MathF.Round(size * 10f), medium, tabular, preserveSpaces, widthKey);
        if (_cache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = size,
            FontWeight = medium ? FontWeight.Medium : FontWeight.Normal,
            Color = Color.Black,
            Features = tabular ? s_tabular : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = widthKey > 0 ? ParagraphStyle.HorizontalEllipsis : null,
            WhiteSpace = preserveSpaces ? WhiteSpace.Pre : WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, widthKey > 0 ? widthKey : float.PositiveInfinity);
        _cache[key] = layout;
        return layout;
    }

    public static void Paint(DrawingContext dc, TextLayout layout, float x, float y, Color color, float opacity = 1f)
    {
        if (opacity <= 0.001f || color.A <= 0f)
        {
            return;
        }
        Color effective = opacity >= 0.999f ? color : ArcSpecialParts.WithAlpha(color, color.A * opacity);
        layout.Paint(dc, new Point(x, y), new Paint(effective));
    }
}

/// <summary>
/// Smooth wall-time rolling digit display (matching <c>RollingDigits Falloff="None"</c>) rendered directly
/// in <see cref="DrawingContext"/> with zero DOM rebuilds.
/// </summary>
internal struct MixtureOfExpertsRollingNumber
{
    private double _from;
    private double _to;
    private double _start;
    private double _duration;
    private bool _initialized;

    // Cached formatted strings so steady-state frames allocate zero strings
    private bool _hasCachedTo;
    private double _cachedToVal;
    private string? _cachedToSuffix;
    private bool _cachedToFrac;
    private string? _cachedToStr;

    private bool _hasCachedFrom;
    private double _cachedFromVal;
    private string? _cachedFromSuffix;
    private bool _cachedFromFrac;
    private string? _cachedFromStr;

    public double Target => _to;
    public double Until => _duration > 0 ? _start + _duration : 0;

    private string GetToString(string suffix, bool showFraction)
    {
        if (_hasCachedTo && _cachedToVal == _to && _cachedToFrac == showFraction && ReferenceEquals(_cachedToSuffix, suffix) && _cachedToStr is not null)
        {
            return _cachedToStr;
        }
        _hasCachedTo = true;
        _cachedToVal = _to;
        _cachedToFrac = showFraction;
        _cachedToSuffix = suffix;
        _cachedToStr = Format(_to, showFraction) + suffix;
        return _cachedToStr;
    }

    private string GetFromString(string suffix, bool showFraction)
    {
        if (_hasCachedFrom && _cachedFromVal == _from && _cachedFromFrac == showFraction && ReferenceEquals(_cachedFromSuffix, suffix) && _cachedFromStr is not null)
        {
            return _cachedFromStr;
        }
        _hasCachedFrom = true;
        _cachedFromVal = _from;
        _cachedFromFrac = showFraction;
        _cachedFromSuffix = suffix;
        _cachedFromStr = Format(_from, showFraction) + suffix;
        return _cachedFromStr;
    }

    public bool Set(double value, double now, bool animate)
    {
        if (!_initialized)
        {
            _initialized = true;
            _from = _to = value;
            _duration = 0;
            return false;
        }
        if (Math.Abs(value - _to) < 1e-9)
        {
            return false;
        }
        if (!animate)
        {
            _from = _to = value;
            _duration = 0;
            return true;
        }
        _from = Current(now);
        _to = value;
        _start = now;
        _duration = 0.28;
        return true;
    }

    public double Current(double now)
    {
        if (_duration <= 0) return _to;
        double t = now - _start;
        if (t <= 0) return _from;
        if (t >= _duration) return _to;
        return _from + (_to - _from) * MixtureOfExpertsEasing.Evaluate(MixtureOfExpertsEaseKind.Standard, t / _duration);
    }

    /// <summary>Draws the rolling value (vertical digit slide on transition) with optional suffix.</summary>
    public void Draw(
        DrawingContext dc,
        MixtureOfExpertsTextCache texts,
        TextEngine engine,
        float x,
        float centerY,
        float fontSize,
        bool medium,
        Color color,
        double now,
        string suffix,
        bool showFraction,
        int align)
    {
        string toStr = GetToString(suffix, showFraction);
        var toLayout = texts.Get(engine, toStr, fontSize, medium, tabular: true);
        float w = toLayout.Width;
        float h = toLayout.Height;
        float drawX = align switch
        {
            1 => x - w,
            0 => x - w * 0.5f,
            _ => x,
        };

        if (_duration <= 0 || now >= _start + _duration || Math.Abs(_to - _from) < 1e-9)
        {
            MixtureOfExpertsTextCache.Paint(dc, toLayout, drawX, centerY - h * 0.5f, color);
            return;
        }

        double u = MixtureOfExpertsEasing.Evaluate(MixtureOfExpertsEaseKind.Standard, Math.Clamp((now - _start) / _duration, 0.0, 1.0));
        float dir = _to > _from ? 1f : -1f;
        string fromStr = GetFromString(suffix, showFraction);
        var fromLayout = texts.Get(engine, fromStr, fontSize, medium, tabular: true);
        float fromX = align switch
        {
            1 => x - fromLayout.Width,
            0 => x - fromLayout.Width * 0.5f,
            _ => x,
        };

        float clipW = MathF.Max(w, fromLayout.Width) + 2f;
        float clipX = MathF.Min(drawX, fromX) - 1f;
        float clipH = h + 2f;
        dc.Save();
        dc.ClipRect(new Rect(clipX, centerY - clipH * 0.5f, clipW, clipH));
        float travel = h * 0.85f;
        MixtureOfExpertsTextCache.Paint(dc, fromLayout, fromX, centerY - fromLayout.Height * 0.5f - dir * (float)u * travel, color, (float)(1.0 - u));
        MixtureOfExpertsTextCache.Paint(dc, toLayout, drawX, centerY - h * 0.5f + dir * (float)(1.0 - u) * travel, color, (float)u);
        dc.Restore();
    }

    public float MeasureWidth(MixtureOfExpertsTextCache texts, TextEngine engine, float fontSize, bool medium, string suffix, bool showFraction)
    {
        string toStr = GetToString(suffix, showFraction);
        return texts.Get(engine, toStr, fontSize, medium, tabular: true).Width;
    }

    private static string Format(double val, bool showFraction)
        => showFraction
            ? val.ToString("0.#", CultureInfo.InvariantCulture)
            : Math.Round(val, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
}

/// <summary>
/// Full animation &amp; rendering state for <see cref="MixtureOfExperts"/>: Stage (router, lines, chips, expert tiles,
/// packets), Sequence (wrapping token chips), and Footer (inspector route line, wrapped note with inline token chip,
/// and proportional load balance bar). Rendered directly on <see cref="DrawingContext"/> with zero per-frame DOM rebuilds.
/// </summary>
internal sealed class MixtureOfExpertsVisualEngine
{
    private static readonly float[] s_dash3 = [3f, 3f];
    private static readonly string[] s_percents = CreatePercentStrings();

    private static readonly Stroke s_stroke1 = new(1f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_stroke15 = new(1.5f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_stroke1Dashed = new(1f, StrokeCap.Butt, StrokeJoin.Round, 4f, s_dash3);
    private static readonly Stroke s_stroke15Dashed = new(1.5f, StrokeCap.Butt, StrokeJoin.Round, 4f, s_dash3);
    private static readonly Stroke s_trailStroke = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_haloStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_focusStroke = new(2f, StrokeCap.Butt, StrokeJoin.Round);

    private readonly MixtureOfExpertsTextCache _texts = new();
    private readonly MixtureOfExpertsPalette _palette = new();

    private readonly record struct IconCacheKey(SvgDocument Doc, Color Color, int XBits, int YBits, int WBits, int HBits);
    private readonly Dictionary<IconCacheKey, DisplayList> _iconCache = new(32);

    private double _cachedTotalB = double.NaN;
    private MixtureOfExpertsLabels? _cachedTotalLabels;
    private string _cachedTotalStr = "";

    private double _sequenceAnimUntil;
    private double _footerAnimUntil;
    private double _paramsAnimUntil;

    private void DrawSvgCached(DrawingContext dc, SvgDocument doc, Rect box, Color color, float opacity)
    {
        if (opacity <= 0.001f || color.A <= 0f || box.Width <= 0.5f || box.Height <= 0.5f) return;
        if (opacity < 0.999f)
        {
            doc.Draw(dc, box, new SvgRenderOptions { CurrentColor = color, Opacity = opacity });
            return;
        }
        var key = new IconCacheKey(
            doc,
            color,
            BitConverter.SingleToInt32Bits(box.X),
            BitConverter.SingleToInt32Bits(box.Y),
            BitConverter.SingleToInt32Bits(box.Width),
            BitConverter.SingleToInt32Bits(box.Height));
        if (!_iconCache.TryGetValue(key, out var list))
        {
            if (_iconCache.Count > 128) _iconCache.Clear();
            list = doc.ToDisplayList(
                box,
                new SvgRenderOptions { CurrentColor = color, Opacity = 1f });
            _iconCache[key] = list;
        }
        dc.DrawDisplayList(list);
    }

    // Cached layout & hit boxes
    private MixtureOfExpertsLayout? _stageLayout;
    private Rect[] _sequenceRects = [];
    private float _sequenceMeasuredHeight = 28f;
    private float _footerMeasuredHeight = 76f;

    // Stage animation state
    private MixtureOfExpertsFade _router = new(0);
    private MixtureOfExpertsFade _flowIn = new(0);
    private MixtureOfExpertsFade[] _rows = [];
    private MixtureOfExpertsTween[] _fills = [];
    private int[] _percents = [];
    private MixtureOfExpertsFade[] _gates = [];
    private MixtureOfExpertsFade[] _curves = [];

    // Tiles animation state
    private MixtureOfExpertsFade[] _tileLooks = [];
    private MixtureOfExpertsFade[] _barLooks = [];
    private MixtureOfExpertsTween[] _barFills = [];
    private MixtureOfExpertsRollingNumber[] _tileCounts = [];

    // Input & output chips
    private int _input = -1;
    private int _inputLeaving = -1;
    private MixtureOfExpertsTween _inputIn = new(1);
    private MixtureOfExpertsTween _inputOut = new(0);
    private MixtureOfExpertsFade _inputLook = new(0);
    private int _output = -1;
    private int _outputLeaving = -1;
    private MixtureOfExpertsTween _outputIn = new(1);
    private MixtureOfExpertsTween _outputOut = new(0);

    // Packets state
    private MixtureOfExpertsTween _packetOpacity = new(1);
    private int _packetToken = -1;
    private double _packetLocal;

    // Sequence tokens state
    private MixtureOfExpertsFade[] _tokenLooks = [];
    private MixtureOfExpertsTween[] _tokenOpacities = [];

    // Load bar & readout state
    private MixtureOfExpertsTween[] _loadWeights = [];
    private MixtureOfExpertsFade[] _loadLooks = [];
    private MixtureOfExpertsRollingNumber _loadBalanceNumber;
    private bool _hasLoadBalance;

    // Header active parameters rolling number
    private MixtureOfExpertsRollingNumber _activeParamsNumber;
    private bool _activeParamsFraction;

    // Footer content swap state
    private FooterSnapshot? _footerCurrent;
    private FooterSnapshot? _footerExiting;
    private MixtureOfExpertsTween _footerEnter = new(1);
    private MixtureOfExpertsTween _footerExit = new(0);
    private (MixtureOfExpertsFooterKind Kind, int Subject, int PlanVersion, bool Compact, MixtureOfExpertsLabels? Labels) _footerKey;

    private double _animatingUntil;

    private sealed class FooterSnapshot
    {
        public MixtureOfExpertsFooterKind Kind { get; init; }
        public int Subject { get; init; }
        public string LinePlain { get; init; } = "";
        public string NotePlain { get; init; } = "";
        public string RawNote { get; init; } = "";
        public string[] RawNoteWords { get; init; } = [];
        public string? TokenText { get; init; }
        public bool Warning { get; init; }
        public int ExpertCount { get; init; }
        public MixtureOfExpertsTokenRoute? Route { get; init; }
        public MixtureOfExpertsExpert? Expert { get; init; }
        public string? ExpertLoadText { get; init; }
    }

    public MixtureOfExpertsLayout? StageLayout => _stageLayout;
    public IReadOnlyList<Rect> SequenceRects => _sequenceRects;
    public float SequenceMeasuredHeight => _sequenceMeasuredHeight;
    public float FooterMeasuredHeight => _footerMeasuredHeight;
    public string FooterLineText => _footerCurrent?.LinePlain ?? "";
    public string FooterNoteText => _footerCurrent?.NotePlain ?? "";
    public double AnimatingUntil => _animatingUntil;

    public bool IsAnimating(double wall) => _animatingUntil > 0 && wall <= _animatingUntil + 0.05;
    public bool IsSequenceAnimating(double wall) => _sequenceAnimUntil > 0 && wall <= _sequenceAnimUntil + 0.05;
    public bool IsFooterAnimating(double wall) => _footerAnimUntil > 0 && wall <= _footerAnimUntil + 0.05;
    public bool IsParamsAnimating(double wall) => _paramsAnimUntil > 0 && wall <= _paramsAnimUntil + 0.05;

    public void EnsureCapacity(int experts, int tokens)
    {
        if (_rows.Length != experts)
        {
            _rows = new MixtureOfExpertsFade[experts];
            _fills = new MixtureOfExpertsTween[experts];
            _percents = new int[experts];
            _gates = new MixtureOfExpertsFade[experts];
            _curves = new MixtureOfExpertsFade[experts];
            _tileLooks = new MixtureOfExpertsFade[experts];
            _barLooks = new MixtureOfExpertsFade[experts];
            _barFills = new MixtureOfExpertsTween[experts];
            _tileCounts = new MixtureOfExpertsRollingNumber[experts];
            _loadWeights = new MixtureOfExpertsTween[experts];
            _loadLooks = new MixtureOfExpertsFade[experts];
            for (int i = 0; i < experts; i++)
            {
                _rows[i] = new MixtureOfExpertsFade(MixtureOfExpertsLooks.RowIdle);
                _fills[i] = new MixtureOfExpertsTween(0);
                _gates[i] = new MixtureOfExpertsFade(MixtureOfExpertsLooks.LineIdle);
                _curves[i] = new MixtureOfExpertsFade(MixtureOfExpertsLooks.LineIdle);
                _tileLooks[i] = new MixtureOfExpertsFade(MixtureOfExpertsLooks.TileNormal);
                _barLooks[i] = new MixtureOfExpertsFade(0);
                _barFills[i] = new MixtureOfExpertsTween(0);
                _loadWeights[i] = new MixtureOfExpertsTween(0);
                _loadLooks[i] = new MixtureOfExpertsFade(MixtureOfExpertsLooks.LoadNormal);
            }
            _stageLayout = null;
        }
        if (_tokenLooks.Length != tokens)
        {
            _tokenLooks = new MixtureOfExpertsFade[tokens];
            _tokenOpacities = new MixtureOfExpertsTween[tokens];
            _sequenceRects = new Rect[tokens];
            for (int i = 0; i < tokens; i++)
            {
                _tokenLooks[i] = new MixtureOfExpertsFade(MixtureOfExpertsLooks.TokenNext);
                _tokenOpacities[i] = new MixtureOfExpertsTween(1.0);
            }
        }
    }

    public void SetActiveParameters(double active, double total, double wall, bool animate)
    {
        _activeParamsFraction = MixtureOfExpertsParameters.HasFraction(active) || MixtureOfExpertsParameters.HasFraction(total);
        if (_activeParamsNumber.Set(active, wall, animate))
        {
            Track(_activeParamsNumber.Until);
            _paramsAnimUntil = Math.Max(_paramsAnimUntil, _activeParamsNumber.Until);
        }
    }

    public void SetPacketTime(int token, double local)
    {
        _packetToken = token;
        _packetLocal = local;
    }

    public void ApplyScene(
        MixtureOfExpertsPlan plan,
        MixtureOfExpertsScene scene,
        IReadOnlyList<MixtureOfExpertsExpert> experts,
        MixtureOfExpertsParameters parameters,
        MixtureOfExpertsLabels labels,
        int planVersion,
        bool isCompact,
        double wall,
        bool animate)
    {
        EnsureCapacity(plan.ExpertCount, plan.Routes.Length);

        double t = animate ? 0.24 : 0.0;
        if (_router.Set(scene.RouterLive ? 1 : 0, wall, t)) Track(_router.Until);
        if (_flowIn.Set(scene.FlowInActive ? 1 : 0, wall, t)) Track(_flowIn.Until);

        var routerRoute = scene.RouterToken >= 0 && scene.RouterToken < plan.Routes.Length
            ? plan.Routes[scene.RouterToken]
            : null;
        var loads = plan.LoadsAfter(scene.Counted);

        for (int i = 0; i < plan.ExpertCount; i++)
        {
            double p = routerRoute?.Scores[i] ?? 0.0;
            _percents[i] = MixtureOfExpertsPlanner.Percent(p);
            if (_fills[i].Set(p, wall, t)) Track(_fills[i].Until);
            if (_rows[i].Set(scene.RowLooks[i], wall, t)) Track(_rows[i].Until);
            if (_gates[i].Set(scene.Gates[i], wall, t)) Track(_gates[i].Until);
            if (_curves[i].Set(scene.Curves[i], wall, t)) Track(_curves[i].Until);

            int tileLook = scene.Tiles[i];
            int load = i < loads.Count ? loads[i] : 0;
            double capFill = plan.CapacityFill(load, loads);
            bool full = !plan.IsUnlimited && load >= plan.Capacity;
            double tileDur = !animate ? 0.0 : tileLook == MixtureOfExpertsLooks.TileNormal ? 0.48 : 0.16;
            if (_tileLooks[i].Set(tileLook, wall, tileDur)) Track(_tileLooks[i].Until);
            int barLook = tileLook is MixtureOfExpertsLooks.TileFirst or MixtureOfExpertsLooks.TileSecond ? tileLook + 1 : full ? 1 : 0;
            if (_barLooks[i].Set(barLook, wall, t)) Track(_barLooks[i].Until);
            if (_barFills[i].Set(capFill, wall, animate ? 0.48 : 0.0)) Track(_barFills[i].Until);
            if (_tileCounts[i].Set(load, wall, animate)) Track(_tileCounts[i].Until);

            if (_loadWeights[i].Set(load, wall, animate ? 0.48 : 0.0))
            {
                Track(_loadWeights[i].Until);
                _footerAnimUntil = Math.Max(_footerAnimUntil, _loadWeights[i].Until);
            }
            if (_loadLooks[i].Set(scene.LoadLooks[i], wall, t))
            {
                Track(_loadLooks[i].Until);
                _footerAnimUntil = Math.Max(_footerAnimUntil, _loadLooks[i].Until);
            }
        }

        // Input chip transitions
        if (scene.InputToken != _input)
        {
            _inputLeaving = _input;
            _inputOut.Jump(1.0);
            if (_inputOut.Set(0.0, wall, animate ? 0.10 : 0.0)) Track(_inputOut.Until);
            _input = scene.InputToken;
            _inputIn.Jump(0.0);
            if (_inputIn.Set(1.0, wall, animate ? 0.25 : 0.0, MixtureOfExpertsEaseKind.Enter)) Track(_inputIn.Until);
            _inputLook.Jump(scene.InputFresh ? 0 : 1);
        }
        else if (_inputLook.Set(scene.InputFresh ? 0 : 1, wall, t))
        {
            Track(_inputLook.Until);
        }

        // Output chip transitions
        if (scene.OutputToken != _output)
        {
            _outputLeaving = _output;
            _outputOut.Jump(1.0);
            if (_outputOut.Set(0.0, wall, animate ? 0.16 : 0.0)) Track(_outputOut.Until);
            _output = scene.OutputToken;
            _outputIn.Jump(0.0);
            if (_outputIn.Set(1.0, wall, animate ? 0.23 : 0.0, MixtureOfExpertsEaseKind.Enter)) Track(_outputIn.Until);
        }

        if (_packetOpacity.Set(scene.PacketsVisible ? 1.0 : 0.0, wall, animate ? 0.16 : 0.0))
        {
            Track(_packetOpacity.Until);
        }

        for (int i = 0; i < plan.Routes.Length; i++)
        {
            if (_tokenLooks[i].Set(scene.TokenLooks[i], wall, t))
            {
                Track(_tokenLooks[i].Until);
                _sequenceAnimUntil = Math.Max(_sequenceAnimUntil, _tokenLooks[i].Until);
            }
            if (_tokenOpacities[i].Set(scene.TokenDim[i] ? 0.45 : 1.0, wall, t))
            {
                Track(_tokenOpacities[i].Until);
                _sequenceAnimUntil = Math.Max(_sequenceAnimUntil, _tokenOpacities[i].Until);
            }
        }

        double? balance = plan.BalanceAfter(scene.Counted);
        _hasLoadBalance = balance.HasValue;
        if (balance is { } b)
        {
            if (_loadBalanceNumber.Set(MixtureOfExpertsPlanner.Percent(b), wall, animate))
            {
                Track(_loadBalanceNumber.Until);
                _footerAnimUntil = Math.Max(_footerAnimUntil, _loadBalanceNumber.Until);
            }
        }

        // Footer content snapshot
        var nextKey = (scene.Footer, scene.FooterSubject, planVersion, isCompact, (MixtureOfExpertsLabels?)labels);
        if (nextKey != _footerKey || _footerCurrent is null)
        {
            _footerKey = nextKey;
            var nextSnap = BuildFooterSnapshot(plan, scene, experts, parameters, labels);
            if (_footerCurrent is not null && animate)
            {
                _footerExiting = _footerCurrent;
                _footerExit.Jump(1.0);
                if (_footerExit.Set(0.0, wall, 0.10))
                {
                    Track(_footerExit.Until);
                    _footerAnimUntil = Math.Max(_footerAnimUntil, _footerExit.Until);
                }
                _footerEnter.Jump(0.0);
                if (_footerEnter.Set(1.0, wall, 0.16, MixtureOfExpertsEaseKind.Enter))
                {
                    Track(_footerEnter.Until);
                    _footerAnimUntil = Math.Max(_footerAnimUntil, _footerEnter.Until);
                }
            }
            else
            {
                _footerExiting = null;
                _footerExit.Jump(0.0);
                _footerEnter.Jump(1.0);
            }
            _footerCurrent = nextSnap;
        }
    }

    public int HitTestTile(Point localPoint)
    {
        var layout = _stageLayout;
        if (layout is null) return -1;
        for (int i = 0; i < layout.Tiles.Length; i++)
        {
            if (layout.Tiles[i].Contains(localPoint))
            {
                return i;
            }
        }
        return -1;
    }

    public int HitTestSequenceToken(Point localPoint)
    {
        for (int i = 0; i < _sequenceRects.Length; i++)
        {
            if (_sequenceRects[i].Contains(localPoint))
            {
                return i;
            }
        }
        return -1;
    }

    // ------------------------------------------------------------------ Active Parameters Readout Render

    public void RenderActiveParametersReadout(
        DrawingContext dc,
        Rect bounds,
        TextEngine engine,
        ArcDesignTokens tokens,
        Color? firstChoice,
        Color? secondChoice,
        MixtureOfExpertsLabels labels,
        MixtureOfExpertsParameters parameters,
        double wall)
    {
        _palette.Sync(tokens, firstChoice, secondChoice);
        float cy = bounds.Height * 0.5f;
        float x = 0f;

        var prefix = _texts.Get(engine, labels.ActiveParameters, 14f, medium: false);
        MixtureOfExpertsTextCache.Paint(dc, prefix, x, cy - prefix.Height * 0.5f, _palette.TextSecondary);
        x += prefix.Width + 6f;

        float valW = _activeParamsNumber.MeasureWidth(_texts, engine, 14f, medium: true, "B", _activeParamsFraction);
        _activeParamsNumber.Draw(
            dc,
            _texts,
            engine,
            x,
            cy,
            14f,
            medium: true,
            _palette.Foreground,
            wall,
            "B",
            _activeParamsFraction,
            align: -1);
        x += valW + 6f;

        if (_cachedTotalB != parameters.Total || !ReferenceEquals(_cachedTotalLabels, labels))
        {
            _cachedTotalB = parameters.Total;
            _cachedTotalLabels = labels;
            _cachedTotalStr = labels.OfTotal(MixtureOfExpertsParameters.FormatBillions(parameters.Total));
        }
        var suffix = _texts.Get(engine, _cachedTotalStr, 14f, medium: false);
        MixtureOfExpertsTextCache.Paint(dc, suffix, x, cy - suffix.Height * 0.5f, _palette.TextSecondary);
    }

    // ------------------------------------------------------------------ Stage Render

    public void RenderStage(
        DrawingContext dc,
        Rect bounds,
        TextEngine engine,
        ArcDesignTokens tokens,
        Color? firstChoice,
        Color? secondChoice,
        MixtureOfExpertsPlan plan,
        IReadOnlyList<MixtureOfExpertsExpert> experts,
        MixtureOfExpertsLabels labels,
        double wall,
        bool travelShown,
        int pinnedExpert)
    {
        _palette.Sync(tokens, firstChoice, secondChoice);
        int expertCount = plan.ExpertCount;
        if (bounds.Width < 4f || expertCount < 1)
        {
            return;
        }

        if (_stageLayout is null || MathF.Abs(_stageLayout.Width - bounds.Width) > 0.5f || _stageLayout.Experts != expertCount)
        {
            _stageLayout = MixtureOfExpertsLayout.Build(bounds.Width, expertCount);
        }
        var layout = _stageLayout;

        // 1. Column labels
        DrawLabel(dc, engine, labels.Input, layout.InputLabel);
        DrawLabel(dc, engine, labels.Output, layout.OutputLabel);
        if (layout.HasColumnLabels)
        {
            DrawLabel(dc, engine, labels.Router, layout.RouterLabel);
            DrawLabel(dc, engine, labels.Experts, layout.ExpertsLabel);
        }

        // 2. Connector lines (under router, tiles, chips)
        DrawFlowInLine(dc, layout.FlowIn, wall);
        for (int i = 0; i < expertCount && i < _gates.Length; i++)
        {
            DrawRouteLine(dc, layout.Gates[i], _gates[i], wall);
            DrawRouteLine(dc, layout.Curves[i], _curves[i], wall);
        }
        if (layout.FlowOut.Length > 0)
        {
            dc.StrokePath(layout.FlowOut.VectorPath, _palette.BorderStrong, s_stroke1);
        }

        // 3. Router box + score bars + percentages
        DrawRouter(dc, engine, layout, wall);

        // 4. Merge joint
        ArcSpecialParts.DrawCircle(dc, layout.Joint.X, layout.Joint.Y, 2.5f, _palette.Surface);
        ArcSpecialParts.StrokeCircle(dc, layout.Joint.X, layout.Joint.Y, 2.5f, _palette.BorderStrong, s_stroke1);

        // 5. Input & Output chips
        DrawChips(dc, engine, layout, plan, wall);

        // 6. Expert tiles
        for (int i = 0; i < expertCount && i < _tileLooks.Length && i < experts.Count; i++)
        {
            DrawTile(dc, engine, layout.Tiles[i], layout.TileRadius, !layout.IsWide, experts[i], i, wall, pinnedExpert == i);
        }

        // 7. Travelling packets (drawn last on top of everything)
        DrawPackets(dc, layout, plan, wall, travelShown);
    }

    private void DrawLabel(DrawingContext dc, TextEngine engine, string text, (Point At, int Align) anchor)
    {
        if (string.IsNullOrEmpty(text)) return;
        var layout = _texts.Get(engine, text, 12f, medium: false);
        float x = anchor.Align switch
        {
            1 => anchor.At.X - layout.Width,
            0 => anchor.At.X - layout.Width * 0.5f,
            _ => anchor.At.X,
        };
        MixtureOfExpertsTextCache.Paint(dc, layout, x, anchor.At.Y - layout.Height * 0.5f, _palette.TextMuted);
    }

    private void DrawFlowInLine(DrawingContext dc, MixtureOfExpertsPath path, double wall)
    {
        if (path.Length <= 0) return;
        double mix = _flowIn.Mix(wall);
        Color from = _flowIn.From == 1 ? _palette.FlowActive : _palette.BorderStrong;
        Color to = _flowIn.To == 1 ? _palette.FlowActive : _palette.BorderStrong;
        var (fa, ta) = MixtureOfExpertsPalette.FadeOpacity(from, to, mix);
        if (fa > 0.001f) dc.StrokePath(path.VectorPath, ArcSpecialParts.WithAlpha(from, from.A * fa), s_stroke1);
        if (ta > 0.001f) dc.StrokePath(path.VectorPath, ArcSpecialParts.WithAlpha(to, to.A * ta), s_stroke1);
    }

    private void DrawRouteLine(DrawingContext dc, MixtureOfExpertsPath path, MixtureOfExpertsFade fade, double wall)
    {
        if (path.Length <= 0) return;
        double mix = fade.Mix(wall);
        var (fc, fw, fd) = LineStyle(fade.From);
        var (tc, tw, td) = LineStyle(fade.To);
        if (fade.From == fade.To || mix >= 1.0)
        {
            StrokePath(dc, path, tc, tw, td, 1f);
            return;
        }
        StrokePath(dc, path, fc, fw, fd, (float)(1.0 - mix));
        StrokePath(dc, path, tc, tw, td, (float)mix);
    }

    private (Color Color, bool Thick, bool Dashed) LineStyle(int look) => look switch
    {
        MixtureOfExpertsLooks.LineFirst => (_palette.RankLine[0], true, false),
        MixtureOfExpertsLooks.LineSecond => (_palette.RankLine[1], true, false),
        MixtureOfExpertsLooks.LineDropped => (_palette.WarningLine, true, true),
        _ => (_palette.Border, false, false),
    };

    private static void StrokePath(DrawingContext dc, MixtureOfExpertsPath path, Color color, bool thick, bool dashed, float opacity)
    {
        if (opacity <= 0.001f || color.A <= 0f || path.Length <= 0) return;
        Stroke stroke = (thick, dashed) switch
        {
            (true, true) => s_stroke15Dashed,
            (true, false) => s_stroke15,
            (false, true) => s_stroke1Dashed,
            _ => s_stroke1,
        };
        dc.StrokePath(path.VectorPath, ArcSpecialParts.WithAlpha(color, color.A * opacity), stroke);
    }

    private void DrawRouter(DrawingContext dc, TextEngine engine, MixtureOfExpertsLayout layout, double wall)
    {
        Rect box = layout.Router;
        float radius = layout.RouterRadius;
        dc.FillRoundRect(new RoundRect(box, radius), _palette.SurfaceMuted);

        var inner = new RoundRect(box.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));
        double mix = _router.Mix(wall);
        Color fromBorder = _router.From == 1 ? _palette.RouterLiveBorder : _palette.Border;
        Color toBorder = _router.To == 1 ? _palette.RouterLiveBorder : _palette.Border;
        var (fa, ta) = MixtureOfExpertsPalette.FadeOpacity(fromBorder, toBorder, mix);
        if (fa > 0.001f) dc.StrokeRoundRect(inner, ArcSpecialParts.WithAlpha(fromBorder, fromBorder.A * fa), s_stroke1);
        if (ta > 0.001f) dc.StrokeRoundRect(inner, ArcSpecialParts.WithAlpha(toBorder, toBorder.A * ta), s_stroke1);

        for (int i = 0; i < layout.Experts && i < _rows.Length; i++)
        {
            Rect track = layout.Tracks[i];
            dc.FillRoundRect(new RoundRect(track, 2f), _palette.Track);

            float p = (float)Math.Clamp(_fills[i].Value(wall), 0.0, 1.0);
            double rowMix = _rows[i].Mix(wall);
            Color fromFill = RowFillColor(_rows[i].From);
            Color toFill = RowFillColor(_rows[i].To);
            Rect bar = layout.IsWide
                ? new Rect(track.X, track.Y, track.Width * p, track.Height)
                : new Rect(track.X, track.Bottom - track.Height * p, track.Width, track.Height * p);

            if (bar.Width > 0.05f && bar.Height > 0.05f)
            {
                var (oa, na) = MixtureOfExpertsPalette.FadeOpacity(fromFill, toFill, rowMix);
                if (oa > 0.001f) dc.FillRoundRect(new RoundRect(bar, 2f), ArcSpecialParts.WithAlpha(fromFill, fromFill.A * oa));
                if (na > 0.001f) dc.FillRoundRect(new RoundRect(bar, 2f), ArcSpecialParts.WithAlpha(toFill, toFill.A * na));
            }

            string pctText = s_percents[Math.Clamp(_percents[i], 0, 100)];
            var (fromText, fromMed) = RowTextStyle(_rows[i].From);
            var (toText, toMed) = RowTextStyle(_rows[i].To);
            var (xa, xb) = (fromText == toText && fromMed == toMed) || rowMix >= 1.0
                ? (0f, 1f)
                : ((float)(1.0 - rowMix), (float)rowMix);
            DrawScoreText(dc, engine, layout, i, pctText, fromText, fromMed, xa);
            DrawScoreText(dc, engine, layout, i, pctText, toText, toMed, xb);
        }
    }

    private void DrawScoreText(
        DrawingContext dc,
        TextEngine engine,
        MixtureOfExpertsLayout layout,
        int i,
        string text,
        Color color,
        bool medium,
        float opacity)
    {
        if (opacity <= 0.001f || color.A <= 0f) return;
        var formatted = _texts.Get(engine, text, 12f, medium, tabular: true);
        Rect rect = layout.ScoreTexts[i];
        float x = layout.IsWide ? rect.Right - formatted.Width : rect.X + (rect.Width - formatted.Width) * 0.5f;
        float y = rect.Y + (rect.Height - formatted.Height) * 0.5f;
        MixtureOfExpertsTextCache.Paint(dc, formatted, x, y, color, opacity);
    }

    private Color RowFillColor(int look) => look switch
    {
        MixtureOfExpertsLooks.RowLive => _palette.FillLive,
        MixtureOfExpertsLooks.RowFirst => _palette.Rank[0],
        MixtureOfExpertsLooks.RowSecond => _palette.Rank[1],
        _ => _palette.FillIdle,
    };

    private (Color Color, bool Medium) RowTextStyle(int look) => look switch
    {
        MixtureOfExpertsLooks.RowLive => (_palette.TextMuted, false),
        MixtureOfExpertsLooks.RowFirst or MixtureOfExpertsLooks.RowSecond => (_palette.Foreground, true),
        _ => (_palette.TextIdle, false),
    };

    private void DrawChips(
        DrawingContext dc,
        TextEngine engine,
        MixtureOfExpertsLayout layout,
        MixtureOfExpertsPlan plan,
        double wall)
    {
        int n = plan.Routes.Length;
        float outFade = (float)_inputOut.Value(wall);
        if (_inputLeaving >= 0 && _inputLeaving < n && outFade > 0.001f)
        {
            DrawChip(dc, engine, layout.InputSlot, layout.IsWide ? 1 : 0, plan.Routes[_inputLeaving], false, false, 1f, 0f, outFade);
        }
        if (_input >= 0 && _input < n)
        {
            float appear = (float)Math.Clamp(_inputIn.Value(wall), 0.0, 1.0);
            double lookMix = _inputLook.Mix(wall);
            float used = (float)(_inputLook.To == 1 ? lookMix : 1.0 - lookMix);
            DrawChip(dc, engine, layout.InputSlot, layout.IsWide ? 1 : 0, plan.Routes[_input], false, false, used, -14f * (1f - appear), appear);
        }

        float leaving = (float)_outputOut.Value(wall);
        if (_outputLeaving >= 0 && _outputLeaving < n && leaving > 0.001f)
        {
            DrawChip(dc, engine, layout.OutputSlot, layout.IsWide ? -1 : 0, plan.Routes[_outputLeaving], true, plan.Routes[_outputLeaving].IsPassThrough, 0f, 10f * (1f - leaving), leaving);
        }
        if (_output >= 0 && _output < n)
        {
            float appear = (float)Math.Clamp(_outputIn.Value(wall), 0.0, 1.0);
            DrawChip(dc, engine, layout.OutputSlot, layout.IsWide ? -1 : 0, plan.Routes[_output], true, plan.Routes[_output].IsPassThrough, 0f, -10f * (1f - appear), appear);
        }
    }

    private void DrawChip(
        DrawingContext dc,
        TextEngine engine,
        Rect slot,
        int align,
        MixtureOfExpertsTokenRoute route,
        bool output,
        bool dashed,
        float used,
        float offset,
        float opacity)
    {
        if (opacity <= 0.001f) return;

        int dots = 0;
        if (output && !dashed)
        {
            for (int r = 0; r < route.Experts.Count; r++)
            {
                if (!route.IsDropped(route.Experts[r])) dots++;
            }
        }
        float dotsWidth = dots > 0 ? dots * 6f + (dots - 1) * 2f + 6f : 0f;
        float maxText = MathF.Max(8f, slot.Width - 20f - dotsWidth);
        Color textColor = used > 0.5f ? _palette.TextSecondary : _palette.Foreground;
        var textLayout = _texts.Get(engine, route.Token, 14f, medium: true, preserveSpaces: true, maxWidth: maxText);
        float width = MathF.Ceiling(20f + dotsWidth + MathF.Min(maxText, textLayout.Width));
        float x = align switch
        {
            1 => slot.Right - width,
            -1 => slot.X,
            _ => slot.X + (slot.Width - width) * 0.5f,
        } + offset;
        var rect = new Rect(x, slot.Y, width, slot.Height);

        dc.FillRoundRect(new RoundRect(rect, 9f), ArcSpecialParts.WithAlpha(_palette.Surface, _palette.Surface.A * opacity));
        Color border = used > 0.5f ? _palette.Border : _palette.BorderStrong;
        dc.StrokeRoundRect(
            new RoundRect(rect.Inflate(-0.5f), 8.5f),
            ArcSpecialParts.WithAlpha(border, border.A * opacity),
            dashed ? s_stroke1Dashed : s_stroke1);

        float cx = rect.X + 10f;
        if (dots > 0)
        {
            for (int r = 0; r < route.Experts.Count; r++)
            {
                int e = route.Experts[r];
                if (route.IsDropped(e)) continue;
                Color dotC = _palette.Rank[Math.Min(r, 1)];
                ArcSpecialParts.DrawCircle(dc, cx + 3f, rect.Center.Y, 3f, ArcSpecialParts.WithAlpha(dotC, dotC.A * opacity));
                cx += 8f;
            }
            cx += 4f;
        }
        MixtureOfExpertsTextCache.Paint(dc, textLayout, cx, rect.Y + (rect.Height - textLayout.Height) * 0.5f, textColor, opacity);
    }

    private void DrawTile(
        DrawingContext dc,
        TextEngine engine,
        Rect rect,
        float radius,
        bool compact,
        MixtureOfExpertsExpert expert,
        int index,
        double wall,
        bool isPinned)
    {
        if (rect.Width < 2f || rect.Height < 2f) return;

        ref var lookFade = ref _tileLooks[index];
        double mix = lookFade.Mix(wall);
        var outer = new RoundRect(rect, radius);

        var (fromFill, fromBorder, fromDashed, fromIcon) = TileStyle(lookFade.From);
        var (toFill, toBorder, toDashed, toIcon) = TileStyle(lookFade.To);
        var (fa, ta) = MixtureOfExpertsPalette.FadeOpacity(fromFill, toFill, mix);
        if (fa > 0.001f) dc.FillRoundRect(outer, ArcSpecialParts.WithAlpha(fromFill, fromFill.A * fa));
        if (ta > 0.001f) dc.FillRoundRect(outer, ArcSpecialParts.WithAlpha(toFill, toFill.A * ta));

        // 2 px capacity bar clipped inside the rounded tile bottom
        float capFill = (float)Math.Clamp(_barFills[index].Value(wall), 0.0, 1.0);
        if (capFill > 0.001f)
        {
            dc.Save();
            dc.ClipRoundRect(outer);
            var barRect = new Rect(rect.X, rect.Bottom - 2f, rect.Width * capFill, 2f);
            double barMix = _barLooks[index].Mix(wall);
            Color bf = TileBarColor(_barLooks[index].From);
            Color bt = TileBarColor(_barLooks[index].To);
            var (ba, bb) = MixtureOfExpertsPalette.FadeOpacity(bf, bt, barMix);
            if (ba > 0.001f) dc.FillRect(barRect, ArcSpecialParts.WithAlpha(bf, bf.A * ba));
            if (bb > 0.001f) dc.FillRect(barRect, ArcSpecialParts.WithAlpha(bt, bt.A * bb));
            dc.Restore();
        }

        // Border (dashed fades against solid instead of stacking)
        var inner = new RoundRect(rect.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));
        if (fromDashed != toDashed && mix < 1.0)
        {
            DrawBorder(dc, inner, fromBorder, fromDashed, (float)(1.0 - mix));
            DrawBorder(dc, inner, toBorder, toDashed, (float)mix);
        }
        else
        {
            var (oa, na) = MixtureOfExpertsPalette.FadeOpacity(fromBorder, toBorder, mix);
            DrawBorder(dc, inner, fromBorder, fromDashed, oa);
            DrawBorder(dc, inner, toBorder, toDashed, na);
        }

        // Icon (or warning glyph when dropped)
        Rect iconBox = compact
            ? new Rect(rect.X + (rect.Width - 14f) * 0.5f, rect.Y + (rect.Height - 36.8f) * 0.5f, 14f, 14f)
            : new Rect(rect.X + 10f, rect.Y + (rect.Height - 14f) * 0.5f, 14f, 14f);
        bool fromWarn = lookFade.From == MixtureOfExpertsLooks.TileDropped;
        bool toWarn = lookFade.To == MixtureOfExpertsLooks.TileDropped;
        if (fromWarn != toWarn && mix < 1.0)
        {
            DrawExpertIcon(dc, engine, expert, iconBox, fromWarn, fromIcon, (float)(1.0 - mix));
            DrawExpertIcon(dc, engine, expert, iconBox, toWarn, toIcon, (float)mix);
        }
        else
        {
            var (ia, ib) = MixtureOfExpertsPalette.FadeOpacity(fromIcon, toIcon, mix);
            DrawExpertIcon(dc, engine, expert, iconBox, toWarn, fromIcon, ia);
            DrawExpertIcon(dc, engine, expert, iconBox, toWarn, toIcon, ib);
        }

        bool lit = lookFade.To is MixtureOfExpertsLooks.TileFirst or MixtureOfExpertsLooks.TileSecond;
        Color countColor = lit ? _palette.Foreground : _palette.TextMuted;

        if (compact)
        {
            float countCenterY = rect.Y + (rect.Height - 36.8f) * 0.5f + 20f + 8.4f;
            _tileCounts[index].Draw(dc, _texts, engine, rect.Center.X, countCenterY, 12f, false, countColor, wall, "", false, align: 0);
        }
        else
        {
            float countWidth = _tileCounts[index].MeasureWidth(_texts, engine, 12f, false, "", false);
            float nameMaxWidth = MathF.Max(8f, rect.Width - 10f - 14f - 8f - 8f - countWidth - 10f);
            var nameLayout = _texts.Get(engine, expert.Name, 14f, medium: false, maxWidth: nameMaxWidth);
            MixtureOfExpertsTextCache.Paint(dc, nameLayout, rect.X + 32f, rect.Y + (rect.Height - nameLayout.Height) * 0.5f, _palette.Foreground);
            _tileCounts[index].Draw(dc, _texts, engine, rect.Right - 10f, rect.Center.Y, 12f, false, countColor, wall, "", false, align: 1);
        }

        if (isPinned)
        {
            dc.StrokeRoundRect(new RoundRect(rect.Inflate(2f), radius + 2f), _palette.FocusRing, s_focusStroke);
        }
    }

    private (Color Fill, Color Border, bool Dashed, Color Icon) TileStyle(int look) => look switch
    {
        MixtureOfExpertsLooks.TileFirst => (_palette.TileFill[0], _palette.TileBorder[0], false, _palette.Rank[0]),
        MixtureOfExpertsLooks.TileSecond => (_palette.TileFill[1], _palette.TileBorder[1], false, _palette.Rank[1]),
        MixtureOfExpertsLooks.TileDropped => (_palette.Surface, _palette.WarningBorder, true, _palette.Warning),
        MixtureOfExpertsLooks.TileInspected => (_palette.SurfaceMuted, _palette.BorderStrong, false, _palette.TextMuted),
        _ => (_palette.Surface, _palette.Border, false, _palette.TextMuted),
    };

    private Color TileBarColor(int look) => look switch
    {
        1 => _palette.CapacityFull,
        2 => _palette.RankLine[0],
        3 => _palette.RankLine[1],
        _ => _palette.CapacityIdle,
    };

    private static void DrawBorder(DrawingContext dc, RoundRect inner, Color color, bool dashed, float opacity)
    {
        if (opacity <= 0.001f || color.A <= 0f) return;
        dc.StrokeRoundRect(inner, ArcSpecialParts.WithAlpha(color, color.A * opacity), dashed ? s_stroke1Dashed : s_stroke1);
    }

    private void DrawExpertIcon(
        DrawingContext dc,
        TextEngine engine,
        MixtureOfExpertsExpert expert,
        Rect box,
        bool warning,
        Color color,
        float opacity)
    {
        if (opacity <= 0.001f || color.A <= 0f) return;
        SvgDocument? glyph = warning ? ArcIcons.TriangleAlert : expert.Icon;
        if (glyph is null)
        {
            string letter = string.IsNullOrWhiteSpace(expert.Name) ? "?" : char.ToUpperInvariant(expert.Name.TrimStart()[0]).ToString();
            var l = _texts.Get(engine, letter, 12f, medium: true);
            MixtureOfExpertsTextCache.Paint(dc, l, box.X + (box.Width - l.Width) * 0.5f, box.Y + (box.Height - l.Height) * 0.5f, color, opacity);
            return;
        }
        DrawSvgCached(dc, glyph, box, color, opacity);
    }

    private void DrawPackets(
        DrawingContext dc,
        MixtureOfExpertsLayout layout,
        MixtureOfExpertsPlan plan,
        double wall,
        bool travelShown)
    {
        if (!travelShown || _packetToken < 0 || _packetToken >= plan.Routes.Length) return;
        float opacity = (float)Math.Clamp(_packetOpacity.Value(wall), 0.0, 1.0);
        if (opacity <= 0.001f) return;

        var route = plan.Routes[_packetToken];
        double local = _packetLocal;

        double u = MixtureOfExpertsTimeline.Leg(local, MixtureOfExpertsTimeline.RouterStart, MixtureOfExpertsTimeline.RouterEnd);
        if (u >= 0)
        {
            DrawPacket(dc, layout.FlowIn, u * layout.FlowIn.Length, _palette.Foreground, opacity);
        }

        u = MixtureOfExpertsTimeline.Leg(local, MixtureOfExpertsTimeline.GateStart, MixtureOfExpertsTimeline.GateEnd);
        if (u >= 0)
        {
            for (int r = 0; r < route.Experts.Count; r++)
            {
                int e = route.Experts[r];
                if (e >= layout.Experts) continue;
                var path = layout.Gates[e];
                double end = route.IsDropped(e) ? Math.Max(0.0, path.Length - MixtureOfExpertsTimeline.DropGap) : path.Length;
                DrawPacket(dc, path, u * end, _palette.Rank[Math.Min(r, 1)], opacity);
            }
        }

        u = MixtureOfExpertsTimeline.Leg(local, MixtureOfExpertsTimeline.MergeStart, MixtureOfExpertsTimeline.MergeEnd);
        if (u >= 0)
        {
            for (int r = 0; r < route.Experts.Count; r++)
            {
                int e = route.Experts[r];
                if (e >= layout.Experts || route.IsDropped(e)) continue;
                var path = layout.Curves[e];
                DrawPacket(dc, path, u * path.Length, _palette.Rank[Math.Min(r, 1)], opacity);
            }
        }

        u = MixtureOfExpertsTimeline.Leg(local, MixtureOfExpertsTimeline.OutputStart, MixtureOfExpertsTimeline.OutputEnd);
        if (u >= 0 && !route.IsPassThrough)
        {
            DrawPacket(dc, layout.FlowOut, u * layout.FlowOut.Length, _palette.Foreground, opacity);
        }
    }

    private void DrawPacket(DrawingContext dc, MixtureOfExpertsPath path, double s, Color color, float opacity)
    {
        double len = path.Length;
        if (len <= 0) return;

        double trail = Math.Min(34.0, 0.70 * len);
        path.DrawSubPath(dc, s - trail, s, ArcSpecialParts.WithAlpha(color, color.A * 0.16f * opacity), s_trailStroke);
        path.DrawSubPath(dc, s - 0.45 * trail, s, ArcSpecialParts.WithAlpha(color, color.A * 0.38f * opacity), s_trailStroke);

        Point head = path.PointAt(s);
        ArcSpecialParts.DrawCircle(dc, head.X, head.Y, 3.5f, ArcSpecialParts.WithAlpha(color, color.A * opacity));
        ArcSpecialParts.StrokeCircle(dc, head.X, head.Y, 3.5f, ArcSpecialParts.WithAlpha(_palette.Surface, _palette.Surface.A * opacity), s_haloStroke);
    }

    // ------------------------------------------------------------------ Sequence Render

    public void RenderSequence(
        DrawingContext dc,
        Rect bounds,
        TextEngine engine,
        ArcDesignTokens tokens,
        Color? firstChoice,
        Color? secondChoice,
        IReadOnlyList<MixtureOfExpertsToken> tokenItems,
        double wall,
        int pinnedToken)
    {
        _palette.Sync(tokens, firstChoice, secondChoice);
        int count = tokenItems.Count;
        if (count == 0 || bounds.Width < 4f)
        {
            _sequenceMeasuredHeight = 0f;
            return;
        }
        if (_sequenceRects.Length != count)
        {
            _sequenceRects = new Rect[count];
        }

        float maxW = bounds.Width;
        float x = 0f;
        float y = 0f;
        for (int i = 0; i < count; i++)
        {
            string text = tokenItems[i].Text ?? string.Empty;
            var layout = _texts.Get(engine, text, 14f, medium: false, preserveSpaces: true);
            float w = MathF.Min(maxW, MathF.Ceiling(layout.Width + 16f));
            if (x > 0f && x + w > maxW + 0.5f)
            {
                x = 0f;
                y += 32f; // 28 chip + 4 gap
            }
            var rect = new Rect(x, y, w, 28f);
            _sequenceRects[i] = rect;
            x += w + 4f;

            if (i >= _tokenLooks.Length) continue;
            double mix = _tokenLooks[i].Mix(wall);
            float op = (float)Math.Clamp(_tokenOpacities[i].Value(wall), 0.0, 1.0);
            var (ff, fb, ft) = SequenceStyle(_tokenLooks[i].From);
            var (tf, tb, tt) = SequenceStyle(_tokenLooks[i].To);

            var outer = new RoundRect(rect, 8f);
            var (fa, ta) = MixtureOfExpertsPalette.FadeOpacity(ff, tf, mix);
            if (fa > 0.001f && ff.A > 0f) dc.FillRoundRect(outer, ArcSpecialParts.WithAlpha(ff, ff.A * fa * op));
            if (ta > 0.001f && tf.A > 0f) dc.FillRoundRect(outer, ArcSpecialParts.WithAlpha(tf, tf.A * ta * op));

            var inner = new RoundRect(rect.Inflate(-0.5f), 7.5f);
            var (ba, bb) = MixtureOfExpertsPalette.FadeOpacity(fb, tb, mix);
            if (ba > 0.001f && fb.A > 0f) dc.StrokeRoundRect(inner, ArcSpecialParts.WithAlpha(fb, fb.A * ba * op), s_stroke1);
            if (bb > 0.001f && tb.A > 0f) dc.StrokeRoundRect(inner, ArcSpecialParts.WithAlpha(tb, tb.A * bb * op), s_stroke1);

            var (xa, xb) = MixtureOfExpertsPalette.FadeOpacity(ft, tt, mix);
            float ty = rect.Y + (rect.Height - layout.Height) * 0.5f;
            if (xa > 0.001f) MixtureOfExpertsTextCache.Paint(dc, layout, rect.X + 8f, ty, ft, xa * op);
            if (xb > 0.001f) MixtureOfExpertsTextCache.Paint(dc, layout, rect.X + 8f, ty, tt, xb * op);

            if (pinnedToken == i)
            {
                dc.StrokeRoundRect(new RoundRect(rect.Inflate(2f), 10f), _palette.FocusRing, s_focusStroke);
            }
        }
        _sequenceMeasuredHeight = y + 28f;
    }

    private (Color Fill, Color Border, Color Text) SequenceStyle(int look) => look switch
    {
        MixtureOfExpertsLooks.TokenCurrent => (_palette.Surface, _palette.CurrentRing, _palette.Foreground),
        MixtureOfExpertsLooks.TokenDone => (_palette.SurfaceMuted, Color.Transparent, _palette.Foreground),
        MixtureOfExpertsLooks.TokenInspected => (_palette.Surface, _palette.Foreground, _palette.Foreground),
        MixtureOfExpertsLooks.TokenFirst => (_palette.TokenTint[0], _palette.TokenTintBorder[0], _palette.Foreground),
        MixtureOfExpertsLooks.TokenSecond => (_palette.TokenTint[1], _palette.TokenTintBorder[1], _palette.Foreground),
        _ => (Color.Transparent, Color.Transparent, _palette.TextMuted),
    };

    // ------------------------------------------------------------------ Footer Render

    public void RenderFooter(
        DrawingContext dc,
        Rect bounds,
        TextEngine engine,
        ArcDesignTokens tokens,
        Color? firstChoice,
        Color? secondChoice,
        IReadOnlyList<MixtureOfExpertsExpert> experts,
        MixtureOfExpertsLabels labels,
        bool isCompact,
        double wall)
    {
        _palette.Sync(tokens, firstChoice, secondChoice);
        float w = bounds.Width;
        if (w < 4f) return;

        bool stacked = w < 590f;
        const float loadColW = 220f;
        float leftW = stacked ? w : MathF.Max(120f, w - loadColW - 32f);
        float rightW = stacked ? w : loadColW;

        // Draw left side (Inspector: route line + wrapped note) with smooth content swap
        float leftHeight = 0f;
        float exitOp = (float)Math.Clamp(_footerExit.Value(wall), 0.0, 1.0);
        if (_footerExiting is { } exiting && exitOp > 0.001f)
        {
            DrawFooterInspector(dc, engine, exiting, experts, labels, isCompact, 0f, 0f, leftW, exitOp);
        }
        if (_footerCurrent is { } current)
        {
            float enterP = (float)Math.Clamp(_footerEnter.Value(wall), 0.0, 1.0);
            float riseY = 2f * (1f - enterP);
            leftHeight = DrawFooterInspector(dc, engine, current, experts, labels, isCompact, 0f, riseY, leftW, enterP);
        }

        // Draw right side (Load balance readout + 8px bar)
        float rightX = stacked ? 0f : w - rightW;
        float rightY = stacked ? leftHeight + 16f : 4f;
        DrawLoadColumn(dc, engine, labels, rightX, rightY, rightW, wall);

        float rightHeight = 38f; // 20 header + 10 gap + 8 bar
        _footerMeasuredHeight = stacked ? leftHeight + 16f + rightHeight + 4f : MathF.Max(leftHeight, rightHeight + 4f);
    }

    private float DrawFooterInspector(
        DrawingContext dc,
        TextEngine engine,
        FooterSnapshot snap,
        IReadOnlyList<MixtureOfExpertsExpert> experts,
        MixtureOfExpertsLabels labels,
        bool isCompact,
        float x,
        float y,
        float maxW,
        float opacity)
    {
        // Line 1 (28 px tall)
        float lineY = y;
        float cy = lineY + 14f;
        float cx = x;

        switch (snap.Kind)
        {
            case MixtureOfExpertsFooterKind.Empty:
                break;

            case MixtureOfExpertsFooterKind.Summary:
            {
                DrawSvgCached(dc, ArcIcons.CircleCheck, new Rect(cx, cy - 7f, 14f, 14f), _palette.Success, opacity);
                cx += 22f;
                var l = _texts.Get(engine, snap.LinePlain, 14f, medium: true);
                MixtureOfExpertsTextCache.Paint(dc, l, cx, cy - l.Height * 0.5f, _palette.Foreground, opacity);
                break;
            }

            case MixtureOfExpertsFooterKind.Expert when snap.Expert is { } ex:
            {
                var iconBox = new Rect(cx, cy - 7f, 14f, 14f);
                if (ex.Icon is not null)
                {
                    DrawSvgCached(dc, ex.Icon, iconBox, _palette.TextSecondary, opacity);
                }
                else
                {
                    string letter = string.IsNullOrWhiteSpace(ex.Name) ? "?" : char.ToUpperInvariant(ex.Name.TrimStart()[0]).ToString();
                    var ll = _texts.Get(engine, letter, 13f, medium: true);
                    MixtureOfExpertsTextCache.Paint(dc, ll, iconBox.X + (14f - ll.Width) * 0.5f, cy - ll.Height * 0.5f, _palette.TextSecondary, opacity);
                }
                cx += 22f;
                var nameL = _texts.Get(engine, ex.Name, 14f, medium: true);
                MixtureOfExpertsTextCache.Paint(dc, nameL, cx, cy - nameL.Height * 0.5f, _palette.Foreground, opacity);
                cx += nameL.Width + 8f;
                if (!string.IsNullOrEmpty(snap.ExpertLoadText))
                {
                    var loadL = _texts.Get(engine, snap.ExpertLoadText, 14f, medium: false);
                    MixtureOfExpertsTextCache.Paint(dc, loadL, cx, cy - loadL.Height * 0.5f, _palette.TextMuted, opacity);
                }
                break;
            }

            case MixtureOfExpertsFooterKind.Scoring:
            {
                if (!isCompact && snap.TokenText is not null)
                {
                    cx = DrawFooterTokenChipAndArrow(dc, engine, snap.TokenText, cx, cy, opacity);
                }
                var l = _texts.Get(engine, snap.LinePlain, 14f, medium: false);
                MixtureOfExpertsTextCache.Paint(dc, l, cx, cy - l.Height * 0.5f, _palette.Foreground, opacity);
                break;
            }

            case MixtureOfExpertsFooterKind.Route when snap.Route is { } route:
            {
                if (!isCompact)
                {
                    cx = DrawFooterTokenChipAndArrow(dc, engine, route.Token, cx, cy, opacity);
                }
                for (int r = 0; r < route.Experts.Count; r++)
                {
                    int e = route.Experts[r];
                    if (e >= experts.Count) continue;
                    string name = experts[e].Name;
                    if (r > 0) cx += 12f;
                    if (route.IsDropped(e))
                    {
                        DrawSvgCached(dc, ArcIcons.TriangleAlert, new Rect(cx, cy - 6f, 12f, 12f), _palette.Warning, opacity);
                        cx += 18f;
                        var nl = _texts.Get(engine, name, 14f, medium: false);
                        MixtureOfExpertsTextCache.Paint(dc, nl, cx, cy - nl.Height * 0.5f, _palette.TextSecondary, opacity);
                        cx += nl.Width + 6f;
                        var fl = _texts.Get(engine, labels.Full, 14f, medium: false);
                        MixtureOfExpertsTextCache.Paint(dc, fl, cx, cy - fl.Height * 0.5f, _palette.TextMuted, opacity);
                        cx += fl.Width;
                    }
                    else
                    {
                        Color dotC = _palette.Rank[Math.Min(r, 1)];
                        ArcSpecialParts.DrawCircle(dc, cx + 4f, cy, 4f, ArcSpecialParts.WithAlpha(dotC, dotC.A * opacity));
                        cx += 14f;
                        var nl = _texts.Get(engine, name, 14f, medium: false);
                        MixtureOfExpertsTextCache.Paint(dc, nl, cx, cy - nl.Height * 0.5f, _palette.Foreground, opacity);
                        cx += nl.Width + 6f;
                        string pct = s_percents[Math.Clamp(MixtureOfExpertsPlanner.Percent(route.Weights[r]), 0, 100)];
                        var pl = _texts.Get(engine, pct, 14f, medium: false, tabular: true);
                        MixtureOfExpertsTextCache.Paint(dc, pl, cx, cy - pl.Height * 0.5f, _palette.TextSecondary, opacity);
                        cx += pl.Width;
                    }
                }
                break;
            }
        }

        // Line 2 (Note: 4 px below line 1, wraps at maxW with inline {token} chip & optional warning sign)
        float noteY = lineY + 32f;
        float noteHeight = DrawWrappedNote(dc, engine, snap.RawNote, snap.RawNoteWords, snap.TokenText, snap.Warning, x, noteY, maxW, opacity);
        return 32f + noteHeight;
    }

    private float DrawFooterTokenChipAndArrow(DrawingContext dc, TextEngine engine, string tokenText, float cx, float cy, float opacity)
    {
        var tl = _texts.Get(engine, tokenText, 14f, medium: true, preserveSpaces: true);
        float chipW = MathF.Ceiling(tl.Width + 16f);
        var chipRect = new Rect(cx, cy - 12f, chipW, 24f);
        dc.FillRoundRect(new RoundRect(chipRect, 7f), ArcSpecialParts.WithAlpha(_palette.Surface, _palette.Surface.A * opacity));
        dc.StrokeRoundRect(new RoundRect(chipRect.Inflate(-0.5f), 6.5f), ArcSpecialParts.WithAlpha(_palette.BorderStrong, _palette.BorderStrong.A * opacity), s_stroke1);
        MixtureOfExpertsTextCache.Paint(dc, tl, chipRect.X + 8f, cy - tl.Height * 0.5f, _palette.Foreground, opacity);
        cx += chipW + 8f;
        DrawSvgCached(dc, ArcIcons.ArrowRight, new Rect(cx, cy - 7f, 14f, 14f), _palette.TextMuted, opacity);
        return cx + 14f + 8f;
    }

    private float DrawWrappedNote(
        DrawingContext dc,
        TextEngine engine,
        string rawNote,
        string[] segments,
        string? tokenText,
        bool warning,
        float x,
        float y,
        float maxW,
        float opacity)
    {
        if (string.IsNullOrEmpty(rawNote))
        {
            return 20f;
        }
        float textX = x;
        float availW = maxW;
        if (warning)
        {
            DrawSvgCached(dc, ArcIcons.TriangleAlert, new Rect(x, y + 2.8f, 14f, 14f), _palette.Warning, opacity);
            textX += 20f;
            availW = MathF.Max(60f, maxW - 20f);
        }

        const float lineHeight = 19.6f;
        float curX = textX;
        float curY = y;
        float spaceW = _texts.Get(engine, " ", 14f, medium: false, preserveSpaces: true).Width;

        // Pre-split words from FooterSnapshot preserving "{token}" placeholder
        for (int i = 0; i < segments.Length; i++)
        {
            string seg = segments[i];
            int tokenPos = tokenText is not null ? seg.IndexOf("{token}", StringComparison.Ordinal) : -1;
            if (tokenPos >= 0 && tokenText is not null)
            {
                string before = seg[..tokenPos];
                string after = seg[(tokenPos + "{token}".Length)..];

                var chipLayout = _texts.Get(engine, tokenText, 14f, medium: false, preserveSpaces: true);
                float chipW = MathF.Ceiling(chipLayout.Width + 8f);
                var beforeL = before.Length > 0 ? _texts.Get(engine, before, 14f, medium: false) : null;
                var afterL = after.Length > 0 ? _texts.Get(engine, after, 14f, medium: false) : null;
                float groupW = (beforeL?.Width ?? 0f) + chipW + (afterL?.Width ?? 0f);
                float needX = curX > textX ? spaceW + groupW : groupW;
                if (curX > textX && curX + needX > textX + availW + 0.5f)
                {
                    curX = textX;
                    curY += lineHeight;
                }
                else if (curX > textX)
                {
                    curX += spaceW;
                }

                if (beforeL is not null)
                {
                    MixtureOfExpertsTextCache.Paint(dc, beforeL, curX, curY + (lineHeight - beforeL.Height) * 0.5f, _palette.TextSecondary, opacity);
                    curX += beforeL.Width;
                }
                var chipRect = new Rect(curX, curY + 0.5f, chipW, lineHeight - 1f);
                dc.FillRoundRect(new RoundRect(chipRect, 4f), ArcSpecialParts.WithAlpha(_palette.SurfaceMuted, _palette.SurfaceMuted.A * opacity));
                MixtureOfExpertsTextCache.Paint(dc, chipLayout, curX + 4f, curY + (lineHeight - chipLayout.Height) * 0.5f, _palette.Foreground, opacity);
                curX += chipW;
                if (afterL is not null)
                {
                    MixtureOfExpertsTextCache.Paint(dc, afterL, curX, curY + (lineHeight - afterL.Height) * 0.5f, _palette.TextSecondary, opacity);
                    curX += afterL.Width;
                }
            }
            else
            {
                var wordLayout = _texts.Get(engine, seg, 14f, medium: false);
                float needX = curX > textX ? spaceW + wordLayout.Width : wordLayout.Width;
                if (curX > textX && curX + needX > textX + availW + 0.5f)
                {
                    curX = textX;
                    curY += lineHeight;
                }
                else if (curX > textX)
                {
                    curX += spaceW;
                }
                MixtureOfExpertsTextCache.Paint(dc, wordLayout, curX, curY + (lineHeight - wordLayout.Height) * 0.5f, _palette.TextSecondary, opacity);
                curX += wordLayout.Width;
            }
        }

        return (curY - y) + lineHeight;
    }

    private void DrawLoadColumn(
        DrawingContext dc,
        TextEngine engine,
        MixtureOfExpertsLabels labels,
        float x,
        float y,
        float width,
        double wall)
    {
        var labelLayout = _texts.Get(engine, labels.LoadBalance, 14f, medium: false);
        float headCy = y + 10f;
        MixtureOfExpertsTextCache.Paint(dc, labelLayout, x, headCy - labelLayout.Height * 0.5f, _palette.TextSecondary);

        if (_hasLoadBalance)
        {
            _loadBalanceNumber.Draw(dc, _texts, engine, x + width, headCy, 14f, medium: true, _palette.Foreground, wall, "%", false, align: 1);
        }
        else
        {
            var emptyLayout = _texts.Get(engine, labels.NothingRouted, 14f, medium: false);
            MixtureOfExpertsTextCache.Paint(dc, emptyLayout, x + width - emptyLayout.Width, headCy - emptyLayout.Height * 0.5f, _palette.TextMuted);
        }

        // 8 px rounded load bar 10 px below the header (20 + 10 = 30)
        float barY = y + 30f;
        var trackRect = new Rect(x, barY, width, 8f);
        var trackRr = new RoundRect(trackRect, 4f);
        dc.FillRoundRect(trackRr, _palette.LoadTrack);

        double total = 0.0;
        for (int i = 0; i < _loadWeights.Length; i++)
        {
            total += Math.Max(0.0, _loadWeights[i].Value(wall));
        }
        if (total <= 0.0001) return;

        dc.Save();
        dc.ClipRoundRect(trackRr);
        float sx = x;
        bool drawn = false;
        for (int i = 0; i < _loadWeights.Length; i++)
        {
            double weight = Math.Max(0.0, _loadWeights[i].Value(wall));
            float segW = (float)(width * weight / total);
            if (segW <= 0.05f) continue;

            float gap = drawn ? MathF.Min(2f, segW) : 0f;
            var segRect = new Rect(sx + gap, barY, MathF.Max(0f, segW - gap), 8f);
            double mix = _loadLooks[i].Mix(wall);
            Color from = LoadColor(_loadLooks[i].From);
            Color to = LoadColor(_loadLooks[i].To);
            var (fa, ta) = MixtureOfExpertsPalette.FadeOpacity(from, to, mix);
            if (fa > 0.001f) dc.FillRect(segRect, ArcSpecialParts.WithAlpha(from, from.A * fa));
            if (ta > 0.001f) dc.FillRect(segRect, ArcSpecialParts.WithAlpha(to, to.A * ta));

            sx += segW;
            drawn = true;
        }
        dc.Restore();
    }

    private Color LoadColor(int look) => look switch
    {
        MixtureOfExpertsLooks.LoadFirst => _palette.Rank[0],
        MixtureOfExpertsLooks.LoadSecond => _palette.Rank[1],
        MixtureOfExpertsLooks.LoadInspected => _palette.TextSecondary,
        _ => _palette.LoadSegment,
    };

    // ------------------------------------------------------------------ Footer Snapshot Builder

    private static FooterSnapshot BuildFooterSnapshot(
        MixtureOfExpertsPlan plan,
        MixtureOfExpertsScene scene,
        IReadOnlyList<MixtureOfExpertsExpert> experts,
        MixtureOfExpertsParameters parameters,
        MixtureOfExpertsLabels labels)
    {
        switch (scene.Footer)
        {
            case MixtureOfExpertsFooterKind.Empty:
                return new FooterSnapshot
                {
                    Kind = MixtureOfExpertsFooterKind.Empty,
                    LinePlain = "",
                    RawNote = labels.NoTokens,
                    RawNoteWords = string.IsNullOrEmpty(labels.NoTokens) ? [] : labels.NoTokens.Split(' '),
                    NotePlain = labels.NoTokens,
                };

            case MixtureOfExpertsFooterKind.Summary:
            {
                string active = MixtureOfExpertsParameters.FormatBillions(parameters.Active(plan.K));
                string total = MixtureOfExpertsParameters.FormatBillions(parameters.Total);
                string line = labels.Summary(plan.Routes.Length);
                string note = labels.SummaryNote(plan.K, plan.ExpertCount, active, total);
                return new FooterSnapshot
                {
                    Kind = MixtureOfExpertsFooterKind.Summary,
                    LinePlain = line,
                    RawNote = note,
                    RawNoteWords = string.IsNullOrEmpty(note) ? [] : note.Split(' '),
                    NotePlain = note,
                };
            }

            case MixtureOfExpertsFooterKind.Expert:
            {
                int e = Math.Clamp(scene.FooterSubject, 0, experts.Count - 1);
                var ex = experts[e];
                int load = plan.LoadsAfter(scene.Counted)[e];
                string loadText = labels.ExpertLoad(load, plan.IsUnlimited ? null : plan.Capacity);
                string note = ex.Description ?? "";
                return new FooterSnapshot
                {
                    Kind = MixtureOfExpertsFooterKind.Expert,
                    Subject = e,
                    Expert = ex,
                    ExpertLoadText = loadText,
                    LinePlain = ex.Name + " " + loadText,
                    RawNote = note,
                    RawNoteWords = string.IsNullOrEmpty(note) ? [] : note.Split(' '),
                    NotePlain = note,
                };
            }

            case MixtureOfExpertsFooterKind.Scoring:
            {
                int t = Math.Clamp(scene.FooterSubject, 0, plan.Routes.Length - 1);
                string tok = plan.Routes[t].Token;
                string line = labels.Scoring(plan.ExpertCount);
                string note = labels.ScoringNote(plan.K, plan.ExpertCount);
                return new FooterSnapshot
                {
                    Kind = MixtureOfExpertsFooterKind.Scoring,
                    Subject = t,
                    TokenText = tok,
                    ExpertCount = plan.ExpertCount,
                    LinePlain = line,
                    RawNote = note,
                    RawNoteWords = string.IsNullOrEmpty(note) ? [] : note.Split(' '),
                    NotePlain = note,
                };
            }

            default:
            {
                int t = Math.Clamp(scene.FooterSubject, 0, plan.Routes.Length - 1);
                var route = plan.Routes[t];
                var spoken = new List<string>(route.Experts.Count);
                for (int r = 0; r < route.Experts.Count; r++)
                {
                    int e = route.Experts[r];
                    string name = e < experts.Count ? experts[e].Name : "";
                    spoken.Add(route.IsDropped(e)
                        ? name + " " + labels.Full
                        : name + " " + MixtureOfExpertsPlanner.Percent(route.Weights[r]).ToString(CultureInfo.InvariantCulture) + "%");
                }
                var (rawNote, warning) = RouteNote(route, experts, plan.ExpertCount, labels);
                string trimmedTok = route.Token.Trim();
                string spokenTok = trimmedTok.Length > 0 ? trimmedTok : route.Token;
                return new FooterSnapshot
                {
                    Kind = MixtureOfExpertsFooterKind.Route,
                    Subject = t,
                    Route = route,
                    TokenText = route.Token,
                    LinePlain = string.Join(", ", spoken),
                    RawNote = rawNote,
                    RawNoteWords = string.IsNullOrEmpty(rawNote) ? [] : rawNote.Split(' '),
                    NotePlain = rawNote.Replace("{token}", spokenTok, StringComparison.Ordinal),
                    Warning = warning,
                };
            }
        }
    }

    private static (string Text, bool Warning) RouteNote(
        MixtureOfExpertsTokenRoute route,
        IReadOnlyList<MixtureOfExpertsExpert> experts,
        int expertCount,
        MixtureOfExpertsLabels labels)
    {
        string Name(int e) => e < experts.Count ? experts[e].Name : "";
        if (route.IsPassThrough)
        {
            string names = route.Experts.Count == 1
                ? Name(route.Experts[0])
                : labels.And(Name(route.Experts[0]), Name(route.Experts[1]));
            return (labels.NotePassThrough(names), true);
        }
        if (route.Dropped.Count > 0)
        {
            int full = route.Dropped[0];
            int kept = route.Experts[0];
            for (int r = 0; r < route.Experts.Count; r++)
            {
                if (!route.IsDropped(route.Experts[r]))
                {
                    kept = route.Experts[r];
                    break;
                }
            }
            return (labels.NoteDropped(Name(full), Name(kept)), true);
        }
        if (route.Experts.Count == 1)
        {
            return (labels.NoteSingle(Name(route.Experts[0]), expertCount - 1), false);
        }
        return (
            labels.NotePair(
                Name(route.Experts[0]),
                Name(route.Experts[1]),
                MixtureOfExpertsPlanner.Percent(route.Weights[0]),
                MixtureOfExpertsPlanner.Percent(route.Weights[1])),
            false);
    }

    private void Track(double until)
    {
        if (until > _animatingUntil)
        {
            _animatingUntil = until;
        }
    }

    private static string[] CreatePercentStrings()
    {
        var arr = new string[101];
        for (int i = 0; i <= 100; i++)
        {
            arr[i] = i.ToString(CultureInfo.InvariantCulture) + "%";
        }
        return arr;
    }
}
