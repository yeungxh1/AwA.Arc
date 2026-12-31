using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-DOM-rebuild gliding highlight pill renderer for <see cref="InstallSnippet"/> tab strips
/// (both framework tabs and package manager tabs). Animates X and Width on a critically damped 0.24 s spring
/// (<see cref="InstallSnippetToken.GlideOmega"/>) under <c>Full</c> motion; snaps immediately under <c>Reduced</c>/<c>Off</c>.
/// </summary>
internal sealed class InstallSnippetTabsGlideEngine
{
    internal bool QuickStart { get; set; }
    private double _x;
    private double _vx;
    private double _targetX;
    private double _width;
    private double _vw;
    private double _targetWidth;
    private bool _hasTarget;
    private bool _isSmall;

    public bool IsSmall
    {
        get => _isSmall;
        set => _isSmall = value;
    }

    public bool HasTarget => _hasTarget;
    public double CurrentX => _x;
    public double CurrentWidth => _width;
    public double TargetX => _targetX;
    public double TargetWidth => _targetWidth;
    public int PaintCount { get; private set; }

    public bool IsAnimating =>
        _hasTarget
        && (Math.Abs(_x - _targetX) > 0.05 || Math.Abs(_vx) > 0.05
            || Math.Abs(_width - _targetWidth) > 0.05 || Math.Abs(_vw) > 0.05);

    public bool MoveTo(double targetX, double targetWidth, ArcMotionLevel level, bool animate)
    {
        if (targetWidth <= 0.5)
        {
            return false;
        }
        if (_hasTarget && Math.Abs(_targetX - targetX) < 0.25 && Math.Abs(_targetWidth - targetWidth) < 0.25)
        {
            return false;
        }

        _targetX = targetX;
        _targetWidth = targetWidth;

        if (!_hasTarget || !animate || level != ArcMotionLevel.Full)
        {
            _x = targetX;
            _vx = 0.0;
            _width = targetWidth;
            _vw = 0.0;
            _hasTarget = true;
            return true;
        }

        _hasTarget = true;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_hasTarget || !IsAnimating) return false;

        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }

        bool movedX = InstallSnippetToken.StepCriticallyDamped(ref _x, ref _vx, _targetX, dt, InstallSnippetToken.GlideOmega, 0.05, 0.05);
        bool movedW = InstallSnippetToken.StepCriticallyDamped(ref _width, ref _vw, _targetWidth, dt, InstallSnippetToken.GlideOmega, 0.05, 0.05);
        return movedX || movedW;
    }

    public void Snap()
    {
        _x = _targetX;
        _vx = 0.0;
        _width = _targetWidth;
        _vw = 0.0;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (!_hasTarget || _width <= 1.0 || bounds.Height <= 1.0)
        {
            return;
        }

        float pad = _isSmall ? InstallSnippetToken.SmallTrackPadding : InstallSnippetToken.TrackPadding;
        float radius = _isSmall ? InstallSnippetToken.SmallHighlightCornerRadius : InstallSnippetToken.HighlightCornerRadius;
        if (QuickStart)
        {
            pad = _isSmall ? 0 : 3;
            radius = _isSmall ? 10 : 11;
        }
        float h = MathF.Max(1f, bounds.Height - pad * 2f);
        float x = (float)_x;
        float w = (float)_width;
        var pill = new Rect(x, pad, w, h);

        if (QuickStart && _isSmall)
        {
            dc.FillRoundRect(new RoundRect(pill, radius), ArcSpecialAiParts.WithAlpha(tokens.Foreground, .07f));
            return;
        }

        // Subtle resting shadow underneath raised Surface pill
        bool dark = InstallSnippetToken.IsDarkPalette(tokens);
        Color shadowColor = dark
            ? new Color(0f, 0f, 0f, 0.28f)
            : new Color(0f, 0f, 0f, 0.07f);
        dc.FillRoundRect(new RoundRect(new Rect(pill.X, pill.Y + 1f, pill.Width, pill.Height), radius), shadowColor);

        dc.FillRoundRect(new RoundRect(pill, radius), tokens.Surface);
        dc.StrokeRoundRect(new RoundRect(pill, radius), ArcSpecialAiParts.WithAlpha(tokens.BorderSubtle, dark ? 0.6f : 0.85f), new Stroke(1f));
    }
}

/// <summary>
/// Retained zero-DOM-rebuild numbered step marker &amp; vertical rail renderer for <see cref="InstallSnippet"/>.
/// Smoothly crossfades between the step number (<c>1</c>/<c>2</c>/<c>3</c>) and an accented <c>Check</c> badge
/// when the step is marked done.
/// </summary>
internal sealed class InstallSnippetStepMarkerEngine
{
    internal bool QuickStart { get; set; }
    internal bool HideConnector { get; set; }
    private int _number;
    private bool _isLast;
    private bool _isDone;
    private double _doneProgress;
    private bool _animating;
    private TextEngine? _engine;
    private TextLayout? _numberLayout;
    private uint _cachedColor;
    private int _cachedNumber = -1;

    public int Number
    {
        get => _number;
        set => _number = value;
    }

    public bool IsLast
    {
        get => _isLast;
        set => _isLast = value;
    }

    public bool IsDone => _isDone;
    public double DoneProgress => _doneProgress;
    public bool IsAnimating => _animating;
    public int PaintCount { get; private set; }

    public bool SetDone(bool done, ArcMotionLevel level, bool animate)
    {
        if (_isDone == done && !_animating) return false;
        _isDone = done;
        double target = done ? 1.0 : 0.0;
        if (!animate || level == ArcMotionLevel.Off || Math.Abs(_doneProgress - target) < 0.001)
        {
            _doneProgress = target;
            _animating = false;
            return true;
        }
        _animating = true;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_animating) return false;
        double target = _isDone ? 1.0 : 0.0;
        if (level == ArcMotionLevel.Off)
        {
            _doneProgress = target;
            _animating = false;
            return true;
        }

        double duration = level == ArcMotionLevel.Reduced ? 0.08 : InstallSnippetToken.MarkerTransitionSeconds;
        double delta = dt / Math.Max(0.01, duration);
        if (_doneProgress < target)
        {
            _doneProgress = Math.Min(target, _doneProgress + delta);
        }
        else
        {
            _doneProgress = Math.Max(target, _doneProgress - delta);
        }

