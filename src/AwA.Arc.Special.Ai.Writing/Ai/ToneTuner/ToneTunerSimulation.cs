using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A tuning session a <see cref="ToneTuner"/> plays without a model, from data you give it: a draft, who it is for, the
/// model the status names and the rewritten versions per tone (1:1 port of official <c>TKCode.Arc.ToneTunerSimulation</c>).
/// </summary>
public sealed partial class ToneTunerSimulation
{
    private static readonly (string Long, string Short)[] s_contractions =
    [
        ("I am", "I'm"), ("I will", "I'll"), ("I have", "I've"), ("we are", "we're"), ("we have", "we've"),
        ("we will", "we'll"), ("you are", "you're"), ("it is", "it's"), ("that is", "that's"), ("do not", "don't"),
        ("does not", "doesn't"), ("cannot", "can't"), ("will not", "won't"), ("is not", "isn't"), ("are not", "aren't"),
        ("let us", "let's"), ("Thank you", "Thanks"),
    ];

    private static readonly string[] s_signOffs =
        ["Best", "Best regards", "Kind regards", "Regards", "Cheers", "Thanks", "Warm regards", "Sincerely", "Warmly"];

    /// <summary>The draft to tune, shown at the starting tone (<see cref="ToneSettings.Default"/>). Blank lines split paragraphs.</summary>
    public string? Text { get; set; }

    /// <summary>
    /// The rewritten draft per tone. Keep the sentences a dial does not touch identical between versions, so only the
    /// changed ones crossfade. A tone that is missing is written by the simulation's plain rules.
    /// </summary>
    public IReadOnlyList<ToneTunerVersion>? Versions { get; set; }

    /// <summary>Who the message is for, shown in the header when the card has no explicit <see cref="ToneTuner.RecipientName"/>.</summary>
    public string? RecipientName { get; set; }

    /// <summary>The subject under the recipient's name.</summary>
    public string? RecipientSubject { get; set; }

    /// <summary>The model the status names while a simulated rewrite runs, when the card has no <see cref="ToneTuner.Model"/>.</summary>
    public string? Model { get; set; }

    /// <summary>How long a simulated rewrite pretends the model takes (650ms by default; zero answers at once).</summary>
    public TimeSpan Latency { get; set; } = TimeSpan.FromMilliseconds(650);

    /// <summary>The draft, normalized the way the card shows it.</summary>
    internal string Original => ToneTunerText.Normalize(Text ?? string.Empty);

    /// <summary>The draft in <paramref name="value"/>'s tone: the version given for it, else the plain rules.</summary>
    internal string Rewrite(ToneSettings value)
    {
        string original = Original;
        if (value == ToneSettings.Default)
        {
            return original;
        }
        if (Versions is { } versions)
        {
            for (int i = 0; i < versions.Count; i++)
            {
                var version = versions[i];
                if (version is not null
                    && version.Settings.F == value.F
                    && version.Settings.D == value.D
                    && version.Settings.Voice == value.Voice)
                {
                    return version.Text ?? string.Empty;
                }
            }
        }
        return Rules(original, value);
    }

    /// <summary>
    /// The plain rules: contractions and greetings for formality, fewer sentences or a closing offer for detail, an
    /// opening line for the voice. The draft comes back unchanged at the starting tone.
    /// </summary>
    internal static string Rules(string original, ToneSettings value)
    {
        if (value == ToneSettings.Default)
        {
            return original;
        }
        var paragraphs = ToneTunerText.Paragraphs(original).Select(static p => p.Text).ToList();
        if (paragraphs.Count == 0)
        {
            return original;
        }
        int first = IsGreeting(paragraphs[0]) ? 1 : 0;
        int last = paragraphs.Count > first && IsSignOff(paragraphs[^1]) ? paragraphs.Count - 2 : paragraphs.Count - 1;
        for (int i = 0; i < paragraphs.Count; i++)
        {
            string text = paragraphs[i];
            if (i < first)
            {
                text = Greeting(text, value.F);
            }
            else if (i > last)
            {
                text = SignOff(text, value.F);
            }
            else
            {
                text = Formality(text, value.F);
                text = Detail(text, value.D, i == last, value.F);
                if (i == first)
                {
                    text = Voice(text, value.Voice, value.F);
                }
            }
            paragraphs[i] = text;
        }
        return string.Join("\n\n", paragraphs.Where(static p => p.Length > 0));
    }

