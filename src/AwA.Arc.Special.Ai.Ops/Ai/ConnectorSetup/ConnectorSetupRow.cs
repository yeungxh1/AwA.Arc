using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Imperative per-row controller for <see cref="ConnectorSetup"/>: owns the row's state, retained rendering engines
/// (<see cref="ConnectorHairlineEngine"/>, <see cref="ConnectorStatusLineEngine"/>, <see cref="ConnectorCheckEngine"/>,
/// <see cref="ConnectorChevronEngine"/>, <see cref="ConnectorHeightEngine"/>), and element refs so every phase change,
/// sync tick, scope expansion, and inline disconnect confirmation runs with 0 per-frame DOM rebuilds.
/// </summary>
internal sealed class ConnectorSetupRowController
{
    public ConnectorSetup Owner { get; }
    public ConnectorApp App { get; }

    // Logical state
    public ConnectorPhase Phase { get; private set; }
    public long Synced { get; private set; }
    public long? Total { get; private set; }
    public string? Account { get; private set; }
    public IReadOnlyList<string> Scopes { get; private set; }
    public string? Error { get; private set; }
    public bool IsExpanded { get; private set; }
    public bool IsConfirming { get; private set; }
    public bool IsVisible { get; set; } = true;
    public bool IsFirstVisible { get; set; }
    public string StatusText { get; private set; } = string.Empty;

    // Async/simulation cancellation & run token
    public CancellationTokenSource? Cts { get; set; }
    public IDisposable? SimTimer { get; set; }
    public int Run { get; set; }
    public Action? OnSimComplete { get; set; }

    // Retained rendering & motion engines
    public ConnectorHairlineEngine Hairline { get; } = new();
    public ConnectorStatusLineEngine StatusEngine { get; } = new();
    public ConnectorCheckEngine CheckEngine { get; } = new();
    public ConnectorChevronEngine ChevronEngine { get; } = new();
    public ConnectorHeightEngine DetailsHeight { get; } = new();

    // Element refs for zero-DOM-rebuild imperative updates
    public Ref<Element> RowRef { get; } = new();
    public Ref<Element> DividerRef { get; } = new();
    private readonly Ref<Element> _connectedLabel = new();
    private readonly Ref<Element> _rowMain = new();
    private readonly Ref<Element> _initialSync = new();
    private readonly Ref<Element> _newSync = new();
    public Ref<Element> MarkSurfaceRef { get; } = new();
    public Ref<Element> StatusSurfaceRef { get; } = new();
    public Ref<Element> HairlineSurfaceRef { get; } = new();
    public Ref<Element> ConnectBtnRef { get; } = new();
    public Ref<Element> RetryBtnRef { get; } = new();
    public Ref<Element> CancelBtnRef { get; } = new();
    public Ref<Element> ConnectedBtnRef { get; } = new();
    public Ref<Element> CheckSurfaceRef { get; } = new();
    public Ref<Element> ChevronSurfaceRef { get; } = new();
    public Ref<Element> DetailsClipRef { get; } = new();
    public Ref<Element> DetailsInnerRef { get; } = new();
    public Ref<Element> DisconnectBtnRef { get; } = new();
    public Ref<Element> ConfirmWrapRef { get; } = new();
    public Ref<Element> ConfirmCancelBtnRef { get; } = new();
    public Ref<Element> ConfirmDisconnectBtnRef { get; } = new();

    // Cached paint/measure delegates (zero per-frame delegate allocations)
    public Action<DrawingSurfacePaintContext> PaintMark { get; }
    public Func<DrawingSurfaceMeasureContext, Size> MeasureMark { get; }
    public Action<DrawingSurfacePaintContext> PaintStatus { get; }
    public Func<DrawingSurfaceMeasureContext, Size> MeasureStatus { get; }
    public Action<DrawingSurfacePaintContext> PaintHairline { get; }
    public Func<DrawingSurfaceMeasureContext, Size> MeasureHairline { get; }
    public Action<DrawingSurfacePaintContext> PaintCheck { get; }
    public Action<DrawingSurfacePaintContext> PaintChevron { get; }

    public IReadOnlyList<string> RenderedScopes { get; set; }