        if (Math.Abs(_doneProgress - target) < 0.001)
        {
            _doneProgress = target;
            _animating = false;
        }
        return true;
    }

    public void Snap()
    {
        _doneProgress = _isDone ? 1.0 : 0.0;
        _animating = false;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        float size = InstallSnippetToken.MarkerSize;
        float cx = bounds.Width * 0.5f;
        float top = InstallSnippetToken.MarkerTopOffset;
        float cy = top + size * 0.5f;
        float r = size * 0.5f;

        if (QuickStart)
        {
            if (!_isLast && !HideConnector)
                dc.DrawLine(new Point(cx + .5f, 28), new Point(cx + .5f, bounds.Height + 14),
                    tokens.Border, new Stroke(1));
            float reveal = (float)InstallSnippetToken.StandardEase(_doneProgress);
            if (reveal <= .005f) return;
            var ink = ArcSpecialAiParts.WithAlpha(tokens.Success, reveal);
            float factor = .7f + .3f * reveal;
            var pen = new Stroke(1.2f, StrokeCap.Round, StrokeJoin.Round);
            var middle = new Point(cx - 1.6f * factor, 10 + 3.3f * factor);
            dc.DrawLine(new Point(cx - 4.6f * factor, 10 + .5f * factor), middle, ink, pen);
            dc.DrawLine(middle, new Point(cx + 4.8f * factor, 10 - 3.2f * factor), ink, pen);
            return;
        }

        // Vertical rail to next step (hidden on last step)
        if (!_isLast)
        {
            float railTop = top + size + InstallSnippetToken.RailTopGap;
            float railBottom = bounds.Height - InstallSnippetToken.RailBottomGap;
            if (railBottom > railTop + 1f)
            {
                Color railColor = InstallSnippetToken.LerpColor(tokens.Border, ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.45f), (float)_doneProgress);
                dc.DrawLine(
                    new Point(cx, railTop),
                    new Point(cx, railBottom),
                    railColor,
                    new Stroke(InstallSnippetToken.RailWidth));
            }
        }

        float p = (float)InstallSnippetToken.StandardEase(_doneProgress);
        Color fill = InstallSnippetToken.LerpColor(tokens.Surface, tokens.Accent, p);
        Color stroke = InstallSnippetToken.LerpColor(tokens.BorderStrong, tokens.Accent, p);

        ArcSpecialAiParts.DrawCircle(dc, cx, cy, r - 0.5f, fill);
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r - 0.5f, stroke, new Stroke(1f));

        // Step number (fades out as step becomes done)
        if (p < 0.99f && textEngine is not null)
        {
            Color numColor = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, 1f - p);
            var layout = GetNumberLayout(textEngine, _number, numColor);
            layout.Paint(dc, new Point(cx - layout.Width * 0.5f, cy - layout.Height * 0.5f));
        }

        // Checkmark glyph (fades + scales in as step becomes done)
        if (p > 0.01f)
        {
            float scale = 0.72f + 0.28f * p;
            Color checkColor = ArcSpecialAiParts.WithAlpha(tokens.AccentForeground, p);
            var checkStroke = new Stroke(1.8f);
            var p1 = new Point(cx - 4.2f * scale, cy + 0.2f * scale);
            var p2 = new Point(cx - 1.2f * scale, cy + 3.2f * scale);
            var p3 = new Point(cx + 4.4f * scale, cy - 3.0f * scale);
            dc.DrawLine(p1, p2, checkColor, checkStroke);
            dc.DrawLine(p2, p3, checkColor, checkStroke);
        }
    }

    private TextLayout GetNumberLayout(TextEngine engine, int number, Color color)
    {
        uint colorStamp = InstallSnippetToken.PackRgba(color);
        if (ReferenceEquals(_engine, engine) && _numberLayout is not null && _cachedNumber == number && _cachedColor == colorStamp)
        {
            return _numberLayout;
        }
        var style = new TextStyle
        {
            FontFamilies = InstallSnippetToken.UiFonts,
            FontSize = InstallSnippetToken.MarkerFontSize,
            FontWeight = FontWeight.Medium,
            Color = color,
        };
        _numberLayout = engine.CreateLayout(
            number.ToString(CultureInfo.InvariantCulture),
            new ParagraphStyle { TextStyle = style, MaxLines = 1, WhiteSpace = WhiteSpace.NoWrap },
            float.PositiveInfinity);
        _engine = engine;
        _cachedNumber = number;
        _cachedColor = colorStamp;
        return _numberLayout;
    }
}

/// <summary>
/// Retained zero-DOM-rebuild syntax-highlighted code renderer for <see cref="InstallSnippet"/>
/// (1:1 port of official <c>TKCode.Arc.InstallSnippetCodeView</c>):
/// <list type="bullet">
///   <item>Memoized syntax-highlighted monospace lines in Arc Light/Dark OKLCH palettes.</item>
///   <item>Inline <c>{{key}}</c> slots tinted with <c>AccentStrong</c> on <c>AccentSubtle</c> until a key arrives.</item>
///   <item>340 ms left-to-right clip wipe + exact character-width ease when a key arrives or toggles mask/reveal,
///     followed by a 240 ms tint fade into the surrounding syntax color.</item>
///   <item>160 ms smooth crossfade when switching frameworks or package managers while reserving <see cref="MinLines"/>
///     height so nothing ever shifts vertically.</item>
/// </list>
/// </summary>
internal sealed class InstallSnippetCodeEngine
{
    internal bool QuickStart { get; set; }
    internal bool Numbered { get; set; }
    private float FontSize => QuickStart ? 12 : InstallSnippetToken.CodeFontSize;
    private sealed class CodeSnapshot
    {
        public string Template = string.Empty;
        public string Language = "bash";
        public string Placeholder = "YOUR_API_KEY";
        public string Display = string.Empty;
        public string[] RawLines = [];
        public List<InstallSnippetSegment>[] Segments = [];
        public InstallSnippetSyntaxSpan[][] Tokens = [];
        public bool HasSlots;
    }

    private CodeSnapshot _current = new();
    private CodeSnapshot? _leaving;
    private string? _activeKey;
    private string _fromSlotText = "YOUR_API_KEY";
    private string _toSlotText = "YOUR_API_KEY";
    private bool _hasActiveKey;

    private double _wipe = 1.0;
    private double _wipeElapsed;
    private bool _wiping;

