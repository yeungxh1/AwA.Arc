using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>One entry of a <see cref="SocialProofToastSimulation"/>: an event and how long before each pass it happened.</summary>
public sealed class SocialProofToastSimulationEvent
{
    /// <summary>What happened and who did it. Its <see cref="SocialProofEvent.Time"/> is replaced by now minus <see cref="Ago"/> on every pass.</summary>
    public SocialProofEvent? Event { get; set; }

    /// <summary>How long before the pass started it happened, so the feed reads "14 min ago" on every pass instead of drifting.</summary>
    public TimeSpan Ago { get; set; }
}

/// <summary>
/// A simulated feed for a <see cref="SocialProofToast"/> that has no <see cref="SocialProofToast.Events"/>,
/// with times measured back from the start of each pass (1:1 port of <c>TKCode.Arc.SocialProofToastSimulation</c>).
/// </summary>
public sealed class SocialProofToastSimulation
{
    /// <summary>The events, oldest first.</summary>
    public IReadOnlyList<SocialProofToastSimulationEvent> Events { get; set; } = [];

    /// <summary>Copies of the events with their times measured back from <paramref name="now"/>, oldest first.</summary>
    internal SocialProofEvent[] Pass(DateTimeOffset now)
    {
        var events = new List<SocialProofEvent>(Events.Count);
        for (int i = 0; i < Events.Count; i++)
        {
            var entry = Events[i];
            if (entry.Event is not { } source)
            {
                continue;
            }
            events.Add(source with { Time = now - entry.Ago });
        }
        return [.. events];
    }

    /// <summary>Creates a curated SaaS activity simulation feed matching the official Arc showcase.</summary>
    public static SocialProofToastSimulation CreateSample() => new()
    {
        Events =
        [
            Entry("sp-1", "Sofia Morales", "started a Pro trial", "Madrid", TimeSpan.FromMinutes(14), isVerified: true, verifiedLabel: "Verified"),
            Entry("sp-2", "Northwind Labs", "upgraded to Business", "48 seats", TimeSpan.FromMinutes(12), isVerified: true, verifiedLabel: "Verified purchase", actor: SocialProofActor.Company),
            Entry("sp-3", "Mateo Silva", "bought the Team plan", "Lisbon", TimeSpan.FromMinutes(10), isVerified: true, verifiedLabel: "Verified purchase"),
            Entry("sp-4", "Kestrel Studio", "switched to Annual Pro", "London", TimeSpan.FromMinutes(8), isVerified: true, verifiedLabel: "Verified purchase", actor: SocialProofActor.Company),
            Entry("sp-5", "Kenji Takahashi", "deployed 4 AI agents", "Tokyo", TimeSpan.FromMinutes(5), isVerified: true, verifiedLabel: "Verified"),
            Entry("sp-6", "Harbor & Pine", "renewed Enterprise", "120 seats", TimeSpan.FromMinutes(3), isVerified: true, verifiedLabel: "Verified purchase", actor: SocialProofActor.Company),
            Entry("sp-7", "Claire Bennett", "started a Pro trial", "San Francisco", TimeSpan.FromSeconds(25), isVerified: true, verifiedLabel: "Verified"),
        ],
    };

    internal static SocialProofToastSimulation Activity() => new()
    {
        Events =
        [
            Recent("sofia", "Sofia", "started a Pro trial", "Madrid", 2),
            Recent("linear", "Linear", "upgraded to Business", "48 seats", 4, AiMarks.Linear),
            Recent("daniel", "Daniel", "subscribed to Pro yearly", "Seoul", 7, verified: true),
            Recent("vercel", "Vercel", "added 12 seats to Team", "San Francisco", 11, AiMarks.Vercel),
            Recent("chloe", "Chloe", "booked a product demo", "Melbourne", 14),
            Recent("supabase", "Supabase", "moved to annual billing", "Enterprise", 18, GrowthMarks.Supabase),
            Recent("hannah", "Hannah", "started a Pro trial", "Dublin", 21),
            Recent("raycast", "Raycast", "upgraded to Business", "32 seats", 26, GrowthMarks.Raycast),
            Recent("mateo", "Mateo", "invited 6 teammates", "Buenos Aires", 30),
            Recent("resend", "Resend", "renewed Enterprise", "Annual plan", 34, GrowthMarks.Resend),
        ],
    };

    private static SocialProofToastSimulationEvent Recent(
        string id, string name, string action, string meta, int minutes,
        AwAUI.Svg.SvgDocument? logo = null, bool verified = false) =>
        new()
        {
            Event = new SocialProofEvent(id, name, action, meta,
                Actor: logo is null ? SocialProofActor.Person : SocialProofActor.Company,
                IsVerified: verified || logo is not null, Logo: logo),
            Ago = TimeSpan.FromMinutes(minutes),
        };

    private static SocialProofToastSimulationEvent Entry(
        string id,
        string name,
        string action,
        string meta,
        TimeSpan ago,
        bool isVerified = false,
        string? verifiedLabel = null,
        SocialProofActor actor = SocialProofActor.Person) =>
        new()
        {
            Event = new SocialProofEvent(
                id,
                name,
                action,
                Meta: meta,
                TimeText: null,
                Actor: actor,
                IsVerified: isVerified,
                VerifiedLabel: verifiedLabel),
            Ago = ago,
        };

    internal static bool ContentEquals(SocialProofToastSimulation? a, SocialProofToastSimulation? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        var ea = a.Events;
        var eb = b.Events;
        if (ReferenceEquals(ea, eb)) return true;
        if (ea is null || eb is null || ea.Count != eb.Count) return false;
        for (int i = 0; i < ea.Count; i++)
        {
            var xa = ea[i];
            var xb = eb[i];
            if (ReferenceEquals(xa, xb)) continue;
            if (xa is null || xb is null) return false;
            if (xa.Ago != xb.Ago || !Equals(xa.Event, xb.Event)) return false;
        }
        return true;
    }
}
