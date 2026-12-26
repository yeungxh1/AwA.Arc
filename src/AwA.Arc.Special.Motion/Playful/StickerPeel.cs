using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>The outline of a sticker's die cut. The peel starts from the real edge of this shape.</summary>
public enum StickerPeelShape
{
    /// <summary>A rectangle with rounded corners (14 px die-cut radius). Peels from a corner along its diagonal.</summary>
    Rounded = 0,

    /// <summary>Alias for <see cref="Rounded"/> preserved for backwards compatibility.</summary>
    Badge = Rounded,

    /// <summary>A pill: a rectangle with fully rounded ends. Peels from a corner along its diagonal.</summary>
    Pill = 1,

    /// <summary>A circle (the smaller side is its diameter). Peels from the rim point nearest the pointer.</summary>
    Circle = 2,
}

/// <summary>Where a sticker sits on its <see cref="StickerPeel"/> surface: the centre as fractions of the surface (0..1) and rotation in degrees.</summary>
public readonly record struct StickerPlacement(double X, double Y, double AngleDeg = 0.0)
{
    /// <summary>Rotation in degrees (alias for <see cref="AngleDeg"/> matching official Arc).</summary>
    public double Rotate => AngleDeg;
}

/// <summary>
/// One peelable sticker on a <see cref="StickerPeel"/> surface. Supports arbitrary AwAUI <see cref="Content"/> nodes
/// framed inside the white die-cut border, or quick text/accent badges via <see cref="Label"/> and <see cref="Tagline"/>.
/// </summary>
public sealed record StickerPeelItem
{
    public StickerPeelItem() { }

    public StickerPeelItem(
        string Id,
        string Label,
        string Tagline = "",
        StickerPeelShape Shape = StickerPeelShape.Badge,
        double InitialX = 0.2,
        double InitialY = 0.25,
        double InitialAngle = -4.0,
        Color? Accent = null,
        Node? Content = null)
    {
        this.Id = Id;
        this.Label = Label;
        this.Tagline = Tagline;
        this.Shape = Shape;
        this.InitialX = InitialX;
        this.InitialY = InitialY;
        this.InitialAngle = InitialAngle;
        this.Accent = Accent;
        this.Content = Content;
    }

    /// <summary>Stable id, used as the key in <see cref="StickerPeel.Positions"/>.</summary>
    public string Id { get; init; } = "";

    /// <summary>Accessible name (and headline when <see cref="Content"/> is omitted).</summary>
    public string Label { get; init; } = "";

    /// <summary>Optional subtitle rendered when <see cref="Content"/> is omitted.</summary>
    public string Tagline { get; init; } = "";

    /// <summary>Arbitrary AwAUI node printed inside the white die-cut border.</summary>
    public Node? Content { get; init; }

    /// <summary>Outline of the die cut.</summary>
    public StickerPeelShape Shape { get; init; } = StickerPeelShape.Rounded;

    /// <summary>Starting centre across the surface, from 0 to 1.</summary>
    public double InitialX { get; init; } = 0.5;

    /// <summary>Starting centre down the surface, from 0 to 1.</summary>
    public double InitialY { get; init; } = 0.5;

    /// <summary>Starting rotation in degrees.</summary>
    public double InitialAngle { get; init; }

    /// <summary>Optional background accent color when <see cref="Content"/> is omitted.</summary>
    public Color? Accent { get; init; }

    /// <summary>Starting centre across the surface, from 0 to 1 (alias for <see cref="InitialX"/>).</summary>
    public double X { get => InitialX; init => InitialX = value; }

    /// <summary>Starting centre down the surface, from 0 to 1 (alias for <see cref="InitialY"/>).</summary>
    public double Y { get => InitialY; init => InitialY = value; }

    /// <summary>Starting rotation in degrees (alias for <see cref="InitialAngle"/>).</summary>
    public double Rotate { get => InitialAngle; init => InitialAngle = value; }
}

/// <summary>Data reported when a sticker settles at a new location on <see cref="StickerPeel"/>.</summary>
public sealed class StickerPeelPositionsChangedEventArgs : EventArgs
{
    public StickerPeelPositionsChangedEventArgs(string id, IReadOnlyDictionary<string, StickerPlacement> positions)
    {
        Id = id;
        Positions = positions;
    }

    /// <summary>Id of the sticker that was placed.</summary>
    public string Id { get; }

    /// <summary>The placement of every sticker, ready to save and pass back as <see cref="StickerPeel.Positions"/>.</summary>
    public IReadOnlyDictionary<string, StickerPlacement> Positions { get; }
}

/// <summary>
/// A tactile surface of peelable die-cut vinyl stickers (Arc Sticker peel, 1:1 fidelity).
/// <para>
/// Hovering lifts the nearest corner (or nearest 8-way rim point on circles) by 10 px; dragging folds the sticker
/// back along the real perpendicular-bisector fold line (clamped to ±35° lean) with a glossy vinyl sheen, soft
/// screen-downward cast shadows, and a matte warm paper/adhesive backing; pulling past the peel-off threshold
/// lifts the sticker by 3% with a 200 ms shadow fade and rubber-band edge resistance; releasing settles it onto
/// the surface via critically damped springs with ZERO per-frame DOM rebuilds.
/// </para>
/// <para>
/// Full keyboard support: Tab to a sticker (keyboard-only focus ring), Enter/Space picks up or sticks down,
/// Arrow keys nudge by 10 px (Shift + Arrow by 40 px), and Escape returns it to where it was picked up.
/// Under reduced motion there is no hover lift or fold: pressing picks up and follows the pointer 1:1.
/// </para>
/// </summary>
public sealed partial class StickerPeel : Component
{
    private const double KeyStep = 10.0;
    private const double KeyStepLarge = 40.0;

