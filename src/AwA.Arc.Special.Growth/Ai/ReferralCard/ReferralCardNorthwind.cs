using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class ReferralCard
{
    private bool _northwind;
    private NorthwindView? _northwindView;
    private double _hintSeconds;
    private string HintId => field ??= ArcSpecialAiParts.NextId("arc-referral-hint");

    /// <summary>Creates the compact referral program with six friends and a five-payment goal.</summary>
    public static ReferralCard CreateNorthwind() => new()
    {
        _northwind = true,
        Title = "Give $20, get $20",
        Description = "You both earn $20 when a friend subscribes.",
        InviteLink = "https://northwind.app/r/emma20",
        Milestone = new ReferralMilestone(5, "3 months free"),
        Simulation = ReferralCardSimulation.CreateNorthwind(),
        Labels = new ReferralCardLabels
        {
            CopyLink = "Copy",
            SharePost = "Post on X",
            ShareNetwork = "Share on LinkedIn",
            EmailPlaceholder = "Invite by email",
            HintIdle = "Enter adds an address",
            HintReady = _ => "Enter adds an address",
            HintSending = _ => "Enter adds an address",
            HintSimulated = count => count == 1 ? "Simulated 1 invite." : $"Simulated {count} invites.",
            ErrorInvalid = value => $"{value} is not a full email address",
            ErrorAlreadyInvited = value => $"{value} was already invited",
            ErrorDuplicate = value => $"{value} is already in the list",
            ErrorEmpty = "Add at least one email address",
            MilestoneToGo = (left, reward) => $"{left} more for {reward}",
        },
    };

    // Reject the draft as a whole so invalid addresses stay editable, and valid chips
    // cannot accidentally be sent while the user is correcting an address.
    private bool ValidateDraft(string value)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var labels = EffectiveLabels;
        foreach (string address in ReferralCardFormat.Split(value))
        {
            string? error = !ReferralCardFormat.IsEmail(address) ? labels.ErrorInvalid(address)
                : ContainsItemEmail(address) ? labels.ErrorAlreadyInvited(address)
                : ContainsChip(address) || !seen.Add(address) ? labels.ErrorDuplicate(address)
                : _chips.Count + seen.Count > MaxInvites ? labels.ErrorLimit(MaxInvites) : null;
            if (error is null) continue;
            SetHint(ReferralCardHintKind.Error, error);
            return false;
        }
        return true;
    }

    private Div NorthwindComposer(UIInput input, bool touch)
    {
        input.Key = "draft";
        input.Placeholder = _chips.Count == 0 ? EffectiveLabels.EmailPlaceholder : "";
        input.ReadOnly = _sending;
        input.OnBlur = null;
        input.Attributes["aria-describedby"] = HintId;
        input.Attributes["aria-invalid"] = _hintEngine.Kind == ReferralCardHintKind.Error ? "true" : "false";
        input.Class = "min-w-[44px] h-9 flex-1 bg-transparent px-1 text-foreground placeholder:text-muted outline-none " +
            (touch ? "text-[16px]" : "text-[13px]");
        var frame = new Div
        {
            Ref = _emailFrameRef,
            Class = "flex min-w-0 flex-1 h-[38px] items-center gap-1 overflow-x-auto rounded-[14px] border border-border bg-surface px-1 transition-colors",
            OnClick = _ => _emailInputRef.Current?.Focus(),
        };
        frame.Attributes["data-slot"] = "arc-referral-card-composer";
        for (int i = 0; i < _chips.Count; i++)
        {
            int index = i;
            var address = _chips[i].Email;
            var remove = new UIButton
            {
                Key = address,
                Class = "inline-flex shrink-0 max-w-[176px] h-6 items-center gap-1 rounded-full bg-surface-muted px-2 text-xs cursor-pointer hover:bg-surface-raised",
                Disabled = _sending,
                AriaLabel = EffectiveLabels.RemoveChip(address),
                OnClick = _ => RemoveChipAt(index),
                Children =
                [
                    new UIText(address) { Class = "min-w-0 truncate" },
                    ArcSpecialAiParts.Glyph(ArcIcons.X, "shrink-0 size-3 text-secondary"),
                ],
            };
            remove.Attributes["data-slot"] = "arc-referral-card-chip";
            frame.Children.Add(remove);
        }
        frame.Children.Add(input);
        return frame;
    }

    private void SyncDescriptions(int invited, int signed, int earned, long total)
    {
        var labels = EffectiveLabels;
        _funnelSurfaceRef.Current?.SetAttributeOverride("aria-label",
            $"{labels.Invited} {invited}, {labels.SignedUp} {signed}, {labels.Earned} {total} {Currency}");
        if (EffectiveMilestone is { } milestone && _milestoneSurfaceRef.Current is { } el)
        {
            int reached = Math.Min(earned, milestone.Goal);
            el.SetAttributeOverride("aria-valuenow", reached.ToString(System.Globalization.CultureInfo.InvariantCulture));
            el.SetAttributeOverride("aria-valuetext", $"{reached} of {milestone.Goal} paid referrals");
        }
        if (_listSurfaceRef.Current is { } list)
        {
            var entries = _items.ConvertAll(entry =>
                ReferralCardFormat.Who(entry) + " " + StageWord(entry.Stage, labels));
            list.SetAttributeOverride("aria-label", string.Join(", ", entries));
        }
    }

    private enum NorthwindLayout { Wide, Medium, Mobile, Stacked }

    private sealed partial class NorthwindView : Component
    {
        public required ReferralCard Owner { get; init; }
        private NorthwindLayout _layout;

        protected override void OnMount()
        {
            Owner._northwindView = this;
            var (invited, signed, earned) = ReferralCardFormat.Count(Owner._items);
            Owner.SyncDescriptions(invited, signed, earned, (long)earned * Owner.Reward);
        }

        protected override void OnUnmount() => Owner._northwindView = null;
        internal void Refresh()
        {
            if (IsMounted) Invalidate();
        }

        protected override Node Build()
        {
            return new Div
            {
                Class = "relative flex w-full max-w-[560px] flex-col",
                Children =
                [
                    new DrawingSurface
                    {
                        Class = "absolute h-px w-full pointer-events-none",
                        OnContentBoxChanged = (box, _) =>
                        {
                            if (box.Width <= 0) return;
                            var layout = box.Width switch
                            {
                                <= 335 => NorthwindLayout.Stacked,
                                <= 420 => NorthwindLayout.Mobile,
                                <= ReferralCardToken.NarrowWidth => NorthwindLayout.Medium,
                                _ => NorthwindLayout.Wide,
                            };
                            if (layout == _layout) return;
                            _layout = layout;
                            Refresh();
                        },
                    },
                    Owner.BuildCard(Owner.EffectiveLabels, _layout),
                ],
            };
        }
    }
}