    private double _chars;
    private double _charsFrom;
    private double _charsTo;

    private double _tint;
    private double _tintElapsed;
    private bool _fadingTint;

    private double _swap = 1.0;
    private bool _swapping;

    private int _minLines = 1;
    private float _charWidth = 7.8f;
    private bool _charWidthMeasured;

    // Layout cache (cleared on theme/palette change)
    private TextEngine? _engine;
    private uint _paletteStamp;
    private readonly Dictionary<string, TextLayout> _plainCache = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TextLayout> _styledCache = new(StringComparer.Ordinal);

    public string Template => _current.Template;
    public string Language => _current.Language;
    public string Placeholder => _current.Placeholder;
    public string? Key => _activeKey;
    public int LineCount => Math.Max(1, _current.RawLines.Length);
    public int MinLines => _minLines;
    public double WipeProgress => _wipe;
    public double SlotCharacters => _chars;
    public double Tint => !_hasActiveKey ? 1.0 : _tint;
    public double SwapProgress => _swap;
    public bool HasTokens => _current.Tokens.Length > 0;
    public int PaintCount { get; private set; }

    public string ShownText => InstallSnippetText.Fill(_current.Template, _hasActiveKey ? _toSlotText : _current.Placeholder);

    public bool IsAnimating => _wiping || _fadingTint || _swapping;

    public float DesiredHeight
    {
        get
        {
            int lines = Math.Max(LineCount, Math.Max(1, _minLines));
            return lines * InstallSnippetToken.CodeLineHeight + InstallSnippetToken.CodePaddingY * 2f;
        }
    }

    public float DesiredWidth
    {
        get
        {
            int maxChars = 0;
            int slotLen = Math.Max(_current.Placeholder.Length, _toSlotText.Length);
            for (int i = 0; i < _current.RawLines.Length; i++)
            {
                int len = 0;
                var segs = _current.Segments[i];
                for (int s = 0; s < segs.Count; s++)
                {
                    len += segs[s].IsSlot ? slotLen : segs[s].Length;
                }
                if (len > maxChars) maxChars = len;
            }
            float width = QuickStart && !_charWidthMeasured ? 7.22f : _charWidth;
            return MathF.Ceiling(maxChars * width + InstallSnippetToken.CodePaddingX * 2f + (Numbered ? 31 : QuickStart ? 1 : 16));
        }
    }

    public bool SetSnippet(
        string template,
        string language,
        string placeholder,
        string? displayKey,
        int minLines,
        ArcMotionLevel level,
        bool animateSwap)
    {
        string norm = InstallSnippetText.Normalize(template);
        string lang = string.IsNullOrWhiteSpace(language) ? "bash" : language.Trim().ToLowerInvariant();
        string ph = string.IsNullOrEmpty(placeholder) ? "YOUR_API_KEY" : placeholder;
        string? keyVal = string.IsNullOrEmpty(displayKey) ? null : displayKey;
        int clampedMin = Math.Max(1, minLines);

        bool snippetChanged = !string.Equals(_current.Template, norm, StringComparison.Ordinal)
            || !string.Equals(_current.Language, lang, StringComparison.Ordinal)
            || !string.Equals(_current.Placeholder, ph, StringComparison.Ordinal);

        bool minChanged = _minLines != clampedMin;
        _minLines = clampedMin;

        if (!snippetChanged)
        {
            bool keyChanged = SetKey(keyVal, level, animate: animateSwap);
            return keyChanged || minChanged;
        }

        if (_current.RawLines.Length > 0 && animateSwap && level == ArcMotionLevel.Full)
        {
            _leaving = _current;
            _swap = 0.0;
            _swapping = true;
        }
        else
        {
            _leaving = null;
            _swap = 1.0;
            _swapping = false;
        }

        _current = BuildSnapshot(norm, lang, ph);
        _hasActiveKey = keyVal is not null;
        _activeKey = keyVal;
        _toSlotText = keyVal ?? ph;
        _fromSlotText = _toSlotText;
        _wipe = 1.0;
        _wiping = false;
        _chars = _toSlotText.Length;
        _charsFrom = _chars;
        _charsTo = _chars;
        _tint = 0.0;
        _fadingTint = false;
        return true;
    }

    public bool SetKey(string? displayKey, ArcMotionLevel level, bool animate)
    {
        string? keyVal = string.IsNullOrEmpty(displayKey) ? null : displayKey;
        string nextSlot = keyVal ?? _current.Placeholder;
        bool nextHasKey = keyVal is not null;

        if (_hasActiveKey == nextHasKey && string.Equals(_toSlotText, nextSlot, StringComparison.Ordinal))
        {
            return false;
        }

        string prevSlot = _toSlotText;
        _activeKey = keyVal;
        _hasActiveKey = nextHasKey;
        _fromSlotText = prevSlot;
        _toSlotText = nextSlot;

        if (!nextHasKey || !animate || !_current.HasSlots || level == ArcMotionLevel.Off)
        {
            _wipe = 1.0;
            _wiping = false;
            _chars = nextSlot.Length;
            _charsFrom = _chars;
            _charsTo = _chars;
            _tint = 0.0;
            _fadingTint = false;
            return true;
        }

        _tint = 1.0;
        _tintElapsed = 0.0;
        if (level == ArcMotionLevel.Full)
        {
            _wipe = 0.0;
            _wipeElapsed = 0.0;
            _wiping = true;
            _charsFrom = prevSlot.Length;
            _charsTo = nextSlot.Length;
            _chars = _charsFrom;
            _fadingTint = false;
        }
        else
        {
            // Reduced motion drops wipe & width ease, keeps tint fade
            _wipe = 1.0;
            _wiping = false;
            _chars = nextSlot.Length;
            _charsFrom = _chars;
            _charsTo = _chars;
            _fadingTint = true;
        }
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;

        if (_swapping)
        {
            if (level != ArcMotionLevel.Full)
            {
                _swap = 1.0;
                _leaving = null;
                _swapping = false;
            }
            else
            {
                _swap = Math.Min(1.0, _swap + dt / InstallSnippetToken.ContentSwapSeconds);
                if (_swap >= 1.0)
                {
                    _swap = 1.0;
                    _leaving = null;
                    _swapping = false;
                }
            }
            changed = true;
        }

        if (_wiping)
        {
            if (level != ArcMotionLevel.Full)
            {
                _wipe = 1.0;
                _chars = _charsTo;
                _wiping = false;
                if (level == ArcMotionLevel.Reduced)
                {
                    _fadingTint = true;
                    _tintElapsed = 0.0;
                }
                else
                {
                    _tint = 0.0;
                    _fadingTint = false;
                }
            }
            else
            {
                _wipeElapsed += dt;
                double raw = Math.Clamp(_wipeElapsed / InstallSnippetToken.WipeDurationSeconds, 0.0, 1.0);
                double eased = InstallSnippetToken.StandardEase(raw);
                _wipe = eased;
                _chars = _charsFrom + (_charsTo - _charsFrom) * eased;
                if (raw >= 1.0)
                {
                    _wipe = 1.0;
                    _chars = _charsTo;
                    _wiping = false;
                    _fadingTint = true;
                    _tintElapsed = 0.0;
                }
            }
            changed = true;
        }
        else if (_fadingTint)
        {
            if (level == ArcMotionLevel.Off)
            {
                _tint = 0.0;
                _fadingTint = false;
            }
            else
            {
                _tintElapsed += dt;
                double hold = QuickStart && level == ArcMotionLevel.Full ? .76 : 0;
                double raw = Math.Clamp((_tintElapsed - hold) / (QuickStart ? .18 : InstallSnippetToken.TintFadeSeconds), 0, 1);
                _tint = 1.0 - InstallSnippetToken.StandardEase(raw);
                if (raw >= 1.0)
                {
                    _tint = 0.0;
                    _fadingTint = false;
                }
            }
            changed = true;
        }

        return changed;
    }