    public bool IsBusy => Phase is ConnectorPhase.Redirecting or ConnectorPhase.Authorizing or ConnectorPhase.Syncing;

    private string Noun => string.IsNullOrEmpty(App.SyncNoun) ? Owner.EffectiveLabels.DefaultNoun : App.SyncNoun!;

    public ConnectorSetupRowController(ConnectorSetup owner, ConnectorApp app)
    {
        Owner = owner;
        App = app;
        Account = app.Account;
        Scopes = app.Scopes ?? Array.Empty<string>();
        RenderedScopes = Scopes;

        PaintMark = ctx =>
        {
            var glyph = App.Glyph ?? ConnectorMark.GlyphOf(App.Kind);
            if (Owner.Workspace && glyph is not null)
            {
                glyph.Draw(ctx.DrawingContext, new Rect(0, 0, 20, 20),
                    new SvgRenderOptions { CurrentColor = ArcThemeManager.PeekTokens().Foreground });
                return;
            }
            ConnectorMark.PaintTile(
                ctx.DrawingContext,
                ctx.TextEngine,
                new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
                ArcThemeManager.PeekTokens(),
                glyph,
                ConnectorMark.ResolveMonogram(App.Name),
                ConnectorSetupTokens.MarkDefaultGlyphSize,
                explicitColor: null,
                Owner.IconCache);
        };
        MeasureMark = static _ =>
        {
            float s = ConnectorMark.ComputeTileSize(ConnectorSetupTokens.MarkDefaultGlyphSize);
            return new Size(s, s);
        };

        PaintStatus = ctx => StatusEngine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            Owner.EffectiveMotionLevel,
            Owner.IconCache);
        MeasureStatus = static ctx => new Size(
            float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f ? ctx.AvailableWidth : 240f,
            ConnectorSetupTokens.StatusLineHeight);

        PaintHairline = ctx => Hairline.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        MeasureHairline = static ctx => new Size(
            float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f ? ctx.AvailableWidth : 480f,
            ConnectorSetupTokens.HairlineHeight);

