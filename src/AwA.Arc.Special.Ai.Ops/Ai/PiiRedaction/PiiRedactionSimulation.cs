using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A conversation a <see cref="PiiRedaction"/> plays without a live model
/// (1:1 port of official <c>TKCode.Arc.PiiRedactionSimulation</c>).
/// </summary>
public sealed class PiiRedactionSimulation
{
    /// <summary>The message to check.</summary>
    public string? Message { get; set; }

    /// <summary>Names the built-in detector always flags when the card has no <see cref="PiiRedaction.Names"/>.</summary>
    public IReadOnlyList<string>? Names { get; set; }

    /// <summary>The model the safe prompt goes to when the card has no <see cref="PiiRedaction.ModelName"/>.</summary>
    public string? ModelName { get; set; }

    /// <summary>
    /// The model's reply to <see cref="Message"/>, with placeholders such as <c>[NAME_1]</c> that the guard restores.
    /// Null, or an edited message, gets a deterministic stand-in reply.
    /// </summary>
    public string? Reply { get; set; }

    internal bool InlinePreview { get; private init; }

    /// <summary>Shows a support request passing through a local guard and back to the customer.</summary>
    public static PiiRedactionSimulation CreateDuplicateCharge() => new()
    {
        InlinePreview = true,
        Message = "Hi, this is Sofia Ramirez. I was charged twice for my October 24 order on the card 4539 1488 0343 6467. Could you refund the duplicate $48.00? You can reach me at sofia.ramirez@fastmail.com or +1 415 555 0132.",
        Names = ["Sofia Ramirez"],
        ModelName = "Claude Sonnet 5.5",
        Reply = "Thanks, [NAME_1]. I can see two charges of $48.00 on [CARD_1] from October 24, and the second one is a duplicate. I have started a refund, which usually lands in 3 to 5 business days. A confirmation is on its way to [EMAIL_1], and we will text [PHONE_1] if we need anything else.",
    };

    /// <summary>Default billing refund preset matching AwA.Arc's canonical prompt.</summary>
    public static PiiRedactionSimulation CreateDefault() => new()
    {
        Message = "Please refund Clara Chen (clara.chen@acme.io, +1 415-555-0192) on card 4532-0151-1283-0366 for invoice #8841.",
        Names = ["Clara Chen", "Maya Lin", "Alex Rivera"],
        ModelName = "Claude Sonnet 4",
        Reply = "Refund queued for [NAME_1] on [CARD_1]. I have sent the confirmation receipt to [EMAIL_1] and logged a callback for [PHONE_1] without exposing raw PII to the model.",
    };

    /// <summary>Security incident preset exercising SSN, API key, and IPv4 detection alongside email and name.</summary>
    public static PiiRedactionSimulation CreateSecurityIncident() => new()
    {
        Message = "Hi, I'm Maya Lin (maya.lin@northstar.dev). Rotating leaked key sk-live-9f8a7b6c5d4e3f2a1b0c from 10.42.18.94 and verifying taxpayer SSN 123-45-6789.",
        Names = ["Maya Lin"],
        ModelName = "GPT-5",
        Reply = "Thanks [NAME_1]. Key [APIKEY_1] has been revoked for host [IP_1], identity [SSN_1] verified locally, and the audit summary was sent to [EMAIL_1].",
    };

    /// <summary>
    /// Stand-in reply when there is no written one: greets the first name and references detected placeholders
    /// so the restore step puts original values back.
    /// </summary>
    internal static string StandInReply(IReadOnlyList<PiiEntity> entities)
    {
        string? First(PiiType type)
        {
            for (int i = 0; i < entities.Count; i++)
            {
                if (entities[i].Type == type) return entities[i].Placeholder;
            }
            return null;
        }

        string? name = First(PiiType.Name);
        string? contact = First(PiiType.Email) ?? First(PiiType.Phone);
        string? card = First(PiiType.Card);
        string? secret = First(PiiType.ApiKey) ?? First(PiiType.Ssn);

        string reply = name is null
            ? "Thanks for reaching out."
            : "Thanks for reaching out, " + name + ".";
        reply += " I have looked into your request and can help with it.";
        if (card is not null)
        {
            reply += " I will only refer to the card as " + card + ".";
        }
        if (secret is not null)
        {
            reply += " Sensitive credential " + secret + " stayed strictly local.";
        }
        reply += contact is null
            ? " I will follow up here as soon as I have an update."
            : " I will send an update to " + contact + " as soon as I have one.";
        return reply;
    }

    /// <summary>The written reply restored for the person, used to reserve reply box height.</summary>
    internal string RestoredReply() => RestoredReply(out _);

    internal string RestoredReply(out PiiRedactionResult? redaction)
    {
        redaction = null;
        if (Reply is not { Length: > 0 } reply || string.IsNullOrEmpty(Message))
        {
            return string.Empty;
        }
        redaction = PiiRedactor.Redact(Message, PiiRedactor.Detect(Message, Names ?? []));
        return PiiRedactor.Restore(reply, redaction.Entities);
    }

    internal static bool ContentEquals(PiiRedactionSimulation? a, PiiRedactionSimulation? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a.InlinePreview != b.InlinePreview) return false;
        if (!string.Equals(a.Message, b.Message, StringComparison.Ordinal)) return false;
        if (!string.Equals(a.ModelName, b.ModelName, StringComparison.Ordinal)) return false;
        if (!string.Equals(a.Reply, b.Reply, StringComparison.Ordinal)) return false;
        var na = a.Names;
        var nb = b.Names;
        if (ReferenceEquals(na, nb)) return true;
        if (na is null || nb is null || na.Count != nb.Count) return false;
        for (int i = 0; i < na.Count; i++)
        {
            if (!string.Equals(na[i], nb[i], StringComparison.Ordinal)) return false;
        }
        return true;
    }
}
