using System;
using System.Threading;

namespace AwA.Arc.Special.Ai;

/// <summary>Language supported by <see cref="AiTranslate"/>.</summary>
public enum AiTranslateLanguage
{
    /// <summary>English (en).</summary>
    English,

    /// <summary>German, Deutsch (de).</summary>
    German,

    /// <summary>French, Français (fr).</summary>
    French,

    /// <summary>Spanish, Español (es).</summary>
    Spanish,

    /// <summary>Japanese, 日本語 (ja).</summary>
    Japanese,

    /// <summary>Portuguese, Português (pt).</summary>
    Portuguese,
}

/// <summary>Translation display state of <see cref="AiTranslate"/>.</summary>
public enum AiTranslateState
{
    /// <summary>The text in its own language.</summary>
    Original,

    /// <summary>A translation is streaming in over the dimmed text.</summary>
    Translating,

    /// <summary>A finished translation.</summary>
    Translated,

    /// <summary>The last translation failed: the previous text is back, with Couldn't translate and Retry.</summary>
    Failed,
}

/// <summary>Who wrote the text of an <see cref="AiTranslate"/> card, shown in its byline.</summary>
public sealed class AiTranslateAuthor
{
    /// <summary>The person's name; the avatar shows its initials.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>A role or title shown after the name, for example "Release Lead".</summary>
    public string? Role { get; init; }

    /// <summary>Optional avatar image source URI; initials are shown without one.</summary>
    public string? AvatarUrl { get; init; }

    public override bool Equals(object? obj)
        => ReferenceEquals(this, obj)
           || (obj is AiTranslateAuthor other
               && string.Equals(Name, other.Name, StringComparison.Ordinal)
               && string.Equals(Role, other.Role, StringComparison.Ordinal)
               && string.Equals(AvatarUrl, other.AvatarUrl, StringComparison.Ordinal));

    public override int GetHashCode()
        => HashCode.Combine(Name, Role, AvatarUrl);
}

/// <summary>One translation the card asks your <see cref="AiTranslate.Translator"/> for.</summary>
/// <param name="Text">The text to translate, in its original language.</param>
/// <param name="From">The language of <paramref name="Text"/>.</param>
/// <param name="To">The language to translate into.</param>
/// <param name="CancellationToken">Cancelled when the reader picks another language, shows the original, or the card unmounts.</param>
public sealed record AiTranslateRequest(
    string Text,
    AiTranslateLanguage From,
    AiTranslateLanguage To,
    CancellationToken CancellationToken);

/// <summary>Payload when a translation finishes and is cached.</summary>
public sealed record AiTranslateCompletedEvent(
    AiTranslateLanguage From,
    AiTranslateLanguage To,
    string Text);

/// <summary>Payload when a translation fails (cancelled requests never raise this).</summary>
public sealed record AiTranslateFailedEvent(
    AiTranslateLanguage From,
    AiTranslateLanguage To,
    string Message,
    Exception? Exception);
