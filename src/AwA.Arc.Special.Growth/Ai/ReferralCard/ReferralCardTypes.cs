using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>Progress stage of an invited friend in <see cref="ReferralCard"/>.</summary>
public enum ReferralStage
{
    /// <summary>The invite went out; the friend has not signed up yet.</summary>
    Invited,

    /// <summary>The friend created an account but has not paid yet.</summary>
    SignedUp,

    /// <summary>The friend subscribed, so both sides earned the reward.</summary>
    Earned,
}

/// <summary>Share destination channel for <see cref="ReferralCard"/>.</summary>
public enum ReferralShareChannel
{
    /// <summary>A public post on a social network (send glyph).</summary>
    Post,

    /// <summary>A share to a professional network or group (people glyph).</summary>
    Network,

    /// <summary>An email from the user's own mail app (mail glyph and <c>mailto:</c> link).</summary>
    Email,
}

/// <summary>A single referral record displayed inside <see cref="ReferralCard"/>.</summary>
public sealed record ReferralEntry(
    string Id,
    string Email,
    ReferralStage Stage,
    string? Name = null,
    string? InvitedLabel = null)
{
    /// <summary>Optional timestamp for when the invite was sent; formatted via <see cref="ReferralCardLabels.Date"/> when <see cref="InvitedLabel"/> is null.</summary>
    public DateTimeOffset? InvitedAt { get; init; }

    /// <summary>Returns a copy of this referral at another stage with the same id so the row updates in place.</summary>
    public ReferralEntry WithStage(ReferralStage stage) => this with { Stage = stage };

    /// <summary>Returns a copy of this referral with a display name (e.g., once a friend signs up).</summary>
    public ReferralEntry WithName(string? name) => this with { Name = name };
}

/// <summary>Bonus milestone unlocked after reaching a target count of earned referrals.</summary>
public sealed record ReferralMilestone(int Goal, string Reward, string? Detail = null);

/// <summary>
/// Event payload raised when a share button is pressed in <see cref="ReferralCard"/>.
/// Set <see cref="Handled"/> to true when the host app opens <see cref="Url"/>; otherwise the card treats the share as simulated.
/// </summary>
public sealed class ReferralShareEventArgs
{
    public ReferralShareEventArgs(ReferralShareChannel channel, string url, string link, string? message)
    {
        Channel = channel;
        Url = url;
        Link = link;
        Message = message;
    }

    /// <summary>The share channel button that was pressed.</summary>
    public ReferralShareChannel Channel { get; }

    /// <summary>A ready share URL built via <see cref="ReferralCard.BuildShareUrl"/>.</summary>
    public string Url { get; }

    /// <summary>The full invite link.</summary>
    public string Link { get; }

    /// <summary>The optional message accompanying the link.</summary>
    public string? Message { get; }

    /// <summary>Set to true by a listener that handled opening <see cref="Url"/>.</summary>
    public bool Handled { get; set; }
}

/// <summary>Event payload raised after invites have been sent (or simulated) in <see cref="ReferralCard"/>.</summary>
public sealed class ReferralInvitesEventArgs
{
    public ReferralInvitesEventArgs(IReadOnlyList<string> emails, bool isSimulated)
    {
        Emails = emails;
        IsSimulated = isSimulated;
    }

    /// <summary>The email addresses that were sent, in order.</summary>
    public IReadOnlyList<string> Emails { get; }

    /// <summary>True when no <see cref="ReferralCard.InviteHandler"/> was configured and the send was simulated.</summary>
    public bool IsSimulated { get; }
}

/// <summary>
/// One beat of a <see cref="ReferralCardSimulation"/>: after <see cref="Delay"/>, the referral <see cref="Id"/>
/// moves to <see cref="Stage"/> (taking <see cref="Name"/> when it has none yet).
/// </summary>
public sealed class ReferralCardSimulationBeat
{
    public ReferralCardSimulationBeat()
    {
    }

    public ReferralCardSimulationBeat(TimeSpan delay, string id, ReferralStage stage, string? name = null)
    {
        Delay = delay;
        Id = id;
        Stage = stage;
        Name = name;
    }