        PaintCheck = ctx => CheckEngine.Paint(ctx.DrawingContext, ArcThemeManager.PeekTokens());
        PaintChevron = ctx => ChevronEngine.Paint(ctx.DrawingContext, ArcThemeManager.PeekTokens());
    }

    /// <summary>The share of the hairline while syncing: 40 % for the handshake, 60 % for the rolling count.</summary>
    internal static double SyncShare(long synced, long? total)
    {
        double part = total is { } t && t > 0
            ? Math.Clamp((double)synced / t, 0.0, 1.0)
            : 1.0 - Math.Exp(-synced / 400.0);
        return 0.4 + 0.6 * part;
    }

    /// <summary>"acme.chat · 2,480 messages synced", or whichever parts are known.</summary>
    internal string ConnectedDetail()
    {
        var labels = Owner.EffectiveLabels;
        string? synced = Total is { } total && total > 0 ? labels.Synced(labels.Count(total), Noun) : null;
        if (!string.IsNullOrEmpty(Account) && synced is not null)
        {
            return Account + " · " + synced;
        }
        return !string.IsNullOrEmpty(Account) ? Account! : synced ?? labels.ConnectedStatus;
    }

    public bool IsAnimating(ArcMotionLevel level)
        => Hairline.IsAnimating(level)
            || StatusEngine.IsAnimating(level)
            || CheckEngine.IsAnimating(level)
            || ChevronEngine.IsAnimating(level)
            || DetailsHeight.IsAnimating(level);

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;

        if (Hairline.Step(dt, level))
        {
            (HairlineSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            dirty = true;
        }
        if (StatusEngine.Step(dt, level))
        {
            (StatusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            dirty = true;
        }
        if (CheckEngine.Step(dt, level))
        {
            (CheckSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            dirty = true;
        }
        if (ChevronEngine.Step(dt, level))
        {
            (ChevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            dirty = true;
        }
        if (DetailsHeight.Step(dt, level))
        {
            ApplyDetailsStyle();
            dirty = true;
        }

        return dirty;
    }

    public void SnapAll()
    {
        Hairline.Snap();
        StatusEngine.Snap();
        CheckEngine.Snap();
        ChevronEngine.Snap();
        DetailsHeight.Snap();
        InvalidateSurfaces();
        ApplyDetailsStyle();
    }

    public void InvalidateSurfaces()
    {
        (MarkSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (StatusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (HairlineSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (CheckSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (ChevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ---- State Transitions ----

    public void SetIdle(bool animate = true)
    {
        Phase = ConnectorPhase.Idle;
        Error = null;
        Synced = 0;
        Total = null;
        IsExpanded = false;
        IsConfirming = false;
        var level = Owner.EffectiveMotionLevel;
        Hairline.Finish(complete: false, level);
        DetailsHeight.SetExpanded(false, level, animate);
        ChevronEngine.SetExpanded(false, level, animate);
        SyncVisuals(animate);
    }

    public void SetConnected(string? account, IReadOnlyList<string> scopes, long? synced, bool animate = true)
    {
        bool wasBusy = IsBusy;
        Phase = ConnectorPhase.Connected;
        Error = null;
        Account = account;
        Scopes = scopes;
        Synced = synced ?? 0;
        Total = synced;
        IsConfirming = false;

        var level = Owner.EffectiveMotionLevel;
        if (wasBusy)
        {
            Hairline.Finish(complete: true, level);
            CheckEngine.TriggerDrawIn(level);
        }
        else
        {
            CheckEngine.Snap();
        }
        SyncVisuals(animate);
    }

    public void BeginConnect(bool animate = true)
    {
        Phase = ConnectorPhase.Redirecting;
        Error = null;
        Synced = 0;
        Total = App.SyncCount;
        IsExpanded = false;
        IsConfirming = false;

        var level = Owner.EffectiveMotionLevel;
        Hairline.MoveTo(0.12, tracking: false, level);
        DetailsHeight.SetExpanded(false, level, animate);
        ChevronEngine.SetExpanded(false, level, animate);
        SyncVisuals(animate);
    }

    public void Report(ConnectorPhase phase, long? synced, long? total)
    {
        if (!IsBusy) return;
        var level = Owner.EffectiveMotionLevel;

        if (phase == ConnectorPhase.Authorizing && Phase == ConnectorPhase.Redirecting)
        {
            Phase = ConnectorPhase.Authorizing;
            Hairline.MoveTo(0.3, tracking: false, level);
            SyncVisuals(animate: true);
            return;
        }
        if (phase == ConnectorPhase.Syncing)
        {
            bool entering = Phase != ConnectorPhase.Syncing;
            Phase = ConnectorPhase.Syncing;
            if (total is { } t && t > 0)
            {
                Total = t;
            }
            Synced = synced ?? Synced;
            Hairline.MoveTo(SyncShare(Synced, Total), tracking: !entering, level);
            SyncVisuals(animate: entering);
        }
    }

    public void SetFailed(string reason, bool animate = true)
    {
        Phase = ConnectorPhase.Failed;
        Error = reason;
        Hairline.Finish(complete: false, Owner.EffectiveMotionLevel);
        SyncVisuals(animate);
    }

    public void SetDisconnecting(bool animate = true)
    {
        Phase = ConnectorPhase.Disconnecting;
        SyncVisuals(animate);
    }

    public void SetExpanded(bool expanded, bool animate = true)
    {
        if (expanded && Phase is not (ConnectorPhase.Connected or ConnectorPhase.Disconnecting))
        {
            expanded = false;
        }
        IsExpanded = expanded;
        if (!expanded)
        {
            IsConfirming = false;
        }
        var level = Owner.EffectiveMotionLevel;
        DetailsHeight.SetExpanded(expanded, level, animate);
        ChevronEngine.SetExpanded(expanded, level, animate);
        SyncVisuals(animate);
    }

    public void SetConfirming(bool confirming, bool focusCancel = false)
    {
        IsConfirming = confirming && Phase == ConnectorPhase.Connected && IsExpanded;
        SyncVisuals(animate: true);
        if (IsConfirming && focusCancel)
        {
            ConfirmCancelBtnRef.Current?.Focus();
        }
        else if (!IsConfirming && focusCancel)
        {
            DisconnectBtnRef.Current?.Focus();
        }
    }

    public void SyncVisuals(bool animate)
    {
        var labels = Owner.EffectiveLabels;
        var level = Owner.EffectiveMotionLevel;

        // 1. Compute status text & configure retained status-line engine
        string key;
        string text;
        string syncPrefix = string.Empty;
        string syncCountText = string.Empty;
        string syncReserveText = string.Empty;
        string syncNounText = string.Empty;

        switch (Phase)
        {
            case ConnectorPhase.Redirecting:
                text = labels.Redirecting(string.IsNullOrEmpty(App.Host) ? App.Name : App.Host!);
                key = "redirect";
                break;
            case ConnectorPhase.Authorizing:
                text = labels.Authorizing(App.Name);
                key = "auth";
                break;
            case ConnectorPhase.Syncing:
                syncPrefix = labels.Syncing + " ";
                syncCountText = labels.Count(Synced);
                syncReserveText = labels.Count(Math.Max(Synced, Total ?? 0));
                syncNounText = " " + Noun;
                text = labels.Syncing + " " + syncCountText + " " + Noun;
                key = "sync";
                break;
            case ConnectorPhase.Connected:
                text = ConnectedDetail();
                key = "connected:" + text;
                break;
            case ConnectorPhase.Disconnecting:
                text = labels.Disconnecting;
                key = "disconnecting";
                break;
            case ConnectorPhase.Failed:
                text = Error ?? labels.ConnectFailed;
                key = "failed:" + text;
                break;
            default:
                text = App.Description ?? string.Empty;
                key = "idle:" + text;
                break;
        }

        StatusText = text;
        if (Owner.Workspace)
        {
            Owner.SyncConsent(this);
            bool narrow = Owner.CompactWorkspace;
            if (narrow && Phase == ConnectorPhase.Connected && !string.IsNullOrEmpty(Account))
            {
                text = Account!;
                key = "connected:" + text;
            }
            _connectedLabel.Current?.SetStyleOverride("display", narrow ? "none" : "flex");
            _rowMain.Current?.SetStyleOverride("gap", narrow ? "8px" : "12px");
            _rowMain.Current?.SetStyleOverride("padding", narrow ? "0px 6px" : "0px 12px");
            _initialSync.Current?.SetStyleOverride("display", Run == 0 ? "block" : "none");
            _newSync.Current?.SetStyleOverride("display", Run > 0 ? "block" : "none");
            RowRef.Current?.SetStyleOverride("background-color", IsExpanded
                ? ArcSpecialAiParts.CssColor(ArcSpecialAiParts.ExampleTokens.Foreground, .025f) : null);
        }
        StatusEngine.Configure(key, Phase, text, syncPrefix, syncCountText, syncReserveText, syncNounText, level, animate);

        // 2. Imperative DOM updates (zero Build() calls)
        if (RowRef.Current is { } rowEl)
        {
            rowEl.SetAttributeOverride("data-phase", Phase.ToString().ToLowerInvariant());
            rowEl.SetAttributeOverride("data-expanded", IsExpanded ? "true" : "false");
            rowEl.SetAttributeOverride("data-confirming", IsConfirming ? "true" : "false");
            rowEl.SetStyleOverride("display", IsVisible ? "flex" : "none");
        }
        if (DividerRef.Current is { } divEl)
        {
            divEl.SetStyleOverride("display", Owner.Workspace || IsFirstVisible ? "none" : "block");
        }
        if (StatusSurfaceRef.Current is DrawingSurfaceElement statusSurface)
        {
            statusSurface.SetAttributeOverride("aria-label", StatusText);
            statusSurface.InvalidatePaint();
        }
        (HairlineSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (CheckSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (ChevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        // 3. Action button visibility + active data-slot management
        bool showConnect = Phase == ConnectorPhase.Idle;
        bool showRetry = Phase == ConnectorPhase.Failed;
        bool showCancel = IsBusy;
        bool showConnected = Phase is ConnectorPhase.Connected or ConnectorPhase.Disconnecting;

        ApplyActionBtn(ConnectBtnRef.Current, showConnect, "arc-connector-setup-connect", labels.ConnectApp(App.Name));
        ApplyActionBtn(RetryBtnRef.Current, showRetry, "arc-connector-setup-retry", labels.RetryApp(App.Name));
        ApplyActionBtn(CancelBtnRef.Current, showCancel, "arc-connector-setup-cancel", labels.CancelApp(App.Name));

        if (ConnectedBtnRef.Current is { } connBtn)
        {
            connBtn.SetStyleOverride("display", showConnected ? "inline-flex" : "none");
            if (Owner.Workspace) connBtn.SetStyleOverride("background-color", IsExpanded
                ? ArcSpecialAiParts.CssColor(ArcSpecialAiParts.ExampleTokens.Foreground, .05f) : null);
            connBtn.SetAttributeOverride("data-slot", showConnected ? "arc-connector-setup-connected" : "arc-connector-setup-connected-hidden");
            connBtn.SetAttributeOverride("aria-expanded", IsExpanded ? "true" : "false");
            connBtn.SetAttributeOverride("aria-label", IsExpanded ? labels.HideAccess(App.Name) : labels.ShowAccess(App.Name));
            connBtn.SetAttributeOverride("aria-disabled", Phase == ConnectorPhase.Disconnecting ? "true" : "false");
            connBtn.SetStyleOverride("opacity", Phase == ConnectorPhase.Disconnecting ? "0.6" : "1");
        }

        // 4. Disconnect vs Inline Confirmation inside details
        bool showConfirm = IsExpanded && (IsConfirming || Phase == ConnectorPhase.Disconnecting);
        bool showDisconnect = IsExpanded && !showConfirm && Phase == ConnectorPhase.Connected;

        if (DisconnectBtnRef.Current is { } discBtn)
        {
            discBtn.SetStyleOverride("display", showDisconnect ? "inline-flex" : "none");
            discBtn.SetAttributeOverride("data-slot", showDisconnect ? "arc-connector-setup-disconnect" : "arc-connector-setup-disconnect-hidden");
        }
        if (ConfirmWrapRef.Current is { } confirmWrap)
        {
            confirmWrap.SetStyleOverride("display", showConfirm ? "flex" : "none");
        }
        if (ConfirmDisconnectBtnRef.Current is { } confirmBtn)
        {
            confirmBtn.SetAttributeOverride("data-slot", showConfirm ? "arc-connector-setup-confirm-disconnect" : "arc-connector-setup-confirm-disconnect-hidden");
            confirmBtn.SetAttributeOverride("aria-disabled", Phase == ConnectorPhase.Disconnecting ? "true" : "false");
            confirmBtn.SetStyleOverride("opacity", Phase == ConnectorPhase.Disconnecting ? "0.6" : "1");
        }
        if (ConfirmCancelBtnRef.Current is { } confirmCancel)
        {
            confirmCancel.SetAttributeOverride("data-slot", showConfirm ? "arc-connector-setup-confirm-cancel" : "arc-connector-setup-confirm-cancel-hidden");
        }

        ApplyDetailsStyle();
        Owner.EnsureAnimationLoop();
    }

    private static void ApplyActionBtn(Element? btn, bool visible, string activeSlot, string ariaLabel)
    {
        if (btn is null) return;
        btn.SetStyleOverride("display", visible ? "inline-flex" : "none");
        btn.SetAttributeOverride("data-slot", visible ? activeSlot : activeSlot + "-hidden");
        btn.SetAttributeOverride("aria-label", ariaLabel);
    }

    public void ApplyDetailsStyle()
    {
        if (DetailsClipRef.Current is not { } clip) return;

        bool visible = DetailsHeight.IsVisible;
        double p = DetailsHeight.Progress;

        clip.SetAttributeOverride("data-open", IsExpanded ? "true" : "false");
        clip.SetAttributeOverride("aria-hidden", IsExpanded ? "false" : "true");

        if (!visible)
        {
            clip.SetStyleOverride("display", "none");
            clip.SetStyleOverride("max-height", "0px");
            clip.SetStyleOverride("opacity", "0");
            return;
        }

        clip.SetStyleOverride("display", "block");
        if (IsExpanded && !DetailsHeight.IsAnimating(Owner.EffectiveMotionLevel))
        {
            clip.SetStyleOverride("max-height", "none");
            clip.SetStyleOverride("opacity", "1");
        }
        else
        {
            float naturalH = DetailsInnerRef.Current is { } innerEl && innerEl.BoundingRect.IsFinite
                ? innerEl.BoundingRect.Height
                : 0f;
            if (naturalH < 24f)
            {
                // Fallback estimate before first layout pass: heading + scopes + disconnect line
                int scopeLines = Math.Max(1, Scopes.Count);
                naturalH = 24f + scopeLines * 24f + 44f + ConnectorSetupTokens.DetailsPadBottom;
            }
            float curH = MathF.Max(0f, naturalH * (float)p);
            clip.SetStyleOverride("max-height", FormattableString.Invariant($"{curH:0.##}px"));
            clip.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(p, 0.0, 1.0):0.###}"));
        }
    }

    public Node BuildRowNode(int index)
    {
        var labels = Owner.EffectiveLabels;
        string assistant = Owner.EffectiveAssistantName;

        // Top 1px divider (hidden on first visible row)
        var divider = new Div
        {
            Ref = DividerRef,
            Class = "h-px w-full bg-border-subtle shrink-0",
        };

        // 36x36 retained mark surface
        var markSurface = new DrawingSurface(PaintMark)
        {
            Ref = MarkSurfaceRef,
            Measure = MeasureMark,
            ClipToBounds = false,
            Role = Role.Image,
            Class = Owner.Workspace ? "block size-5 shrink-0 pointer-events-none select-none" : "block size-9 shrink-0 pointer-events-none select-none",
        };
        markSurface.Attributes["aria-hidden"] = "true";

        // Retained 16px status-line surface
        var statusSurface = new DrawingSurface(PaintStatus)
        {
            Ref = StatusSurfaceRef,
            Measure = MeasureStatus,
            ClipToBounds = true,
            Role = Role.Image,
            Class = "block h-4 w-full pointer-events-none select-none",
        };
        statusSurface.Attributes["data-slot"] = "arc-connector-setup-status";

        // Action buttons (all pre-mounted for 0 DOM rebuilds on phase transitions)
        var connectBtn = new UIButton(labels.Connect)
        {
            Ref = ConnectBtnRef,
            Class = "inline-flex h-8 shrink-0 cursor-pointer items-center justify-center rounded-pill border border-border bg-surface px-3 text-[13px] font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                Owner.StopAutoPlay();
                Owner.RequestAccess(this);
            },
        };
        connectBtn.Attributes["type"] = "button";

        var retryBtn = new UIButton(labels.Retry)
        {
            Ref = RetryBtnRef,
            Class = "inline-flex h-8 shrink-0 cursor-pointer items-center justify-center rounded-pill border border-border bg-surface px-3 text-[13px] font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                Owner.StopAutoPlay();
                Owner.RequestAccess(this);
            },
        };
        retryBtn.Attributes["type"] = "button";

        var cancelBtn = new UIButton(labels.Cancel)
        {
            Ref = CancelBtnRef,
            Class = "inline-flex h-8 shrink-0 cursor-pointer items-center justify-center rounded-pill border-0 bg-transparent px-3 text-[13px] font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                Owner.StopAutoPlay();
                Owner.CancelConnect(App.Id);
            },
        };
        cancelBtn.Attributes["type"] = "button";

        var checkSurface = new DrawingSurface(PaintCheck)
        {
            Ref = CheckSurfaceRef,
            Measure = static _ => new Size(ConnectorSetupTokens.ActionGlyphSize, ConnectorSetupTokens.ActionGlyphSize),
            ClipToBounds = false,
            Role = Role.Image,
            Class = "block size-3.5 shrink-0 pointer-events-none",
        };
        checkSurface.Attributes["aria-hidden"] = "true";

        var chevronSurface = new DrawingSurface(PaintChevron)
        {
            Ref = ChevronSurfaceRef,
            Measure = static _ => new Size(ConnectorSetupTokens.ActionGlyphSize, ConnectorSetupTokens.ActionGlyphSize),
            ClipToBounds = false,
            Role = Role.Image,
            Class = "block size-3.5 shrink-0 pointer-events-none",
        };
        chevronSurface.Attributes["aria-hidden"] = "true";

        var connectedBtn = new UIButton
        {
            Ref = ConnectedBtnRef,
            Class = "inline-flex h-8 shrink-0 cursor-pointer items-center gap-1.5 rounded-pill border border-border bg-transparent px-3 text-[13px] font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                Owner.StopAutoPlay();
                if (Phase == ConnectorPhase.Connected)
                {
                    Owner.SetAccessOpen(App.Id, !IsExpanded);
                }
            },
            Children =
            [
                checkSurface,
                new Div
                {
                    Ref = _connectedLabel,
                    Class = "flex items-center",
                    Children = [new UIText(labels.Connected) { Class = "leading-none" }],
                },
                chevronSurface,
            ],
        };
        if (Owner.Workspace)
        {
            connectBtn.Class = retryBtn.Class = "inline-flex h-8 shrink-0 cursor-pointer items-center justify-center rounded-[12px] border border-border-subtle bg-surface px-3 text-[13px] font-medium hover:bg-surface-muted";
            connectedBtn.Class = "inline-flex h-8 shrink-0 cursor-pointer items-center gap-2 rounded-[12px] px-2 text-[13px] text-secondary font-medium hover:bg-surface-muted";
        }
        connectedBtn.Attributes["type"] = "button";

        // 2px progress hairline along the bottom edge of the 60px row
        var hairlineSurface = new DrawingSurface(PaintHairline)
        {
            Ref = HairlineSurfaceRef,
            Measure = MeasureHairline,
            ClipToBounds = true,
            Role = Role.Image,
            Class = "block h-0.5 w-full pointer-events-none",
        };
        hairlineSurface.Attributes["data-slot"] = "arc-connector-setup-hairline";
        hairlineSurface.Attributes["aria-hidden"] = "true";

        // 60px main row band
        var mainBand = new Div
        {
            Class = Owner.Workspace ? "relative flex h-[62px] w-full flex-col justify-between" : "relative flex h-[60px] w-full flex-col justify-between",
            Children =
            [
                divider,
                new Div
                {
                    Ref = _rowMain,
                    Class = "flex flex-1 items-center gap-3 min-w-0",
                    Children =
                    [
                        markSurface,
                        new Div
                        {
                            Class = "flex min-w-0 flex-1 flex-col justify-center gap-0.5",
                            Children =
                            [
                                new UIText(App.Name) { Class = Owner.Workspace ? "truncate text-[13px] font-medium leading-[18px]" : "truncate text-sm font-medium leading-5 text-foreground" },
                                statusSurface,
                            ],
                        },
                        new Div
                        {
                            Class = "flex shrink-0 items-center justify-end",
                            Children = [connectBtn, retryBtn, cancelBtn, connectedBtn],
                        },
                    ],
                },
                hairlineSurface,
            ],
        };

        // Access details drawer (spring-animated max-height + opacity)
        RenderedScopes = Scopes;
        var scopeNodes = new NodeList();
        if (Scopes.Count == 0)
        {
            scopeNodes.Add(new UIText(labels.NoScopes) { Class = "text-[13px] leading-5 text-secondary" });
        }
        else
        {
            for (int i = 0; i < Scopes.Count; i++)
            {
                scopeNodes.Add(new Div
                {
                    Key = "scope-" + i.ToString(CultureInfo.InvariantCulture),
                    Class = "flex items-start gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Check, "mt-0.5 size-4 shrink-0 text-success pointer-events-none"),
                        new UIText(Scopes[i]) { Class = "min-w-0 flex-1 text-[13px] leading-5 text-secondary" },
                    ],
                });
            }
        }

        var disconnectBtn = new UIButton(labels.Disconnect)
        {
            Ref = DisconnectBtnRef,
            Class = "-ml-3 inline-flex h-8 cursor-pointer items-center rounded-pill border-0 bg-transparent px-3 text-[13px] font-medium text-danger transition-colors hover:bg-danger-subtle focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                Owner.StopAutoPlay();
                Owner.RequestDisconnect(this);
            },
        };
        if (Owner.Workspace)
        {
            disconnectBtn.Class = "inline-flex h-8 shrink-0 cursor-pointer items-center rounded-[12px] border border-border-subtle bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted";
            disconnectBtn.Attributes["aria-label"] = labels.Disconnect + " " + App.Name;
        }
        disconnectBtn.Attributes["type"] = "button";

        var confirmCancelBtn = new UIButton(labels.Cancel)
        {
            Ref = ConfirmCancelBtnRef,
            Class = "inline-flex h-8 shrink-0 cursor-pointer items-center rounded-pill border-0 bg-transparent px-3 text-[13px] font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                Owner.StopAutoPlay();
                SetConfirming(false, focusCancel: true);
            },
        };
        confirmCancelBtn.Attributes["type"] = "button";

        var confirmDisconnectBtn = new UIButton(labels.ConfirmDisconnectButton)
        {
            Ref = ConfirmDisconnectBtnRef,
            Class = "inline-flex h-8 shrink-0 cursor-pointer items-center rounded-pill border border-danger/30 bg-danger px-3 text-[13px] font-medium text-accent-foreground transition-colors hover:opacity-90 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                Owner.StopAutoPlay();
                if (Phase == ConnectorPhase.Connected)
                {
                    Owner.Disconnect(App.Id);
                }
            },
        };
        confirmDisconnectBtn.Attributes["type"] = "button";
        confirmDisconnectBtn.Attributes["aria-label"] = labels.ConfirmDisconnectButton + " " + App.Name;

        var confirmWrap = new Div
        {
            Ref = ConfirmWrapRef,
            Class = "flex w-full items-center gap-1.5",
            Children =
            [
                new UIText(labels.ConfirmDisconnect(App.Name, assistant))
                {
                    Class = "min-w-0 flex-1 truncate text-[13px] text-foreground",
                },
                confirmCancelBtn,
                confirmDisconnectBtn,
            ],
        };

        var detailsInner = new Div
        {
            Ref = DetailsInnerRef,
            Style = Owner.Workspace ? "padding:0px 12px 12px 44px" : null,
            Class = Owner.Workspace ? "flex flex-col gap-1.5" : "flex flex-col gap-1.5 pl-12 pb-3.5",
            Children =
            [
                new UIText(labels.ScopesHeading(assistant))
                {
                    Class = "truncate text-xs font-medium text-muted",
                },
                new Div
                {
                    Class = Owner.Workspace ? "flex flex-col gap-1" : "flex flex-col gap-0.5",
                    Children = scopeNodes,
                },
                new Div
                {
                    Class = Owner.Workspace ? "mt-1.5 flex flex-wrap items-center justify-between gap-1 border-t border-border-subtle pt-3"
                        : "mt-2 flex flex-wrap items-center justify-between gap-1",
                    Children = Owner.Workspace
                        ? [
                            new UIText("Synced 12 min ago") { Ref = _initialSync, Class = "text-xs text-muted" },
                            new UIText("Synced just now") { Ref = _newSync, Class = "text-xs text-muted" },
                            disconnectBtn, confirmWrap,
                        ] : [disconnectBtn, confirmWrap],
                },
            ],
        };

        var detailsClip = new Div
        {
            Ref = DetailsClipRef,
            Class = "overflow-hidden",
            Children = [detailsInner],
        };
        detailsClip.Attributes["data-slot"] = "arc-connector-setup-details";

        var row = new Div
        {
            Key = "conn-row-" + App.Id + "-" + index.ToString(CultureInfo.InvariantCulture),
            Ref = RowRef,
            Class = Owner.Workspace ? "flex w-full flex-col rounded-[14px] hover:bg-surface-muted" : "flex w-full flex-col",
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && IsConfirming)
                {
                    SetConfirming(false, focusCancel: true);
                    e.StopPropagation();
                }
            },
            Children = [mainBand, detailsClip],
        };
        row.Attributes["data-slot"] = "arc-connector-setup-row";
        row.Attributes["data-app-id"] = App.Id;
        row.Attributes["role"] = "listitem";
        row.Attributes["aria-label"] = App.Name;
        return row;
    }
}
