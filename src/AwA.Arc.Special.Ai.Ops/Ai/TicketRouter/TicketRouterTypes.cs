using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>Origin channel of a support ticket in <see cref="TicketRouter"/>.</summary>
public enum TicketChannel
{
    /// <summary>An email to the support address.</summary>
    Email,

    /// <summary>A live chat on the website or in the app.</summary>
    Chat,

    /// <summary>A message in a team messaging workspace.</summary>
    Messages,

    /// <summary>A ticket filed in the help desk.</summary>
    HelpDesk,
}

/// <summary>Classified intent of a <see cref="TicketMessage"/>.</summary>
public enum TicketIntent
{
    /// <summary>A question about an invoice, a plan or a charge.</summary>
    Billing,

    /// <summary>A request for money back.</summary>
    Refund,

    /// <summary>Something is broken.</summary>
    Bug,

    /// <summary>Something the product does not do yet.</summary>
    Feature,

    /// <summary>A how-to question or anything else.</summary>
    Question,
}

/// <summary>Classified customer sentiment of a <see cref="TicketMessage"/>.</summary>
public enum TicketSentiment
{
    /// <summary>Happy or thankful.</summary>
    Positive,

    /// <summary>Matter of fact.</summary>
    Neutral,

    /// <summary>Upset or frustrated.</summary>
    Negative,
}

/// <summary>Responsive layout breakpoints matching official <c>TKCode.Arc.TicketRouter</c>.</summary>
public enum TicketRouterLayoutMode
{
    /// <summary>600 px and wider: 4-column lanes, visible connector tree, single-row classifier strip.</summary>
    Wide = 0,

    /// <summary>Below 600 px: 2×2 lanes grid, hidden connector, stacked 2-row classifier strip, max 2 rows per lane.</summary>
    Narrow = 1,

    /// <summary>Below 400 px: inherits Narrow layout and hides the confidence meter bar and model name.</summary>
    Compact = 2,
}

/// <summary>Where a <see cref="TicketRouter"/> is in the lifecycle of the current ticket.</summary>
internal enum TicketRouterPhase
{
    /// <summary>No tickets were given and the queue does not loop.</summary>
    Empty,

    /// <summary>The ticket card crossfades in (220 ms).</summary>
    Arriving,

    /// <summary>The classifier is reading the ticket.</summary>
    Classifying,

    /// <summary>The labels fade in with a 50 ms stagger and hold (560 ms).</summary>
    Labeled,

    /// <summary>The pulse draws along the connector to the target lane (240 ms).</summary>
    Routing,

    /// <summary>The row lands in its lane and lights up (360 ms).</summary>
    Landing,

    /// <summary>The classifier threw: Retry or Send to review.</summary>
    Failed,

    /// <summary>The queue ran out and does not loop.</summary>
    CaughtUp,
}

/// <summary>Semantic tone of a classifier strip chip.</summary>
internal enum TicketRouterTone
{
    Neutral,
    Accent,
    Success,
    Warning,
    Danger,
}

/// <summary>Classifier output for a ticket: intent, sentiment, and confidence (0..1).</summary>
public sealed record TicketClassification(TicketIntent Intent, TicketSentiment Sentiment, double Confidence);

/// <summary>
/// Incoming support message queued for triage inside <see cref="TicketRouter"/>.
/// 100% backward compatible with <c>(Id, Channel, Customer, Company, Subject, Preview, Classification)</c>
/// while supporting official <c>TKCode.Arc.TicketMessage</c> <see cref="ReceivedAt"/> and <see cref="Sample"/>.
/// </summary>
public sealed record TicketMessage(
    string Id,
    TicketChannel Channel,
    string Customer,
    string Company,
    string Subject,
    string Preview,
    TicketClassification? Classification = null)
{
    /// <summary>Optional arrival timestamp label (e.g. <c>"2m ago"</c>), displayed as given.</summary>
    public string? ReceivedAt { get; init; }

    /// <summary>
    /// Simulated classifier result used when no <see cref="TicketRouter.Classifier"/> is configured.
    /// Falls back to <see cref="Classification"/> when unset.
    /// </summary>
    public TicketClassification? Sample { get; init; }

    /// <summary>Resolves the effective sample classification for built-in simulation.</summary>
    internal TicketClassification? EffectiveSample => Sample ?? Classification;

    public override string ToString() => Subject;
}

