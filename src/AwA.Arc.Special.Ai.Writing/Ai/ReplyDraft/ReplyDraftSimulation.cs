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