    /// <summary>Pause before this beat at full motion (halved under reduced motion).</summary>
    public TimeSpan Delay { get; set; }

    /// <summary>The referral id to update.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>The target stage for this beat.</summary>
    public ReferralStage Stage { get; set; }

    /// <summary>Optional friend name assigned when the referral does not yet have one.</summary>
    public string? Name { get; set; }

    public override string ToString() => $"{Id} → {Stage}";
}

/// <summary>
/// A referral program for <see cref="ReferralCard"/> to play while <see cref="ReferralCard.Referrals"/> is null:
/// its starting list and optional beats that move friends through the funnel stages.
/// </summary>
public sealed class ReferralCardSimulation
{
    /// <summary>Everyone invited when the program starts, newest first.</summary>
    public IReadOnlyList<ReferralEntry> Referrals { get; set; } = [];

    /// <summary>Ordered beats that advance referrals through stages.</summary>
    public IReadOnlyList<ReferralCardSimulationBeat> Beats { get; set; } = [];

    /// <summary>Six invited friends and three events leading up to the reward.</summary>
    public static ReferralCardSimulation CreateNorthwind() => new()
    {
        Referrals =
        [
            new("ryan", "ryan@ledgerly.com", ReferralStage.Invited, "Ryan Sullivan", "Oct 26"),
            new("chloe", "chloe@parcel.so", ReferralStage.SignedUp, "Chloe Nguyen", "Oct 23"),
            new("priya", "priya@hexwork.io", ReferralStage.Invited, "Priya Shah", "Oct 21"),
            new("daniel", "daniel@fieldnote.studio", ReferralStage.Earned, "Daniel Kim", "Oct 17"),
            new("jasmine", "jasmine@lumen.dev", ReferralStage.Earned, "Jasmine Brooks", "Oct 12"),
            new("marcus", "marcus@tidewater.co", ReferralStage.Earned, "Marcus Johnson", "Oct 6"),
        ],
        Beats =
        [
            new(TimeSpan.FromSeconds(1.4), "chloe", ReferralStage.Earned),
            new(TimeSpan.FromSeconds(1.5), "ryan", ReferralStage.SignedUp),
            new(TimeSpan.FromSeconds(1.5), "ryan", ReferralStage.Earned),
        ],
    };

    /// <summary>Creates the default 4-friend referral program matching the Arc showcase.</summary>
    public static ReferralCardSimulation CreateDefault(bool includeBeats = false)
    {
        ReferralEntry[] initial =
        [
            new("r-1", "elena@northstar.io", ReferralStage.Earned, "Elena Park", "2d ago"),
            new("r-2", "marcus@studio42.dev", ReferralStage.Earned, "Marcus Lin", "5d ago"),
            new("r-3", "priya@kestrel.ai", ReferralStage.SignedUp, "Priya Nair", "1d ago"),
            new("r-4", "devon@fieldwork.co", ReferralStage.Invited, null, "4h ago"),
        ];

        ReferralCardSimulationBeat[] beats = includeBeats
            ? [
                new(TimeSpan.FromSeconds(1.8), "r-4", ReferralStage.SignedUp, "Devon Brooks"),
                new(TimeSpan.FromSeconds(2.4), "r-3", ReferralStage.Earned),
                new(TimeSpan.FromSeconds(2.6), "r-4", ReferralStage.Earned),
            ]
            : [];

        return new ReferralCardSimulation
        {
            Referrals = initial,
            Beats = beats,
        };
    }

    internal static bool ContentEquals(ReferralCardSimulation? a, ReferralCardSimulation? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a.Referrals.Count != b.Referrals.Count || a.Beats.Count != b.Beats.Count) return false;
        for (int i = 0; i < a.Referrals.Count; i++)
        {
            if (!Equals(a.Referrals[i], b.Referrals[i])) return false;
        }
        for (int i = 0; i < a.Beats.Count; i++)
        {
            var ba = a.Beats[i];
            var bb = b.Beats[i];
            if (ReferenceEquals(ba, bb)) continue;
            if (ba.Delay != bb.Delay
                || !string.Equals(ba.Id, bb.Id, StringComparison.Ordinal)
                || ba.Stage != bb.Stage
                || !string.Equals(ba.Name, bb.Name, StringComparison.Ordinal))
            {
                return false;
            }
        }
        return true;
    }
}