    private static readonly ToneTunerVersion[] s_defaultVersions =
    [
        new(
            new ToneSettings(0, 1, ToneVoice.Friendly),
            "Hey Alex,\n\n" +
            "Quick heads-up! We're shifting the v2.4 launch to Thursday afternoon so QA can wrap up the offline sync checks. All API endpoints remain backwards compatible.\n\n" +
            "Cheers,\nMaya"),
        new(
            new ToneSettings(1, 0, ToneVoice.Confident),
            "Hi Alex,\n\n" +
            "We've moved the v2.4 launch to Thursday afternoon while QA completes offline sync verification. All API endpoints remain backwards compatible.\n\n" +
            "Best,\nMaya"),
        new(
            new ToneSettings(1, 2, ToneVoice.Empathetic),
            "Hi Alex,\n\n" +
            "Thanks for your patience with the schedule shift. We are moving the v2.4 launch to Thursday afternoon so QA can finish verifying the offline sync migration without rushing. All API endpoints remain backwards compatible, and I will share a green-light note as soon as the final check passes.\n\n" +
            "Best,\nMaya"),
    ];

    private static readonly ToneTunerVersion[] s_supportVersions =
    [
        new(
            new ToneSettings(0, 1, ToneVoice.Friendly),
            "Hey Jordan,\n\n" +
            "Thanks for flagging this! We caught the duplicate $148.00 charge on invoice #4821 and sent a full refund right away. You'll see it back on your statement in 3 to 5 business days.\n\n" +
            "Cheers,\nSupport Team"),
        new(
            new ToneSettings(1, 0, ToneVoice.Confident),
            "Hi Jordan,\n\n" +
            "The duplicate $148.00 charge on invoice #4821 has been refunded in full. Funds settle within 3 to 5 business days.\n\n" +
            "Best,\nSupport Team"),
        new(
            new ToneSettings(1, 2, ToneVoice.Empathetic),
            "Hi Jordan,\n\n" +
            "I'm really sorry for the frustration of seeing a duplicate charge. We located the $148.00 charge on invoice #4821 and processed a full refund immediately. It will appear on your statement within 3 to 5 business days, and I'm happy to send a receipt confirmation if you need one for accounting.\n\n" +
            "Warmly,\nSupport Team"),
    ];

    /// <summary>Creates a rich default customer-reply simulation with crafted preset versions and realistic latency.</summary>
    public static ToneTunerSimulation CreateDefault() => new()
    {
        RecipientName = "Alex Rivera",
        RecipientSubject = "Re: Release v2.4 timeline update",
        Model = "Sonnet 4.5",
        Latency = TimeSpan.FromMilliseconds(520),
        Text =
            "Hi Alex,\n\n" +
            "We are moving the v2.4 launch to Thursday afternoon so QA can finish verifying the offline sync migration. All API endpoints remain backwards compatible.\n\n" +
            "Best,\nMaya",
        Versions = s_defaultVersions,
    };

