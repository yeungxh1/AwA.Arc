using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// An article a <see cref="TldrToggle"/> plays without a live summarizer, from data you give it:
/// the article, the model credited, a summary written for each length (1–5), and key points ranked by weight
/// (returned in article order). 1:1 port of official <c>TKCode.Arc.TldrToggleSimulation</c>.
/// </summary>
public sealed class TldrToggleSimulation
{
    /// <summary>Keep simulating timeouts, including retries, until the example switch is turned off.</summary>
    public bool SimulateFailure { get; set; }

    /// <summary>Simulate a timeout on the next uncached generation, then allow retry.</summary>
    public bool FailNextRequest { get; set; }

    /// <summary>Notifies the host that the one-shot failure was consumed.</summary>
    public Action? OnFailure { get; set; }

    internal bool Blog { get; private init; }

    /// <summary>A workspace sync article, with five summary lengths and paragraph-linked findings.</summary>
    public static TldrToggleSimulation CreateWorkspaceArticle() => new()
    {
        Blog = true,
        ThinkTime = TimeSpan.FromMilliseconds(660),
        Model = new("Claude Haiku 5.5", AiMarks.Claude),
        Article = new TldrArticle(
            "Syncing large workspaces 4× faster",
            [
                new("scale", "Last spring we heard from teams waiting eleven seconds to open Linear. Some of their workspaces held over 400,000 issues. After a laptop went to sleep, reconnecting meant replaying updates the device had already received. Our sync protocol was built for a team of fifty. Today, thousands of people can share a single workspace."),
                new("snapshot", "We traced the delay to our initial sync. The client fetched every issue, project and comment in the workspace before it started processing new updates. For a customer with 400,000 issues that meant parsing a 180 MB JSON snapshot on the main thread. People had to wait for that work to finish before they could see their first issue."),
                new("partial", "We now use partial bootstrapping. The client asks for just the teams, views and issues visible on the first screen, usually around 2 percent of the workspace. The rest follows over the same connection while you work. Opening another view fetches any missing records and saves them in IndexedDB for next time."),
                new("reconnect", "Each model now tracks its own sequence number. When a laptop wakes up, the client sends the last number it saw for each model and the server sends only the changes it missed. After a weekend offline it takes about 300 milliseconds to catch up. The old approach could replay some 40,000 updates."),
                new("results", "Across our largest workspaces the median time to interactive went from 11.2 seconds to 2.6 seconds. We also saw first-load memory fall 58 percent. We completed the rollout on October 6. In the following month the support team received two thirds fewer reports about sync."),
                new("future", "Every workspace now uses partial bootstrapping automatically. Next we’re moving the search index into a web worker to keep the command menu responsive while you type. We’ll share documentation for the sync protocol with integration partners in November."),
            ],
            SourceName: "Linear blog", AuthorName: "Olivia Bennett", Date: "Oct 21", ReadingTime: "2 min read")
        { SourceMark = AiMarks.Linear },
        Summaries =
        [
            "Linear now loads just the first screen of large workspaces and streams the rest. Median startup fell from 11.2 to 2.6 seconds, and first-load memory dropped 58 percent.",
            "Linear made its largest workspaces sync about 4x faster with partial bootstrapping. Instead of waiting for a full snapshot, the app loads the first screen, about 2 percent of a workspace, and streams other records in the background as people start working. Median time to interactive dropped from 11.2 to 2.6 seconds, and first-load memory fell 58 percent.",
            "Linear cut startup time for its largest workspaces by replacing a 180 MB snapshot with partial bootstrapping. The client fetches the first screen, about 2 percent of the workspace, and streams the rest in the background. Each model has its own sequence number, so reconnecting after a weekend takes about 300 milliseconds. Median time to interactive fell from 11.2 seconds to 2.6 seconds. Memory on first load dropped 58 percent, and sync support tickets fell by two thirds.",
            "Opening a Linear workspace with 400,000 issues used to mean parsing a 180 MB JSON snapshot on the main thread. Partial bootstrapping now loads just the records needed for the first screen, around 2 percent of the workspace. The rest streams in the background. After a weekend offline, per-model sequence numbers let the client catch up in about 300 milliseconds. Large workspaces became interactive in 2.6 seconds, down from 11.2. First-load memory dropped 58 percent. In the month after the rollout, Linear saw two thirds fewer support tickets about sync.",
            "For Linear’s largest teams, startup took over eleven seconds because the app downloaded a full copy of the workspace before showing any issues. The new sync protocol loads just enough data for the first screen, about 2 percent of the workspace, then streams other records in the background. Each model keeps a sequence number, so reconnecting devices can skip changes they already have. A laptop that was offline for the weekend now catches up in about 300 milliseconds. Median time to interactive fell from 11.2 to 2.6 seconds and initial memory use dropped 58 percent. The team saw two thirds fewer support tickets about sync after the October 6 rollout. Next, Linear plans to move search indexing into a web worker.",
        ],
        KeyPoints =
        [
            new("results", "For the largest workspaces, median time to interactive fell from 11.2 to 2.6 seconds."),
            new("partial", "Partial bootstrapping fetches roughly 2 percent of the workspace first and streams the rest."),
            new("snapshot", "Parsing a 180 MB snapshot on the main thread delayed the first render."),
            new("reconnect", "With a separate sequence number for each model, a client can reconnect after a weekend offline in about 300 ms."),
            new("results", "Memory use on first load fell 58 percent and sync tickets dropped by two thirds."),
            new("scale", "Teams with more than 400,000 issues waited over eleven seconds for a cold start."),
            new("future", "Linear plans to move search indexing to a web worker and publish sync documentation."),
        ],
    };