    public void Snap()
    {
        _leaving = null;
        _swap = 1.0;
        _swapping = false;
        _wipe = 1.0;
        _wiping = false;
        _chars = _toSlotText.Length;
        _charsFrom = _chars;
        _charsTo = _chars;
        _tint = 0.0;
        _fadingTint = false;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (textEngine is null || bounds.Width <= 1f || bounds.Height <= 1f) return;

        EnsureCache(textEngine, tokens);
        bool dark = InstallSnippetToken.IsDarkPalette(tokens);

        if (_leaving is not null && _swap < 0.999)
        {
            float outAlpha = (float)Math.Clamp(1.0 - InstallSnippetToken.StandardEase(_swap * 1.6), 0.0, 1.0);
            if (outAlpha > 0.01f)
            {
                PaintSnapshot(dc, _leaving, tokens, textEngine, dark, outAlpha, drawAnimatedKey: false);
            }
        }

        float inAlpha = _swapping ? (float)InstallSnippetToken.StandardEase(_swap) : 1f;
        if (inAlpha > 0.01f)
        {
            dc.Save();
            dc.Translate(0, 2 * (1 - inAlpha));
            PaintSnapshot(dc, _current, tokens, textEngine, dark, inAlpha, drawAnimatedKey: true);
            dc.Restore();
        }
    }

