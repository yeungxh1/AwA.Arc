using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>An action row inside a mobile <see cref="ActionSheet"/>.</summary>
public sealed record ActionSheetItem(
    string Label,
    SvgDocument? Icon = null,
    bool Destructive = false,
    bool Disabled = false,
    Action? OnClick = null);

/// <summary>
/// Bottom mobile action sheet with optional title/message header, grouped 44px+ action rows,
/// separated Cancel pill, backdrop dismiss, haptics, and <see cref="MobileBackNavigation"/> integration.
/// </summary>
public sealed partial class ActionSheet : Component
{
    private static int s_nextId;
    private readonly string _idBase = "arc-mobile-action-sheet-" + Interlocked.Increment(ref s_nextId).ToString(CultureInfo.InvariantCulture);
    private readonly ControllableState<bool> _open = new();
    private IDisposable? _backRegistration;

    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public string? Title { get; set; }
    public string? Message { get; set; }
    public IReadOnlyList<ActionSheetItem>? Actions { get; set; }
    public string? CancelLabel { get; set; } = "Cancel";
    public bool DismissOnBackdrop { get; set; } = true;
    public Action<ActionSheetItem>? OnActionInvoked { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _backRegistration?.Dispose();
        _backRegistration = null;
    }

    protected override Node Build()
    {
        bool isOpen = _open.Sync(Open, DefaultOpen, OpenChanged);
        bool dismissible = DismissOnBackdrop;

        UseEffect(() =>
        {
            _backRegistration?.Dispose();
            _backRegistration = null;
            if (isOpen)
            {
                _backRegistration = MobileBackNavigation.Register(MobileBackPriority.Overlay, () =>
                {
                    if (!(_open.Value)) return false;
                    if (DismissOnBackdrop)
                    {
                        _open.Set(false);
                    }
                    return true;
                });
            }
            return () =>
            {
                _backRegistration?.Dispose();
                _backRegistration = null;
            };
        }, isOpen, dismissible);

        if (!isOpen)
        {
            return new Fragment();
        }

        string? titleId = null;
        string? descId = null;
        var groupChildren = new NodeList();
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Message))
        {
            var headerLines = new NodeList();
            if (!string.IsNullOrEmpty(Title))
            {
                titleId = _idBase + "-title";
                var titleNode = new UIText(Title)
                {
                    Class = "text-[13px] font-semibold text-foreground text-center",
                };
                titleNode.Attributes["id"] = titleId;
                headerLines.Add(titleNode);
            }
            if (!string.IsNullOrEmpty(Message))
            {
                descId = _idBase + "-desc";
                var msgNode = new UIText(Message)
                {
                    Class = "text-xs text-secondary text-center leading-relaxed",
                };
                msgNode.Attributes["id"] = descId;
                headerLines.Add(msgNode);
            }
            var header = new Div
            {
                Class = "flex flex-col items-center gap-1 px-4 py-3.5 border-b border-border-subtle",
                Children = headerLines,
            };
            header.Attributes["data-slot"] = "arc-mobile-action-sheet-header";
            groupChildren.Add(header);
        }

        if (Actions is { Count: > 0 })
        {
            for (int i = 0; i < Actions.Count; i++)
            {
                var action = Actions[i];
                if (i > 0)
                {
                    var sep = new Div { Class = "h-px bg-border-subtle" };
                    sep.Attributes["aria-hidden"] = "true";
                    groupChildren.Add(sep);
                }

                var rowContent = new NodeList();
                if (action.Icon is not null)
                {
                    rowContent.Add(MobileParts.Glyph(action.Icon, "size-5 shrink-0 pointer-events-none"));
                }
                rowContent.Add(new UIText(action.Label));

                var itemBtn = new UIButton
                {
                    Key = "action-" + i.ToString(CultureInfo.InvariantCulture),
                    Disabled = action.Disabled,
                    Class = MobileParts.Cn(
                        "arc-mobile-row-press flex w-full min-h-[52px] items-center justify-center gap-2 border-0 bg-transparent px-4 py-3 text-[16px] font-medium outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none",
                        action.Destructive ? "text-danger" : "text-accent"),
                    Children = rowContent,
                    OnClick = e =>
                    {
                        if (action.Disabled)
                        {
                            e.PreventDefault();
                            return;
                        }
                        Haptics.Trigger(action.Destructive ? HapticKind.Warning : HapticKind.Light);
                        action.OnClick?.Invoke();
                        OnActionInvoked?.Invoke(action);
                        _open.Set(false);
                    },
                };
                itemBtn.Attributes["type"] = "button";
                itemBtn.Attributes["data-slot"] = "arc-mobile-action-sheet-item";
                if (action.Destructive) itemBtn.Attributes["data-destructive"] = "true";
                MobileParts.TouchTarget(itemBtn);
                groupChildren.Add(itemBtn);
            }
        }

        var actionsCard = new Div
        {
            Class = "flex w-full flex-col overflow-hidden rounded-[18px] border border-border bg-surface-raised shadow-floating",
            Children = groupChildren,
        };
        actionsCard.Attributes["data-slot"] = "arc-mobile-action-sheet-group";

        var stackChildren = new NodeList { actionsCard };

        if (!string.IsNullOrEmpty(CancelLabel))
        {
            string cancelLabel = string.Equals(CancelLabel, "Cancel", StringComparison.Ordinal)
                ? ArcLocalization.Text(this, "arc.Mobile.ActionSheet.Cancel", "Cancel")
                : CancelLabel;
            var cancelBtn = new UIButton
            {
                Class = "arc-mobile-press flex w-full min-h-[52px] items-center justify-center rounded-[18px] border border-border bg-surface-raised px-4 py-3 text-[16px] font-semibold text-foreground shadow-floating outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring",
                Children = [new UIText(cancelLabel)],
                OnClick = _ =>
                {
                    Haptics.Trigger(HapticKind.Light);
                    _open.Set(false);
                },
            };
            cancelBtn.Attributes["type"] = "button";
            cancelBtn.Attributes["data-slot"] = "arc-mobile-action-sheet-cancel";
            MobileParts.TouchTarget(cancelBtn);
            stackChildren.Add(cancelBtn);
        }

        var panel = new Div
        {
            Class = "arc-mobile-sheet relative z-10 mx-auto flex w-full max-w-[500px] flex-col gap-2.5 p-3",
            Children = stackChildren,
        };
        panel.Attributes["data-slot"] = "arc-mobile-action-sheet-panel";
        panel.Attributes["role"] = "dialog";
        panel.Attributes["aria-modal"] = "true";
        if (titleId is not null)
        {
            panel.Attributes["aria-labelledby"] = titleId;
        }
        if (descId is not null)
        {
            panel.Attributes["aria-describedby"] = descId;
        }

        var scrim = new Div
        {
            Class = "absolute inset-0 bg-scrim",
            OnPointerDown = _ =>
            {
                if (dismissible)
                {
                    _open.Set(false);
                }
            },
        };
        scrim.Attributes["data-slot"] = "arc-mobile-action-sheet-scrim";

        var root = new Div
        {
            Children = [scrim, panel],
            OnKeyDown = e =>
            {
                if (e.Key == "Escape" && dismissible)
                {
                    e.PreventDefault();
                    _open.Set(false);
                }
            },
        };
        root.Attributes["data-state"] = "open";

        var styledRoot = MobileParts.Style(
            root,
            "arc-mobile-action-sheet",
            "fixed inset-0 z-50 flex flex-col justify-end",
            Class,
            Rest);

        return new FocusScope
        {
            Active = true,
            Loop = true,
            Trapped = true,
            Children = [styledRoot],
        };
    }
}
