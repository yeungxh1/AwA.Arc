using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A floating ghost mascot that shows what an assistant is doing (1:1 port of official <c>TKCode.Arc</c>'s
/// <c>GhostMascot</c>): a soft sheet whose two-wave hem ripples while it hovers, a quiet form shade clipped to the sheet,
/// two expressive eyes on a critically damped spring, pointer follow, playful tap bounce, and per-status poses
/// (Idle, Listening, Thinking, Writing, Done, Error, Sleeping). Every status change blends from the pose on screen over
/// 400ms on a velocity-preserving cubic Hermite. Rendered on a retained <see cref="DrawingSurface"/> driven by
/// <see cref="UIClock"/> -> <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class GhostMascot : Component
{
    private static readonly string[] s_statusDisplayNames =
    [
        "Idle",
        "Listening",
        "Thinking",
        "Writing",
        "Done",
        "Error",
        "Sleeping",
    ];

    private static readonly string[] s_statusDataValues =
    [
        "idle",
        "listening",
        "thinking",
        "writing",
        "done",
        "error",
        "sleeping",
    ];

    private Ref<Element>? _rootRef;
    private Ref<Element>? _surfaceRef;
    private State<string>? _labelText;
    private Func<string?>? _labelReader;

    private GhostMascotStatus? _status;
    private float _size = 96f;
    private GhostMascotTone _tone = GhostMascotTone.Accent;
    private Color? _sheetColor;
    private Color? _eyeColorOverride;
    private Color? _markColorOverride;
    private Color? _shadeColorOverride;
    private Color? _groundColorOverride;
    private bool _showGround = true;
    private bool _showStatusLabel = true;
    private bool _isPaused;
    private string _assistantName = "Assistant";
    private string? _accessibleName;
    private bool _announce;
    private GhostMascotLabels? _labels;
    private GhostMascotLabels EffectiveLabels =>
        _labels ?? GhostMascotLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ArcMotionLevel? _motionLevelOverride;

    private ArcDesignTokens? _lastTokens;
    private float _lastAppliedStyleSize = float.NaN;
    private int _paintVersion;
    private int _buildCount;

    private Action<DrawingSurfacePaintContext>? _paintDelegate;

    public GhostMascot()
    {
    }

    protected override bool PropsEqual(Component other) => other is GhostMascot o
        && _status == o._status
        && _size == o._size
        && _tone == o._tone
        && _sheetColor == o._sheetColor
        && _eyeColorOverride == o._eyeColorOverride
        && _markColorOverride == o._markColorOverride
        && _shadeColorOverride == o._shadeColorOverride
        && _groundColorOverride == o._groundColorOverride
        && _showGround == o._showGround
        && _showStatusLabel == o._showStatusLabel
        && _isPaused == o._isPaused
        && string.Equals(_assistantName, o._assistantName, StringComparison.Ordinal)
        && string.Equals(_accessibleName, o._accessibleName, StringComparison.Ordinal)
        && _announce == o._announce
        && ReferenceEquals(_labels, o._labels)
        && FollowPointer == o.FollowPointer
        && TapBounce == o.TapBounce
        && _motionLevelOverride == o._motionLevelOverride
        && OnStatusChanged == o.OnStatusChanged
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (GhostMascot)other;
        Status = o._status;
        Size = o._size;
        Tone = o._tone;
        SheetColor = o._sheetColor;
        EyeColor = o._eyeColorOverride;
        MarkColor = o._markColorOverride;
        ShadeColor = o._shadeColorOverride;
        GroundColor = o._groundColorOverride;
        ShowGround = o._showGround;
        ShowStatusLabel = o._showStatusLabel;
        IsPaused = o._isPaused;
        AssistantName = o._assistantName;
        AccessibleName = o._accessibleName;
        Announce = o._announce;
        if (!ReferenceEquals(_labels, o._labels))
        {
            _labels = o._labels;
            if (IsMounted) SyncDomAttributes();
        }
        FollowPointer = o.FollowPointer;
        TapBounce = o.TapBounce;
        MotionLevelOverride = o._motionLevelOverride;
        OnStatusChanged = o.OnStatusChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    /// <summary>
    /// Explicit status. Leave null to cycle through all states automatically (Idle -> Listening -> Thinking -> Writing ->
    /// Done -> Error); <see cref="OnStatusChanged"/> and <see cref="StatusChanged"/> report each step.
    /// </summary>
    public GhostMascotStatus? Status
    {
        get => _status;
        set
        {
            if (_status == value)
            {
                return;
            }
            _status = value;
            if (_motionReady)
            {
                OnRequestedStatusChanged(value);
            }
            else
            {
                _effectiveStatus = value ?? GhostMascotSamples.StatusAt(0);
                _poseStatus = _effectiveStatus;
            }
        }
    }

    /// <summary>
    /// Width and height in logical pixels (default 96), clamped to 8..1024 (non-finite or non-positive falls back to 96).
    /// Below 56 a compact drawing takes over: tighter framing, bigger eyes, heavier marks, and no ground shadow.
    /// </summary>
    public float Size
    {
        get => _size;
        set
        {
            float coerced = float.IsFinite(value) && value > 0f ? Math.Clamp(value, 8f, 1024f) : 96f;
            if (MathF.Abs(_size - coerced) < 1e-6f)
            {
                return;
            }
            _size = coerced;
            if (_drawingReady)
            {
                UpdateDrawingLayout();
                UpdateStrokes();
                SyncOutline();
                SyncDomAttributes();
                InvalidateSurface();
            }
        }
    }

    /// <summary>Color treatment for the sheet, eyes, and marks when <see cref="SheetColor"/> is unset.</summary>
    public GhostMascotTone Tone
    {
        get => _tone;
        set
        {
            if (_tone == value)
            {
                return;
            }
            _tone = value;
            if (_drawingReady)
            {
                UpdateColors(_lastTokens ?? ArcThemeManager.PeekTokens());
                InvalidateSurface();
            }
        }
    }

    /// <summary>Optional custom sheet fill color. Overrides <see cref="Tone"/>; eyes become a dark OKLab mix unless <see cref="EyeColor"/> is set.</summary>
    public Color? SheetColor
    {
        get => _sheetColor;
        set
        {
            if (_sheetColor == value)
            {
                return;
            }
            _sheetColor = value;
            if (_drawingReady)
            {
                UpdateColors(_lastTokens ?? ArcThemeManager.PeekTokens());
                InvalidateSurface();
            }
        }
    }

    /// <summary>Optional custom eye, happy-arc, and smile color.</summary>
    public Color? EyeColor
    {
        get => _eyeColorOverride;
        set
        {
            if (_eyeColorOverride == value)
            {
                return;
            }
            _eyeColorOverride = value;
            if (_drawingReady)
            {
                UpdateColors(_lastTokens ?? ArcThemeManager.PeekTokens());
                InvalidateSurface();
            }
        }
    }

    /// <summary>Optional custom mark color (thinking swirl, writing pen &amp; line, done sparkle, sleep Z marks).</summary>
    public Color? MarkColor
    {
        get => _markColorOverride;
        set
        {
            if (_markColorOverride == value)
            {
                return;
            }
            _markColorOverride = value;
            if (_drawingReady)
            {
                UpdateColors(_lastTokens ?? ArcThemeManager.PeekTokens());
                InvalidateSurface();
            }
        }
    }

    /// <summary>Optional custom form shade color clipped to the sheet.</summary>
    public Color? ShadeColor
    {
        get => _shadeColorOverride;
        set
        {
            if (_shadeColorOverride == value)
            {
                return;
            }
            _shadeColorOverride = value;
            if (_drawingReady)
            {
                UpdateColors(_lastTokens ?? ArcThemeManager.PeekTokens());
                InvalidateSurface();
            }
        }
    }

    /// <summary>Optional custom ground shadow color.</summary>
    public Color? GroundColor
    {
        get => _groundColorOverride;
        set
        {
            if (_groundColorOverride == value)
            {
                return;
            }
            _groundColorOverride = value;
            if (_drawingReady)
            {
                UpdateColors(_lastTokens ?? ArcThemeManager.PeekTokens());
                InvalidateSurface();
            }
        }
    }

    /// <summary>Shows the soft floating ground shadow below the ghost (56px and up).</summary>
    public bool ShowGround
    {
        get => _showGround;
        set
        {
            if (_showGround == value)
            {
                return;
            }
            _showGround = value;
            InvalidateSurface();
        }
    }

    /// <summary>Shows a compact status caption pill below the mascot.</summary>
    public bool ShowStatusLabel
    {
        get => _showStatusLabel;
        set => _showStatusLabel = value;
    }

    /// <summary>Freezes the ghost on the current frame; resuming continues from the exact same frame.</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (_isPaused == value)
            {
                return;
            }
            _isPaused = value;
            UpdateLoop();
        }
    }

    /// <summary>Assistant name used in the accessible label (default "Assistant").</summary>
    public string AssistantName
    {
        get => _assistantName;
        set
        {
            _assistantName = value;
            SyncDomAttributes();
        }
    }

    /// <summary>Overrides the entire accessible label (null builds it from <see cref="AssistantName"/> and the status).</summary>
    public string? AccessibleName
    {
        get => _accessibleName;
        set
        {
            _accessibleName = value;
            SyncDomAttributes();
        }
    }

    /// <summary>Announces status changes as a polite live region (<c>aria-live="polite"</c>).</summary>
    public bool Announce
    {
        get => _announce;
        set
        {
            _announce = value;
            SyncDomAttributes();
        }
    }

    /// <summary>Localizable status words and label format pattern for the accessible label.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public GhostMascotLabels Labels
    {
        get => _labels ?? GhostMascotLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            SyncDomAttributes();
        }
    }

    /// <summary>When true (default), the ghost's eyes subtly follow the pointer while hovering over the mascot.</summary>
    public bool FollowPointer { get; set; } = true;

    /// <summary>When true (default), clicking/tapping the ghost triggers a playful squash-and-stretch bounce.</summary>
    public bool TapBounce { get; set; } = true;

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value)
            {
                return;
            }
            _motionLevelOverride = value;
            if (IsMounted)
            {
                RefreshLevel();
            }
        }
    }

    /// <summary>Invoked when the displayed status changes (during self-play cycling or click).</summary>
    public Action<GhostMascotStatus>? OnStatusChanged { get; set; }

    /// <summary>Raised when the self-playing ghost moves to the next state (official <c>TKCode.Arc</c> event parity).</summary>
    public event EventHandler<GhostMascotStatusChangedEventArgs>? StatusChanged;

    /// <summary>Optional callback delivering the mounted component instance for imperative control or testing.</summary>
    public Action<GhostMascot>? OnReady { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The status the ghost currently shows: <see cref="Status"/>, or the active self-play step when unset.</summary>
    public GhostMascotStatus EffectiveStatus => _effectiveStatus;

    /// <summary>True while <see cref="Status"/> is null and the ghost plays through its showcase sequence.</summary>
    public bool IsSelfPlaying => _status is null;

    /// <summary>Whether the compact drawing is active (under 56px).</summary>
    public bool IsCompact => EffectiveSize() < GhostMascotToken.CompactSize;

    /// <summary>The accessible label now: <see cref="AccessibleName"/>, or the formatted assistant name and status word.</summary>
    public string SpokenName
    {
        get
        {
            if (!string.IsNullOrEmpty(_accessibleName))
            {
                return _accessibleName;
            }
            var name = string.IsNullOrWhiteSpace(_assistantName) ? "Assistant" : _assistantName;
            return EffectiveLabels.LabelFor(name, _effectiveStatus);
        }
    }

    public int BuildCount => _buildCount;

    /// <summary>Imperatively sets <see cref="Status"/> (blending smoothly under full motion).</summary>
    public void SetStatus(GhostMascotStatus? status)
    {
        if (_status == status)
        {
            return;
        }
        EnsureMotion();
        _status = status;
        OnRequestedStatusChanged(status);
    }

    /// <summary>Triggers a playful squash-and-stretch hop under full motion.</summary>
    public void Bounce()
    {
        if (IsStill)
        {
            return;
        }
        EnsureMotion();
        _bounceStart = _clock;
        InvalidateSurface();
        UpdateLoop();
    }

    /// <summary>Advances to the next self-play status immediately (when <see cref="Status"/> is null).</summary>
    public void AdvanceStatus()
    {
        if (!IsSelfPlaying)
        {
            return;
        }
        EnsureMotion();
        _playTime = 0;
        _playIndex = (_playIndex + 1) % GhostMascotSamples.Count;
        ShowStatus(GhostMascotSamples.StatusAt(_playIndex), selfPlay: true);
    }

    protected override void OnMount()
    {
        EnsureMotion();
        RefreshLevel();
        SyncDomAttributes();
        SyncStatusLabel(_effectiveStatus);
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        _buildCount++;
        EnsureMotion();
        _ = _labels is null ? GhostMascotLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var tokens = ArcThemeManager.Tokens;
        var motionLevel = _motionLevelOverride ?? ArcThemeManager.MotionLevel;
        float size = EffectiveSize();

        if (!ReferenceEquals(_lastTokens, tokens))
        {
            _lastTokens = tokens;
            UpdateColors(tokens);
            _paintVersion++;
        }

        UpdateDrawingLayout();
        UpdateStrokes();
        SyncOutline();

        if (IsMounted)
        {
            RefreshLevel(motionLevel);
        }

        _paintDelegate ??= PaintSurface;
        _rootRef ??= new Ref<Element>();
        _surfaceRef ??= new Ref<Element>();

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = size,
            Height = size,
            ClipToBounds = false,
            PaintVersion = _paintVersion,
            Role = Role.Image,
            AriaLabel = SpokenName,
            Class = "block select-none cursor-pointer",
            Style = FormattableString.Invariant($"width:{size:0.##}px;height:{size:0.##}px;"),
            OnPointerMove = OnSurfacePointerMove,
            OnPointerLeave = OnSurfacePointerLeave,
            OnPointerDown = OnSurfacePointerDown,
            OnClick = OnSurfaceClick,
        };
        surface.Attributes["data-slot"] = "arc-ghost-mascot-canvas";
        surface.Attributes["aria-live"] = _announce ? "polite" : "off";

        var children = new NodeList(_showStatusLabel ? 2 : 1) { surface };
        if (_showStatusLabel)
        {
            _labelText ??= new State<string>(StatusDisplayName(_effectiveStatus));
            _labelReader ??= () => _labelText.Value;
            var badgeText = UIText.Bind(_labelReader);
            var badge = new Span
            {
                Class = "rounded-pill border border-border-subtle bg-surface-muted px-2.5 py-0.5 text-[11px] font-medium text-secondary",
                Children = [badgeText],
            };
            badge.Attributes["data-slot"] = "arc-ghost-mascot-label";
            children.Add(badge);
        }

        var root = new Div
        {
            Ref = _rootRef,
            Children = children,
        };
        root.Attributes["data-status"] = StatusDataValue(_effectiveStatus);

        return ArcSpecialAiParts.Style(
            root,
            "arc-ghost-mascot",
            "inline-flex flex-col items-center gap-2 select-none overflow-visible",
            Class,
            Rest);
    }

    private float EffectiveSize() => float.IsFinite(_size) && _size > 0f ? Math.Clamp(_size, 8f, 1024f) : 96f;

    private void InvalidateSurface()
    {
        if (_surfaceRef?.Current is DrawingSurfaceElement surface)
        {
            surface.InvalidatePaint();
        }
    }

    private void SyncDomAttributes()
    {
        if (_surfaceRef?.Current is { } surface)
        {
            surface.SetAttributeOverride("aria-label", SpokenName);
            surface.SetAttributeOverride("aria-live", _announce ? "polite" : "off");
            float size = EffectiveSize();
            if (_lastAppliedStyleSize != size)
            {
                _lastAppliedStyleSize = size;
                string px = FormattableString.Invariant($"{size:0.##}px");
                surface.SetStyleOverride("width", px);
                surface.SetStyleOverride("height", px);
            }
        }
        if (_rootRef?.Current is { } root)
        {
            root.SetAttributeOverride("data-status", StatusDataValue(_effectiveStatus));
            root.SetAttributeOverride("data-compact", IsCompact ? "true" : null);
        }
    }

    private void SyncStatusLabel(GhostMascotStatus status)
    {
        string text = StatusDisplayName(status);
        if (_labelText is null)
        {
            if (!_showStatusLabel) return;
            _labelText = new State<string>(text);
            return;
        }
        if (string.Equals(_labelText.Peek(), text, StringComparison.Ordinal))
        {
            return;
        }
        if (!IsMounted)
        {
            _labelText = new(text);
            return;
        }
        _labelText.Value = text;
    }

    private static string StatusDisplayName(GhostMascotStatus status)
    {
        int idx = (int)status;
        return (uint)idx < (uint)s_statusDisplayNames.Length ? s_statusDisplayNames[idx] : status.ToString();
    }

    private static string StatusDataValue(GhostMascotStatus status)
    {
        int idx = (int)status;
        return (uint)idx < (uint)s_statusDataValues.Length ? s_statusDataValues[idx] : "idle";
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (!FollowPointer)
        {
            return;
        }
        var el = _surfaceRef?.Current ?? e.CurrentTarget;
        if (el is null)
        {
            return;
        }
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f || b.Height <= 0f)
        {
            b = el.GetBoundingClientRect();
        }
        if (!b.IsFinite || b.Width <= 0f || b.Height <= 0f)
        {
            return;
        }
        float halfW = MathF.Max(1f, b.Width * 0.5f);
        float halfH = MathF.Max(1f, b.Height * 0.5f);
        _pointerGazeX = Math.Clamp((e.Position.X - (b.Left + halfW)) / halfW, -1.0, 1.0);
        _pointerGazeY = Math.Clamp((e.Position.Y - (b.Top + halfH)) / halfH, -1.0, 1.0);
        _pointerInside = true;
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        _pointerInside = false;
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (TapBounce)
        {
            Bounce();
        }
    }

    private void OnSurfaceClick(PointerEvent e)
    {
        if (IsSelfPlaying)
        {
            AdvanceStatus();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        RenderMascot(ctx.DrawingContext, ctx.ContentBox);
    }
}