    private void PaintSnapshot(
        DrawingContext dc,
        CodeSnapshot snap,
        ArcDesignTokens tokens,
        TextEngine textEngine,
        bool dark,
        float alpha,
        bool drawAnimatedKey)
    {
        float padX = InstallSnippetToken.CodePaddingX;
        float padY = InstallSnippetToken.CodePaddingY;
        float lineH = InstallSnippetToken.CodeLineHeight;

        for (int i = 0; i < snap.RawLines.Length; i++)
        {
            float y = padY + i * lineH;
            float x = padX;
            if (Numbered)
            {
                var number = GetPlainLayout(textEngine, (i + 1).ToString(CultureInfo.InvariantCulture),
                    ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha));
                number.Paint(dc, new Point(x + 15 - number.Width, y + (lineH - number.Height) * .5f));
                x += 31;
            }
            var segs = snap.Segments[i];
            var lineTokens = i < snap.Tokens.Length ? snap.Tokens[i] : [];
            string lineDisplay = snap.RawLines[i];

            for (int s = 0; s < segs.Count; s++)
            {
                var seg = segs[s];
                if (seg.IsSlot)
                {
                    Color plainSlotColor = ColorAt(lineTokens, seg.Start, tokens, dark);
                    x += DrawSlot(dc, textEngine, x, y, lineH, tokens, plainSlotColor, alpha, drawAnimatedKey, snap.Placeholder);
                    continue;
                }

                string part = lineDisplay.Substring(seg.Start, seg.Length);
                var layout = GetStyledSegmentLayout(textEngine, part, lineTokens, seg.Start, tokens, dark, alpha);
                layout.Paint(dc, new Point(x, y + (lineH - layout.Height) * 0.5f));
                x += layout.Width;
            }
        }
    }

    private float DrawSlot(
        DrawingContext dc,
        TextEngine textEngine,
        float x,
        float y,
        float lineH,
        ArcDesignTokens tokens,
        Color plainColor,
        float alpha,
        bool drawAnimatedKey,
        string snapshotPlaceholder)
    {
        bool hasKey = drawAnimatedKey && _hasActiveKey;
        string targetText = hasKey ? _toSlotText : snapshotPlaceholder;
        float width = (float)((hasKey ? _chars : snapshotPlaceholder.Length) * _charWidth);
        float tint = (float)(hasKey ? _tint : 1.0);

        if (tint > 0.005f)
        {
            if (QuickStart)
            {
                var ink = ArcSpecialAiParts.WithAlpha(tokens.Accent, tint * alpha * (hasKey ? .16f : .13f));
                dc.FillRoundRect(new RoundRect(new Rect(x - 2, y - 2, width + 4, lineH + 4), 9), ink);
            }
            else
            {
                Color bg = ArcSpecialAiParts.ScaleAlpha(tokens.AccentSubtle, tint * alpha);
                dc.FillRoundRect(new RoundRect(new Rect(x - 2f, y + 1f, width + 4f, lineH - 2f), 4f), bg);
            }
        }

        Color slotFg = QuickStart ? tokens.Accent : tokens.AccentStrong;
        if (QuickStart && hasKey) plainColor = InstallSnippetHighlighter.ExampleColor(InstallSnippetSyntaxKind.String, tokens);
        if (!hasKey)
        {
            var phLayout = GetPlainLayout(textEngine, snapshotPlaceholder, ArcSpecialAiParts.WithAlpha(slotFg, alpha));
            phLayout.Paint(dc, new Point(x, y + (lineH - phLayout.Height) * 0.5f));
            return MathF.Max(width, phLayout.Width);
        }

        if (_wiping && _wipe < 0.999)
        {
            float wipe = (float)_wipe;
            float edge = x + wipe * width;

            // Outgoing text clipped to right of wipe edge
            float rightW = MathF.Max(0f, x + width - edge);
            if (rightW > 0.5f)
            {
                dc.Save();
                dc.ClipRect(new Rect(edge, y, rightW, lineH));
                var fromLayout = GetPlainLayout(textEngine, _fromSlotText, ArcSpecialAiParts.WithAlpha(slotFg, (1f - wipe) * alpha));
                fromLayout.Paint(dc, new Point(x, y + (lineH - fromLayout.Height) * 0.5f));
                dc.Restore();
            }

            // Incoming key clipped to left of wipe edge
            float leftW = MathF.Max(0f, edge - x);
            if (leftW > 0.5f)
            {
                dc.Save();
                dc.ClipRect(new Rect(x, y, leftW, lineH));
                var keyLayout = GetPlainLayout(textEngine, targetText, ArcSpecialAiParts.WithAlpha(QuickStart ? plainColor : slotFg, alpha));
                keyLayout.Paint(dc, new Point(x, y + (lineH - keyLayout.Height) * 0.5f));
                dc.Restore();
            }

            return width;
        }

        Color blended = QuickStart ? plainColor : InstallSnippetToken.LerpColor(plainColor, slotFg, tint);
        var settledLayout = GetPlainLayout(textEngine, targetText, ArcSpecialAiParts.WithAlpha(blended, alpha));
        settledLayout.Paint(dc, new Point(x, y + (lineH - settledLayout.Height) * 0.5f));
        return MathF.Max(width, settledLayout.Width);
    }

    private static CodeSnapshot BuildSnapshot(string template, string language, string placeholder)
    {
        string[] raw = template.Split('\n');
        var segs = new List<InstallSnippetSegment>[raw.Length];
        var displayLines = new string[raw.Length];
        bool hasSlots = false;

        for (int i = 0; i < raw.Length; i++)
        {
            var lineSegs = InstallSnippetText.Split(raw[i], placeholder, out string shown);
            segs[i] = lineSegs;
            displayLines[i] = shown;
            if (!hasSlots)
            {
                for (int s = 0; s < lineSegs.Count; s++)
                {
                    if (lineSegs[s].IsSlot)
                    {
                        hasSlots = true;
                        break;
                    }
                }
            }
        }

        string display = string.Join('\n', displayLines);
        return new CodeSnapshot
        {
            Template = template,
            Language = language,
            Placeholder = placeholder,
            Display = display,
            RawLines = displayLines,
            Segments = segs,
            Tokens = InstallSnippetHighlighter.Highlight(display, language),
            HasSlots = hasSlots,
        };
    }

    private void EnsureCache(TextEngine engine, ArcDesignTokens tokens)
    {
        uint stamp = ComputePaletteStamp(tokens);
        if (!ReferenceEquals(_engine, engine) || _paletteStamp != stamp)
        {
            _engine = engine;
            _paletteStamp = stamp;
            _plainCache.Clear();
            _styledCache.Clear();
            _charWidthMeasured = false;
        }

        if (!_charWidthMeasured)
        {
            var probe = GetPlainLayout(engine, "0000000000", tokens.Foreground);
            _charWidth = MathF.Max(5f, probe.Width / 10f);
            _charWidthMeasured = true;
        }
    }

    private TextLayout GetPlainLayout(TextEngine engine, string text, Color color)
    {
        uint colorStamp = InstallSnippetToken.PackRgba(color);
        string cacheKey = colorStamp.ToString("X8", CultureInfo.InvariantCulture) + ":" + text;
        if (_plainCache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var style = new TextStyle
        {
            FontFamilies = InstallSnippetToken.MonoFonts,
            FontSize = FontSize,
            FontWeight = FontWeight.Normal,
            Color = color,
            LineHeight = new LineHeight(new PixelLineHeight(InstallSnippetToken.CodeLineHeight)),
        };
        var layout = engine.CreateLayout(
            text,
            new ParagraphStyle { TextStyle = style, MaxLines = 1, WhiteSpace = WhiteSpace.NoWrap },
            float.PositiveInfinity);

        if (_plainCache.Count > 256) _plainCache.Clear();
        _plainCache[cacheKey] = layout;
        return layout;
    }

    private TextLayout GetStyledSegmentLayout(
        TextEngine engine,
        string text,
        InstallSnippetSyntaxSpan[] lineTokens,
        int offset,
        ArcDesignTokens tokens,
        bool dark,
        float alpha)
    {
        int alphaBucket = (int)MathF.Round(alpha * 255f);
        string cacheKey = (dark ? "d|" : "l|") + alphaBucket.ToString(CultureInfo.InvariantCulture) + "|" + offset.ToString(CultureInfo.InvariantCulture) + "|" + text;
        if (_styledCache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        Color baseFg = ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha);
        var baseStyle = new TextStyle
        {
            FontFamilies = InstallSnippetToken.MonoFonts,
            FontSize = FontSize,
            FontWeight = FontWeight.Normal,
            Color = baseFg,
            LineHeight = new LineHeight(new PixelLineHeight(InstallSnippetToken.CodeLineHeight)),
        };

        var para = new ParagraphStyle { TextStyle = baseStyle, MaxLines = 1, WhiteSpace = WhiteSpace.Pre };
        if (text.Length == 0)
        {
            return engine.CreateLayout(" ", para, float.PositiveInfinity);
        }

        var pb = engine.CreateParagraphBuilder(para);
        int cursor = 0;
        bool pushedAny = false;
        for (int i = 0; i < lineTokens.Length; i++)
        {
            var tok = lineTokens[i];
            int from = Math.Max(tok.Start - offset, 0);
            int to = Math.Min(tok.Start + tok.Length - offset, text.Length);
            if (to <= from) continue;

            if (from > cursor)
            {
                pb.AddText(text.Substring(cursor, from - cursor));
            }

            var pigment = QuickStart ? InstallSnippetHighlighter.ExampleColor(tok.Kind, tokens)
                : InstallSnippetHighlighter.ColorFor(tok.Kind, tokens, dark);
            if (QuickStart && tok.Kind == InstallSnippetSyntaxKind.Keyword && _current.Language == "bash")
                pigment = tokens.Foreground;
            Color tokColor = ArcSpecialAiParts.WithAlpha(pigment, alpha);
            var tokStyle = new TextStyle
            {
                FontFamilies = InstallSnippetToken.MonoFonts,
                FontSize = FontSize,
                FontWeight = FontWeight.Normal,
                FontStyle = tok.Kind == InstallSnippetSyntaxKind.Comment ? FontStyle.Italic : FontStyle.Normal,
                Color = tokColor,
                LineHeight = new LineHeight(new PixelLineHeight(InstallSnippetToken.CodeLineHeight)),
            };
            pb.PushStyle(tokStyle);
            pb.AddText(text.Substring(from, to - from));
            pb.Pop();
            pushedAny = true;
            cursor = to;
        }

        TextLayout layout;
        if (!pushedAny)
        {
            layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        }
        else
        {
            if (cursor < text.Length)
            {
                pb.AddText(text.Substring(cursor));
            }
            layout = pb.Build();
            layout.Layout(float.PositiveInfinity);
        }

        if (_styledCache.Count > 256) _styledCache.Clear();
        _styledCache[cacheKey] = layout;
        return layout;
    }

    private static Color ColorAt(InstallSnippetSyntaxSpan[] tokens, int position, ArcDesignTokens themeTokens, bool dark)
    {
        for (int i = 0; i < tokens.Length; i++)
        {
            var t = tokens[i];
            if (t.Start <= position && position < t.Start + t.Length)
            {
                return InstallSnippetHighlighter.ColorFor(t.Kind, themeTokens, dark);
            }
        }
        return themeTokens.Foreground;
    }

    private static uint ComputePaletteStamp(ArcDesignTokens t)
    {
        unchecked
        {
            uint h = 2166136261u;
            h = (h ^ InstallSnippetToken.PackRgba(t.Foreground)) * 16777619u;
            h = (h ^ InstallSnippetToken.PackRgba(t.SurfaceMuted)) * 16777619u;
            h = (h ^ InstallSnippetToken.PackRgba(t.AccentStrong)) * 16777619u;
            h = (h ^ InstallSnippetToken.PackRgba(t.AccentSubtle)) * 16777619u;
            return h;
        }
    }
}

