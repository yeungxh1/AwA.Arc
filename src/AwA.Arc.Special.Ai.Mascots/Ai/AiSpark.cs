using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// An animated Arc AI spark mark: four tapered primary rays and four lighter diagonal rays (dots under 18 px) around a
/// soft core with OKLCH radial/conic luminescence and writing satellite sparks (40 px and up). Ported 1:1 from official
/// <c>TKCode.Arc.AiSpark</c> onto a single retained <see cref="DrawingSurface"/> driven by <see cref="UIClock"/> →
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// <para>
/// Each status is its own motion: a 6.4 s breath &amp; diagonal twinkle at rest, a 1.9 s ripple spin while thinking, a
/// 1.04 s lub-dub heartbeat with orbiting particles while writing, a gather &amp; monotonic spin glide home when done,
/// and a decaying shake with OKLab danger tone easing on error. Leave <see cref="Status"/> unset (<see langword="null"/>)
/// for self-play through idle, thinking, writing, and done.
/// </para>
/// </summary>
public sealed partial class AiSpark : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_borderStroke = new(1f);

    private Ref<Element>? _rootRef;
    private Ref<Element>? _surfaceRef;
    private AiSparkMark? _mark;
    private AiSparkLabelEngine? _labelEngine;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _hovered;
    private bool _pressed;
    private int _paintVersion;
    private int _layoutVersion;
    private int _buildCount;
    private ArcDesignTokens? _tokens;
    private ArcMotionLevel _effectiveMotionLevel = ArcMotionLevel.Full;

    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action? _tickDelegate;

    public AiSpark()
    {
    }

    private AiSparkMark EnsureMark()
    {
        if (_mark is null)
        {
            _mark = new AiSparkMark();
            _mark.EffectiveStatusChanged += OnMarkStatusChanged;
        }
        return _mark;
    }

    private AiSparkLabelEngine EnsureLabelEngine() => _labelEngine ??= new AiSparkLabelEngine();

    private ArcDesignTokens EffectiveTokens => _tokens ??= ArcThemeManager.PeekTokens();

    protected override bool PropsEqual(Component other) => other is AiSpark o
        && Status == o.Status
        && EqualityComparer<float>.Default.Equals(Size, o.Size)
        && Tone == o.Tone
        && MarkColor == o.MarkColor
        && InheritColor == o.InheritColor
        && Variant == o.Variant
        && string.Equals(Label, o.Label, StringComparison.Ordinal)
        && ReferenceEquals(_labelsOverride, o._labelsOverride)
        && EqualityComparer<double>.Default.Equals(Speed, o.Speed)
        && Twinkle == o.Twinkle
        && IsPaused == o.IsPaused
        && Luminescence == o.Luminescence
        && Announce == o.Announce
        && string.Equals(AccessibleName, o.AccessibleName, StringComparison.Ordinal)
        && MotionLevelOverride == o.MotionLevelOverride
        && OnStatusChanged == o.OnStatusChanged
        && OnClick == o.OnClick
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (AiSpark)other;
        Status = o.Status;
        Size = o.Size;
        Tone = o.Tone;
        MarkColor = o.MarkColor;
        InheritColor = o.InheritColor;
        Variant = o.Variant;
        Label = o.Label;
        _labelsOverride = o._labelsOverride;
        Speed = o.Speed;
        Twinkle = o.Twinkle;
        IsPaused = o.IsPaused;
        Luminescence = o.Luminescence;
        Announce = o.Announce;
        AccessibleName = o.AccessibleName;
        MotionLevelOverride = o.MotionLevelOverride;
        OnStatusChanged = o.OnStatusChanged;
        OnClick = o.OnClick;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    /// <summary>What the AI is doing. Leave <see langword="null"/> for self-play (idle → thinking → writing → done).</summary>
    public AiSparkStatus? Status { get; set; }

    /// <summary>
    /// Mark side (or avatar tile side) in px. <see cref="float.NaN"/> (default) resolves to 24 px for Mark, 32 px for
    /// Avatar, 16 px for Pill/Button, and 14 px for Inline.
    /// </summary>
    public float Size { get; set; } = float.NaN;

    /// <summary>The semantic color of the mark; diagonals and core use a lighter OKLab mix toward the surface.</summary>
    public AiSparkTone Tone { get; set; } = AiSparkTone.Accent;

    /// <summary>Explicit color override for the mark, taking precedence over <see cref="Tone"/>.</summary>
    public Color? MarkColor { get; set; }

    /// <summary>Optional inherited foreground color used when <see cref="Tone"/> is <see cref="AiSparkTone.Inherit"/>.</summary>
    public Color? InheritColor { get; set; }

    /// <summary>Presentation variant: <see cref="AiSparkVariant.Mark"/>, <see cref="AiSparkVariant.Pill"/>, <see cref="AiSparkVariant.Avatar"/>, <see cref="AiSparkVariant.Button"/>, or <see cref="AiSparkVariant.Inline"/>.</summary>
    public AiSparkVariant Variant { get; set; } = AiSparkVariant.Mark;

    /// <summary>Explicit label override for Pill, Button, and Inline variants ("Reading 12 files").</summary>
    public string? Label { get; set; }

    /// <summary>Customizable status labels and spoken accessible phrases.</summary>
    private AiSparkLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AiSparkLabels Labels
    {
        get => _labelsOverride ?? AiSparkLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private AiSparkLabels EffectiveLabels =>
        _labelsOverride ?? AiSparkLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Speed multiplier applied to every loop and spin (1.0 is the designed pace).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Slow breathing twinkle while idle. Turn off for a completely still idle mark.</summary>
    public bool Twinkle { get; set; } = true;

    /// <summary>Freezes the animation in place; resuming continues from the exact same phase.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Enables soft OKLCH radial &amp; conic luminescence behind the rays (default true).</summary>
    public bool Luminescence { get; set; } = true;

    /// <summary>Announces status changes as a polite live region when <see cref="Status"/> is explicitly set.</summary>
    public bool Announce { get; set; } = true;

    /// <summary>Accessible name override; null uses the label (in labelled variants) or the status phrase.</summary>
    public string? AccessibleName { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to active <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked whenever <see cref="EffectiveStatus"/> changes (explicitly, via self-play, or via click cycling).</summary>
    public Action<AiSparkStatus>? OnStatusChanged { get; set; }

    /// <summary>Invoked when the spark is clicked or activated via keyboard (Space/Enter in <see cref="AiSparkVariant.Button"/>).</summary>
    public Action? OnClick { get; set; }

    /// <summary>Invoked on mount with this component instance.</summary>
    public Action<AiSpark>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The status currently displayed: <see cref="Status"/> or the active self-play step.</summary>
    public AiSparkStatus EffectiveStatus => _mark is not null ? _mark.EffectiveStatus : (Status ?? AiSparkStatus.Idle);

    /// <summary>The underlying vector mark engine (pose, spring blend, spin glide, colors, particles).</summary>
    public AiSparkMark Mark => EnsureMark();

    /// <summary>Resolved mark (or avatar tile) size in px for the active <see cref="Variant"/> and <see cref="Size"/>.</summary>
    public float ResolvedSize => float.IsNaN(Size) || Size <= 0f
        ? Variant switch
        {
            AiSparkVariant.Avatar => AiSparkTokens.AvatarDefaultSize,
            AiSparkVariant.Pill => AiSparkTokens.PillDefaultSize,
            AiSparkVariant.Button => AiSparkTokens.ButtonDefaultSize,
            AiSparkVariant.Inline => AiSparkTokens.InlineDefaultSize,
            _ => AiSparkTokens.MarkDefaultSize,
        }
        : Size;

    /// <summary>The label text shown by Pill, Button, and Inline variants.</summary>
    public string LabelText => string.IsNullOrEmpty(Label)
        ? EffectiveLabels.LabelFor(EffectiveStatus)
        : Label;

    /// <summary>The accessible name: <see cref="AccessibleName"/>, the visible label, or the spoken status phrase.</summary>
    public string SpokenName
    {
        get
        {
            if (!string.IsNullOrEmpty(AccessibleName))
            {
                return AccessibleName;
            }
            return HasLabel
                ? LabelText
                : EffectiveLabels.PhraseFor(EffectiveStatus);
        }
    }

    /// <summary>True when the internal <see cref="UIClock"/> animation timer is currently scheduled.</summary>
    public bool IsLoopActive => _timer is not null;

    /// <summary>Number of times <see cref="Build"/> has executed (stays constant across animation frames).</summary>
    public int BuildCount => _buildCount;

    /// <summary>Whether the label is currently in its busy shimmer state.</summary>
    public bool IsLabelShimmering => HasLabel && (_labelEngine?.IsShimmering ?? false);

    /// <summary>Whether the label is currently crossfading between two status strings.</summary>
    public bool IsLabelCrossfading => HasLabel && (_labelEngine?.IsCrossfading ?? false);

    private bool HasLabel => Variant is AiSparkVariant.Pill or AiSparkVariant.Button or AiSparkVariant.Inline;
    private bool IsBusy => EffectiveStatus is AiSparkStatus.Thinking or AiSparkStatus.Writing;

    /// <summary>Advances the spark simulation deterministically by <paramref name="seconds"/> without rebuilding the DOM.</summary>
    public bool Advance(double seconds)
    {
        bool markNeeds = EnsureMark().Advance(seconds);
        bool labelNeeds = false;
        bool layoutChanged = false;
        if (HasLabel && _labelEngine is { } le)
        {
            layoutChanged = le.Advance(seconds);
            labelNeeds = le.NeedsFrames();
        }
        if (layoutChanged)
        {
            InvalidateSurfaceLayout();
        }
        else
        {
            InvalidateSurfacePaint();
        }
        return !IsPaused && (markNeeds || labelNeeds);
    }

    protected override void OnMount()
    {
        _tokens = ArcThemeManager.PeekTokens();
        _effectiveMotionLevel = ResolveMotionLevel();
        EnsureMark().SetMounted(true, _effectiveMotionLevel);
        SyncEngines(_tokens, _effectiveMotionLevel);
        SyncLiveAttributes();
        UpdateLoop();
        InvalidateSurfacePaint();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _mark?.SetMounted(false, ArcMotionLevel.Off);
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? AiSparkLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        ArcDesignTokens tokens = ArcThemeManager.Tokens;
        ArcMotionLevel motionLevel = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        _tokens = tokens;
        _effectiveMotionLevel = motionLevel;

        bool labelLayoutChanged = SyncEngines(tokens, motionLevel);
        _paintVersion++;
        if (labelLayoutChanged)
        {
            _layoutVersion++;
        }

        if (IsMounted)
        {
            UpdateLoop();
            SyncLiveAttributes();
        }

        _measureDelegate ??= MeasureSurface;
        _paintDelegate ??= PaintSurface;
        _rootRef ??= new Ref<Element>();
        _surfaceRef ??= new Ref<Element>();

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = false,
            PaintVersion = _paintVersion,
            LayoutVersion = _layoutVersion,
            Class = "block shrink-0 pointer-events-none",
        };
        surface.Attributes["data-slot"] = "arc-ai-spark-mark";

        bool isButton = Variant == AiSparkVariant.Button;
        bool isInteractive = isButton || OnClick is not null || OnStatusChanged is not null || Status is null;

        var root = new Div
        {
            Ref = _rootRef,
            Children = [surface],
        };

        if (isInteractive)
        {
            root.OnClick = _ => HandleActivate();
            root.OnPointerEnter = _ =>
            {
                _hovered = true;
                EnsureMark().HoverBoost = 1.0;
                InvalidateSurfacePaint();
            };
            root.OnPointerLeave = _ =>
            {
                _hovered = false;
                _pressed = false;
                EnsureMark().HoverBoost = 0.0;
                InvalidateSurfacePaint();
            };
            root.OnPointerDown = _ =>
            {
                _pressed = true;
                InvalidateSurfacePaint();
            };
            root.OnPointerUp = _ =>
            {
                _pressed = false;
                InvalidateSurfacePaint();
            };
        }

        if (isButton)
        {
            root.Role = Role.Button;
            root.TabIndex = 0;
            root.OnKeyDown = e =>
            {
                if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                {
                    e.PreventDefault();
                    HandleActivate();
                }
            };
        }
        else
        {
            bool speaks = Announce && Status is not null;
            root.Role = speaks ? Role.Status : Role.Image;
            if (speaks)
            {
                root.Attributes["aria-live"] = "polite";
            }
        }

        root.AriaLabel = SpokenName;
        root.Attributes["data-status"] = StatusKey(EffectiveStatus);
        root.Attributes["data-variant"] = VariantKey(Variant);
        root.Attributes["data-busy"] = IsBusy ? "true" : "false";

        string defaults = Variant switch
        {
            AiSparkVariant.Button => "inline-flex items-center justify-center rounded-pill cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            AiSparkVariant.Pill => isInteractive
                ? "inline-flex items-center justify-center rounded-pill cursor-pointer select-none"
                : "inline-flex items-center justify-center rounded-pill select-none",
            AiSparkVariant.Avatar => isInteractive
                ? "inline-flex items-center justify-center rounded-pill cursor-pointer select-none"
                : "inline-flex items-center justify-center rounded-pill select-none",
            AiSparkVariant.Inline => "inline-flex items-center align-middle select-none",
            _ => isInteractive
                ? "inline-flex items-center justify-center cursor-pointer select-none"
                : "inline-flex items-center justify-center select-none",
        };

        return ArcSpecialAiParts.Style(root, "arc-ai-spark", defaults, Class, Rest);
    }

    private bool SyncEngines(ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        float side = ResolvedSize;
        EnsureMark().Configure(
            requestedStatus: Status,
            tone: Tone,
            overrideColor: MarkColor,
            inheritColor: InheritColor,
            speed: Speed,
            twinkle: Twinkle,
            isPaused: IsPaused,
            isTile: Variant == AiSparkVariant.Avatar,
            luminescence: Luminescence,
            renderedSide: side,
            tokens: tokens,
            motionLevel: motionLevel);

        if (HasLabel)
        {
            return EnsureLabelEngine().Configure(LabelText, IsBusy, motionLevel, IsMounted);
        }
        return false;
    }

    private void OnMarkStatusChanged(AiSparkStatus status)
    {
        if (HasLabel)
        {
            bool changed = EnsureLabelEngine().Configure(LabelText, IsBusy, _effectiveMotionLevel, IsMounted);
            if (changed)
            {
                InvalidateSurfaceLayout();
            }
        }
        SyncLiveAttributes();
        UpdateLoop();
        OnStatusChanged?.Invoke(status);
    }

    private void HandleActivate()
    {
        if (Status is null)
        {
            EnsureMark().CycleSampleStatus();
            UpdateLoop();
            InvalidateSurfacePaint();
        }
        OnClick?.Invoke();
    }

    private void SyncLiveAttributes()
    {
        if (_rootRef?.Current is not { } el)
        {
            return;
        }
        el.SetAttributeOverride("data-status", StatusKey(EffectiveStatus));
        el.SetAttributeOverride("data-busy", IsBusy ? "true" : "false");
        el.SetAttributeOverride("aria-label", SpokenName);
    }

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        float markSize = ResolvedSize;
        var tokens = EffectiveTokens;
        AiSparkTokens st = AiSparkTokens.For(tokens.IsDark);

        if (!HasLabel)
        {
            return new Size(markSize, markSize);
        }

        float fontSize = ResolveLabelFontSize();
        float labelW = EnsureLabelEngine().MeasureWidth(ctx.TextEngine, fontSize);

        return Variant switch
        {
            AiSparkVariant.Pill => new Size(
                st.PillPadLeft + markSize + (labelW > 0f ? st.PillGap + labelW : 0f) + st.PillPadRight,
                MathF.Max(st.PillHeight, markSize + 8f)),
            AiSparkVariant.Button => new Size(
                st.ButtonPadLeft + markSize + (labelW > 0f ? st.ButtonGap + labelW : 0f) + st.ButtonPadRight,
                MathF.Max(st.ButtonHeight, markSize + 10f)),
            AiSparkVariant.Inline => new Size(
                markSize + (labelW > 0f ? st.InlineGap + labelW : 0f),
                MathF.Max(markSize, fontSize + 4f)),
            _ => new Size(markSize, markSize),
        };
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        DrawingContext dc = ctx.DrawingContext;
        Rect box = ctx.ContentBox;
        if (box.Width <= 0f || box.Height <= 0f)
        {
            return;
        }

        var tokens = EffectiveTokens;
        var mark = EnsureMark();

        // Support Tone == Inherit from computed CSS color when InheritColor isn't explicitly set.
        if (Tone == AiSparkTone.Inherit && !InheritColor.HasValue && !MarkColor.HasValue)
        {
            Color styleColor = ctx.Style.Color.Value;
            if (styleColor.A > 0f && !styleColor.Equals(mark.RayColor) && mark.ErrorMix <= 0.001)
            {
                mark.ApplyTheme(tokens, styleColor);
            }
        }

        float markSize = ResolvedSize;
        AiSparkTokens st = AiSparkTokens.For(tokens.IsDark);

        if (!HasLabel)
        {
            mark.UpdateRenderedSide(MathF.Min(box.Width, box.Height));
            mark.Paint(dc, box);
            return;
        }

        // Capsule chrome for Pill & Button variants
        float padLeft;
        float padRight;
        float gap;
        if (Variant == AiSparkVariant.Pill)
        {
            padLeft = st.PillPadLeft;
            padRight = st.PillPadRight;
            gap = st.PillGap;
            float radius = MathF.Min(st.PillCornerRadius, box.Height * 0.5f);
            var rr = new RoundRect(box, radius);
            dc.FillRoundRect(in rr, tokens.Surface);
            var strokeRect = new RoundRect(box.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));
            dc.StrokeRoundRect(in strokeRect, tokens.Border, s_borderStroke);
        }
        else if (Variant == AiSparkVariant.Button)
        {
            padLeft = st.ButtonPadLeft;
            padRight = st.ButtonPadRight;
            gap = st.ButtonGap;
            float radius = MathF.Min(st.ButtonCornerRadius, box.Height * 0.5f);
            var rr = new RoundRect(box, radius);
            Color bg = _pressed
                ? Oklch.MixOklab(tokens.SurfaceMuted, mark.RayColor, tokens.IsDark ? 0.14 : 0.09)
                : _hovered
                    ? Oklch.MixOklab(tokens.Surface, tokens.SurfaceMuted, 0.72)
                    : tokens.Surface;
            Color border = _hovered || IsBusy
                ? Oklch.MixOklab(tokens.Border, mark.RayColor, tokens.IsDark ? 0.36 : 0.28)
                : tokens.Border;
            dc.FillRoundRect(in rr, bg);
            var strokeRect = new RoundRect(box.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));
            dc.StrokeRoundRect(in strokeRect, border, s_borderStroke);
        }
        else
        {
            // Inline: frameless
            padLeft = 0f;
            padRight = 0f;
            gap = st.InlineGap;
        }

        // Draw spark mark vertically centered
        float markX = box.X + padLeft;
        float markY = box.Y + (box.Height - markSize) * 0.5f;
        var markBox = new Rect(markX, markY, markSize, markSize);
        mark.UpdateRenderedSide(markSize);
        mark.Paint(dc, markBox);

        // Draw smooth crossfading / shimmering status label
        float labelX = markX + markSize + gap;
        float labelW = MathF.Max(0f, box.Right - padRight - labelX);
        if (labelW > 0.5f)
        {
            float fontSize = ResolveLabelFontSize();
            var labelRect = new Rect(labelX, box.Y, labelW, box.Height);
            Color textColor = Variant == AiSparkVariant.Button
                ? tokens.Foreground
                : tokens.TextSecondary;
            Color highlightColor = tokens.Foreground;
            EnsureLabelEngine().Paint(dc, ctx.TextEngine, labelRect, fontSize, textColor, tokens.TextMuted, highlightColor);
        }
    }

    private float ResolveLabelFontSize()
    {
        var tokens = EffectiveTokens;
        float baseXs = (float)(tokens.TypeXS > 0.0 ? tokens.TypeXS : 12.0);
        return Variant switch
        {
            AiSparkVariant.Button => (float)(tokens.TypeSM > 0.0 ? tokens.TypeSM : 13.0),
            AiSparkVariant.Inline => MathF.Max(11f, ResolvedSize * 0.86f),
            _ => baseXs,
        };
    }

    private ArcMotionLevel ResolveMotionLevel() => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private bool NeedsFrames() =>
        !IsPaused && ((_mark?.NeedsFrames() ?? false) || (HasLabel && (_labelEngine?.NeedsFrames() ?? false)));

    private void UpdateLoop()
    {
        if (IsMounted && NeedsFrames())
        {
            StartLoop();
        }
        else
        {
            StopLoop();
        }
    }

    private void StartLoop()
    {
        if (_timer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        _tickDelegate ??= OnTick;
        _timer = clock.Schedule(s_frameInterval, _tickDelegate);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || IsPaused || Root?.Clock is not { } clock)
        {
            return;
        }
        if (!DemoViewport.Enabled && _rootRef is not null && AiVisibleTimer.WaitIfHidden(_rootRef, _tickDelegate ??= OnTick, out _timer))
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && _rootRef is { } view &&
            (_viewport ??= new(view, UpdateLoop)).WaitIfHidden(Root))
            return;

        TimeSpan now = clock.Now;
        double dt = _hasClock ? (now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastClock = now;
        _hasClock = true;
        if (dt <= 0.0)
        {
            dt = s_frameInterval.TotalSeconds;
        }

        bool keepRunning = Advance(dt);
        if (keepRunning && IsMounted && !IsPaused)
        {
            _tickDelegate ??= OnTick;
            _timer = clock.Schedule(s_frameInterval, _tickDelegate);
        }
    }

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef?.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateSurfaceLayout()
    {
        (_surfaceRef?.Current as DrawingSurfaceElement)?.InvalidateLayout();
    }

    private static string StatusKey(AiSparkStatus s) => s switch
    {
        AiSparkStatus.Thinking => "thinking",
        AiSparkStatus.Writing => "writing",
        AiSparkStatus.Done => "done",
        AiSparkStatus.Error => "error",
        _ => "idle",
    };

    private static string VariantKey(AiSparkVariant v) => v switch
    {
        AiSparkVariant.Pill => "pill",
        AiSparkVariant.Avatar => "avatar",
        AiSparkVariant.Button => "button",
        AiSparkVariant.Inline => "inline",
        _ => "mark",
    };
}