    /// <summary>The article to show and summarize.</summary>
    public TldrArticle? Article { get; set; }

    /// <summary>The model credited in the footer when the card has no <see cref="TldrToggle.Model"/>.</summary>
    public TldrModel? Model { get; set; }

    /// <summary>
    /// The summaries written for lengths 1 to 5, shortest first (aim for about 35, 60, 85, 100 and 130 words).
    /// A length without one falls back to the article's lead sentences.
    /// </summary>
    public IReadOnlyList<string>? Summaries { get; set; }

    /// <summary>
    /// The key points, most important first, each naming the paragraph it came from.
    /// A list of N (3 to 7, from the length) takes the first N and shows them in article order.
    /// </summary>
    public IReadOnlyList<TldrKeyPoint>? KeyPoints { get; set; }

    /// <summary>The thinking pause before the first chunk (0.7s by default).</summary>
    public TimeSpan ThinkTime { get; set; } = TldrStreams.DefaultThinkTime;

    /// <summary>
    /// Streams the written summary or key points for <paramref name="request"/> after <see cref="ThinkTime"/>.
    /// </summary>
    public IAsyncEnumerable<TldrStreamEvent> Summarize(TldrRequest request, bool fail = false)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Stream(request, fail, ThinkTime, paced: true);
    }

    internal IAsyncEnumerable<TldrStreamEvent> Stream(TldrRequest request, bool fail, TimeSpan thinkTime, bool paced) =>
        request.Mode == TldrMode.KeyPoints
            ? TldrStreams.Stream(null, Points(request), thinkTime, paced, request.CancellationToken, fail)
            : TldrStreams.Stream(Summary(request), null, thinkTime, paced, request.CancellationToken, fail);

    /// <summary>The written summary for the request's length, else the lead sentences.</summary>
    internal string Summary(TldrRequest request) =>
        Summaries is { } summaries
        && request.Length - 1 < summaries.Count
        && !string.IsNullOrWhiteSpace(summaries[request.Length - 1])
            ? summaries[request.Length - 1]
            : TldrStreams.SimulatedSummary(request);

    /// <summary>The first <see cref="TldrRequest.PointCount"/> ranked points in article order, else the lead sentences.</summary>
    internal IReadOnlyList<TldrKeyPoint> Points(TldrRequest request)
    {
        if (KeyPoints is not { Count: > 0 } ranked)
        {
            return TldrStreams.SimulatedPoints(request);
        }

        var order = new Dictionary<string, int>(StringComparer.Ordinal);
        var paragraphs = request.Article.Paragraphs;
        for (int i = 0; i < paragraphs.Count; i++)
        {
            order.TryAdd(paragraphs[i].Id, i);
        }

        int count = Math.Clamp(request.PointCount, 1, ranked.Count);
        var selected = new TldrKeyPoint[count];
        for (int i = 0; i < count; i++)
        {
            selected[i] = ranked[i];
        }

        // Insertion sort by article paragraph order (stable, AOT-safe, zero LINQ allocation)
        for (int i = 1; i < selected.Length; i++)
        {
            var cur = selected[i];
            int curIdx = cur.SourceId is { } src && order.TryGetValue(src, out int idx) ? idx : int.MaxValue;
            int j = i - 1;
            while (j >= 0)
            {
                var prev = selected[j];
                int prevIdx = prev.SourceId is { } psrc && order.TryGetValue(psrc, out int pidx) ? pidx : int.MaxValue;
                if (prevIdx <= curIdx) break;
                selected[j + 1] = prev;
                j--;
            }
            selected[j + 1] = cur;
        }

        return selected;
    }

    private static readonly TldrArticle s_defaultArticle = new(
        "Designing Zero-Allocation Vector UI Pipelines",
        [
            new("intro", "Declarative layout trees paired with live vector graphics stay rock solid when per-frame heap churn is eliminated."),
            new("display-list", "Recording paint operations into compact display lists decouples UI layout from rasterization via pooled buffers."),
            new("springs", "Critically damped zero-bounce springs driven by a unified UI clock settle deterministically with zero idle timers."),
            new("results", "Across 40 benchmarked components, display-list recording cut p99 frame build time from 6.4ms to 1.8ms (-78% Gen0)."),
        ],
        SourceName: "Arc Engineering",
        AuthorName: "Devon Brooks",
        Date: "Oct 21, 2026",
        ReadingTime: "3 min read");

    private static readonly TldrModel s_defaultModel = new("Arc Summarize");

    private static readonly string[] s_defaultSummaries =
    [
        // Length 1 (~35 words)
        "Recording vector paint commands into pooled display lists and driving critically damped springs from a unified UI clock cuts p99 frame time from 6.4ms to 1.8ms while dropping Gen0 allocations by 78%.",
        // Length 2 (~60 words)
        "Combining declarative layouts with compact display lists decouples UI layout from rasterization and eliminates per-frame heap churn. Retaining shaped text layouts avoids streaming allocation spikes, while a unified UI clock drives bounce-free springs and clean reduced-motion snapping. Across 40 benchmarked components, p99 frame build time dropped from 6.4ms to 1.8ms with 78% fewer Gen0 allocations.",
        // Length 3 (~85 words)
        "Modern interfaces pair declarative layout trees with live vector surfaces, making allocation discipline essential for smooth frame pacing. Encoding fills, rounded rects, and paths into pooled display lists decouples layout from rasterization, while cached text layouts keep streaming reveals allocation-free. A unified UI clock coordinates critically damped springs, reduced-motion snapping, and imperative accessibility updates without DOM rebuilds. In our 40-component benchmark suite, this architecture cut p99 frame build time from 6.4ms to 1.8ms and lowered Gen0 allocations by 78%.",
        // Length 4 (~100 words)
        "Modern desktop and mobile interfaces rely on declarative layout trees alongside live vector graphics, where avoiding per-frame heap churn is critical on constrained hardware. Recording paint operations into compact display lists decouples layout from rasterization by encoding geometry directly into pooled byte buffers. Retaining shaped paragraph layouts and quantized alpha styles prevents glyph allocation spikes during live text streaming. A unified UI clock drives zero-bounce critically damped springs, reduced-motion snapping, and imperative accessibility updates with zero DOM rebuilds. Benchmarks across 40 components show p99 frame build time falling from 6.4ms to 1.8ms and Gen0 allocations dropping 78%.",
        // Length 5 (~130 words)
        "Modern desktop and mobile interfaces increasingly combine declarative layout trees with live vector graphics, so avoiding per-frame heap churn is essential for consistent frame pacing on constrained devices. Recording paint commands into compact display lists decouples UI layout from rasterization, encoding solid fills, rounded rectangles, and clipped paths straight into pooled byte buffers. Retaining shaped paragraph layouts with quantized alpha styles eliminates per-frame font fallback and glyph run allocations during streaming text reveals. Driving all motion through a unified UI clock allows reduced-motion accessibility settings to snap cleanly and lets critically damped zero-bounce springs settle deterministically with zero idle timers. Imperative style overrides keep semantics and live announcements synchronized without DOM rebuilds, cutting p99 frame time from 6.4ms to 1.8ms and Gen0 allocations by 78% across 40 components.",
    ];

    private static readonly TldrKeyPoint[] s_defaultKeyPoints =
    [
        // Ranked by importance; Simulation.Points() re-orders them into article order!
        new("results", "Benchmarks across 40 components cut p99 frame time from 6.4ms to 1.8ms (-78% Gen0 allocations)."),
        new("display-list", "Display lists encode solid fills, rounded rects, and paths straight into pooled byte buffers."),
        new("springs", "Critically damped zero-bounce springs settle deterministically with zero idle timers."),
        new("intro", "Eliminating per-frame heap churn keeps declarative + vector UI frame pacing rock solid."),
    ];

    private static readonly TldrArticle s_releaseArticle = new(
        "Arc Runtime 2.4 — Instant Cold Starts & Adaptive Contrast",
        [
            new("cold-start", "Arc Runtime 2.4 introduces pre-warmed shader caches and trimmed AOT metadata tables, bringing cold startup latency under 90ms on desktop hardware."),
            new("contrast", "Adaptive OKLCH contrast scaling now adjusts border hairlines and muted captions automatically when switching between standard and high-contrast display profiles."),
            new("telemetry", "Built-in frame-budget diagnostics flag any component exceeding 4ms of layout or paint work during development without adding release overhead."),
            new("migration", "Existing applications upgrade with zero API breaks; legacy style properties remain supported alongside the new retained surface primitives."),
        ],
        SourceName: "Release Notes",
        AuthorName: "Elena Vance",
        Date: "Nov 4, 2026",
        ReadingTime: "2 min read");

    private static readonly string[] s_releaseSummaries =
    [
        "Arc Runtime 2.4 brings sub-90ms cold starts, adaptive OKLCH contrast scaling, and dev-only 4ms frame diagnostics with zero breaking changes.",
        "Arc Runtime 2.4 cuts cold startup below 90ms via pre-warmed shader caches and trimmed AOT tables, adds automatic OKLCH contrast scaling for borders and captions, introduces zero-overhead dev frame-budget diagnostics, and preserves full backward compatibility.",
        "Arc Runtime 2.4 delivers sub-90ms desktop cold starts using pre-warmed shader caches and compact AOT metadata. It also adds adaptive OKLCH contrast scaling for high-contrast displays, dev-only telemetry that flags components exceeding a 4ms budget, and a drop-in upgrade path with zero breaking API changes.",
    ];

    private static readonly TldrKeyPoint[] s_releaseKeyPoints =
    [
        new("cold-start", "Pre-warmed shader caches and trimmed AOT tables bring cold startup under 90ms."),
        new("contrast", "Adaptive OKLCH contrast automatically tunes hairlines and captions across display profiles."),
        new("telemetry", "Dev-only frame diagnostics flag >4ms components with zero release overhead."),
        new("migration", "Drop-in upgrade with zero breaking API changes for existing applications."),
    ];

    /// <summary>
    /// Creates a rich built-in editorial simulation with 5 length-tuned summaries and 7 ranked key points
    /// linked back to source paragraphs.
    /// </summary>
    public static TldrToggleSimulation CreateDefault() => new()
    {
        Article = s_defaultArticle,
        Model = s_defaultModel,
        ThinkTime = TldrStreams.DefaultThinkTime,
        Summaries = s_defaultSummaries,
        KeyPoints = s_defaultKeyPoints,
    };

    /// <summary>Creates a concise product release note simulation for secondary showcase sections.</summary>
    public static TldrToggleSimulation CreateReleaseNote() => new()
    {
        Article = s_releaseArticle,
        Model = s_defaultModel,
        ThinkTime = TimeSpan.FromMilliseconds(550),
        Summaries = s_releaseSummaries,
        KeyPoints = s_releaseKeyPoints,
    };

    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj)) return true;
        if (obj is not TldrToggleSimulation other) return false;
        if (!Equals(Article, other.Article)
            || !Equals(Model, other.Model)
            || ThinkTime != other.ThinkTime)
        {
            return false;
        }
        if (!ListEquals(Summaries, other.Summaries)) return false;
        if (!ListEquals(KeyPoints, other.KeyPoints)) return false;
        return true;
    }

    public override int GetHashCode()
    {
        var h = new HashCode();
        h.Add(Article);
        h.Add(Model);
        h.Add(ThinkTime);
        h.Add(Summaries?.Count ?? 0);
        h.Add(KeyPoints?.Count ?? 0);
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
}