/// <summary>
/// Destination team lane inside <see cref="TicketRouter"/>, or the review lane collecting low-confidence tickets.
/// 100% backward compatible with <c>(Id, Label, Assignee, IsReview = false)</c> while supporting
/// round-robin <see cref="Assignees"/> and baseline <see cref="Count"/>.
/// </summary>
public sealed record TicketLane(string Id, string Label, string Assignee = "", bool IsReview = false)
{
    /// <summary>Round-robin assignees for this lane; empty for the review lane.</summary>
    public IReadOnlyList<string>? Assignees { get; init; }

    /// <summary>Baseline count of earlier tickets not kept in history; added to the lane's displayed count.</summary>
    public int Count { get; init; }

    /// <summary>Resolves the effective assignee list (prefers <see cref="Assignees"/>, else single <see cref="Assignee"/>).</summary>
    internal IReadOnlyList<string> EffectiveAssignees
    {
        get
        {
            if (Assignees is { Count: > 0 })
            {
                return Assignees;
            }
            if (!IsReview && !string.IsNullOrWhiteSpace(Assignee))
            {
                return [Assignee];
            }
            return [];
        }
    }

    public override string ToString() => Label;
}

/// <summary>
/// A ticket that has landed in a lane of <see cref="TicketRouter"/>.
/// 100% backward compatible with <c>(Ticket, LaneId, NeedsReview)</c> while carrying
/// <see cref="Classification"/>, <see cref="Assignee"/>, and <see cref="SuggestedLaneId"/>.
/// </summary>
public sealed record RoutedTicket(TicketMessage Ticket, string LaneId, bool NeedsReview)
{
    private static int s_serial;

    /// <summary>Alias for <see cref="Ticket"/> matching official <c>TKCode.Arc.RoutedTicket.Message</c>.</summary>
    public TicketMessage Message => Ticket;

    /// <summary>What the classifier read, or <see langword="null"/> when classification failed and was sent to review.</summary>
    public TicketClassification? Classification { get; init; } = Ticket.EffectiveSample;

    /// <summary>Assignee selected round-robin in the destination lane, or <see langword="null"/> in the review lane.</summary>
    public string? Assignee { get; init; }

    /// <summary>In the review lane: the lane the classifier picked, which one click confirms.</summary>
    public string? SuggestedLaneId { get; init; }

    /// <summary>Unique key per landing (the same message can land multiple times when looping).</summary>
    internal string Key { get; init; } =
        "ticket-router-" + Interlocked.Increment(ref s_serial).ToString(CultureInfo.InvariantCulture);

    public override string ToString() => Ticket.Subject;
}

