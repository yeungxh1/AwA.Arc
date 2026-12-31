using System;
using System.Globalization;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class TeamSwitcher
{
    private bool _directory;
    private UIRoot? _directoryRoot;
    private readonly ScrollController _directoryScroll = new();
    private WorkspaceForm? _createForm;
    private WorkspaceForm? _joinForm;
    private ArcDesignTokens Palette => _directory ? ArcSpecialAiParts.ExampleTokens : ArcThemeManager.PeekTokens();

    /// <summary>Creates the open workspace picker with simulated create, invite and switch operations.</summary>
    public static TeamSwitcher CreateWorkspaces() => new()
    {
        _directory = true,
        DefaultOpen = true,
        SimulatedDelay = TimeSpan.FromMilliseconds(600),
        Simulation = new TeamSwitcherSimulation
        {
            Workspaces =
            [
                Branded("linear", "Linear", "Enterprise", 214, "Admin", 0x5e6ad2, AiMarks.LinearMono),
                Branded("vercel", "Vercel", "Pro", 38, "Owner", 0x000000, AiMarks.Vercel),
                Branded("stripe", "Stripe", "Enterprise", 1240, "Member", 0x635bff,
                    Mark("M19 3v5q-6-3-8-1-1 1 4 3c8 3 6 12-3 12q-4 0-8-2v-5q8 4 10 1 0-1-5-3C0 10 3 2 12 2q4 0 7 1")),
                Branded("figma", "Figma", "Organization", 96, "Member", 0x1f1f1f, AiMarks.Figma),
                Branded("supabase", "Supabase", "Team", 52, "Billing", 0x1c1c1c,
                    GrowthMarks.Supabase),
                Branded("raycast", "Raycast", "Pro", 24, "Guest", 0xff6363,
                    GrowthMarks.Raycast),
            ],
            Invites =
            [
                new()
                {
                    Code = "https://resend.com/invite/7HK2-QPLM",
                    Workspace = Branded("resend", "Resend", "Pro", 18, "Member", 0,
                        GrowthMarks.Resend),
                },
                new()
                {
                    Code = "https://notion.so/invite/a91f-22cd",
                    Workspace = Branded("notion", "Notion", "Business", 410, "Member", 0xffffff, AiMarks.Notion)
                        with { TileForeground = Color.Black },
                },
            ],
        },
        Labels = new TeamSwitcherLabels
        {
            Switching = "Switching workspace",
            Search = "Find a workspace",
            NoMatches = query => $"No workspaces match “{query}”",
            NamePlaceholder = "Northwind Labs",
            NameRequired = "Give the workspace a name",
            Back = "Back to workspaces",
            InvitePlaceholder = "https://resend.com/invite/…",
            InviteInvalid = "That doesn't look like an invite link",
            InviteRequired = "Paste an invite link or code",
            InviteLabel = "Invite link or code",
            Create = "Create workspace",
            Join = "Join workspace",
        },
    };

    private static TeamSwitcherWorkspace Branded(string id, string name, string plan, int members, string role,
        int rgb, SvgDocument? logo) => new(id, name, plan, members, role)
    {
        TileBackground = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb),
        TileForeground = Color.White,
        Logo = logo,
    };

    private static SvgDocument Mark(string path, string fill = "currentColor") => SvgDocument.Parse(
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24'><path fill='{fill}' d='{path}'/></svg>");

    private string DirectoryTrigger(TeamSwitcherWorkspace? shown)
    {
        var labels = EffectiveLabels;
        if (shown is null) return labels.NoWorkspace;
        if (!_directory) return labels.Trigger(shown.Name, shown.Plan);
        string details = _pending is not null ? "Switching." : labels.PlanLine(shown.Plan, shown.Members);
        return $"Workspace: {shown.Name}. {details}";
    }

    private void OnOutsidePointer(PointerEvent e)
    {
        if (_isOpen && e.Target is Element target && _rootRef.Current?.IsInclusiveAncestorOf(target) != true)
            Close(returnFocus: false);
    }

    private static Div ShortcutCaps(int number)
    {
        static Div Cap(string text) => new()
        {
            Class = "inline-flex h-[18px] min-w-[18px] items-center justify-center rounded-[6px] border border-border bg-surface px-1 text-[11px] text-secondary shadow-resting",
            Children = [text == "⌘" ? ArcSpecialAiParts.Glyph(ArcIcons.Command, "size-3 shrink-0") : new UIText(text)],
        };
        var caps = new Div
        {
            Class = "flex h-5 items-center justify-end gap-0.5",
            Children = [Cap(s_mac ? "⌘" : "Ctrl"), Cap(number.ToString(CultureInfo.InvariantCulture))],
        };
        caps.Attributes["data-slot"] = "arc-team-switcher-keycap";
        return caps;
    }

    private string? SampleLink()
    {
        foreach (var invite in SimulatedInvites)
        {
            if (invite.Workspace is not { } candidate) continue;
            bool added = _added.Exists(w => w.Id == candidate.Id);
            if (!added) return invite.Code;
        }
        return null;
    }

    private TeamSwitcherWorkspace? InvitePreview(string raw)
    {
        string code = TeamSwitcherLogic.InviteCode(raw);
        foreach (var invite in SimulatedInvites)
            if (code.Length > 0 && TeamSwitcherLogic.InviteCode(invite.Code) == code) return invite.Workspace;
        string link = raw.Trim();
        if (!link.Contains("://", StringComparison.Ordinal)) link = "https://" + link;
        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http") ||
            !uri.Host.Contains('.') || uri.AbsolutePath.Trim('/').Length == 0) return null;
        string host = uri.Host.StartsWith("www.", StringComparison.Ordinal) ? uri.Host[4..] : uri.Host;
        string name = host.Split('.')[0];
        if (name.Length == 0) return null;
        return new TeamSwitcherWorkspace(name, char.ToUpperInvariant(name[0]) + name[1..], "Team", null, "Member")
        {
            Logo = ArcIcons.Users,
            TileBackground = Color.FromRgb(23, 23, 23),
            TileForeground = Color.White,
        };
    }

    private TeamSwitcherWorkspace DirectorySubmission(TeamSwitcherAddKind kind, string value)
    {
        if (kind == TeamSwitcherAddKind.Created)
        {
            var id = TeamSwitcherLogic.Slug(value, EffectiveWorkspaces);
            return Branded(id, value, "Free", 1, "Owner", 0x171717, ArcIcons.Users);
        }
        var workspace = InvitePreview(value) ?? throw new InvalidOperationException(EffectiveLabels.InviteInvalid);
        foreach (var existing in EffectiveWorkspaces)
            if (existing.Id == workspace.Id) throw new InvalidOperationException(EffectiveLabels.AlreadyMember(workspace.Name));
        return workspace;
    }

    // Only this form observes typing and validation. The list and the animated trigger
    // stay mounted and can continue their exit animation independently.
    private sealed partial class WorkspaceForm : Component
    {
        public required TeamSwitcher Owner { get; init; }
        public bool Creating { get; init; }

        protected override void OnMount()
        {
            if (Creating) Owner._createForm = this;
            else Owner._joinForm = this;
        }

        protected override void OnUnmount()
        {
            if (Creating) Owner._createForm = null;
            else Owner._joinForm = null;
        }

        internal void Refresh()
        {
            if (IsMounted) Invalidate();
        }

        protected override Node Build()
        {
            var labels = Owner.EffectiveLabels;
            string slot = Creating ? "arc-team-switcher-create-" : "arc-team-switcher-join-";
            string title = Creating ? labels.CreateWorkspace : labels.JoinWorkspace;
            string value = Creating ? Owner._createInput : Owner._joinInput;
            string field = Creating ? labels.NameLabel : labels.InviteLabel;
            string? error = Creating ? Owner._createError : Owner._joinError;
            bool busy = Owner._isSubmitting;
            string submit = Creating ? labels.Create : labels.Join;
            var back = new UIButton
            {
                Class = "flex size-8 items-center justify-center rounded-[10px] text-secondary hover:bg-surface-muted cursor-pointer",
                AriaLabel = labels.Back,
                OnClick = _ => Owner.BackToList(),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.ArrowLeft, "size-4")],
            };
            back.Attributes["data-slot"] = slot + "back";
            var input = new UIInput
            {
                Ref = Creating ? Owner._nameInputRef : Owner._inviteInputRef,
                Value = value,
                Placeholder = Creating ? labels.NamePlaceholder : labels.InvitePlaceholder,
                Class = "h-[38px] w-full rounded-[14px] border bg-surface px-3 text-[13px] text-foreground placeholder:text-muted outline-none " +
                    (error is null ? "border-border focus:border-accent" : "border-danger"),
                ReadOnly = busy,
                OnInput = e =>
                {
                    if (Creating) Owner.SetCreateName(e.Value ?? "");
                    else Owner.SetJoinInvite(e.Value ?? "");
                },
                OnKeyDown = Owner.OnFormKeyDown,
            };
            input.Attributes["aria-invalid"] = error is null ? "false" : "true";
            input.Attributes["aria-label"] = field;
            input.Attributes["data-slot"] = slot + "input";
            var fields = new Div
            {
                Class = "flex w-full flex-col px-4 pt-4",
                Children =
                [
                    Preview(value),
                    new UIText(field) { Class = "mt-4 mb-1 text-[13px] font-medium leading-5" },
                    input,
                ],
            };
            if (error is not null)
            {
                var message = new Div
                {
                    Class = "mt-1.5 flex items-center gap-1.5 text-xs text-danger",
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-3.5"), new UIText(error)],
                };
                message.Attributes["role"] = "alert";
                message.Attributes["data-slot"] = slot + "error";
                fields.Children.Add(message);
            }
            if (!Creating && Owner.JoinHandler is null && Owner.SimulatedInvites.Count > 0)
            {
                var invitation = Owner.SampleLink();
                var sample = new UIButton
                {
                    Class = "mt-4 -ml-3 flex h-8 self-start items-center justify-center rounded-[13px] px-3 text-[13px] font-medium " +
                        (invitation is null ? "text-muted" : "hover:bg-surface-muted cursor-pointer"),
                    Disabled = busy || invitation is null,
                    OnClick = _ => { if (invitation is not null) Owner.SetJoinInvite(invitation); },
                    Children = [new UIText(invitation is null ? "Sample invites used" : "Use a sample invite")],
                };
                sample.Attributes["data-slot"] = "arc-team-switcher-sample";
                fields.Children.Add(sample);
            }
            var confirm = new UIButton
            {
                Ref = Creating ? Owner._createSubmitRef : Owner._joinSubmitRef,
                Class = "inline-flex h-8 items-center justify-center rounded-[13px] bg-accent text-accent-foreground text-[13px] font-medium hover:bg-accent-strong cursor-pointer " +
                    (Creating ? "w-[140px]" : "w-[125px]"),
                AriaLabel = busy ? Creating ? "Creating" : "Joining" : submit,
                Disabled = busy,
                OnClick = e => { _ = Owner.SubmitFormAsync(); },
                Children =
                [
                    busy ? ArcSpecialAiParts.Glyph(ArcIcons.LoaderCircle, Owner.EffectiveMotionLevel == ArcMotionLevel.Full
                        ? "size-4 animate-arc-spin" : "size-4") : new UIText(submit),
                ],
            };
            confirm.Attributes["data-slot"] = slot + "submit";
            confirm.Attributes["aria-busy"] = busy ? "true" : "false";
            return new Div
            {
                Class = "flex h-full w-full flex-col text-foreground",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full h-12 items-center gap-2 border-b border-border-subtle px-2",
                        Children = [back, new UIText(title) { Class = "text-[13px] font-medium" }],
                    },
                    fields,
                    new Div { Class = "min-h-0 flex-1" },
                    new Div
                    {
                        Class = "flex h-14 w-full items-center justify-end gap-2 border-t border-border-subtle px-3",
                        Children =
                        [
                            new UIButton
                            {
                                Class = "flex h-8 items-center rounded-[13px] px-3 text-[13px] font-medium text-secondary hover:bg-surface-muted cursor-pointer",
                                OnClick = _ => Owner.BackToList(),
                                Children = [new UIText(labels.Cancel)],
                            },
                            confirm,
                        ],
                    },
                ],
            };
        }

        private Div Preview(string value)
        {
            value = value.Trim();
            string title;
            string info;
            TeamSwitcherWorkspace? target;
            if (Creating)
            {
                title = value.Length == 0 ? "Untitled workspace" : value;
                info = (value.Length == 0 ? "Free plan" : "/" + TeamSwitcherLogic.Slug(value, Array.Empty<TeamSwitcherWorkspace>())) +
                    " · You are the owner";
                target = value.Length == 0 ? null : Branded("new", title, "Free", 1, "Owner", 0x171717, null);
            }
            else
            {
                target = Owner.InvitePreview(value);
                title = target?.Name ?? "No invite yet";
                info = target is null ? "Paste a link to preview the workspace" :
                    "Invited as Member · " + (target.Members is int count ? $"{count:N0} members" : "Pending");
            }

            return new Div
            {
                Class = "flex h-10 w-full items-center gap-3",
                Children =
                [
                    target is not null
                        ? new TeamSwitcherTile { Workspace = target, TileSize = 40, Key = title }
                        : new Div
                        {
                            Class = "flex size-10 shrink-0 items-center justify-center rounded-[11px] " +
                                (Creating ? "bg-foreground text-background" : "border border-dashed border-border"),
                            Children = [Creating ? ArcSpecialAiParts.Glyph(ArcIcons.Users, "size-4") : null],
                        },
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col",
                        Children =
                        [
                            new UIText(title) { Class = "truncate text-[13px] leading-[18px] " +
                                (target is null ? "text-secondary" : "font-medium") },
                            new UIText(info) { Class = "truncate text-xs leading-4 text-secondary" },
                        ],
                    },
                ],
            };
        }
    }
}