/// <summary>
/// Complete localization table for every visible string and screen-reader announcement in <see cref="ReferralCard"/>
/// (1:1 port of official <c>TKCode.Arc.ReferralCardLabels</c>).
/// </summary>
public sealed class ReferralCardLabels
{
    /// <summary>The English defaults.</summary>
    public static ReferralCardLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ReferralCardLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ReferralCardLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ReferralCardLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        var culture = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        string dateFormat = ArcLocalization.Text(localization, "arc.ReferralCard.Date", "MMM d");
        CultureInfo dateCulture = string.Equals(dateFormat, "MMM d", StringComparison.Ordinal)
            ? global::AwA.Arc.ArcCulture.Get("en-US")
            : culture;
        return new ReferralCardLabels
        {
            Title = reward => ArcLocalization.Text(localization, "arc.ReferralCard.Title", "Give {0}, get {0}", reward),
            Description = reward => ArcLocalization.Text(localization, "arc.ReferralCard.Description",
                "Friends get {0} off their first month. You get {0} in credit for each friend who subscribes.", reward),
            TitleWithoutReward = ArcLocalization.Text(localization, "arc.ReferralCard.TitleWithoutReward", d.TitleWithoutReward),
            DescriptionWithoutReward = ArcLocalization.Text(localization, "arc.ReferralCard.DescriptionWithoutReward", d.DescriptionWithoutReward),
            LinkLabel = ArcLocalization.Text(localization, "arc.ReferralCard.LinkLabel", d.LinkLabel),
            Copy = ArcLocalization.Text(localization, "arc.ReferralCard.Copy", d.Copy),
            Copied = ArcLocalization.Text(localization, "arc.ReferralCard.Copied", d.Copied),
            CopyLink = ArcLocalization.Text(localization, "arc.ReferralCard.CopyLink", d.CopyLink),
            LinkCopied = ArcLocalization.Text(localization, "arc.ReferralCard.LinkCopied", d.LinkCopied),
            SharePost = ArcLocalization.Text(localization, "arc.ReferralCard.SharePost", d.SharePost),
            ShareNetwork = ArcLocalization.Text(localization, "arc.ReferralCard.ShareNetwork", d.ShareNetwork),
            ShareEmail = ArcLocalization.Text(localization, "arc.ReferralCard.ShareEmail", d.ShareEmail),
            Shared = channel => ArcLocalization.Text(localization, "arc.ReferralCard.Shared", "{0}: opened", channel),
            ShareSimulated = ArcLocalization.Text(localization, "arc.ReferralCard.ShareSimulated", d.ShareSimulated),
            EmailLabel = ArcLocalization.Text(localization, "arc.ReferralCard.EmailLabel", d.EmailLabel),
            EmailPlaceholder = ArcLocalization.Text(localization, "arc.ReferralCard.EmailPlaceholder", d.EmailPlaceholder),
            Send = ArcLocalization.Text(localization, "arc.ReferralCard.Send", d.Send),
            RemoveChip = email => ArcLocalization.Text(localization, "arc.ReferralCard.RemoveChip", "Remove {0}", email),
            NotValid = ArcLocalization.Text(localization, "arc.ReferralCard.NotValid", d.NotValid),
            HintIdle = ArcLocalization.Text(localization, "arc.ReferralCard.HintIdle", d.HintIdle),
            HintReady = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ReferralCard.HintReadyOne", "1 address ready. Press Enter or Send.")
                : ArcLocalization.Text(localization, "arc.ReferralCard.HintReady", "{0} addresses ready. Press Enter or Send.", count),
            HintSending = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ReferralCard.HintSendingOne", "Sending 1 invite…")
                : ArcLocalization.Text(localization, "arc.ReferralCard.HintSending", "Sending {0} invites…", count),
            HintSent = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ReferralCard.HintSentOne", "Invite sent to 1 friend.")
                : ArcLocalization.Text(localization, "arc.ReferralCard.HintSent", "Invites sent to {0} friends.", count),
            HintSimulated = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ReferralCard.HintSimulatedOne", "Simulated 1 invite, nothing was sent.")
                : ArcLocalization.Text(localization, "arc.ReferralCard.HintSimulated", "Simulated {0} invites, nothing was sent.", count),
            ErrorInvalid = text => ArcLocalization.Text(localization, "arc.ReferralCard.ErrorInvalid", "{0} is not a valid email address.", text),
            ErrorFixChips = ArcLocalization.Text(localization, "arc.ReferralCard.ErrorFixChips", d.ErrorFixChips),
            ErrorDuplicate = email => ArcLocalization.Text(localization, "arc.ReferralCard.ErrorDuplicate", "{0} is already in the list.", email),
            ErrorAlreadyInvited = email => ArcLocalization.Text(localization, "arc.ReferralCard.ErrorAlreadyInvited", "{0} was already invited.", email),
            ErrorLimit = max => ArcLocalization.Text(localization, "arc.ReferralCard.ErrorLimit", "You can send up to {0} invites at a time.", max),
            ErrorEmpty = ArcLocalization.Text(localization, "arc.ReferralCard.ErrorEmpty", d.ErrorEmpty),
            ErrorSend = ArcLocalization.Text(localization, "arc.ReferralCard.ErrorSend", d.ErrorSend),
            Invited = ArcLocalization.Text(localization, "arc.ReferralCard.Invited", d.Invited),
            SignedUp = ArcLocalization.Text(localization, "arc.ReferralCard.SignedUp", d.SignedUp),
            Earned = ArcLocalization.Text(localization, "arc.ReferralCard.Earned", d.Earned),
            StageInvited = ArcLocalization.Text(localization, "arc.ReferralCard.StageInvited", d.StageInvited),
            StageSignedUp = ArcLocalization.Text(localization, "arc.ReferralCard.StageSignedUp", d.StageSignedUp),
            StageEarned = reward => ArcLocalization.Text(localization, "arc.ReferralCard.StageEarned", "Earned {0}", reward),
            MilestoneToGo = (remaining, reward) => remaining == 1
                ? ArcLocalization.Text(localization, "arc.ReferralCard.MilestoneToGoOne", "1 more paid referral to unlock {0}", reward)
                : ArcLocalization.Text(localization, "arc.ReferralCard.MilestoneToGo", "{0} more paid referrals to unlock {1}", remaining, reward),
            MilestoneUnlocked = reward => ArcLocalization.Text(localization, "arc.ReferralCard.MilestoneUnlocked", "{0} unlocked", reward),
            MilestoneValue = (paid, goal) => ArcLocalization.Text(localization, "arc.ReferralCard.MilestoneValue", "{0} of {1} paid referrals", paid, goal),
            MilestoneName = ArcLocalization.Text(localization, "arc.ReferralCard.MilestoneName", d.MilestoneName),
            MilestoneAnnouncement = reward => ArcLocalization.Text(localization, "arc.ReferralCard.MilestoneAnnouncement", "Milestone unlocked: {0}", reward),
            ListLabel = ArcLocalization.Text(localization, "arc.ReferralCard.ListLabel", d.ListLabel),
            ListEmpty = ArcLocalization.Text(localization, "arc.ReferralCard.ListEmpty", d.ListEmpty),
            StageAnnouncement = (who, stage) => ArcLocalization.Text(localization, "arc.ReferralCard.StageAnnouncement", "{0}: {1}", who, stage),
            Date = date => date.ToLocalTime().ToString(dateFormat, dateCulture),
        };
    }

    public Func<string, string> Title { get; init; } = reward => $"Give {reward}, get {reward}";

    public Func<string, string> Description { get; init; } = reward =>
        $"Friends get {reward} off their first month. You get {reward} in credit for each friend who subscribes.";

    public string TitleWithoutReward { get; init; } = "Invite friends";
    public string DescriptionWithoutReward { get; init; } = "Share your invite link, or invite friends by email.";
    public string LinkLabel { get; init; } = "Your invite link";
    public string Copy { get; init; } = "Copy";
    public string Copied { get; init; } = "Copied";
    public string CopyLink { get; init; } = "Copy invite link";
    public string LinkCopied { get; init; } = "Invite link copied";
    public string SharePost { get; init; } = "Share in a post";
    public string ShareNetwork { get; init; } = "Share with your network";
    public string ShareEmail { get; init; } = "Share by email";
    public Func<string, string> Shared { get; init; } = channel => $"{channel}: opened";
    public string ShareSimulated { get; init; } = "Simulated, nothing was posted.";
    public string EmailLabel { get; init; } = "Invite by email";
    public string EmailPlaceholder { get; init; } = "friend@example.com";
    public string Send { get; init; } = "Send";
    public Func<string, string> RemoveChip { get; init; } = email => $"Remove {email}";
    public string NotValid { get; init; } = "not a valid address";
    public string HintIdle { get; init; } = "Press Enter, comma or space after each address.";
    public Func<int, string> HintReady { get; init; } = count =>
        count == 1 ? "1 address ready. Press Enter or Send." : $"{count} addresses ready. Press Enter or Send.";
    public Func<int, string> HintSending { get; init; } = count =>
        count == 1 ? "Sending 1 invite…" : $"Sending {count} invites…";
    public Func<int, string> HintSent { get; init; } = count =>
        count == 1 ? "Invite sent to 1 friend." : $"Invites sent to {count} friends.";
    public Func<int, string> HintSimulated { get; init; } = count =>
        count == 1 ? "Simulated 1 invite, nothing was sent." : $"Simulated {count} invites, nothing was sent.";
    public Func<string, string> ErrorInvalid { get; init; } = text => $"{text} is not a valid email address.";
    public string ErrorFixChips { get; init; } = "Fix or remove the addresses marked as not valid.";
    public Func<string, string> ErrorDuplicate { get; init; } = email => $"{email} is already in the list.";
    public Func<string, string> ErrorAlreadyInvited { get; init; } = email => $"{email} was already invited.";
    public Func<int, string> ErrorLimit { get; init; } = max => $"You can send up to {max} invites at a time.";
    public string ErrorEmpty { get; init; } = "Add at least one email address.";
    public string ErrorSend { get; init; } = "Could not send the invites. Nothing was sent.";
    public string Invited { get; init; } = "Invited";
    public string SignedUp { get; init; } = "Signed up";
    public string Earned { get; init; } = "Earned";
    public string StageInvited { get; init; } = "Invited";
    public string StageSignedUp { get; init; } = "Signed up";
    public Func<string, string> StageEarned { get; init; } = reward => $"Earned {reward}";
    public Func<int, string, string> MilestoneToGo { get; init; } = (remaining, reward) =>
        remaining == 1 ? $"1 more paid referral to unlock {reward}" : $"{remaining} more paid referrals to unlock {reward}";
    public Func<string, string> MilestoneUnlocked { get; init; } = reward => $"{reward} unlocked";
    public Func<int, int, string> MilestoneValue { get; init; } = (paid, goal) => $"{paid} of {goal} paid referrals";
    public string MilestoneName { get; init; } = "Milestone progress";
    public Func<string, string> MilestoneAnnouncement { get; init; } = reward => $"Milestone unlocked: {reward}";
    public string ListLabel { get; init; } = "Your invites";
    public string ListEmpty { get; init; } = "No invites yet. Friends you invite show up here.";
    public Func<string, string, string> StageAnnouncement { get; init; } = (who, stage) => $"{who}: {stage}";
    public Func<DateTimeOffset, string> Date { get; init; } = date =>
        date.ToLocalTime().ToString("MMM d", global::AwA.Arc.ArcCulture.Get("en-US"));
}

/// <summary>Kind of status hint shown beneath the email invite field.</summary>
internal enum ReferralCardHintKind
{
    Idle,
    Ready,
    Sending,
    Sent,
    Error,
}

/// <summary>An email chip staged in the invite composer.</summary>
internal sealed record ReferralChipItem(string Email, bool IsValid);