/// <summary>
/// Every user-facing string and announcement produced by <see cref="TicketRouter"/>,
/// matching official <c>TKCode.Arc.TicketRouterLabels</c> 1:1.
/// </summary>
public sealed class TicketRouterLabels
{
    /// <summary>The English defaults.</summary>
    public static TicketRouterLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static TicketRouterLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static TicketRouterLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static TicketRouterLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new TicketRouterLabels
        {
            Routing = ArcLocalization.Text(localization, "arc.TicketRouter.Routing", d.Routing),
            Paused = ArcLocalization.Text(localization, "arc.TicketRouter.Paused", d.Paused),
            CaughtUp = ArcLocalization.Text(localization, "arc.TicketRouter.CaughtUp", d.CaughtUp),
            CaughtUpHint = ArcLocalization.Text(localization, "arc.TicketRouter.CaughtUpHint", d.CaughtUpHint),
            Empty = ArcLocalization.Text(localization, "arc.TicketRouter.Empty", d.Empty),
            EmptyHint = ArcLocalization.Text(localization, "arc.TicketRouter.EmptyHint", d.EmptyHint),
            RoutedToday = ArcLocalization.Text(localization, "arc.TicketRouter.RoutedToday", d.RoutedToday),
            Pause = ArcLocalization.Text(localization, "arc.TicketRouter.Pause", d.Pause),
            Resume = ArcLocalization.Text(localization, "arc.TicketRouter.Resume", d.Resume),
            RouteNext = ArcLocalization.Text(localization, "arc.TicketRouter.RouteNext", d.RouteNext),
            ClassifyingWith = model => string.IsNullOrEmpty(model)
                ? ArcLocalization.Text(localization, "arc.TicketRouter.Classifying", d.Classifying)
                : ArcLocalization.Text(localization, "arc.TicketRouter.ClassifyingWith", "Classifying with {0}", model),
            BillingLane = ArcLocalization.Text(localization, "arc.TicketRouter.BillingLane", d.BillingLane),
            EngineeringLane = ArcLocalization.Text(localization, "arc.TicketRouter.EngineeringLane", d.EngineeringLane),
            SuccessLane = ArcLocalization.Text(localization, "arc.TicketRouter.SuccessLane", d.SuccessLane),
            ReadingTicket = ArcLocalization.Text(localization, "arc.TicketRouter.ReadingTicket", d.ReadingTicket),
            Frustrated = ArcLocalization.Text(localization, "arc.TicketRouter.Frustrated", d.Frustrated),
            Bug = ArcLocalization.Text(localization, "arc.TicketRouter.Bug", d.Bug),
            NoTickets = ArcLocalization.Text(localization, "arc.TicketRouter.NoTickets", d.NoTickets),
            Now = ArcLocalization.Text(localization, "arc.TicketRouter.Now", d.Now),
            Classifying = ArcLocalization.Text(localization, "arc.TicketRouter.Classifying", d.Classifying),
            Failed = ArcLocalization.Text(localization, "arc.TicketRouter.Failed", d.Failed),
            Retry = ArcLocalization.Text(localization, "arc.TicketRouter.Retry", d.Retry),
            SendToReview = ArcLocalization.Text(localization, "arc.TicketRouter.SendToReview", d.SendToReview),
            NeedsReview = ArcLocalization.Text(localization, "arc.TicketRouter.NeedsReview", d.NeedsReview),
            Suggested = lane => ArcLocalization.Text(localization, "arc.TicketRouter.Suggested", "Suggested {0}", lane),
            Unclassified = ArcLocalization.Text(localization, "arc.TicketRouter.Unclassified", d.Unclassified),
            Intent = intent => ArcLocalization.Text(localization, IntentKey(intent), IntentDefault(intent)),
            Sentiment = sentiment => ArcLocalization.Text(
                localization, SentimentKey(sentiment), SentimentDefault(sentiment)),
            Channel = channel => ArcLocalization.Text(localization, ChannelKey(channel), ChannelDefault(channel)),
            Percent = confidence => ArcLocalization.Text(
                localization, "arc.TicketRouter.Percent", "{0}%",
                Math.Round(Math.Clamp(confidence, 0.0, 1.0) * 100.0).ToString(CultureInfo.InvariantCulture)),
            Confident = percent => ArcLocalization.Text(
                localization, "arc.TicketRouter.Confident", "{0} confident", percent),
            LaneName = (lane, count) => count == 1
                ? ArcLocalization.Text(localization, "arc.TicketRouter.LaneNameOne", "{0}, {1} ticket", lane, count)
                : ArcLocalization.Text(localization, "arc.TicketRouter.LaneName", "{0}, {1} tickets", lane, count),
            ReviewButton = (subject, percent, lane) => ArcLocalization.Text(
                localization, "arc.TicketRouter.ReviewButton",
                "Route {0} to {1}, {2} confident", subject, lane, percent),
            AnnounceRouted = (subject, lane, assignee) => assignee is null
                ? ArcLocalization.Text(localization, "arc.TicketRouter.AnnounceRouted", "{0} routed to {1}", subject, lane)
                : ArcLocalization.Text(
                    localization, "arc.TicketRouter.AnnounceRoutedAssigned",
                    "{0} routed to {1}, assigned to {2}", subject, lane, assignee),
            AnnounceReview = (subject, percent, lane) => ArcLocalization.Text(
                localization, "arc.TicketRouter.AnnounceReview",
                "{0} needs review, {1} confident, suggested {2}", subject, percent, lane),
            AnnounceFailed = subject => ArcLocalization.Text(
                localization, "arc.TicketRouter.AnnounceFailed", "Couldn't classify {0}", subject),
            AnnounceConfirmed = (subject, lane, assignee) => assignee is null
                ? ArcLocalization.Text(
                    localization, "arc.TicketRouter.AnnounceConfirmed", "Confirmed, {0} routed to {1}", subject, lane)
                : ArcLocalization.Text(
                    localization, "arc.TicketRouter.AnnounceConfirmedAssigned",
                    "Confirmed, {0} routed to {1}, assigned to {2}", subject, lane, assignee),
            AnnouncePaused = ArcLocalization.Text(localization, "arc.TicketRouter.AnnouncePaused", d.AnnouncePaused),
            AnnounceResumed = ArcLocalization.Text(localization, "arc.TicketRouter.AnnounceResumed", d.AnnounceResumed),
            Simulated = ArcLocalization.Text(localization, "arc.TicketRouter.Simulated", d.Simulated),
        };
    }

    private static string IntentKey(TicketIntent intent) => intent switch
    {
        TicketIntent.Billing => "arc.TicketRouter.IntentBilling",
        TicketIntent.Refund => "arc.TicketRouter.IntentRefund",
        TicketIntent.Bug => "arc.TicketRouter.IntentBug",
        TicketIntent.Feature => "arc.TicketRouter.IntentFeature",
        _ => "arc.TicketRouter.IntentQuestion",
    };

    private static string IntentDefault(TicketIntent intent) => intent switch
    {
        TicketIntent.Billing => "Billing",
        TicketIntent.Refund => "Refund",
        TicketIntent.Bug => "Bug report",
        TicketIntent.Feature => "Feature request",
        _ => "Question",
    };

    private static string SentimentKey(TicketSentiment sentiment) => sentiment switch
    {
        TicketSentiment.Positive => "arc.TicketRouter.SentimentPositive",
        TicketSentiment.Negative => "arc.TicketRouter.SentimentNegative",
        _ => "arc.TicketRouter.SentimentNeutral",
    };

    private static string SentimentDefault(TicketSentiment sentiment) => sentiment switch
    {
        TicketSentiment.Positive => "Positive",
        TicketSentiment.Negative => "Negative",
        _ => "Neutral",
    };

    private static string ChannelKey(TicketChannel channel) => channel switch
    {
        TicketChannel.Chat => "arc.TicketRouter.ChannelChat",
        TicketChannel.Messages => "arc.TicketRouter.ChannelMessages",
        TicketChannel.HelpDesk => "arc.TicketRouter.ChannelHelpDesk",
        _ => "arc.TicketRouter.ChannelEmail",
    };

    private static string ChannelDefault(TicketChannel channel) => channel switch
    {
        TicketChannel.Chat => "Chat",
        TicketChannel.Messages => "Messages",
        TicketChannel.HelpDesk => "Help desk",
        _ => "Email",
    };

    public string Routing { get; init; } = "Routing";
    public string Paused { get; init; } = "Paused";
    public string CaughtUp { get; init; } = "All caught up";
    public string CaughtUpHint { get; init; } = "New messages are routed as they arrive.";
    public string Empty { get; init; } = "No tickets yet";
    public string EmptyHint { get; init; } = "Incoming messages appear here one at a time.";
    public string RoutedToday { get; init; } = "routed today";
    public string Pause { get; init; } = "Pause";
    public string Resume { get; init; } = "Resume";
    public string RouteNext { get; init; } = "Route next";

    public Func<string, string> ClassifyingWith { get; init; } = model =>
        string.IsNullOrEmpty(model) ? "Classifying" : "Classifying with " + model;

    public string BillingLane { get; init; } = "Billing";
    public string EngineeringLane { get; init; } = "Engineering";
    public string SuccessLane { get; init; } = "Success";
    public string ReadingTicket { get; init; } = "Classifying ticket";
    public string Frustrated { get; init; } = "Frustrated";
    public string Bug { get; init; } = "Bug";
    public string NoTickets { get; init; } = "No tickets yet";
    public string Now { get; init; } = "now";
    public string Classifying { get; init; } = "Classifying";
    public string Failed { get; init; } = "Couldn't classify";
    public string Retry { get; init; } = "Retry";
    public string SendToReview { get; init; } = "Send to review";
    public string NeedsReview { get; init; } = "Needs review";

    public Func<string, string> Suggested { get; init; } = lane => "Suggested " + lane;
    public string Unclassified { get; init; } = "Unclassified";

    public Func<TicketIntent, string> Intent { get; init; } = intent => intent switch
    {
        TicketIntent.Billing => "Billing",
        TicketIntent.Refund => "Refund",
        TicketIntent.Bug => "Bug report",
        TicketIntent.Feature => "Feature request",
        _ => "Question",
    };

    public Func<TicketSentiment, string> Sentiment { get; init; } = sentiment => sentiment switch
    {
        TicketSentiment.Positive => "Positive",
        TicketSentiment.Negative => "Negative",
        _ => "Neutral",
    };

    public Func<TicketChannel, string> Channel { get; init; } = channel => channel switch
    {
        TicketChannel.Chat => "Chat",
        TicketChannel.Messages => "Messages",
        TicketChannel.HelpDesk => "Help desk",
        _ => "Email",
    };

    public Func<double, string> Percent { get; init; } = confidence =>
        Math.Round(Math.Clamp(confidence, 0.0, 1.0) * 100.0).ToString(CultureInfo.InvariantCulture) + "%";

    public Func<string, string> Confident { get; init; } = percent => percent + " confident";

    public Func<string, int, string> LaneName { get; init; } = (lane, count) =>
        lane + ", " + count.ToString(CultureInfo.InvariantCulture) + (count == 1 ? " ticket" : " tickets");

    public Func<string, string, string, string> ReviewButton { get; init; } = (subject, percent, lane) =>
        "Route " + subject + " to " + lane + ", " + percent + " confident";

    public Func<string, string, string?, string> AnnounceRouted { get; init; } = (subject, lane, assignee) =>
        assignee is null ? subject + " routed to " + lane : subject + " routed to " + lane + ", assigned to " + assignee;

    public Func<string, string, string, string> AnnounceReview { get; init; } = (subject, percent, lane) =>
        subject + " needs review, " + percent + " confident, suggested " + lane;

    public Func<string, string> AnnounceFailed { get; init; } = subject => "Couldn't classify " + subject;

    public Func<string, string, string?, string> AnnounceConfirmed { get; init; } = (subject, lane, assignee) =>
        assignee is null ? "Confirmed, " + subject + " routed to " + lane
                         : "Confirmed, " + subject + " routed to " + lane + ", assigned to " + assignee;

    public string AnnouncePaused { get; init; } = "Routing paused";
    public string AnnounceResumed { get; init; } = "Routing resumed";
    public string Simulated { get; init; } = "Simulated, nothing was sent.";
}

