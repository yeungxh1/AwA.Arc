using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AwAUI.UI;
using StreamMark.AwAUI.Extensions;
using StreamMark.AwAUI.Rendering;
using StreamMark.Core.Pacing;
using StreamMark.Mermaid;
using StreamMark.RaTeX;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    static partial void RegisterMarkdownAndEditor(Dictionary<string, ComponentPageSpec> map)
    {
        // 1. Markdown (StreamMark + Monarch + Mermaid + RaTeX)
        map["markdown"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Streaming Reveal Playground",
                    "Interactive playground for StreamMark's 5 streaming reveal effects (Soft edge, Decode, Pixel trail, Blur in, Rise) with Letter / Word / Phrase pacing units, live parameter sliders, and EN/中文 switching.",
                    _ => new Gallery_StreamRevealPlayground(),
                    """
                    using AwA.Arc;
                    using StreamMark.AwAUI;
                    using StreamMark.AwAUI.Rendering;
                    using StreamMark.Core.Pacing;

                    var stream = new MarkdownStream(
                        reveal: StreamRevealOptions.SoftEdge(
                            edgeChars: 18,
                            tint: 0.85,
                            hueDegrees: 140,
                            unit: StreamRevealUnit.Letter,
                            charsPerSecond: 110));

                    new Markdown { Stream = stream };
                    stream.Push("The lighthouse had not been lit in forty years...");
                    stream.Complete();
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Full Markdown Preview",
                    "Self-drawn streaming Markdown powered by StreamMark with GFM tables, alerts, unified diff blocks, Monarch syntax coloring, native SVG Mermaid diagrams, and KaTeX/RaTeX math rendering.",
                    _ => new Gallery_MarkdownDemo(),
                    """
                    using AwA.Arc;
                    using StreamMark.AwAUI.Extensions;
                    using StreamMark.Mermaid;
                    using StreamMark.RaTeX;

                    new Markdown
                    {
                        Text = markdownSource,
                        Services = new MarkdownServices
                        {
                            Plugins = [new MermaidPlugin(), new RaTeXPlugin()],
                        },
                    };
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Markdown content to render."),
                new("Stream", "MarkdownStream?", "null", "Live incremental stream with pacing and reveal effects."),
                new("StreamReveal", "StreamRevealOptions?", "null", "Configures reveal effect (Fade, SoftEdge, Decode, PixelTrail, BlurIn, Rise), pacing unit (Letter, Word, Phrase), and speed for Append() streams."),
                new("ShowStreamCaret", "bool", "true", "Shows or hides the breathing stream caret at the active tail."),
                new("Services", "MarkdownServices?", "null", "Optional plugins (MermaidPlugin, RaTeXPlugin, MarkdownHighlightPlugin) and link/image policies."),
                new("UseMonarchHighlighting", "bool", "true", "Enables built-in 89-language Monarch syntax coloring for fenced code blocks."),
                new("OpensLinks", "bool", "true", "Opens safe clicked URLs via the host launcher."),
            ]);

        // 2. ChatThread + ChatComposer
        map["chat-thread"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Conversational thread with grouped author messages, live Markdown streaming replies with configurable reveal effects, emoji reactions, delivery badges, and integrated composer.",
                    _ => new Gallery_ChatThreadDemo(),
                    """
                    using AwA.Arc;
                    using StreamMark.AwAUI.Rendering;
                    using StreamMark.Core.Pacing;

                    new ChatThread
                    {
                        Messages = messages,
                        Participants = participants,
                        CurrentUserId = "me",
                        StreamReveal = StreamRevealOptions.BlurIn(unit: StreamRevealUnit.Word),
                        IsComposerVisible = true,
                        OnSendRequested = e => StreamAssistantReply(e.Draft.Text),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Messages", "IReadOnlyList<ChatMessage>?", "null", "Observable or list collection of chat messages."),
                new("Participants", "IEnumerable<ChatParticipant>?", "null", "Participant directory supplying author display names and avatars."),
                new("CurrentUserId", "string?", "null", "Participant id aligned to the outgoing right side."),
                new("StreamReveal", "StreamRevealOptions?", "null", "Reveal effect & pacing unit applied to incremental AppendToMessage() replies."),
                new("ShowStreamCaret", "bool", "true", "Shows or hides the breathing stream caret during active message streaming."),
                new("IsComposerVisible", "bool", "true", "Renders the integrated bottom ChatComposer."),
                new("OnSendRequested", "Action<ChatSendEventArgs>?", "null", "Raised when the user submits a message from the composer."),
            ]);
    }
}

internal sealed partial class Gallery_MarkdownDemo : Component
{
    private static readonly MarkdownServices s_services = new()
    {
        // The browser has no native ratex_ffi library. StreamMark already
        // renders the original LaTeX source when no math layout is available.
        Plugins = OperatingSystem.IsBrowser()
            ? [new MermaidPlugin()]
            : [new MermaidPlugin(), new RaTeXPlugin()],
    };

    private const string SampleMarkdown = """
        # AwA.Arc Markdown (StreamMark)

        Full-fidelity **GFM**, native SVG **Mermaid** diagrams, native **RaTeX** math, and **Monarch** syntax highlighting:

        > [!TIP]
        > Zero SkiaSharp dependency — rendered directly on AwAUI's native `DrawingContext`, `TextEngine`, and `AwAUI.Svg`!

        $$
        \int_{-\infty}^{\infty} e^{-x^2}\,dx = \sqrt{\pi}
        $$

        ```csharp
        public record Pipeline(string Name, bool ZeroSkia = true);
        ```

        ```mermaid
        flowchart LR
            A[Markdown Stream] --> B[StreamMark Parser]
            B --> C[Self-Drawn Blocks]
            B --> D[Mermaid SVG + RaTeX]
        ```

        | Feature | Package | Status |
        | --- | --- | --- |
        | Streaming Incremental Parser | `AwA.Arc.StreamMark` | Ready |
        | Mermaid Diagrams | `AwA.Arc.StreamMark.Mermaid` | Ready |
        | KaTeX / RaTeX Math | `AwA.Arc.StreamMark.RaTeX` | Ready |
        """;

    protected override Node Build() =>
        new Div
        {
            Class = "w-full rounded-panel border border-border bg-surface p-4",
            Children = [new Markdown { Text = SampleMarkdown, Services = s_services }],
        };
}

internal sealed partial class Gallery_ChatThreadDemo : Component
{
    private readonly IReadOnlyList<ChatParticipant> _participants =
    [
        new("ai", "AwA Assistant"),
        new("me", "You"),
    ];

    private readonly ObservableCollection<ChatMessage> _messages =
    [
        new ChatMessage
        {
            Id = "m1",
            AuthorId = "ai",
            CreatedAt = DateTimeOffset.Now.AddMinutes(-3),
            Text = "Hello! Ask me anything about **AwA.Arc.Markdown** or **AwA.Arc.Editor.Controls**.\n\n```csharp\nvar editor = new CodeEditor { LanguageId = \"csharp\" };\n```",
            Reactions = [new ChatReaction("🚀", 2, Mine: true)],
        },
        new ChatMessage
        {
            Id = "m2",
            AuthorId = "me",
            CreatedAt = DateTimeOffset.Now.AddMinutes(-1),
            Text = "Does it support streaming replies and multiple reveal effects?",
            Status = ChatMessageStatus.Read,
        },
    ];

    private readonly State<StreamRevealKind> _revealKind = new(StreamRevealKind.SoftEdge);
    private ChatThread? _thread;

    private StreamRevealOptions CurrentReveal() => _revealKind.Peek() switch
    {
        StreamRevealKind.SoftEdge => StreamRevealOptions.SoftEdge(charsPerSecond: 110),
        StreamRevealKind.Decode => StreamRevealOptions.Decode(charsPerSecond: 110),
        StreamRevealKind.PixelTrail => StreamRevealOptions.PixelTrail(charsPerSecond: 110),
        StreamRevealKind.BlurIn => StreamRevealOptions.BlurIn(unit: StreamRevealUnit.Word, charsPerSecond: 110),
        StreamRevealKind.Rise => StreamRevealOptions.Rise(unit: StreamRevealUnit.Phrase, charsPerSecond: 110),
        _ => StreamRevealOptions.DefaultFade with { CharsPerSecond = 110 },
    };

    private void StreamSimulatedReply(string userText)
    {
        var replyId = $"ai-{Guid.NewGuid():N}";
        _messages.Add(new ChatMessage
        {
            Id = replyId,
            AuthorId = "ai",
            CreatedAt = DateTimeOffset.Now,
            Text = string.Empty,
        });
        var reply = $"Streaming with **{_revealKind.Peek()}** reveal! You asked: *\"{userText}\"*. " +
                    "StreamMark renders each token directly on AwAUI's native `DrawingContext` with zero DOM churn.";
        _thread?.AppendToMessage(replyId, reply);
        _thread?.CompleteMessage(replyId);
    }

    protected override Node Build()
    {
        var active = _revealKind.Value;
        var pill = (bool on) => on
            ? "px-2.5 py-1 rounded-control text-xs font-medium cursor-pointer border border-accent bg-accent-subtle text-accent-strong"
            : "px-2.5 py-1 rounded-control text-xs font-medium cursor-pointer border border-border bg-surface text-secondary hover:bg-surface-muted";

        return new Div
        {
            Class = "w-full flex flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5",
                    Children =
                    [
                        new UIText("Stream reveal:") { Class = "text-xs text-muted mr-1" },
                        new UIButton { Class = pill(active == StreamRevealKind.SoftEdge), OnClick = _ => _revealKind.Value = StreamRevealKind.SoftEdge, Children = [new UIText("Soft edge")] },
                        new UIButton { Class = pill(active == StreamRevealKind.Decode), OnClick = _ => _revealKind.Value = StreamRevealKind.Decode, Children = [new UIText("Decode")] },
                        new UIButton { Class = pill(active == StreamRevealKind.PixelTrail), OnClick = _ => _revealKind.Value = StreamRevealKind.PixelTrail, Children = [new UIText("Pixel trail")] },
                        new UIButton { Class = pill(active == StreamRevealKind.BlurIn), OnClick = _ => _revealKind.Value = StreamRevealKind.BlurIn, Children = [new UIText("Blur in")] },
                        new UIButton { Class = pill(active == StreamRevealKind.Rise), OnClick = _ => _revealKind.Value = StreamRevealKind.Rise, Children = [new UIText("Rise")] },
                        new UIButton
                        {
                            Class = "ml-auto px-2.5 py-1 rounded-control text-xs font-medium cursor-pointer border border-border bg-surface-raised text-foreground hover:bg-surface-muted",
                            OnClick = _ => StreamSimulatedReply("Demo streaming reply"),
                            Children = [new UIText("▶ Stream demo reply")],
                        },
                    ],
                },
                new Div
                {
                    Style = "height:380px;",
                    Class = "w-full rounded-panel border border-border overflow-hidden",
                    Children =
                    [
                        new ChatThread
                        {
                            Messages = _messages,
                            Participants = _participants,
                            CurrentUserId = "me",
                            StreamReveal = CurrentReveal(),
                            ShowStreamCaret = false,
                            IsComposerVisible = true,
                            OnReady = t => _thread = t,
                            OnSendRequested = e =>
                            {
                                _messages.Add(new ChatMessage
                                {
                                    Id = Guid.NewGuid().ToString("N"),
                                    AuthorId = "me",
                                    CreatedAt = DateTimeOffset.Now,
                                    Text = e.Draft.Text,
                                    Status = ChatMessageStatus.Sent,
                                });
                                StreamSimulatedReply(e.Draft.Text);
                            },
                        },
                    ],
                },
            ],
        };
    }
}