/// <summary>
/// Retained zero-DOM-rebuild Copy → Check spring-morphing icon renderer for <see cref="InstallSnippet"/>
/// (1.6 s hold, critically damped spring scale + opacity morph).
/// </summary>
internal sealed class InstallSnippetCopyEngine
{
    private double _morph;
    private double _vmorph;
    private bool _copied;
    private double _holdElapsed;
    private bool _hovered;

    public bool IsCopied => _copied;
    public double MorphValue => _morph;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_copied) return true;
        if (level != ArcMotionLevel.Full) return false;
        return Math.Abs(_morph) > 0.002 || Math.Abs(_vmorph) > 0.005;
    }

    public void SetHovered(bool hovered) => _hovered = hovered;

    public void TriggerCopied(ArcMotionLevel level)
    {
        _copied = true;
        _holdElapsed = 0.0;
        if (level != ArcMotionLevel.Full)
        {
            _morph = 1.0;
            _vmorph = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (_copied)
        {
            _holdElapsed += dt;
            if (_holdElapsed >= InstallSnippetToken.CopyHoldSeconds)
            {
                _copied = false;
                _holdElapsed = 0.0;
                if (level != ArcMotionLevel.Full)
                {
                    _morph = 0.0;
                    _vmorph = 0.0;
                }
                changed = true;
            }
        }

        double target = _copied ? 1.0 : 0.0;
        if (level == ArcMotionLevel.Full)
        {
            if (InstallSnippetToken.StepCriticallyDamped(ref _morph, ref _vmorph, target, dt, InstallSnippetToken.CopyMorphOmega, 0.002, 0.005))
            {
                changed = true;
            }
        }
        else if (Math.Abs(_morph - target) > 0.001)
        {
            _morph = target;
            _vmorph = 0.0;
            changed = true;
        }

        return changed;
    }

    public void Snap()
    {
        _copied = false;
        _holdElapsed = 0.0;
        _morph = 0.0;
        _vmorph = 0.0;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        float p = Math.Clamp((float)_morph, 0f, 1f);

        // Copy icon (fades & shrinks out)
        if (p < 0.99f)
        {
            float a = 1f - p;
            float s = 1f - 0.25f * p;
            Color fg = ArcSpecialAiParts.WithAlpha(_hovered ? tokens.Foreground : tokens.TextSecondary, a);
            var stroke = new Stroke(1.4f);
            // Front document rect
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 2.2f * s, cy - 2.2f * s, 7.6f * s, 7.6f * s), 1.6f * s), fg, stroke);
            // Back document L-edge
            dc.DrawLine(new Point(cx - 5.2f * s, cy + 1.8f * s), new Point(cx - 5.2f * s, cy - 5.2f * s), fg, stroke);
            dc.DrawLine(new Point(cx - 5.2f * s, cy - 5.2f * s), new Point(cx + 1.8f * s, cy - 5.2f * s), fg, stroke);
        }

        // Checkmark icon (fades & pops in with Success color)
        if (p > 0.01f)
        {
            float s = 0.72f + 0.28f * p;
            Color ok = ArcSpecialAiParts.WithAlpha(tokens.Success, p);
            var stroke = new Stroke(1.8f);
            dc.DrawLine(new Point(cx - 4.4f * s, cy + 0.4f * s), new Point(cx - 1.2f * s, cy + 3.6f * s), ok, stroke);
            dc.DrawLine(new Point(cx - 1.2f * s, cy + 3.6f * s), new Point(cx + 4.8f * s, cy - 3.2f * s), ok, stroke);
        }
    }
}

/// <summary>
/// Retained zero-DOM-rebuild key status line renderer under step 2
/// (1:1 port of official <c>TKCode.Arc.InstallSnippetKeyStatus</c>):
/// draws the 14 px glyph (Info / animated spinner / CircleCheck in Success / CircleAlert in Danger)
/// and crossfading 12 px status text over 160 ms.
/// </summary>
internal sealed class InstallSnippetKeyStatusEngine
{
    private InstallSnippetKeyState _state = InstallSnippetKeyState.Idle;
    private string _text = string.Empty;
    private string? _leavingText;
    private double _fade = 1.0;
    private bool _fading;
    private double _spinAngle;