/// <summary>
/// Built-in inbox simulation played by <see cref="TicketRouter"/> when no custom <see cref="TicketRouter.Tickets"/>
/// are supplied, matching official <c>TKCode.Arc.TicketRouterSimulation</c>.
/// </summary>
public sealed class TicketRouterSimulation
{
    /// <summary>Classifier model name displayed in the header and classifying strip.</summary>
    public string? Model { get; set; }

    /// <summary>Lanes left to right; null or empty uses the default 4 lanes.</summary>
    public IReadOnlyList<TicketLane>? Lanes { get; set; }

    /// <summary>Incoming messages in arrival order.</summary>
    public IReadOnlyList<TicketMessage>? Tickets { get; set; }

    /// <summary>Tickets already in the lanes when the inbox opens, newest first.</summary>
    public IReadOnlyList<RoutedTicket>? Routed { get; set; }

    internal bool Inbox { get; private init; }

    /// <summary>Live inbox with a seeded review queue, nine incoming tickets and rotating assignees.</summary>
    public static TicketRouterSimulation CreateInbox()
    {
        const string billing = TicketRouter.BillingLaneId;
        const string engineering = TicketRouter.EngineeringLaneId;
        const string success = TicketRouter.SuccessLaneId;
        const string review = TicketRouter.ReviewLaneId;
        return new TicketRouterSimulation
        {
            Inbox = true,
            Model = "Claude Haiku 5.5",
            Lanes =
            [
                new(billing, "Billing") { Count = 12, Assignees = ["Andre Williams", "Sofia Ramirez"] },
                new(engineering, "Engineering") { Count = 7, Assignees = ["Daniel Kim", "Olivia Bennett"] },
                new(success, "Success") { Count = 5, Assignees = ["Hannah Walsh", "Jordan Reyes"] },
                new(review, "Needs review", IsReview: true),
            ],
            Tickets =
            [
                new("duplicate", TicketChannel.Email, "Priya Raman", "Northwind Logistics", "Duplicate charge",
                    "Our October invoice was charged twice. Can you reverse one payment?",
                    new(TicketIntent.Billing, TicketSentiment.Negative, .97)) { ReceivedAt = "9:41" },
                new("export", TicketChannel.Chat, "Lukas Meyer", "Fernhill", "CSV export",
                    "Exports over 10,000 rows time out. Smaller files work fine.",
                    new(TicketIntent.Bug, TicketSentiment.Negative, .94)) { ReceivedAt = "9:42" },
                new("okta", TicketChannel.Messages, "Aiko Tanaka", "Brightline", "Okta sync",
                    "Can we sync Okta groups before adding 140 seats?",
                    new(TicketIntent.Feature, TicketSentiment.Positive, .91)) { ReceivedAt = "9:42" },
                new("seats", TicketChannel.Email, "Marco Bellini", "Atelier Nove", "Seat refund",
                    "We removed 13 seats on Oct 3. Can you refund the difference?",
                    new(TicketIntent.Refund, TicketSentiment.Neutral, .89)) { ReceivedAt = "9:43" },
                new("reminders", TicketChannel.HelpDesk, "Grace Okafor", "Lumen Health", "Reminders",
                    "Some patients got late reminders yesterday. Can you check?",
                    new(TicketIntent.Bug, TicketSentiment.Neutral, .54)) { ReceivedAt = "9:44" },
                new("webhooks", TicketChannel.Messages, "Tom Becker", "Parcelwise", "Webhooks",
                    "Each order update now sends two identical webhooks.",
                    new(TicketIntent.Bug, TicketSentiment.Negative, .95)) { ReceivedAt = "9:44" },
                new("weekly", TicketChannel.Chat, "Elena Petrova", "Quill & Co", "Weekly PDF",
                    "Could we send a PDF of the new dashboard every Monday?",
                    new(TicketIntent.Feature, TicketSentiment.Positive, .88)) { ReceivedAt = "9:45" },
                new("vat", TicketChannel.Email, "Sam Whitfield", "Harbor Labs", "VAT number",
                    "Please reissue our October invoice with VAT ID GB 293 4471 09.",
                    new(TicketIntent.Billing, TicketSentiment.Neutral, .93)) { ReceivedAt = "9:46" },
                new("plan", TicketChannel.Email, "Nina Alvarez", "Orbital", "Plan change",
                    "We picked annual billing by mistake. Can we switch to monthly?",
                    new(TicketIntent.Refund, TicketSentiment.Neutral, .62)) { ReceivedAt = "9:46" },
            ],
            Routed =
            [
                new(new("receipt", TicketChannel.Email, "", "", "Receipt", "",
                    new(TicketIntent.Billing, TicketSentiment.Neutral, .92)), billing, false) { Assignee = "Andre Williams" },
                new(new("card", TicketChannel.Email, "", "", "New card", "",
                    new(TicketIntent.Billing, TicketSentiment.Neutral, .96)), billing, false) { Assignee = "Sofia Ramirez" },
                new(new("limit", TicketChannel.HelpDesk, "", "", "API limit", "",
                    new(TicketIntent.Bug, TicketSentiment.Neutral, .93)), engineering, false) { Assignee = "Daniel Kim" },
                new(new("safari", TicketChannel.Messages, "", "", "Safari SSO", "",
                    new(TicketIntent.Bug, TicketSentiment.Negative, .95)), engineering, false) { Assignee = "Olivia Bennett" },
                new(new("dark", TicketChannel.Chat, "", "", "Dark mode", "",
                    new(TicketIntent.Feature, TicketSentiment.Positive, .90)), success, false) { Assignee = "Jordan Reyes" },
                new(new("help", TicketChannel.Email, "Ines Duarte", "", "Plan help", "",
                    new(TicketIntent.Question, TicketSentiment.Neutral, .48)), review, true) { SuggestedLaneId = success },
            ],
        };
    }

