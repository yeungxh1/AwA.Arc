using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// One reply of a <see cref="ReplyDraftSimulation"/>: the quick reply, tone and length it answers, and its text.
/// </summary>
/// <param name="SuggestionId">The <see cref="ReplyDraftSuggestion.Id"/> it answers, or null for any quick reply.</param>
/// <param name="Tone">The tone it is written in.</param>
/// <param name="Length">Its length.</param>
/// <param name="Text">The whole reply, greeting and sign off included; blank lines split paragraphs.</param>
public sealed record ReplyDraftVersion(
    string? SuggestionId,
    ReplyDraftTone Tone,
    ReplyDraftLength Length,
    string Text);

/// <summary>
/// An email a <see cref="ReplyDraft"/> plays without a generator, from data you give it (1:1 port of
/// <c>TKCode.Arc.ReplyDraftSimulation</c>): the received message, quick replies, model credited, and replies
/// per quick reply, tone, and length. Nothing is sent.
/// </summary>
public sealed class ReplyDraftSimulation
{
    /// <summary>Simulate a timeout on the next generation. The prior draft remains editable.</summary>
    public bool FailNextRequest { get; set; }

    /// <summary>Raised when the simulated timeout occurs.</summary>
    public Action? OnFailure { get; set; }

    internal bool RenewalTour { get; private init; }

    /// <summary>A Gmail thread with three reply choices and 27 editable combinations of intent, tone and length.</summary>
    public static ReplyDraftSimulation CreateRenewal()
    {
        ReplyDraftSuggestion[] choices = [new("thursday", "Thursday"), new("friday", "Friday"), new("daniel", "Ask Daniel")];
        var versions = new List<ReplyDraftVersion>(27);
        foreach (var choice in choices)
        foreach (var tone in Enum.GetValues<ReplyDraftTone>())
        foreach (var length in Enum.GetValues<ReplyDraftLength>())
        {
            versions.Add(new ReplyDraftVersion(choice.Id, tone, length, ComposeRenewal(choice.Id, tone, length)));
        }
        return new ReplyDraftSimulation
        {
            Message = new ReplyDraftMessage("Diane Foster", "Renewal call",
                "Can we move our call to Thursday afternoon? Does the Business plan include Okta SSO?",
                "diane.foster@haldenlogistics.com", "9:14 AM"),
            Model = new ReplyDraftModel("Claude Sonnet 5.5", AiMarks.Claude),
            Suggestions = choices,
            Replies = versions,
            RenewalTour = true,
        };
    }

    private static string ComposeRenewal(string id, ReplyDraftTone tone, ReplyDraftLength length)
    {
        var (greeting, close) = tone switch
        {
            ReplyDraftTone.Concise => ("Hi Diane,", "Best,\nRyan"),
            ReplyDraftTone.Formal => ("Dear Diane,", "Kind regards,\nRyan Sullivan"),
            _ => ("Hi Diane,", "Talk soon,\nRyan"),
        };
        var (answer, detail, followUp) = (id, tone) switch
        {
            ("thursday", ReplyDraftTone.Concise) => (
                "Thursday at 2:00 PM works, updated invite sent. SAML SSO with Okta is included on the Business plan.",
                "I'll send the Okta setup guide before we meet.",
                "I'll bring the Okta setup guide and the renewal numbers for all 180 seats to the call."),
            ("thursday", ReplyDraftTone.Formal) => (
                "Thank you for getting in touch. I have rescheduled our call for Thursday at 2:00 PM and sent a revised invitation. The Business plan includes support for SAML single sign-on through Okta.",
                "I would be glad to send your IT lead our setup instructions in advance so we can review any questions together.",
                "I will forward the setup instructions to your IT lead before the meeting. We can then cover the renewal for your 180 seats and review the rollout schedule with your team, including any remaining questions."),
            ("thursday", _) => (
                "Thursday at 2 PM works. I sent an updated invite. Yes, Business includes Okta SSO.",
                "I'll bring the setup guide to our meeting.",
                "I'll send our guide so IT can check the Okta setup before we meet to discuss your 180 seats."),
            ("friday", ReplyDraftTone.Concise) => (
                "Thursday is booked. Does Friday at 10:00 AM work? Business includes SAML single sign-on with Okta.",
                "I'll send a new invite once you confirm.",
                "I can send the setup guide now. Your renewal quote is valid until November 14."),
            ("friday", ReplyDraftTone.Formal) => (
                "Unfortunately I have another commitment on Thursday afternoon. Would Friday at 10:00 AM be convenient for you? I can confirm that the Business plan includes SAML single sign-on through Okta.",
                "I am happy to share the configuration guide with your IT team before our call.",
                "If Friday is suitable, I will send a new invitation shortly. Your current renewal terms remain available through November 14."),
            ("friday", _) => (
                "I'm tied up on Thursday afternoon. Could we move our call to Friday at 10:00 AM instead? You can let your IT lead know that Okta SSO comes with the Business plan at no extra cost.",
                "I can send our setup guide if your team wants to take a look beforehand.",
                "I'll send our guide ahead of time. If that slot works for you, I'll update the invite and bring the latest renewal details to our meeting."),
            (_, ReplyDraftTone.Concise) => (
                "Thursday at 2:00 PM works. Adding Daniel Kim from solutions to cover Okta SSO on the Business plan.",
                "He'll bring the setup guide for your IT lead.",
                "I'll send the guide before the meeting so your IT lead can prepare any questions."),
            (_, ReplyDraftTone.Formal) => (
                "I have reserved Thursday at 2:00 PM for our call. I will invite Daniel Kim from our solutions team to join us and address your IT lead’s questions about setting up Okta SSO on the Business plan.",
                "He can also outline the steps we recommend for your deployment.",
                "I will forward the setup guide so your IT lead can review the configuration with Daniel on Thursday."),
            (_, _) => (
                "Thursday at 2:00 PM works for me. I'll add Daniel Kim from our solutions team to the invite. He's helped three other teams get Okta SSO up and running this month.",
                "He can walk your IT lead through the steps during our call.",
                "I'll also send your IT lead the Okta setup guide ahead of time so Daniel can go straight to your team's questions on the call."),
        };
        string body = length switch
        {
            ReplyDraftLength.Medium => $"{answer} {detail}",
            ReplyDraftLength.Long => $"{answer}\n\n{followUp}",
            _ => answer,
        };
        return $"{greeting}\n\n{body}\n\n{close}";
    }