    private TextEngine? _engine;
    private TextLayout? _layout;
    private string? _cachedText;
    private uint _cachedColor;
    private float _cachedRoom = float.NaN;

    public InstallSnippetKeyState State => _state;
    public string ShownText => _text;
    public double FadeProgress => _fade;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full) return false;
        return _fading || _state == InstallSnippetKeyState.Generating;
    }

    public bool Show(string text, InstallSnippetKeyState state, ArcMotionLevel level, bool animate)
    {
        if (string.Equals(_text, text, StringComparison.Ordinal) && _state == state)
        {
            return false;
        }
        if (animate && level == ArcMotionLevel.Full && _text.Length > 0)
        {
            _leavingText = _text;
            _fade = 0.0;
            _fading = true;
        }
        else
        {
            _leavingText = null;
            _fade = 1.0;
            _fading = false;
        }
        _text = text;
        _state = state;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (_fading)
        {
            if (level != ArcMotionLevel.Full)
            {
                _fade = 1.0;
                _leavingText = null;
                _fading = false;
            }
            else
            {
                _fade = Math.Min(1.0, _fade + dt / InstallSnippetToken.ContentSwapSeconds);
                if (_fade >= 1.0)
                {
                    _fade = 1.0;
                    _leavingText = null;
                    _fading = false;
                }
            }
            changed = true;
        }

        if (_state == InstallSnippetKeyState.Generating && level == ArcMotionLevel.Full)
        {
            _spinAngle = (_spinAngle + dt * Math.PI * 2.2) % (Math.PI * 2.0);
            changed = true;
        }

        return changed;
    }

    public void Snap()
    {
        _leavingText = null;
        _fade = 1.0;
        _fading = false;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        float h = bounds.Height;
        float glyphSize = InstallSnippetToken.StatusGlyphSize;
        float cx = glyphSize * 0.5f;
        float cy = h * 0.5f;

        Color glyphColor = _state switch
        {
            InstallSnippetKeyState.Ready => tokens.Success,
            InstallSnippetKeyState.Failed => tokens.Danger,
            InstallSnippetKeyState.Generating => tokens.Accent,
            _ => tokens.TextMuted,
        };

        // Draw status glyph
        if (_state == InstallSnippetKeyState.Generating)
        {
            float r = 5.2f;
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, ArcSpecialAiParts.WithAlpha(tokens.BorderStrong, 0.45f), new Stroke(1.5f));
            DrawArc(dc, cx, cy, r, (float)_spinAngle, MathF.PI * 1.35f, glyphColor, 1.6f);
        }
        else if (_state == InstallSnippetKeyState.Ready)
        {
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, 5.8f, glyphColor, new Stroke(1.35f));
            var st = new Stroke(1.5f);
            dc.DrawLine(new Point(cx - 2.6f, cy + 0.1f), new Point(cx - 0.6f, cy + 2.1f), glyphColor, st);
            dc.DrawLine(new Point(cx - 0.6f, cy + 2.1f), new Point(cx + 2.9f, cy - 1.9f), glyphColor, st);
        }
        else if (_state == InstallSnippetKeyState.Failed)
        {
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, 5.8f, glyphColor, new Stroke(1.35f));
            var st = new Stroke(1.5f);
            dc.DrawLine(new Point(cx, cy - 2.8f), new Point(cx, cy + 0.4f), glyphColor, st);
            ArcSpecialAiParts.DrawCircle(dc, cx, cy + 2.6f, 0.9f, glyphColor);
        }
        else
        {
            // Info circle
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, 5.8f, glyphColor, new Stroke(1.3f));
            ArcSpecialAiParts.DrawCircle(dc, cx, cy - 2.3f, 0.85f, glyphColor);
            dc.DrawLine(new Point(cx, cy - 0.4f), new Point(cx, cy + 2.9f), glyphColor, new Stroke(1.4f));
        }

        if (textEngine is null) return;

        float textX = glyphSize + InstallSnippetToken.StatusGap;
        float room = MathF.Max(1f, bounds.Width - textX);
        Color baseTextColor = _state == InstallSnippetKeyState.Failed ? tokens.Danger : tokens.TextMuted;

        if (_leavingText is not null && _fade < 0.999)
        {
            float outA = (float)(1.0 - InstallSnippetToken.StandardEase(_fade * 1.6));
            if (outA > 0.01f)
            {
                var outLayout = CreateStatusLayout(textEngine, _leavingText, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, outA), room);
                outLayout.Paint(dc, new Point(textX, (h - outLayout.Height) * 0.5f));
            }
        }

        float inA = _fading ? (float)InstallSnippetToken.StandardEase(_fade) : 1f;
        if (inA > 0.01f && _text.Length > 0)
        {
            Color col = ArcSpecialAiParts.WithAlpha(baseTextColor, inA);
            var layout = _fading
                ? CreateStatusLayout(textEngine, _text, col, room)
                : GetCachedStatusLayout(textEngine, _text, col, room);
            layout.Paint(dc, new Point(textX, (h - layout.Height) * .5f + 2 * (1 - inA)));
        }
    }

    private TextLayout GetCachedStatusLayout(TextEngine engine, string text, Color color, float room)
    {
        uint stamp = InstallSnippetToken.PackRgba(color);
        if (ReferenceEquals(_engine, engine)
            && _layout is not null
            && string.Equals(_cachedText, text, StringComparison.Ordinal)
            && _cachedColor == stamp
            && MathF.Abs(_cachedRoom - room) < 0.5f)
        {
            return _layout;
        }
        _layout = CreateStatusLayout(engine, text, color, room);
        _engine = engine;
        _cachedText = text;
        _cachedColor = stamp;
        _cachedRoom = room;
        return _layout;
    }

    private static TextLayout CreateStatusLayout(TextEngine engine, string text, Color color, float room)
    {
        var style = new TextStyle
        {
            FontFamilies = InstallSnippetToken.UiFonts,
            FontSize = InstallSnippetToken.StatusFontSize,
            FontWeight = FontWeight.Normal,
            Color = color,
        };
        return engine.CreateLayout(
            text,
            new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = "\u2026", WhiteSpace = WhiteSpace.NoWrap },
            room);
    }

    private static void DrawArc(DrawingContext dc, float cx, float cy, float radius, float startRad, float sweepRad, Color color, float width)
    {
        const int segments = 14;
        var stroke = new Stroke(width);
        float prevX = cx + MathF.Cos(startRad) * radius;
        float prevY = cy + MathF.Sin(startRad) * radius;
        for (int i = 1; i <= segments; i++)
        {
            float a = startRad + sweepRad * (i / (float)segments);
            float x = cx + MathF.Cos(a) * radius;
            float y = cy + MathF.Sin(a) * radius;
            dc.DrawLine(new Point(prevX, prevY), new Point(x, y), color, stroke);
            prevX = x;
            prevY = y;
        }
    }
}