    /// <summary>Creates the default 4-lane support inbox simulation.</summary>
    public static TicketRouterSimulation CreateDefault()
    {
        TicketLane[] lanes =
        [
            new(TicketRouter.BillingLaneId, "Billing", "Nadia K.") { Assignees = ["Nadia K.", "Devon P."], Count = 12 },
            new(TicketRouter.EngineeringLaneId, "Engineering", "Samir R.") { Assignees = ["Samir R.", "Tessa M."], Count = 9 },
            new(TicketRouter.SuccessLaneId, "Success", "Claire B.") { Assignees = ["Claire B.", "Jordan L."], Count = 7 },
            new(TicketRouter.ReviewLaneId, "Needs review", "", IsReview: true),
        ];

        TicketMessage[] tickets =
        [
            new("tk-101", TicketChannel.Email, "Liam Patel", "Northwind", "Duplicate charge on October invoice",
                "We noticed two identical $240 charges on our card statement this morning.",
                new(TicketIntent.Billing, TicketSentiment.Negative, 0.96)) { ReceivedAt = "Just now" },
            new("tk-102", TicketChannel.Chat, "Sofia Rossi", "Verve Labs", "Webhook retries timing out after 5s",
                "Since v2.4 our order.created webhook returns 504 on cold workers.",
                new(TicketIntent.Bug, TicketSentiment.Negative, 0.93)) { ReceivedAt = "1m ago" },
            new("tk-103", TicketChannel.HelpDesk, "Hannah Wu", "Fieldwork", "Credit note for prorated seat change",
                "Not sure whether to cancel the annual add-on or transfer seats to EU.",
                new(TicketIntent.Refund, TicketSentiment.Neutral, 0.61)) { ReceivedAt = "2m ago" },
            new("tk-104", TicketChannel.Messages, "Owen Kim", "Kestrel AI", "Can we export audit logs to S3?",
                "Looking for scheduled Parquet exports for our compliance team.",
                new(TicketIntent.Feature, TicketSentiment.Positive, 0.89)) { ReceivedAt = "4m ago" },
            new("tk-105", TicketChannel.Email, "Maya Chen", "Helios Cloud", "SSO SAML assertion fails on Okta",
                "Our staging workspace rejects signed assertions after certificate rotation.",
                new(TicketIntent.Bug, TicketSentiment.Negative, 0.95)) { ReceivedAt = "5m ago" },
            new("tk-106", TicketChannel.Chat, "Lucas Weber", "Nordic Grid", "Switch billing currency to EUR?",
                "Could we move our invoice and VAT ID before next quarter's renewal?",
                new(TicketIntent.Question, TicketSentiment.Neutral, 0.64)) { ReceivedAt = "7m ago" },
        ];

        RoutedTicket[] initialRouted =
        [
            new(tickets[0], TicketRouter.BillingLaneId, false) { Classification = tickets[0].Classification, Assignee = "Nadia K." },
            new(tickets[1], TicketRouter.EngineeringLaneId, false) { Classification = tickets[1].Classification, Assignee = "Samir R." },
            new(tickets[2], TicketRouter.ReviewLaneId, true) { Classification = tickets[2].Classification, SuggestedLaneId = TicketRouter.BillingLaneId },
        ];

        return new TicketRouterSimulation
        {
            Model = "Claude Haiku 4.5",
            Lanes = lanes,
            Tickets = tickets,
            Routed = initialRouted,
        };
    }