    /// <summary>The received email.</summary>
    public ReplyDraftMessage? Message { get; set; }

    /// <summary>The quick replies shown as chips; null or empty hides the row.</summary>
    public IReadOnlyList<ReplyDraftSuggestion>? Suggestions { get; set; }

    /// <summary>The model credited on the reply when the card has no <see cref="ReplyDraft.Model"/>.</summary>
    public ReplyDraftModel? Model { get; set; }

    /// <summary>
    /// The replies, one per quick reply, tone and length. A request takes the reply for its quick reply, tone and length;
    /// else one for its tone and length with no quick reply; else the first for its tone and length.
    /// </summary>
    public IReadOnlyList<ReplyDraftVersion>? Replies { get; set; }

    /// <summary>
    /// Streams the reply for <paramref name="request"/> the way the card plays it: after a short read (longer for a fresh
    /// draft than for a rewrite), in chunks of 3 to 8 words every 34ms. It sends nothing and honours the request's token.
    /// </summary>
    public async IAsyncEnumerable<string> Generate(ReplyDraftRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var token = request.CancellationToken;
        await Task.Delay(
                request.Mode == ReplyDraftMode.Rewrite ? ReplyDraftStreams.RewriteDelay : ReplyDraftStreams.ReadDelay,
                token)
            .ConfigureAwait(false);

        await foreach (string chunk in ReplyDraftStreams.Chunk(Reply(request), token).ConfigureAwait(false))
        {
            yield return chunk;
        }
    }

    /// <summary>The reply for the request's quick reply, tone and length (empty when there is none).</summary>
    public string Reply(ReplyDraftRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (Replies is not { Count: > 0 } replies)
        {
            return string.Empty;
        }

        string? id = request.Suggestion?.Id;
        ReplyDraftVersion? unsteered = null;
        ReplyDraftVersion? any = null;
        for (int i = 0; i < replies.Count; i++)
        {
            var reply = replies[i];
            if (reply is null || reply.Tone != request.Tone || reply.Length != request.Length)
            {
                continue;
            }
            if (string.Equals(reply.SuggestionId, id, StringComparison.Ordinal))
            {
                return reply.Text ?? string.Empty;
            }
            unsteered ??= reply.SuggestionId is null ? reply : null;
            any ??= reply;
        }
        return (unsteered ?? any)?.Text ?? string.Empty;
    }

    private static readonly ReplyDraftMessage s_defaultMessage = new(
        "Maya Chen",
        "Q4 design review schedule",
        "Hi team, could we lock in Thursday at 2:00 PM for the Q4 design review?\n\nLet me know if you want to walk through the mobile navigation prototypes first so we can leave enough time for edge cases.",
        "maya@arcstudio.dev",
        "10:24 AM")
    {
        To = "Design team",
    };

    private static readonly ReplyDraftSuggestion[] s_defaultSuggestions =
    [
        new("confirm", "Sounds good"),
        new("reschedule", "Propose Friday"),
        new("agenda", "Confirm agenda"),
    ];

    private static readonly ReplyDraftModel s_defaultModel = new("Arc Writer", ArcIcons.Sparkles);
    private static readonly ReplyDraftVersion[] s_defaultVersions = BuildDefaultVersions();

