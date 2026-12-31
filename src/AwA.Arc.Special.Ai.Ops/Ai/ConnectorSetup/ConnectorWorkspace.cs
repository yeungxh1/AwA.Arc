using System;
using System.Linq;
using AwAUI;
using AwAUI.UI;
using DialogPrimitive = AwAUI.Controls.Primitives.Dialog;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class ConnectorSetup
{
    internal bool Workspace => ShowsSimulation && EffectiveSimulation is { Workspace: true };
    private readonly State<int> _connectedCount = new(-1);
    private WorkspaceConsent? _consent;
    private readonly State<bool> _stackHeading = new(false);
    internal bool CompactWorkspace => Workspace && _stackHeading.Peek();

    private void LayoutWorkspace(float width)
    {
        if (!Workspace || width <= 1) return;
        // The layout probe fills the area inside the two one-pixel borders.
        bool narrow = width <= 456;
        if (narrow == _stackHeading.Peek()) return;
        _stackHeading.Value = narrow;
        foreach (var row in _rows) row.SyncVisuals(animate: false);
    }

    private bool _approvalRequested;

    internal void SyncConsent(ConnectorSetupRowController row) => _consent?.Sync(row);

    /// <summary>Interactive local simulation with a permission preview and a live connected-app count.</summary>
    public static ConnectorSetup CreateWorkspace() => new()
    {
        Simulation = ConnectorSetupSimulation.CreateWorkspace(),
        AutoPlay = false,
        IsFooterVisible = false,
        Labels = new()
        {
            ShowAccess = name => $"{name} connected. Show access details",
            HideAccess = name => $"{name} connected. Hide access details",
            Synced = (count, noun) => $"{count} {noun}",
            Redirecting = host => $"Opening {host}",
        },
    };

    internal void RequestAccess(ConnectorSetupRowController row)
    {
        if (Workspace && IsSimulated && _consent is not null) _consent.Preview(row);
        else StartConnect(row.App.Id);
    }

    internal void RequestDisconnect(ConnectorSetupRowController row)
    {
        if (Workspace && DisconnectHandler is null && _consent is not null) _consent.Preview(row);
        else row.SetConfirming(true, focusCancel: true);
    }

    private sealed partial class WorkspaceHeading : Component
    {
        public required ConnectorSetup Owner { get; init; }
        public required string Title { get; init; }

        protected override Node Build()
        {
            bool narrow = Owner._stackHeading.Value;
            int count = Owner._connectedCount.Value;
            if (count < 0) count = Owner._rows.Count(row => row.Phase == ConnectorPhase.Connected);
            int total = Owner._rows.Count;
            var badge = new Div
            {
                Class = "inline-flex shrink-0 items-center gap-1 rounded-full border border-accent/15 bg-accent/[0.06] px-2 text-xs font-medium text-accent",
                Style = narrow ? "height:24px" : "height:30px",
                AriaLabel = $"{count} of {total} connected",
                Children =
                [
                    new AnimatedCounter { Class = "text-accent font-medium", Value = count, Format = "N0", IsInstant = Owner.EffectiveMotionLevel != ArcMotionLevel.Full },
                    new UIText($"of {total} connected"),
                ],
            };
            badge.Attributes["data-slot"] = "arc-connector-setup-count";
            return new Div
            {
                Class = narrow ? "flex flex-col items-start gap-1 px-3" : "flex items-start justify-between gap-4 px-3",
                Children = [new UIText(Title) { Class = "truncate text-sm font-medium", Style = "line-height:15px;height:15px" }, badge],
            };
        }
    }

    private sealed partial class WorkspaceConsent : Component
    {
        public required ConnectorSetup Owner { get; init; }
        private readonly State<ConnectorSetupRowController?> _request = new(null);
        private readonly State<ConnectorPhase> _phase = new(ConnectorPhase.Idle);
        private readonly Ref<Element> _status = new();
        private readonly Ref<Element> _track = new();
        private IDisposable? _dismiss;
        private bool _disconnect;
        private readonly Ref<Element> _keep = new();

        protected override void OnMount() => Owner._consent = this;
        protected override void OnUnmount()
        {
            _dismiss?.Dispose();
            if (ReferenceEquals(Owner._consent, this)) Owner._consent = null;
        }

        internal void Preview(ConnectorSetupRowController row)
        {
            _dismiss?.Dispose();
            _disconnect = row.Phase == ConnectorPhase.Connected;
            _phase.Value = row.Phase;
            _request.Value = row;
        }

        private void Close()
        {
            _dismiss?.Dispose();
            _dismiss = null;
            var row = _request.Peek();
            _request.Value = null;
            if (_disconnect) return;
            if (row is { IsBusy: true }) Owner.CancelConnect(row.App.Id);
            else if (row is { Phase: ConnectorPhase.Connected }) Owner.SetAccessOpen(row.App.Id, true);
        }

        internal void Sync(ConnectorSetupRowController row)
        {
            if (!ReferenceEquals(_request.Peek(), row)) return;
            if (_phase.Peek() != row.Phase)
            {
                _phase.Value = row.Phase;
                if (_disconnect && row.Phase != ConnectorPhase.Disconnecting)
                {
                    Close();
                    return;
                }
                if (row.Phase == ConnectorPhase.Connected)
                    _dismiss = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(620), Close);
            }
            (_status.Current as DrawingSurfaceElement)?.InvalidatePaint();
            (_track.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        private static Div Mark(Node icon) => new()
        {
            Class = "inline-flex size-11 shrink-0 items-center justify-center rounded-[14px] border border-border",
            Children = [icon],
        };

        protected override Node Build()
        {
            var row = _request.Value;
            if (row is null) return new Fragment();
            var app = row.App;
            var phase = _phase.Value;
            if (_disconnect) return DisconnectPrompt(row, phase == ConnectorPhase.Disconnecting);
            bool idle = phase is ConnectorPhase.Idle or ConnectorPhase.Failed;
            bool connected = phase == ConnectorPhase.Connected;
            bool failed = phase == ConnectorPhase.Failed;

            var scopes = new Div { Class = "flex flex-col gap-1.5" };
            scopes.Children.Add(new UIText($"{Owner.EffectiveAssistantName} will be able to") { Class = "text-xs text-muted" });
            foreach (string scope in app.Scopes ?? [])
            {
                scopes.Children.Add(new Div
                {
                    Class = "flex items-start gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Check, "mt-0.5 size-4 shrink-0 text-success"),
                        new UIText(scope) { Class = "min-w-0 flex-1 text-[13px] leading-5 text-secondary" },
                    ],
                });
            }
            var confirm = new UIButton
            {
                Style = $"background-color:{ArcSpecialAiParts.CssColor(ArcSpecialAiParts.ExampleTokens.Accent)};color:#fff",
                Class = "inline-flex h-8 shrink-0 items-center justify-center rounded-[13px] px-3.5 text-[13px] font-medium cursor-pointer",
                OnClick = _ =>
                {
                    // The built-in modal is solely for the local simulation.
                    if (idle && Owner.IsSimulated) Owner.StartConnect(app.Id);
                },
                Children = [new UIText(failed ? "Try again" : "Continue")],
            };
            confirm.Attributes["data-slot"] = "arc-connector-setup-continue";
            if (!idle)
            {
                confirm.Attributes["aria-disabled"] = "true";
                confirm.Class += " opacity-50";
            }
            var cancel = new UIButton(Owner.EffectiveLabels.Cancel)
            {
                Class = "inline-flex h-8 shrink-0 items-center px-2 text-[13px] font-medium text-secondary cursor-pointer",
                OnClick = _ => Close(),
            };
            cancel.Attributes["data-slot"] = "arc-connector-setup-dismiss";
            var progress = new DrawingSurface(row.PaintStatus)
            {
                Class = "h-5 min-w-0 flex-1",
                Ref = _status,
                Role = Role.Status,
                AriaLabel = row.StatusText,
            };
            return Modal(row, "Connect " + app.Name, app.Account ?? app.Name,
            [
                new Div
                {
                    Class = "flex items-center gap-2.5",
                    Children =
                    [
                        Mark(ArcSpecialAiParts.Glyph(app.Glyph ?? ArcIcons.Link, "size-[22px]")),
                        new DrawingSurface(row.PaintHairline) { Ref = _track, Class = "h-0.5 min-w-0 flex-1 bg-border-subtle" },
                        Mark(ArcSpecialAiParts.Glyph(connected ? ArcIcons.Check : ArcIcons.Link, connected ? "size-4 text-success" : "size-4 text-muted")),
                    ],
                },
                scopes,
                new Div
                {
                    Class = "flex min-h-8 flex-wrap items-center gap-2",
                    Children =
                    [
                        (idle && !failed) || connected ? new UIText(connected ? Owner.EffectiveLabels.Connected : "Disconnect anytime")
                        {
                            Class = "min-w-0 flex-1 text-xs " + (connected ? "text-success" : "text-muted"),
                        } : progress,
                        cancel, confirm,
                    ],
                },
            ]);
        }

        private Node DisconnectPrompt(ConnectorSetupRowController row, bool busy)
        {
            var keep = new UIButton("Keep")
            {
                Ref = _keep,
                Class = "inline-flex h-8 items-center rounded-[12px] border border-border bg-surface px-3 text-[13px] font-medium cursor-pointer hover:bg-surface-muted",
                OnClick = _ => { if (!busy) Close(); },
            };
            keep.Attributes["data-slot"] = "arc-connector-setup-confirm-cancel";
            var disconnect = new UIButton
            {
                AriaLabel = Owner.EffectiveLabels.Disconnect,
                Class = "inline-flex h-8 w-24 items-center justify-center rounded-[12px] border border-border text-[13px] font-medium text-danger cursor-pointer hover:bg-surface-muted",
                OnClick = _ =>
                {
                    if (!busy && Owner.DisconnectHandler is null) Owner.Disconnect(row.App.Id);
                },
                Children = [busy ? new ArcSpinner { Class = "size-4 text-danger" } : new UIText(Owner.EffectiveLabels.Disconnect)],
            };
            disconnect.Attributes["data-slot"] = "arc-connector-setup-confirm-disconnect";
            if (busy)
            {
                keep.Attributes["aria-disabled"] = disconnect.Attributes["aria-disabled"] = "true";
                keep.Class += " opacity-50";
                disconnect.Class += " bg-surface-muted";
            }
            return Modal(row, $"Disconnect {row.App.Name}?", $"{Owner.EffectiveAssistantName} loses access to {row.Account ?? row.App.Name}.",
            [
                new Div { Class = "flex justify-end gap-1", Children = [keep, disconnect] },
            ]);
        }

        private Node Modal(ConnectorSetupRowController row, string title, string description, NodeList body)
        {
            var heading = new Div
            {
                Class = "flex items-start justify-between gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col gap-1.5",
                        Children =
                        [
                            new DialogTitle { Class = "text-[15px] font-medium leading-5", Children = [new UIText(title)] },
                            new DialogDescription { Class = "text-[13px] leading-[18px] text-secondary", Children = [new UIText(description)] },
                        ],
                    },
                    new UIButton
                    {
                        AriaLabel = "Close",
                        Class = "inline-flex size-6 items-center justify-center rounded-full cursor-pointer hover:bg-surface-muted",
                        OnClick = _ => Close(),
                        Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-4 text-secondary")],
                    },
                ],
            };
            var panel = new DialogPrimitive.Content
            {
                Attributes = new AttributeDictionary
                {
                    ["data-slot"] = "arc-connector-setup-dialog",
                    ["class"] = "fixed top-1/2 left-1/2 z-50 flex -translate-x-1/2 -translate-y-1/2 flex-col gap-[18px] rounded-[24px] border border-border bg-surface p-5 text-foreground shadow-floating outline-none data-[state=open]:animate-arc-dialog-in data-[state=closed]:animate-arc-dialog-out",
                    ["style"] = ArcSpecialAiParts.ExampleStyle + "width:calc(100% - 24px);max-width:400px;gap:18px",
                },
                OnOpenAutoFocus = e =>
                {
                    if (!_disconnect) return;
                    e.PreventDefault();
                    _keep.Current?.Focus();
                },
                OnCloseAutoFocus = e =>
                {
                    e.PreventDefault();
                    var target = row.Phase switch
                    {
                        ConnectorPhase.Connected => _disconnect ? row.DisconnectBtnRef : row.ConnectedBtnRef,
                        ConnectorPhase.Failed => row.RetryBtnRef,
                        _ => row.ConnectBtnRef,
                    };
                    target.Current?.Focus();
                },
                Children = [heading, .. body],
            };
            var backdrop = new DialogPrimitive.Overlay
            {
                Attributes = new AttributeDictionary
                {
                    ["data-slot"] = "arc-connector-setup-backdrop",
                    ["style"] = "background-color:rgba(0,0,0,0.2)",
                    ["class"] = "fixed inset-0 z-50 data-[state=open]:animate-arc-backdrop-in data-[state=closed]:animate-arc-backdrop-out",
                },
            };
            return new Dialog
            {
                Open = true,
                OpenChanged = open => { if (!open) Close(); },
                Children = [new DialogPrimitive.Portal { Children = [backdrop, panel] }],
            };
        }
    }
}