    /// <summary>Creates an enterprise support queue simulation with Security &amp; Enterprise lanes.</summary>
    public static TicketRouterSimulation CreateEnterpriseQueue()
    {
        TicketLane[] lanes =
        [
            new("billing", "Billing", "Elena V.") { Assignees = ["Elena V.", "Marcus T."], Count = 18 },
            new("engineering", "Engineering", "Kenji S.") { Assignees = ["Kenji S.", "Priya N."], Count = 14 },
            new("success", "Enterprise", "Claire B.") { Assignees = ["Claire B.", "David H."], Count = 11 },
            new("review", "Needs review", "", IsReview: true),
        ];

        TicketMessage[] tickets =
        [
            new("ent-201", TicketChannel.HelpDesk, "Arjun Mehta", "Apex FinTech", "SOC 2 Type II bridge letter request",
                "Our procurement audit closes Friday and needs the updated bridge letter.",
                new(TicketIntent.Question, TicketSentiment.Neutral, 0.91)) { ReceivedAt = "Just now" },
            new("ent-202", TicketChannel.Email, "Clara Lindqvist", "Krona Systems", "PO invoice #8841 missing VAT ID",
                "Finance cannot release wire payment until DE-298441029 appears on PDF.",
                new(TicketIntent.Billing, TicketSentiment.Negative, 0.97)) { ReceivedAt = "1m ago" },
            new("ent-203", TicketChannel.Messages, "Diego Morales", "Solstice Health", "SCIM group sync drops custom roles",
                "Deprovisioning via Entra ID clears workspace admin flags unexpectedly.",
                new(TicketIntent.Bug, TicketSentiment.Negative, 0.94)) { ReceivedAt = "3m ago" },
            new("ent-204", TicketChannel.Chat, "Nora Al-Mansoor", "Meridian Bio", "Dedicated EU region + custom SLA?",
                "Evaluating 400 seats; need clarity on both legal addendum and refund terms.",
                new(TicketIntent.Feature, TicketSentiment.Positive, 0.58)) { ReceivedAt = "5m ago" },
        ];

        RoutedTicket[] initialRouted =
        [
            new(tickets[1], "billing", false) { Classification = tickets[1].Classification, Assignee = "Elena V." },
            new(tickets[2], "engineering", false) { Classification = tickets[2].Classification, Assignee = "Kenji S." },
            new(tickets[0], "success", false) { Classification = tickets[0].Classification, Assignee = "Claire B." },
            new(tickets[3], "review", true) { Classification = tickets[3].Classification, SuggestedLaneId = "success" },
        ];

        return new TicketRouterSimulation
        {
            Model = "GPT-4.1 Mini",
            Lanes = lanes,
            Tickets = tickets,
            Routed = initialRouted,
        };
    }