    /// <summary>Creates a billing/support apology simulation demonstrating multi-paragraph crossfades.</summary>
    public static ToneTunerSimulation CreateSupportReply() => new()
    {
        RecipientName = "Jordan Park",
        RecipientSubject = "Re: Duplicate invoice #4821",
        Model = "Sonnet 4.5",
        Latency = TimeSpan.FromMilliseconds(480),
        Text =
            "Hi Jordan,\n\n" +
            "We saw the duplicate charge of $148.00 on invoice #4821 and have already issued a full refund. It will appear on your statement within 3 to 5 business days.\n\n" +
            "Best,\nSupport Team",
        Versions = s_supportVersions,
    };

    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj)) return true;
        if (obj is not ToneTunerSimulation other) return false;
        if (!string.Equals(Text, other.Text, StringComparison.Ordinal)
            || !string.Equals(RecipientName, other.RecipientName, StringComparison.Ordinal)
            || !string.Equals(RecipientSubject, other.RecipientSubject, StringComparison.Ordinal)
            || !string.Equals(Model, other.Model, StringComparison.Ordinal)
            || Latency != other.Latency)
        {
            return false;
        }
        if (ReferenceEquals(Versions, other.Versions)) return true;
        if (Versions is null || other.Versions is null || Versions.Count != other.Versions.Count) return false;
        for (int i = 0; i < Versions.Count; i++)
        {
            if (!Equals(Versions[i], other.Versions[i])) return false;
        }
        return true;
    }

    public override int GetHashCode()
    {
        var h = new HashCode();
        h.Add(Text, StringComparer.Ordinal);
        h.Add(RecipientName, StringComparer.Ordinal);
        h.Add(RecipientSubject, StringComparer.Ordinal);
        h.Add(Model, StringComparer.Ordinal);
        h.Add(Latency);
        h.Add(Versions?.Count ?? 0);
        return h.ToHashCode();
    }

    private static bool IsGreeting(string paragraph) =>
        !paragraph.Contains('\n') && paragraph.Length <= 40 && (paragraph.EndsWith(',') || paragraph.EndsWith('!'));

    private static bool IsSignOff(string paragraph)
    {
        string line = paragraph.Split('\n')[0].TrimEnd(',', '!', '.');
        return s_signOffs.Any(s => string.Equals(s, line, StringComparison.OrdinalIgnoreCase));
    }

    private static string Greeting(string text, int f)
    {
        var match = GreetingPattern().Match(text);
        if (!match.Success)
        {
            return text;
        }
        string name = match.Groups["name"].Value;
        return f switch
        {
            0 => "Hey " + name + ",",
            2 => "Dear " + name + ",",
            _ => "Hi " + name + ",",
        };
    }

    private static string SignOff(string text, int f)
    {
        string[] lines = text.Split('\n');
        lines[0] = f switch
        {
            0 => "Cheers,",
            2 => "Kind regards,",
            _ => "Best,",
        };
        return string.Join("\n", lines);
    }

    private static string Formality(string text, int f)
    {
        for (int i = 0; i < s_contractions.Length; i++)
        {
            var (longForm, shortForm) = s_contractions[i];
            text = f switch
            {
                0 => text.Replace(longForm, shortForm, StringComparison.Ordinal),
                2 => text.Replace(shortForm, longForm, StringComparison.Ordinal),
                _ => text,
            };
        }
        return text;
    }

    private static string Detail(string text, int d, bool last, int f)
    {
        var sentences = ToneTunerText.Pieces(text)
            .Where(static p => p.IsSentence)
            .Select(p => text.Substring(p.Start, p.Length))
            .ToList();
        if (d == 0 && sentences.Count > 2)
        {
            var kept = sentences.Where(static (s, i) => i == 0 || s.Any(char.IsDigit)).Take(2).ToList();
            return string.Join(" ", kept);
        }
        if (d == 2 && last)
        {
            return text + " " + (f == 2
                ? "Please let me know if you would like more detail on any of this."
                : "Let me know if you'd like more detail on any of this.");
        }
        return text;
    }

    private static string Voice(string text, ToneVoice voice, int f) => voice switch
    {
        ToneVoice.Friendly => (f == 2 ? "Thank you very much for reaching out. " : "Thanks so much for reaching out! ") + text,
        ToneVoice.Confident => HedgePattern().Replace(text, string.Empty),
        ToneVoice.Empathetic => (f == 2 ? "I am sorry for the trouble this has caused. " : "I'm sorry for the trouble this has caused. ") + text,
        _ => text,
    };

    [GeneratedRegex(@"^(Hi|Hey|Hello|Dear|Good (morning|afternoon|evening))\s+(?<name>[^,!]+)[,!]?$")]
    private static partial Regex GreetingPattern();

    [GeneratedRegex(@"\b(I think|just|maybe|perhaps|hopefully),?\s+", RegexOptions.IgnoreCase)]
    private static partial Regex HedgePattern();
}