    private static ReplyDraftVersion[] BuildDefaultVersions()
    {
        var versions = new ReplyDraftVersion[27];
        int idx = 0;
        ReplyDraftTone[] tones = [ReplyDraftTone.Friendly, ReplyDraftTone.Concise, ReplyDraftTone.Formal];
        ReplyDraftLength[] lengths = [ReplyDraftLength.Short, ReplyDraftLength.Medium, ReplyDraftLength.Long];
        for (int s = 0; s < s_defaultSuggestions.Length; s++)
        {
            string id = s_defaultSuggestions[s].Id;
            for (int t = 0; t < tones.Length; t++)
            {
                for (int l = 0; l < lengths.Length; l++)
                {
                    versions[idx++] = new ReplyDraftVersion(id, tones[t], lengths[l], ComposeDefaultReply(id, tones[t], lengths[l], s_defaultMessage));
                }
            }
        }
        return versions;
    }

    /// <summary>
    /// Creates the default Maya Chen Q4 design review showcase simulation covering all suggestions, tones, and lengths.
    /// </summary>
    public static ReplyDraftSimulation CreateDefault() => new()
    {
        Message = s_defaultMessage,
        Suggestions = s_defaultSuggestions,
        Model = s_defaultModel,
        Replies = s_defaultVersions,
    };

    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj)) return true;
        if (obj is not ReplyDraftSimulation other) return false;
        if (!Equals(Message, other.Message) || !Equals(Model, other.Model)) return false;
        if (!ListEquals(Suggestions, other.Suggestions)) return false;
        if (!ListEquals(Replies, other.Replies)) return false;
        return true;
    }

    public override int GetHashCode()
    {
        var h = new HashCode();
        h.Add(Message);
        h.Add(Model);
        h.Add(Suggestions?.Count ?? 0);
        h.Add(Replies?.Count ?? 0);
        return h.ToHashCode();
    }

    private static bool ListEquals<T>(IReadOnlyList<T>? a, IReadOnlyList<T>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(a[i], b[i])) return false;
        }
        return true;
    }

    internal static string ComposeDefaultReply(
        string intentId,
        ReplyDraftTone tone,
        ReplyDraftLength length,
        ReplyDraftMessage message)
    {
        string firstName = ReplyDraftStreams.FirstName(message.FromName);
        if (string.IsNullOrEmpty(firstName)) firstName = "there";

        string opening = tone switch
        {
            ReplyDraftTone.Formal => "Dear " + firstName + ",",
            ReplyDraftTone.Concise => firstName + ",",
            _ => "Hi " + firstName + ",",
        };

        string core = intentId switch
        {
            "reschedule" => tone switch
            {
                ReplyDraftTone.Concise => "Thursday at 2:00 PM is tight. Can we move the review to Friday at 10:30 AM?",
                ReplyDraftTone.Formal => "Unfortunately, Thursday at 2:00 PM conflicts with another commitment. Would Friday at 10:30 AM work for the Q4 design review instead?",
                _ => "Thursday at 2:00 PM is tight on my end. Could we move the review to Friday at 10:30 AM instead?",
            },
            "agenda" => tone switch
            {
                ReplyDraftTone.Concise => "Thursday 2:00 PM works. Starting with mobile navigation prototypes makes sense.",
                ReplyDraftTone.Formal => "Thursday at 2:00 PM works well. Beginning with the mobile navigation prototypes is an ideal sequence so we have sufficient time for edge cases.",
                _ => "Thursday at 2:00 PM works well. Starting with the mobile navigation prototypes sounds ideal so we have time for edge cases.",
            },
            _ => tone switch
            {
                ReplyDraftTone.Concise => "Thursday 2:00 PM works. Happy to start with mobile navigation prototypes.",
                ReplyDraftTone.Formal => "Thursday at 2:00 PM works well for me. Reviewing the mobile navigation prototypes first is a sensible approach.",
                _ => "Thursday at 2:00 PM works great for me. Walking through the mobile navigation prototypes first makes a lot of sense.",
            },
        };

        string extra = length switch
        {
            ReplyDraftLength.Short => string.Empty,
            ReplyDraftLength.Long => tone switch
            {
                ReplyDraftTone.Formal => " I will circulate the updated Figma links and open questions ahead of the meeting so everyone can review asynchronously beforehand.",
                ReplyDraftTone.Concise => " I'll drop the updated Figma links and open questions in the channel beforehand.",
                _ => " I will share the updated Figma links and open questions ahead of the call so everyone can review asynchronously before we meet.",
            },
            _ => tone switch
            {
                ReplyDraftTone.Formal => " I will bring the latest prototype notes.",
                ReplyDraftTone.Concise => " I'll bring the latest notes.",
                _ => " I will bring the latest prototype notes.",
            },
        };

        string closing = tone switch
        {
            ReplyDraftTone.Formal => "\n\nBest regards,",
            ReplyDraftTone.Concise => string.Empty,
            _ => "\n\nThanks!",
        };

        return opening + " " + core + extra + closing;
    }
}