    private static readonly SvgDocument s_boltSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"40\" height=\"40\" viewBox=\"0 0 24 24\" fill=\"#FFFFFF\">" +
        "<path d=\"M13 2 3 14h8l-1 8 10-12h-8z\"/></svg>");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _boardRef = new();
    private readonly Ref<Element> _statusRef = new();

    private readonly Dictionary<string, StickerRuntime> _runtimes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, StickerPlacement> _placements = new(StringComparer.Ordinal);
    private readonly List<StickerRuntime> _orderedRuntimes = new();

    private IReadOnlyDictionary<string, StickerPlacement>? _lastExternalPositions;
    private bool _hasLastExternalPositions;
    private bool _lastIsDark;
    private bool _hasThemeRecorded;
    private int _topZ = 10;
    private bool _statusFlip;
    private IDisposable? _animTimer;
    private TimeSpan _lastFrameTime;

    /// <summary>Accessible name of the sticker surface.</summary>
    public string Label { get; set; } = "Stickers";

    /// <summary>The stickers on the surface. When omitted, renders the official four Arc Preview stickers.</summary>
    public IReadOnlyList<StickerPeelItem>? Stickers { get; set; }

    /// <summary>Controlled placements by sticker id. Changing this smoothly glides stickers to their new locations.</summary>
    public IReadOnlyDictionary<string, StickerPlacement>? Positions { get; set; }

    /// <summary>Surface content drawn underneath the stickers (single child).</summary>
    public Node? Child { get; set; }

    /// <summary>Alias for <see cref="Child"/> matching Avalonia <c>ContentControl.Content</c>.</summary>
    public Node? Content { get; set; }

    /// <summary>Surface content drawn underneath the stickers (multiple children).</summary>
    public NodeList? Children { get; set; }

    /// <summary>Optional fixed surface height in px (e.g. 340, 300, 260).</summary>
    public float? Height { get; set; }

    /// <summary>Minimum surface height in px (default 280, matching <c>StickerPeelToken.SurfaceMinHeight</c>).</summary>
    public float? MinHeight { get; set; }

    /// <summary>Optional per-instance motion level override for demos/tests.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked when the component mounts so callers can retain a handle to call <see cref="Reset"/>.</summary>
    public Action<StickerPeel>? OnReady { get; set; }

    /// <summary>Raised once a sticker has settled somewhere new, with every placement.</summary>
    public Action<IReadOnlyDictionary<string, StickerPlacement>>? OnPositionsChanged { get; set; }

    /// <summary>Raised once a sticker has settled somewhere new, with the placed sticker id and full placement map.</summary>
    public Action<StickerPeelPositionsChangedEventArgs>? PositionsChanged { get; set; }

    /// <summary>Additional CSS classes merged onto the surface root.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current normalized placement map for all stickers on this surface.</summary>
    public IReadOnlyDictionary<string, StickerPlacement> CurrentPositions => _placements;

    /// <summary>Last screen-reader status announcement (for accessibility &amp; tests).</summary>
    internal string LastAnnouncement { get; private set; } = "";

    /// <summary>Returns the current motion phase of the sticker with <paramref name="id"/>.</summary>
    public StickerPeelPhase GetPhase(string id)
        => _runtimes.TryGetValue(id, out var rt) ? rt.Motion.Phase : StickerPeelPhase.Rest;

    /// <summary>Returns whether the sticker with <paramref name="id"/> currently has a visible peel fold.</summary>
    public bool HasFold(string id)
        => _runtimes.TryGetValue(id, out var rt) && rt.Motion.HasFold;

    /// <summary>Returns the current peel fold length in px for the sticker with <paramref name="id"/>.</summary>
    public double GetFoldLength(string id)
        => _runtimes.TryGetValue(id, out var rt) ? rt.Motion.Fold.Length : 0.0;

    /// <summary>Puts every sticker back where its item says; they glide there smoothly via critically damped springs.</summary>
    public void Reset()
    {
        ApplyExternalPositions(null, animate: true);
    }

    /// <summary>Glides stickers to the supplied <paramref name="positions"/> (or item defaults for omitted ids).</summary>
    public void SetPositions(IReadOnlyDictionary<string, StickerPlacement>? positions)
    {
        ApplyExternalPositions(positions, animate: true);
    }

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        foreach (var rt in _runtimes.Values)
        {
            rt.DisposeSnapshot();
        }
    }

    private ArcMotionLevel EffectiveMotionLevel()
        => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private static IReadOnlyList<StickerPeelItem> BuildDefaultStickers()
    {
        return
        [
            new StickerPeelItem
            {
                Id = "ship",
                Label = "Ship it sticker",
                Shape = StickerPeelShape.Pill,
                X = 0.30,
                Y = 0.35,
                Rotate = -6.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 112px; height: 40px; background: #ffd84d;",
                    Children =
                    [
                        new UIText("Ship it")
                        {
                            Class = "font-bold select-none",
                            Style = "font-size: 14px; color: #1f1f1f;",
                        },
                    ],
                },
            },
            new StickerPeelItem
            {
                Id = "hello",
                Label = "Hello sticker",
                Shape = StickerPeelShape.Circle,
                X = 0.68,
                Y = 0.55,
                Rotate = 8.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 96px; height: 96px; background: #3b82f6;",
                    Children =
                    [
                        new UIText("hello")
                        {
                            Class = "font-bold select-none",
                            Style = "font-size: 20px; color: #ffffff;",
                        },
                    ],
                },
            },
            new StickerPeelItem
            {
                Id = "bolt",
                Label = "Lightning sticker",
                Shape = StickerPeelShape.Rounded,
                X = 0.50,
                Y = 0.25,
                Rotate = 4.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 80px; height: 80px; background: #ef476f;",
                    Children =
                    [
                        new AwAUI.UI.Svg(s_boltSvg)
                        {
                            Class = "pointer-events-none",
                            Style = "width: 40px; height: 40px;",
                        },
                    ],
                },
            },
            new StickerPeelItem
            {
                Id = "smile",
                Label = "Smile sticker",
                Shape = StickerPeelShape.Circle,
                X = 0.15,
                Y = 0.70,
                Rotate = -12.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 72px; height: 72px; background: #06d6a0;",
                    Children =
                    [
                        new UIText(":)")
                        {
                            Class = "font-bold select-none",
                            Style = "font-size: 26px; color: #12372a;",
                        },
                    ],
                },
            },
        ];
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool usingDefaults = Stickers is not { Count: > 0 };
        var items = usingDefaults ? BuildDefaultStickers() : Stickers!;
        bool isDark = tokens.IsDark;

        if (_hasThemeRecorded && _lastIsDark != isDark)
        {
            foreach (var rt in _runtimes.Values)
            {
                rt.DisposeSnapshot();
            }
        }
        _lastIsDark = isDark;
        _hasThemeRecorded = true;

        // Reconcile runtimes by stable sticker id
        var activeIds = new HashSet<string>(items.Count, StringComparer.Ordinal);
        _orderedRuntimes.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            activeIds.Add(item.Id);
            if (!_runtimes.TryGetValue(item.Id, out var rt))
            {
                rt = new StickerRuntime(this, item, ++_topZ);
                _runtimes[item.Id] = rt;
            }
            else
            {
                rt.UpdateItem(item);
            }

            if (!_placements.ContainsKey(item.Id))
            {
                _placements[item.Id] = ResolveInitialPlacement(item, Positions);
            }

            var currentPlacement = _placements[item.Id];
            rt.SetRestRotation(currentPlacement.AngleDeg);
            _orderedRuntimes.Add(rt);
        }

        // Remove stale runtimes
        if (_runtimes.Count > activeIds.Count)
        {
            var toRemove = new List<string>();
            foreach (var key in _runtimes.Keys)
            {
                if (!activeIds.Contains(key))
                {
                    toRemove.Add(key);
                }
            }
            foreach (var key in toRemove)
            {
                _runtimes[key].DisposeSnapshot();
                _runtimes.Remove(key);
                _placements.Remove(key);
            }
        }

        // Detect external Positions prop change -> smoothly glide stickers to new positions
        var externalPositions = Positions;
        UseEffect(() =>
        {
            if (_hasLastExternalPositions && !ReferenceEquals(externalPositions, _lastExternalPositions))
            {
                ApplyExternalPositions(externalPositions, animate: true);
            }
            else if (!_hasLastExternalPositions && externalPositions is not null)
            {
                ApplyExternalPositions(externalPositions, animate: false);
            }
            _lastExternalPositions = externalPositions;
            _hasLastExternalPositions = true;
            InvalidateAllSurfaces();
            return null;
        }, externalPositions, isDark, EffectiveMotionLevel());

        // Surface underlay content (official Arc ContentControl.Content underneath stickers)
        Node? underlayContent = BuildSurfaceUnderlay(usingDefaults);

        // Build sticker layer children
        var layerChildren = new NodeList(_orderedRuntimes.Count);
        Color dieCutColor = StickerPeelPainter.DieCutColor(isDark);
        string dieCutCss = ArcSpecialParts.CssColor(dieCutColor);

        for (int i = 0; i < _orderedRuntimes.Count; i++)
        {
            var rt = _orderedRuntimes[i];
            var item = rt.Item;
            var placement = _placements[item.Id];

            bool isFullRound = item.Shape is StickerPeelShape.Circle or StickerPeelShape.Pill;
            string outerRadiusCss = isFullRound ? "9999px" : FormattableString.Invariant($"{StickerPeelPainter.RoundedRadius:0}px");
            string innerRadiusCss = isFullRound
                ? "9999px"
                : FormattableString.Invariant($"{Math.Max(0f, StickerPeelPainter.RoundedRadius - StickerPeelPainter.DieCutPadding):0}px");

            Node printedFace = item.Content ?? BuildFallbackBadgeContent(item, i, tokens);

            var underlaySurface = new DrawingSurface(ctx => rt.PaintUnderlay(ctx))
            {
                Ref = rt.UnderlayRef,
                ClipToBounds = false,
                AlwaysRepaint = false,
                Class = "pointer-events-none absolute block",
                Style = FormattableString.Invariant(
                    $"left: -{StickerPeelPainter.Bleed:0}px; top: -{StickerPeelPainter.Bleed:0}px; right: -{StickerPeelPainter.Bleed:0}px; bottom: -{StickerPeelPainter.Bleed:0}px;"),
            };
            underlaySurface.Attributes["data-slot"] = "arc-sticker-peel-underlay";

            var innerEl = new Div
            {
                Class = "overflow-hidden",
                Style = FormattableString.Invariant($"border-radius: {innerRadiusCss};"),
                Children = [printedFace],
            };

            var faceEl = new Div
            {
                Ref = rt.FaceRef,
                Class = "relative block",
                Style = FormattableString.Invariant(
                    $"padding: {StickerPeelPainter.DieCutPadding:0}px; background: {dieCutCss}; border-radius: {outerRadiusCss};"),
                Children = [innerEl],
            };
            faceEl.Attributes["data-slot"] = "arc-sticker-peel-face";

            var overlaySurface = new DrawingSurface(ctx => rt.PaintOverlay(ctx))
            {
                Ref = rt.OverlayRef,
                ClipToBounds = false,
                AlwaysRepaint = false,
                Class = "pointer-events-none absolute block",
                Style = FormattableString.Invariant(
                    $"left: -{StickerPeelPainter.Bleed:0}px; top: -{StickerPeelPainter.Bleed:0}px; right: -{StickerPeelPainter.Bleed:0}px; bottom: -{StickerPeelPainter.Bleed:0}px;"),
            };
            overlaySurface.Attributes["data-slot"] = "arc-sticker-peel-overlay";

            string initialTransform = rt.FormatTransform();
            bool initialPeeling = rt.Motion.Phase is StickerPeelPhase.Peeling or StickerPeelPhase.Carried;
            rt.RecordBuiltState(initialTransform, initialPeeling, rt.Motion.Phase, rt.Motion.IsCarried);
            string stickerStyle = FormattableString.Invariant(
                $"left: {placement.X * 100.0:0.###}%; top: {placement.Y * 100.0:0.###}%; transform-origin: 50% 50%; transform: {initialTransform}; z-index: {rt.ZIndex};");

            var stickerEl = new Div
            {
                Key = item.Id,
                Ref = rt.RootRef,
                TabIndex = 0,
                Role = Role.Button,
                AriaLabel = item.Label,
                Class = "absolute inline-flex select-none outline-none cursor-grab",
                Style = stickerStyle,
                OnPointerEnter = rt.OnPointerEnter,
                OnPointerMove = rt.OnPointerMove,
                OnPointerLeave = rt.OnPointerLeave,
                OnPointerDown = rt.OnPointerDown,
                OnPointerUp = rt.OnPointerUp,
                OnPointerCancel = rt.OnPointerCancel,
                OnFocus = rt.OnFocus,
                OnBlur = rt.OnBlur,
                OnKeyDown = rt.OnKeyDown,
                Children = [underlaySurface, faceEl, overlaySurface],
            };
            stickerEl.Attributes["data-slot"] = "arc-sticker-peel-item";
            stickerEl.Attributes["data-sticker-id"] = item.Id;
            stickerEl.Attributes["data-peeling"] = initialPeeling ? "true" : "false";
            stickerEl.Attributes["data-phase"] = PhaseName(rt.Motion.Phase);
            stickerEl.Attributes["aria-roledescription"] = "sticker";
            stickerEl.Attributes["aria-pressed"] = rt.Motion.IsCarried ? "true" : "false";
            layerChildren.Add(stickerEl);
        }

        var stickerLayer = new Div
        {
            Ref = _boardRef,
            Class = "absolute inset-0",
            Children = layerChildren,
        };
        stickerLayer.Attributes["data-slot"] = "arc-sticker-peel-board";

        // Screen-reader polite status region (invisible 1x1 live region matching PART_Status)
        var statusRegion = new Div
        {
            Ref = _statusRef,
            Role = Role.Status,
            Class = "pointer-events-none absolute overflow-hidden opacity-0",
            Style = "width: 1px; height: 1px; left: 0; top: 0;",
        };
        statusRegion.Attributes["aria-live"] = "polite";
        statusRegion.Attributes["data-slot"] = "arc-sticker-peel-status";

        var surfaceChildren = new NodeList(3);
        if (underlayContent is not null)
        {
            surfaceChildren.Add(underlayContent);
        }
        surfaceChildren.Add(stickerLayer);
        surfaceChildren.Add(statusRegion);

        string heightStyle;
        if (Height is { } h && float.IsFinite(h) && h > 0f)
        {
            heightStyle = FormattableString.Invariant($"height: {h:0.##}px;");
        }
        else if (MinHeight is { } mh && float.IsFinite(mh) && mh > 0f)
        {
            heightStyle = FormattableString.Invariant($"min-height: {mh:0.##}px;");
        }
        else
        {
            heightStyle = usingDefaults
                ? "height: 340px;"
                : FormattableString.Invariant($"min-height: {StickerPeelPainter.DefaultMinHeight:0}px;");
        }

        var surface = new Div
        {
            Ref = _surfaceRef,
            Role = Role.Group,
            AriaLabel = Label,
            Style = heightStyle,
            Children = surfaceChildren,
        };

        return ArcSpecialParts.Style(
            surface,
            "arc-sticker-peel",
            "relative block w-full overflow-hidden rounded-surface border border-border bg-surface-muted text-foreground select-none",
            Class,
            Rest);
    }

    private Node? BuildSurfaceUnderlay(bool usingDefaults)
    {
        if (Children is { Count: > 0 })
        {
            return new Div
            {
                Class = "pointer-events-none absolute inset-0 flex flex-col",
                Children = Children,
            };
        }
        if (Content is not null)
        {
            return new Div
            {
                Class = "pointer-events-none absolute inset-0 flex flex-col",
                Children = [Content],
            };
        }
        if (Child is not null)
        {
            return new Div
            {
                Class = "pointer-events-none absolute inset-0 flex flex-col",
                Children = [Child],
            };
        }
        if (usingDefaults)
        {
            return new Div
            {
                Class = "pointer-events-none absolute inset-0 flex items-end justify-center",
                Style = "padding: 16px;",
                Children =
                [
                    new UIText("Pull a corner. Enter picks a sticker up, arrow keys move it.")
                    {
                        Class = "text-muted select-none",
                        Style = "font-size: 12px;",
                    },
                ],
            };
        }
        return null;
    }

    private static Node BuildFallbackBadgeContent(StickerPeelItem item, int index, ArcDesignTokens tokens)
    {
        var tint = ArcSpecialParts.SeriesColor(tokens, index, item.Accent);
        string bgCss = ArcSpecialParts.CssColor(tint);
        // Choose crisp readable foreground over accent
        double lum = 0.2126 * tint.R + 0.7152 * tint.G + 0.0722 * tint.B;
        string fgCss = lum > 0.56 ? "#18181b" : "#ffffff";

        var textChildren = new NodeList(2)
        {
            new UIText(item.Label)
            {
                Class = "font-extrabold tracking-wide select-none",
                Style = FormattableString.Invariant($"font-size: 13px; color: {fgCss};"),
            },
        };
        if (!string.IsNullOrWhiteSpace(item.Tagline))
        {
            textChildren.Add(new UIText(item.Tagline)
            {
                Class = "font-medium select-none",
                Style = FormattableString.Invariant($"font-size: 10px; color: {fgCss}; opacity: 0.88;"),
            });
        }

        string boxStyle = item.Shape switch
        {
            StickerPeelShape.Circle => FormattableString.Invariant(
                $"width: 80px; height: 80px; background: {bgCss};"),
            StickerPeelShape.Pill => FormattableString.Invariant(
                $"min-width: 112px; height: 40px; padding: 0 16px; background: {bgCss};"),
            _ => FormattableString.Invariant(
                $"min-width: 96px; min-height: 52px; padding: 8px 14px; background: {bgCss};"),
        };

        string flexCls = item.Shape == StickerPeelShape.Pill
            ? "flex flex-row items-center justify-center gap-2"
            : "flex flex-col items-center justify-center gap-0.5 text-center";

        return new Div
        {
            Class = flexCls,
            Style = boxStyle,
            Children = textChildren,
        };
    }

    private static StickerPlacement ResolveInitialPlacement(StickerPeelItem item, IReadOnlyDictionary<string, StickerPlacement>? external)
    {
        if (external is not null && external.TryGetValue(item.Id, out var p))
        {
            return p;
        }
        return new StickerPlacement(item.InitialX, item.InitialY, item.InitialAngle);
    }

    private void ApplyExternalPositions(IReadOnlyDictionary<string, StickerPlacement>? external, bool animate)
    {
        var boardRect = GetBoardRect();
        bool hasSize = boardRect.Width > 1f && boardRect.Height > 1f;
        bool full = EffectiveMotionLevel() == ArcMotionLevel.Full;

        foreach (var rt in _orderedRuntimes)
        {
            var prev = _placements.TryGetValue(rt.Item.Id, out var existing)
                ? existing
                : new StickerPlacement(rt.Item.InitialX, rt.Item.InitialY, rt.Item.InitialAngle);
            var target = ResolveInitialPlacement(rt.Item, external);
            _placements[rt.Item.Id] = target;
            rt.SetRestRotation(target.AngleDeg);

            if (hasSize)
            {
                var prevCenter = new StickerVec2(prev.X * boardRect.Width, prev.Y * boardRect.Height);
                var nextCenter = new StickerVec2(target.X * boardRect.Width, target.Y * boardRect.Height);
                var delta = prevCenter - nextCenter;
                rt.ApplyPlacementOverrides(target);
                if (animate && full && delta.Length > 0.5)
                {
                    rt.Glide(delta);
                }
                else
                {
                    rt.Motion.Commit();
                    rt.ApplyPose();
                }
            }
            else
            {
                rt.ApplyPlacementOverrides(target);
                rt.Motion.Commit();
                rt.ApplyPose();
            }
        }

        if (animate)
        {
            Wake();
        }
    }

    private Rect GetBoardRect()
    {
        if (_boardRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 1f && r.Height > 1f)
            {
                return r;
            }
            if (el.BoundingRect.IsFinite && el.BoundingRect.Width > 1f && el.BoundingRect.Height > 1f)
            {
                return el.BoundingRect;
            }
        }
        return Rect.Empty;
    }

    private void BringToFront(StickerRuntime rt)
    {
        rt.ZIndex = ++_topZ;
        rt.RootRef.Current?.SetStyleOverride("z-index", rt.ZIndex.ToString(CultureInfo.InvariantCulture));
    }

    private void Announce(string message)
    {
        LastAnnouncement = message;
        if (_statusRef.Current is { } statusEl)
        {
            _statusFlip = !_statusFlip;
            statusEl.SetAttributeOverride("data-announcement", _statusFlip ? message : message + " ");
        }
    }

    private void OnStickerSettled(StickerRuntime rt, bool moved, StickerPlacement newPlacement)
    {
        _placements[rt.Item.Id] = newPlacement;
        rt.ApplyPlacementOverrides(newPlacement);
        if (!moved)
        {
            return;
        }
        var snapshot = new Dictionary<string, StickerPlacement>(_placements.Count, StringComparer.Ordinal);
        foreach (var entry in _orderedRuntimes)
        {
            snapshot[entry.Item.Id] = _placements[entry.Item.Id];
        }
        OnPositionsChanged?.Invoke(snapshot);
        PositionsChanged?.Invoke(new StickerPeelPositionsChangedEventArgs(rt.Item.Id, snapshot));
    }

    private void InvalidateAllSurfaces()
    {
        foreach (var rt in _orderedRuntimes)
        {
            rt.InvalidateVisuals();
        }
    }

    private void Wake()
    {
        var level = EffectiveMotionLevel();
        if (level == ArcMotionLevel.Off)
        {
            foreach (var rt in _orderedRuntimes)
            {
                rt.Snap();
            }
            return;
        }

        if (_animTimer is not null)
        {
            return;
        }

        if (Root?.Clock is null)
        {
            foreach (var rt in _orderedRuntimes)
            {
                rt.Step(1.0 / 60.0, level == ArcMotionLevel.Full);
            }
            return;
        }

        _lastFrameTime = Root.Clock.Now;
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted)
            {
                return;
            }

            var now = Root?.Clock?.Now ?? _lastFrameTime + TimeSpan.FromMilliseconds(16);
            double dt = (now - _lastFrameTime).TotalSeconds;
            _lastFrameTime = now;
            if (dt <= 1e-5 || dt > 0.1)
            {
                dt = 1.0 / 60.0;
            }

            bool full = EffectiveMotionLevel() == ArcMotionLevel.Full;
            bool moving = false;
            for (int i = 0; i < _orderedRuntimes.Count; i++)
            {
                moving |= _orderedRuntimes[i].Step(dt, full);
            }

            if (moving)
            {
                ScheduleTick();
            }
        });
    }

    private static string PhaseName(StickerPeelPhase phase) => phase switch
    {
        StickerPeelPhase.Peeling => "peeling",
        StickerPeelPhase.Carried => "carried",
        StickerPeelPhase.Settling => "settling",
        _ => "rest",
    };

    /// <summary>Per-sticker imperative physics, input, clipping, and snapshot runtime (zero DOM rebuilds).</summary>
    private sealed class StickerRuntime
    {
        private readonly StickerPeel _owner;
        private readonly StickerPeelMotion _motion = new();
        private readonly StringBuilder _clipBuilder = new(128);

        private Bitmap? _faceSnapshot;
        private bool _snapshotAttempted;
        private bool _pointerHeld;
        private long _capturedPointerId = -1;
        private bool _keyboardCarry;
        private bool _showFocusRing;
        private TimeSpan _lastTimestamp;
        private double _restRotation;
        private float _measuredW;
        private float _measuredH;
        private bool _clipped;
        private string? _lastTransform;
        private bool? _lastPeeling;
        private StickerPeelPhase? _lastPhase;
        private bool? _lastCarried;
        private string? _lastClipPath;

        public void RecordBuiltState(string transform, bool peeling, StickerPeelPhase phase, bool carried)
        {
            _lastTransform = transform;
            _lastPeeling = peeling;
            _lastPhase = phase;
            _lastCarried = carried;
            _lastClipPath = null;
        }

        public StickerRuntime(StickerPeel owner, StickerPeelItem item, int initialZ)
        {
            _owner = owner;
            Item = item;
            ZIndex = initialZ;
            _motion.Settled += OnMotionSettled;
            _motion.PeeledOff += () => _owner.Announce(Item.Label + " peeled off");
        }

        public StickerPeelItem Item { get; private set; }
        public StickerPeelMotion Motion => _motion;
        public int ZIndex { get; set; }

        public Ref<Element> RootRef { get; } = new();
        public Ref<Element> FaceRef { get; } = new();
        public Ref<Element> UnderlayRef { get; } = new();
        public Ref<Element> OverlayRef { get; } = new();

        public void UpdateItem(StickerPeelItem item)
        {
            if (!ReferenceEquals(Item, item))
            {
                Item = item;
                DisposeSnapshot();
                if (_measuredW > 1f && _measuredH > 1f)
                {
                    _motion.Configure(_measuredW, _measuredH, Item.Shape, StickerPeelPainter.RoundedRadius);
                }
            }
        }

        public void SetRestRotation(double degrees)
        {
            if (_restRotation.Equals(degrees))
            {
                return;
            }
            _restRotation = degrees;
            _motion.Rotation = degrees * Math.PI / 180.0;
            ApplyPose();
        }

        public void DisposeSnapshot()
        {
            _faceSnapshot?.Dispose();
            _faceSnapshot = null;
            _snapshotAttempted = false;
        }

        private bool EnsureMeasured()
        {
            float w = 0f;
            float h = 0f;
            if (FaceRef.Current is { } face)
            {
                var r = face.BoundingRect;
                if (r.IsFinite && r.Width > 1f && r.Height > 1f)
                {
                    w = r.Width;
                    h = r.Height;
                }
            }
            if ((w <= 1f || h <= 1f) && RootRef.Current is { } root)
            {
                var r = root.BoundingRect;
                if (r.IsFinite && r.Width > 1f && r.Height > 1f)
                {
                    w = r.Width;
                    h = r.Height;
                }
            }
            if (w <= 1f || h <= 1f)
            {
                return _measuredW > 1f && _measuredH > 1f;
            }

            if (MathF.Abs(w - _measuredW) > 0.5f || MathF.Abs(h - _measuredH) > 0.5f)
            {
                _measuredW = w;
                _measuredH = h;
                DisposeSnapshot();
                _motion.Configure(w, h, Item.Shape, StickerPeelPainter.RoundedRadius);
            }
            return true;
        }

        private void TryCaptureFaceSnapshot()
        {
            if (_snapshotAttempted || _faceSnapshot is not null || _clipped)
            {
                return;
            }
            if (FaceRef.Current is not { } face || !face.IsAttached)
            {
                return;
            }
            _snapshotAttempted = true;
            try
            {
                _faceSnapshot = face.CaptureSubtreeSnapshot(scale: 2f, clear: Color.Transparent);
            }
            catch
            {
                _faceSnapshot = null;
            }
        }

        public void PaintUnderlay(DrawingSurfacePaintContext ctx)
        {
            float w = ctx.ContentBox.Width - StickerPeelPainter.Bleed * 2f;
            float h = ctx.ContentBox.Height - StickerPeelPainter.Bleed * 2f;
            if (w <= 1f || h <= 1f)
            {
                EnsureMeasured();
                w = _measuredW;
                h = _measuredH;
            }
            else if (MathF.Abs(w - _measuredW) > 0.5f || MathF.Abs(h - _measuredH) > 0.5f)
            {
                _measuredW = w;
                _measuredH = h;
                _motion.Configure(w, h, Item.Shape, StickerPeelPainter.RoundedRadius);
            }
            if (w <= 1f || h <= 1f)
            {
                return;
            }

            float radius = (float)StickerPeelGeometry.CornerRadius(Item.Shape, w, h, StickerPeelPainter.RoundedRadius);
            StickerPeelPainter.PaintUnderlay(
                ctx.DrawingContext,
                _motion,
                w,
                h,
                radius,
                _showFocusRing,
                ArcThemeManager.PeekTokens());
        }

        public void PaintOverlay(DrawingSurfacePaintContext ctx)
        {
            float w = ctx.ContentBox.Width - StickerPeelPainter.Bleed * 2f;
            float h = ctx.ContentBox.Height - StickerPeelPainter.Bleed * 2f;
            if (w <= 1f || h <= 1f)
            {
                EnsureMeasured();
                w = _measuredW;
                h = _measuredH;
            }
            if (w <= 1f || h <= 1f)
            {
                return;
            }

            StickerPeelPainter.PaintOverlay(
                ctx.DrawingContext,
                _motion,
                w,
                h,
                _faceSnapshot,
                ArcThemeManager.PeekTokens());
        }

        public string FormatTransform()
        {
            double scale = 1.0 + StickerPeelMotion.CarryRise * _motion.Lift;
            double ox = _motion.Offset.X;
            double oy = _motion.Offset.Y;
            if (Math.Abs(ox) > 0.01 || Math.Abs(oy) > 0.01)
            {
                return FormattableString.Invariant(
                    $"translate({ox:0.##}px, {oy:0.##}px) translate(-50%, -50%) rotate({_restRotation:0.##}deg) scale({scale:0.####})");
            }
            return FormattableString.Invariant(
                $"translate(-50%, -50%) rotate({_restRotation:0.##}deg) scale({scale:0.####})");
        }

        public void ApplyPlacementOverrides(StickerPlacement p)
        {
            if (RootRef.Current is { } el)
            {
                el.SetStyleOverride("left", FormattableString.Invariant($"{p.X * 100.0:0.###}%"));
                el.SetStyleOverride("top", FormattableString.Invariant($"{p.Y * 100.0:0.###}%"));
            }
        }

        public bool Step(double dt, bool full)
        {
            EnsureMeasured();
            _motion.CanMove = full;

            var prevOffset = _motion.Offset;
            var prevFold = _motion.Fold;
            double prevLift = _motion.Lift;
            double prevShadow = _motion.Shadow;
            bool prevHasFold = _motion.HasFold;
            var prevPhase = _motion.Phase;

            bool moving = _motion.Step(dt);

            bool changed = prevHasFold != _motion.HasFold
                || prevPhase != _motion.Phase
                || prevShadow != _motion.Shadow
                || prevLift != _motion.Lift
                || prevOffset.X != _motion.Offset.X || prevOffset.Y != _motion.Offset.Y
                || prevFold.X != _motion.Fold.X || prevFold.Y != _motion.Fold.Y;
            if (changed)
            {
                ApplyPose(invalidateOverlay: prevHasFold || _motion.HasFold);
            }
            return moving;
        }

        public void Snap()
        {
            EnsureMeasured();
            _motion.Snap();
            ApplyPose();
        }

        public void Glide(StickerVec2 delta)
        {
            Prepare();
            _motion.Glide(delta);
            ApplyPose();
        }

        public void ApplyPose(bool invalidateOverlay = true)
        {
            if (RootRef.Current is { } rootEl)
            {
                string tf = FormatTransform();
                if (!string.Equals(_lastTransform, tf, StringComparison.Ordinal))
                {
                    _lastTransform = tf;
                    rootEl.SetStyleOverride("transform", tf);
                }

                bool isPeeling = _motion.Phase is StickerPeelPhase.Peeling or StickerPeelPhase.Carried;
                if (_lastPeeling != isPeeling)
                {
                    _lastPeeling = isPeeling;
                    rootEl.SetAttributeOverride("data-peeling", isPeeling ? "true" : "false");
                }
                if (_lastPhase != _motion.Phase)
                {
                    _lastPhase = _motion.Phase;
                    rootEl.SetAttributeOverride("data-phase", PhaseName(_motion.Phase));
                }
                bool isCarried = _motion.IsCarried;
                if (_lastCarried != isCarried)
                {
                    _lastCarried = isCarried;
                    rootEl.SetAttributeOverride("aria-pressed", isCarried ? "true" : "false");
                    rootEl.SetStyleOverride("cursor", isCarried ? "grabbing" : "grab");
                }
            }

            if (FaceRef.Current is { } faceEl)
            {
                if (_motion.HasFold && _motion.StuckPoints.Length >= 3)
                {
                    if (!_clipped)
                    {
                        TryCaptureFaceSnapshot();
                    }
                    var pts = _motion.StuckPoints;
                    _clipBuilder.Clear();
                    _clipBuilder.Append("polygon(");
                    for (int i = 0; i < pts.Length; i++)
                    {
                        if (i > 0)
                        {
                            _clipBuilder.Append(", ");
                        }
                        _clipBuilder.Append(pts[i].X.ToString("0.##", CultureInfo.InvariantCulture));
                        _clipBuilder.Append("px ");
                        _clipBuilder.Append(pts[i].Y.ToString("0.##", CultureInfo.InvariantCulture));
                        _clipBuilder.Append("px");
                    }
                    _clipBuilder.Append(')');
                    string clip = _clipBuilder.ToString();
                    if (!string.Equals(_lastClipPath, clip, StringComparison.Ordinal))
                    {
                        _lastClipPath = clip;
                        faceEl.SetStyleOverride("clip-path", clip);
                    }
                    _clipped = true;
                }
                else if (_clipped)
                {
                    _lastClipPath = null;
                    faceEl.SetStyleOverride("clip-path", null);
                    _clipped = false;
                }
            }

            (UnderlayRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (invalidateOverlay)
            {
                (OverlayRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }

        public void InvalidateVisuals()
        {
            (UnderlayRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            (OverlayRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        private StickerVec2 GetHomeCenter(Rect boardRect)
        {
            var p = _owner._placements.TryGetValue(Item.Id, out var existing)
                ? existing
                : new StickerPlacement(Item.InitialX, Item.InitialY, Item.InitialAngle);
            return new StickerVec2(p.X * boardRect.Width, p.Y * boardRect.Height);
        }

        private void UpdateLimits()
        {
            var boardRect = _owner.GetBoardRect();
            if (boardRect.Width <= 1f || boardRect.Height <= 1f)
            {
                return;
            }
            EnsureMeasured();
            var home = GetHomeCenter(boardRect);
            var (sin, cos) = Math.SinCos(_motion.Rotation);
            double w = Math.Max(1.0, _measuredW);
            double h = Math.Max(1.0, _measuredH);
            double hx = (Math.Abs(cos) * w + Math.Abs(sin) * h) / 2.0;
            double hy = (Math.Abs(sin) * w + Math.Abs(cos) * h) / 2.0;
            Axis(hx, boardRect.Width, home.X, out double minX, out double maxX);
            Axis(hy, boardRect.Height, home.Y, out double minY, out double maxY);
            _motion.MinOffset = new StickerVec2(minX, minY);
            _motion.MaxOffset = new StickerVec2(maxX, maxY);

            static void Axis(double half, double size, double homeCoord, out double min, out double max)
            {
                min = half - homeCoord;
                max = size - half - homeCoord;
                if (min > max)
                {
                    min = max = (min + max) / 2.0;
                }
            }
        }

        private void Prepare()
        {
            EnsureMeasured();
            _motion.CanMove = _owner.EffectiveMotionLevel() == ArcMotionLevel.Full;
            UpdateLimits();
        }

        private StickerVec2 ToRel(Point viewportPos)
        {
            var boardRect = _owner.GetBoardRect();
            var home = GetHomeCenter(boardRect);
            return new StickerVec2(
                viewportPos.X - boardRect.Left - home.X,
                viewportPos.Y - boardRect.Top - home.Y);
        }

        private void OnMotionSettled(bool dropped)
        {
            var boardRect = _owner.GetBoardRect();
            if (boardRect.Width <= 1f || boardRect.Height <= 1f)
            {
                _motion.Commit();
                ApplyPose();
                return;
            }
            var home = GetHomeCenter(boardRect);
            var landed = new StickerVec2(home.X + _motion.Offset.X, home.Y + _motion.Offset.Y);
            bool moved = dropped && (Math.Abs(_motion.Offset.X) > 0.5 || Math.Abs(_motion.Offset.Y) > 0.5);
            var nextPlacement = new StickerPlacement(
                Math.Clamp(landed.X / boardRect.Width, 0.0, 1.0),
                Math.Clamp(landed.Y / boardRect.Height, 0.0, 1.0),
                _restRotation);
            _motion.Commit();
            _owner.OnStickerSettled(this, moved, nextPlacement);
            ApplyPose();
        }

        // --- Pointer Events ---

        public void OnPointerEnter(PointerEvent e)
        {
            Hover(e);
        }

        public void OnPointerLeave(PointerEvent e)
        {
            if (!_pointerHeld)
            {
                _motion.Unhover();
                _owner.Wake();
            }
        }

        private void Hover(PointerEvent e)
        {
            if (_pointerHeld || e.PointerType == PointerType.Touch)
            {
                return;
            }
            Prepare();
            _motion.Hover(ToRel(e.Position));
            _owner.Wake();
        }

        public void OnPointerDown(PointerEvent e)
        {
            if (_keyboardCarry)
            {
                return;
            }
            if (e.PointerType == PointerType.Mouse && (e.Button != PointerButtons.Left && (e.Buttons & PointerButtons.Left) == 0))
            {
                return;
            }
            Prepare();
            TryCaptureFaceSnapshot();
            _pointerHeld = true;
            _capturedPointerId = e.PointerId;
            _lastTimestamp = e.Timestamp;
            RootRef.Current?.SetPointerCapture(e.PointerId);
            _owner.BringToFront(this);
            var before = _motion.Phase;
            _motion.Grab(ToRel(e.Position));
            if (_motion.Phase == StickerPeelPhase.Carried && before != StickerPeelPhase.Carried)
            {
                _owner.Announce(Item.Label + " picked up");
            }
            ApplyPose();
            _owner.Wake();
            e.StopPropagation();
        }

        public void OnPointerMove(PointerEvent e)
        {
            if (!_pointerHeld)
            {
                Hover(e);
                return;
            }
            double dt = (e.Timestamp - _lastTimestamp).TotalSeconds;
            if (dt < 0.001)
            {
                dt = 0.016;
            }
            _lastTimestamp = e.Timestamp;
            UpdateLimits();
            _motion.Drag(ToRel(e.Position), dt);
            ApplyPose();
            _owner.Wake();
            e.StopPropagation();
        }

        public void OnPointerUp(PointerEvent e)
        {
            if (!_pointerHeld)
            {
                return;
            }
            EndPointer();
            if (_capturedPointerId >= 0)
            {
                RootRef.Current?.ReleasePointerCapture(_capturedPointerId);
                _capturedPointerId = -1;
            }
            e.StopPropagation();
        }

        public void OnPointerCancel(PointerEvent e)
        {
            if (_pointerHeld)
            {
                EndPointer();
                _capturedPointerId = -1;
            }
        }

        private void EndPointer()
        {
            _pointerHeld = false;
            bool wasCarried = _motion.IsCarried;
            _motion.Release();
            if (wasCarried)
            {
                _owner.Announce(Item.Label + " stuck down");
            }
            ApplyPose();
            _owner.Wake();
        }

        // --- Keyboard & Focus Events ---

        public void OnFocus(FocusEvent e)
        {
            _showFocusRing = e.Origin == FocusOrigin.Keyboard;
            InvalidateVisuals();
        }

        public void OnBlur(FocusEvent e)
        {
            _showFocusRing = false;
            if (_keyboardCarry)
            {
                Stick();
            }
            InvalidateVisuals();
        }

        public void OnKeyDown(KeyEvent e)
        {
            if (e.DefaultPrevented)
            {
                return;
            }
            if ((e.Modifiers & ~(KeyModifiers.Shift)) != KeyModifiers.None)
            {
                return;
            }

            switch (e.Key)
            {
                case "Enter":
                case " ":
                case "Space":
                    ToggleCarry();
                    e.PreventDefault();
                    e.StopPropagation();
                    break;

                case "Escape" when _keyboardCarry:
                    _keyboardCarry = false;
                    _motion.Cancel();
                    _owner.Announce(Item.Label + " put back");
                    ApplyPose();
                    _owner.Wake();
                    e.PreventDefault();
                    e.StopPropagation();
                    break;

                case "ArrowLeft" or "ArrowRight" or "ArrowUp" or "ArrowDown" when _keyboardCarry:
                    double step = (e.Modifiers & KeyModifiers.Shift) != 0 ? KeyStepLarge : KeyStep;
                    UpdateLimits();
                    _motion.MoveBy(e.Key switch
                    {
                        "ArrowLeft" => new StickerVec2(-step, 0.0),
                        "ArrowRight" => new StickerVec2(step, 0.0),
                        "ArrowUp" => new StickerVec2(0.0, -step),
                        _ => new StickerVec2(0.0, step),
                    });
                    ApplyPose();
                    _owner.Wake();
                    e.PreventDefault();
                    e.StopPropagation();
                    break;
            }
        }

        private void ToggleCarry()
        {
            if (_keyboardCarry)
            {
                Stick();
                return;
            }
            if (_pointerHeld)
            {
                return;
            }
            Prepare();
            _keyboardCarry = true;
            _owner.BringToFront(this);
            _motion.PickUp();
            _owner.Announce(Item.Label + " picked up");
            ApplyPose();
            _owner.Wake();
        }

        private void Stick()
        {
            _keyboardCarry = false;
            _motion.Drop();
            _owner.Announce(Item.Label + " stuck down");
            ApplyPose();
            _owner.Wake();
        }
    }
}