    internal static bool ContentEquals(TicketRouterSimulation? a, TicketRouterSimulation? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a.Inbox != b.Inbox) return false;
        if (!string.Equals(a.Model, b.Model, StringComparison.Ordinal)) return false;
        if (!LanesEqual(a.Lanes, b.Lanes)) return false;
        if (!TicketsEqual(a.Tickets, b.Tickets)) return false;
        if (!RoutedEqual(a.Routed, b.Routed)) return false;
        return true;
    }

    private static bool LanesEqual(IReadOnlyList<TicketLane>? a, IReadOnlyList<TicketLane>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            var la = a[i];
            var lb = b[i];
            if (ReferenceEquals(la, lb)) continue;
            if (!string.Equals(la.Id, lb.Id, StringComparison.Ordinal)
                || !string.Equals(la.Label, lb.Label, StringComparison.Ordinal)
                || !string.Equals(la.Assignee, lb.Assignee, StringComparison.Ordinal)
                || la.IsReview != lb.IsReview
                || la.Count != lb.Count)
            {
                return false;
            }
            var aa = la.Assignees;
            var ab = lb.Assignees;
            if (!ReferenceEquals(aa, ab))
            {
                if (aa is null || ab is null || aa.Count != ab.Count) return false;
                for (int j = 0; j < aa.Count; j++)
                {
                    if (!string.Equals(aa[j], ab[j], StringComparison.Ordinal)) return false;
                }
            }
        }
        return true;
    }

    private static bool TicketsEqual(IReadOnlyList<TicketMessage>? a, IReadOnlyList<TicketMessage>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!Equals(a[i], b[i])) return false;
        }
        return true;
    }

    private static bool RoutedEqual(IReadOnlyList<RoutedTicket>? a, IReadOnlyList<RoutedTicket>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            var ra = a[i];
            var rb = b[i];
            if (ReferenceEquals(ra, rb)) continue;
            if (!Equals(ra.Ticket, rb.Ticket)
                || !string.Equals(ra.LaneId, rb.LaneId, StringComparison.Ordinal)
                || ra.NeedsReview != rb.NeedsReview
                || !Equals(ra.Classification, rb.Classification)
                || !string.Equals(ra.Assignee, rb.Assignee, StringComparison.Ordinal)
                || !string.Equals(ra.SuggestedLaneId, rb.SuggestedLaneId, StringComparison.Ordinal))
            {
                return false;
            }
        }
        return true;
    }
}