/// <summary>
/// Retained zero-DOM-rebuild crossfading label (optionally with a leading Terminal or FileCode glyph)
/// for step descriptions and code-block file headers (160 ms crossfade under <c>Full</c> motion).
/// </summary>
internal sealed class InstallSnippetTextSwapEngine
{
    private string _text = string.Empty;
    private string? _leaving;
    private bool _hasFileIcon;
    private bool _isCommand;
    private bool _isMono;
    private float _fontSize = InstallSnippetToken.StepDescriptionFontSize;
    private double _fade = 1.0;
    private bool _fading;

    private TextEngine? _engine;
    private TextLayout? _layout;
    private string? _cachedText;
    private uint _cachedColor;
    private float _cachedRoom = float.NaN;

    public string Text => _text;
    public bool IsCommand => _isCommand;
    public bool IsAnimating => _fading;
    public int PaintCount { get; private set; }

    public InstallSnippetTextSwapEngine(bool isMono, float fontSize, bool hasFileIcon)
    {
        _isMono = isMono;
        _fontSize = fontSize;
        _hasFileIcon = hasFileIcon;
    }

    public bool Show(string text, bool isCommand, ArcMotionLevel level, bool animate)
    {
        if (string.Equals(_text, text, StringComparison.Ordinal) && _isCommand == isCommand)
        {
            return false;
        }
        if (animate && level == ArcMotionLevel.Full && _text.Length > 0)
        {
            _leaving = _text;
            _fade = 0.0;
            _fading = true;
        }
        else
        {
            _leaving = null;
            _fade = 1.0;
            _fading = false;
        }
        _text = text;
        _isCommand = isCommand;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_fading) return false;
        if (level != ArcMotionLevel.Full)
        {
            _fade = 1.0;
            _leaving = null;
            _fading = false;
            return true;
        }
        _fade = Math.Min(1.0, _fade + dt / InstallSnippetToken.ContentSwapSeconds);
        if (_fade >= 1.0)
        {
            _fade = 1.0;
            _leaving = null;
            _fading = false;
        }
        return true;
    }

    public void Snap()
    {
        _leaving = null;
        _fade = 1.0;
        _fading = false;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        float h = bounds.Height;
        float textX = 0f;

        if (_hasFileIcon)
        {
            float cy = h * 0.5f;
            Color iconColor = tokens.TextSecondary;
            var stroke = new Stroke(1.35f);
            if (_isCommand)
            {
                // Terminal chevron >_
                dc.DrawLine(new Point(2f, cy - 3.2f), new Point(5.6f, cy), iconColor, stroke);
                dc.DrawLine(new Point(5.6f, cy), new Point(2f, cy + 3.2f), iconColor, stroke);
                dc.DrawLine(new Point(7.2f, cy + 3.2f), new Point(12.2f, cy + 3.2f), iconColor, stroke);
            }
            else
            {
                // File document outline
                dc.StrokeRoundRect(new RoundRect(new Rect(2.2f, cy - 5.6f, 9.6f, 11.2f), 1.6f), iconColor, stroke);
                dc.DrawLine(new Point(4.6f, cy - 1.5f), new Point(9.4f, cy - 1.5f), iconColor, new Stroke(1.1f));
                dc.DrawLine(new Point(4.6f, cy + 1.8f), new Point(8.2f, cy + 1.8f), iconColor, new Stroke(1.1f));
            }
            textX = 18f;
        }

        if (textEngine is null) return;
        float room = MathF.Max(1f, bounds.Width - textX);
        Color baseColor = tokens.TextSecondary;

        if (_leaving is not null && _fade < 0.999)
        {
            float outA = (float)(1.0 - InstallSnippetToken.StandardEase(_fade * 1.6));
            if (outA > 0.01f)
            {
                var outLayout = CreateLayout(textEngine, _leaving, ArcSpecialAiParts.WithAlpha(baseColor, outA), room);
                outLayout.Paint(dc, new Point(textX, (h - outLayout.Height) * 0.5f));
            }
        }

        float inA = _fading ? (float)InstallSnippetToken.StandardEase(_fade) : 1f;
        if (inA > 0.01f && _text.Length > 0)
        {
            Color col = ArcSpecialAiParts.WithAlpha(baseColor, inA);
            var layout = _fading
                ? CreateLayout(textEngine, _text, col, room)
                : GetCachedLayout(textEngine, _text, col, room);
            layout.Paint(dc, new Point(textX, (h - layout.Height) * .5f + 2 * (1 - inA)));
        }
    }

    private TextLayout GetCachedLayout(TextEngine engine, string text, Color color, float room)
    {
        uint stamp = InstallSnippetToken.PackRgba(color);
        if (ReferenceEquals(_engine, engine)
            && _layout is not null
            && string.Equals(_cachedText, text, StringComparison.Ordinal)
            && _cachedColor == stamp
            && MathF.Abs(_cachedRoom - room) < 0.5f)
        {
            return _layout;
        }
        _layout = CreateLayout(engine, text, color, room);
        _engine = engine;
        _cachedText = text;
        _cachedColor = stamp;
        _cachedRoom = room;
        return _layout;
    }

    private TextLayout CreateLayout(TextEngine engine, string text, Color color, float room)
    {
        var style = new TextStyle
        {
            FontFamilies = _isMono ? InstallSnippetToken.MonoFonts : InstallSnippetToken.UiFonts,
            FontSize = _fontSize,
            FontWeight = FontWeight.Normal,
            Color = color,
        };
        return engine.CreateLayout(
            text,
            new ParagraphStyle { TextStyle = style, MaxLines = 1, Ellipsis = "\u2026", WhiteSpace = WhiteSpace.NoWrap },
            room);
    }
}
