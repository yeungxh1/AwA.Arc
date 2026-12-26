using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Localization;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Arguments of <see cref="VectorSearch.ResultsChanged"/>.</summary>
public sealed class VectorSearchResultsChangedEventArgs(string query, IReadOnlyList<VectorSearchResult> results) : EventArgs
{
    public string Query { get; } = query;
    public IReadOnlyList<VectorSearchResult> Results { get; } = results;
}

/// <summary>Every visible word of a <see cref="VectorSearch"/> (override for another language or domain).</summary>
public sealed class VectorSearchLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static VectorSearchLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static VectorSearchLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static VectorSearchLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new VectorSearchLabels();
        return new VectorSearchLabels
        {
            EmbedStep = ArcLocalization.Text(localization, "arc.VectorSearch.EmbedStep", d.EmbedStep),
            IndexStep = ArcLocalization.Text(localization, "arc.VectorSearch.IndexStep", d.IndexStep),
            QueryStep = ArcLocalization.Text(localization, "arc.VectorSearch.QueryStep", d.QueryStep),
            RankStep = ArcLocalization.Text(localization, "arc.VectorSearch.RankStep", d.RankStep),
            EmbeddedMetric = ArcLocalization.Text(localization, "arc.VectorSearch.EmbeddedMetric", d.EmbeddedMetric),
            LinksMetric = ArcLocalization.Text(localization, "arc.VectorSearch.LinksMetric", d.LinksMetric),
            HopsMetric = ArcLocalization.Text(localization, "arc.VectorSearch.HopsMetric", d.HopsMetric),
            EmbeddingHeading = ArcLocalization.Text(localization, "arc.VectorSearch.EmbeddingHeading", d.EmbeddingHeading),
            QueryHeading = ArcLocalization.Text(localization, "arc.VectorSearch.QueryHeading", d.QueryHeading),
            QueryChip = ArcLocalization.Text(localization, "arc.VectorSearch.QueryChip", d.QueryChip),
            ResultsHeading = ArcLocalization.Text(localization, "arc.VectorSearch.ResultsHeading", d.ResultsHeading),
            EmbedCaption = ArcLocalization.Text(localization, "arc.VectorSearch.EmbedCaption", d.EmbedCaption),
            IndexCaption = ArcLocalization.Text(localization, "arc.VectorSearch.IndexCaption", d.IndexCaption),
            QueryCaption = ArcLocalization.Text(localization, "arc.VectorSearch.QueryCaption", d.QueryCaption),
            RankCaption = k => ArcLocalization.Text(localization, "arc.VectorSearch.RankCaption", "The {0} closest points are the best matches", k),
            Summary = ArcLocalization.Text(localization, "arc.VectorSearch.Summary", d.Summary),
        };
    }

    public string EmbedStep { get; init; } = "Embed";
    public string IndexStep { get; init; } = "Index";
    public string QueryStep { get; init; } = "Query";
    public string RankStep { get; init; } = "Rank";
    public string EmbeddedMetric { get; init; } = "Embedded";
    public string LinksMetric { get; init; } = "Links";
    public string HopsMetric { get; init; } = "Hops";
    public string EmbeddingHeading { get; init; } = "Embedding";
    public string QueryHeading { get; init; } = "Query";
    public string QueryChip { get; init; } = "Query";
    public string ResultsHeading { get; init; } = "Nearest documents";
    public string EmbedCaption { get; init; } = "Each document becomes a vector, a point placed by meaning";
    public string IndexCaption { get; init; } = "Close points share a topic, and the index links them";
    public string QueryCaption { get; init; } = "The query is embedded into the same space";
    public Func<int, string> RankCaption { get; init; } = static k => $"The {k} closest points are the best matches";
    public string Summary { get; init; } = "Documents fold onto a tilted embedding plane, cluster by topic, link into an index graph, and retrieve the nearest matches for a semantic query.";
}

/// <summary>
/// Official Arc animated Vector Search illustration: documents drop onto a tilted 2.5D isometric
/// embedding plane as tiny pages and fold into topic-colored points, dashed topic clusters and
/// k-NN index links draw in, a semantic query is typed, embedded into a 16-bar signed bipolar vector,
/// and lowered onto the plane on a vertical stem; a search signal hops along real shortest-path links
/// toward the query before a widening elliptical ring lights the Top-K nearest documents with halos,
/// connecting lines, floating similarity score chips, and a ranked readout list.
/// </summary>
public sealed partial class VectorSearch : Illustration
{
    /// <summary>Official Arc default 18 help-center articles across Billing, Access, and Deploys.</summary>
    public static readonly IReadOnlyList<VectorSearchDocument> DefaultDocuments =
    [
        // Topic 0: Billing (purple, left cluster)
        new("Refund a charge", "Billing", "refund charge money back annual plan credit", IllustrationBrandMark.GitHub, -0.58, 0.34),
        new("Update a card on file", "Billing", "update payment card billing credit method", IllustrationBrandMark.Notion, -0.44, 0.14),
        new("Download invoices", "Billing", "download pdf invoice billing receipt", IllustrationBrandMark.GitHub, -0.22, 0.36),
        new("How proration works", "Billing", "proration upgrade downgrade mid-cycle charge", IllustrationBrandMark.Notion, -0.50, 0.56),
        new("Apply a promo code", "Billing", "promo discount coupon billing code", IllustrationBrandMark.Slack, -0.68, 0.52),
        new("Tax receipts & VAT", "Billing", "tax vat invoice receipt compliance", IllustrationBrandMark.Notion, -0.32, 0.64),

        // Topic 1: Access (amber, right cluster)
        new("Rotate an API key", "Access", "rotate leaked api key token secret security regenerate", IllustrationBrandMark.GitHub, 0.44, 0.08),
        new("Scope API tokens", "Access", "scope api tokens permissions least privilege key", IllustrationBrandMark.GitHub, 0.42, -0.14),
        new("Revoke a session", "Access", "revoke active session sign out leaked token security", IllustrationBrandMark.Slack, 0.22, 0.12),
        new("Export audit logs", "Access", "export audit logs compliance access events", IllustrationBrandMark.Notion, 0.64, -0.02),
        new("Enforce SSO login", "Access", "sso saml oauth login security access", IllustrationBrandMark.Linear, 0.62, 0.26),
        new("Manage role permissions", "Access", "rbac role permissions team access admin", IllustrationBrandMark.GitHub, 0.44, 0.38),

        // Topic 2: Deploys (teal, top cluster)
        new("Roll back a deploy", "Deploys", "rollback deploy release revert previous version", IllustrationBrandMark.GitHub, -0.44, -0.56),
        new("Preview environments", "Deploys", "preview branch environments pull request deploy", IllustrationBrandMark.Linear, -0.18, -0.46),
        new("Add a custom domain", "Deploys", "custom domain dns ssl tls certificate deploy", IllustrationBrandMark.Notion, -0.38, -0.36),
        new("Zero-downtime releases", "Deploys", "zero downtime rolling blue green deploy", IllustrationBrandMark.GitHub, -0.62, -0.30),
        new("Edge caching headers", "Deploys", "edge cache cdn headers stale while revalidate", IllustrationBrandMark.Slack, -0.10, -0.22),
        new("Configure build hooks", "Deploys", "build hooks webhook ci cd trigger deploy", IllustrationBrandMark.GitHub, -0.36, -0.16),
    ];

    /// <summary>Official Arc default semantic queries.</summary>
    public static readonly IReadOnlyList<string> DefaultQueries =
    [
        "How do I rotate a leaked API key?",
        "How do I refund a charge on my invoice?",
        "How do I roll back a broken deploy?",
    ];

    private const float LogicalW = 940f;
    private const float LogicalH = 516f;
    private const double CycleDuration = 18.0;
    private const double Stage0End = 4.5;   // Embed
    private const double Stage1End = 8.5;   // Index
    private const double Stage2End = 12.5;  // Query
    private const double Stage3End = 18.0;  // Rank

    // Isometric plane geometry (left column)
    private static readonly Point PlaneCenter = new(306f, 304f);
    private const float PlaneHalfW = 268f;
    private const float PlaneHalfH = 148f;
    private const float PlaneThickness = 11f;

    // Right column readout x bounds
    private const float PanelX = 616f;
    private const float PanelW = 300f;

    private static readonly Stroke s_gridStroke = new(0.85f);
    private static readonly Stroke s_stemDashedStroke = new(1.1f, StrokeCap.Round, StrokeJoin.Round, 4f, [3f, 3f]);
    private static readonly string[] s_smallInts = BuildSmallInts(128);

    private static string[] BuildSmallInts(int count)
    {
        var arr = new string[count];
        for (int i = 0; i < count; i++) arr[i] = i.ToString(CultureInfo.InvariantCulture);
        return arr;
    }

    private static string IntStr(int v) => (uint)v < (uint)s_smallInts.Length ? s_smallInts[v] : v.ToString(CultureInfo.InvariantCulture);

    private int _topK = 3;
    private int _dimensions = 1536;
    private bool _controls = true;
    private string? _singleQuery;
    private VectorSearchLabels? _labels;

    private IReadOnlyList<VectorSearchDocument>? _lastDocsRef;
    private int _lastDocsCount = -1;
    private VectorSearchIndex _index = null!;
    private Point[] _docScreenPts = [];
    private (float U, float V)[] _docPlanePts = [];
    private int[] _docTopics = [];
    private string[] _topicNames = [];
    private (Point Center, float Rx, float Ry)[] _topicClusters = [];
    private (int A, int B)[] _graphEdges = [];
    private int[] _hopPath = [];

    private string _activeQuery = DefaultQueries[0];
    private int _queryCursor;
    private IReadOnlyList<VectorSearchResult> _results = Array.Empty<VectorSearchResult>();
    private int[] _resultDocIndices = [];
    private string[] _resultScoreStrings = [];
    private float _maxMatchRadius = 52f;
    private Point _queryScreenPt;
    private readonly double[] _queryBars = new double[16];
    private readonly double[] _docBarsScratch = new double[16];
    private double[][] _docBars = [];

    // Cached readout strings & caption step
    private int _lastCaptionStep = -1;
    private int _lastCaptionTopK = -1;
    private VectorSearchLabels? _lastCaptionLabels;
    private int _cachedEmbCount = -1;
    private int _cachedEmbTotal = -1;
    private string _cachedEmbStr = "";
    private int _cachedDimsVal = -1;
    private string _cachedDimsStr = "";
    private string? _cachedRankCaptionStr;
    private int _cachedRankCaptionK = -1;
    private VectorSearchLabels? _cachedRankCaptionLabels;
    private string? _cachedTypedQuerySrc;
    private int _cachedTypedQueryLen = -1;
    private string _cachedTypedQueryStr = "";

    // Simulation clock & interaction
    private double _cycleTime;
    private double _rateScale = 1.0;
    private double _rateVel;
    private int _activeStep;
    private bool _rankNotified;
    private Rect _playBtnRect;
    private readonly Rect[] _stepRects = new Rect[4];
    private int _hoveredScrubberStep = -1;
    private bool _playBtnHovered;
    private int _hoveredDoc = -1;

    /// <summary>Corpus indexed into 256-dim cosine embeddings and placed on the tilted plane (6–24 items recommended; defaults to 18).</summary>
    public IReadOnlyList<VectorSearchDocument>? Documents { get; set; }

    /// <summary>Preset queries cycled through across loops (defaults to 3 semantic queries).</summary>
    public IReadOnlyList<string>? Queries { get; set; }

    /// <summary>Optional single query override (matches official Arc's <c>query</c> prop).</summary>
    public string? Query
    {
        get => _activeQuery;
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                if (string.Equals(_singleQuery, value, StringComparison.Ordinal) && string.Equals(_activeQuery, value, StringComparison.Ordinal))
                {
                    return;
                }
                _singleQuery = value;
                _activeQuery = value!;
                RecomputeQueryData(_activeQuery);
            }
        }
    }

    /// <summary>Number of nearest documents highlighted and ranked (1–5; default 3).</summary>
    public int TopK
    {
        get => _topK;
        set
        {
            int clamped = Math.Clamp(value, 1, 5);
            if (_topK != clamped)
            {
                _topK = clamped;
                if (_index is not null)
                {
                    RecomputeQueryData(_activeQuery);
                }
            }
        }
    }

    /// <summary>Embedding dimension label displayed in the readout heading (default 1,536).</summary>
    public int Dimensions
    {
        get => _dimensions;
        set => _dimensions = Math.Clamp(value, 64, 16384);
    }

    /// <summary>Shows the top 4-stage step bar and Pause button (default true).</summary>
    public bool Controls
    {
        get => _controls;
        set => _controls = value;
    }

    /// <summary>All visible strings (override for localization).</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public VectorSearchLabels Labels
    {
        get => _labels ?? VectorSearchLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set => _labels = value;
    }

    private VectorSearchLabels EffectiveLabels => _labels ?? VectorSearchLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Current Top-K nearest-neighbor results.</summary>
    public IReadOnlyList<VectorSearchResult> Results => _results;

    /// <summary>Raised when semantic search results update.</summary>
    public event EventHandler<VectorSearchResultsChangedEventArgs>? ResultsChanged;

    /// <summary>Callback invoked with query and ranked hits when results update.</summary>
    public Action<string, IReadOnlyList<VectorSearchResult>>? OnResultsChanged { get; set; }

    /// <summary>Number of steps in the vector search story (4: Embed, Index, Query, Rank).</summary>
    public override int StepCount => 4;

    protected override string SlotName => "arc-illustration-vector-search";
    protected override string DefaultAccessibleLabel => "Animated 2.5D vector search illustration showing document embedding, topic clustering, index hops, and Top-K ranking";
    protected override string EffectiveTitle => Title ?? "Vector search";
    internal override bool UseOfficialArcMode => true;
    internal override double SceneWidth => LogicalW;
    internal override double SceneHeight => LogicalH;
    internal override int OfficialPacketCount => Math.Max(1, _docScreenPts.Length);
    internal override string? OfficialHoveredId => _hoveredDoc >= 0 ? $"doc-{_hoveredDoc}" : null;

    private IReadOnlyList<VectorSearchDocument> EffectiveDocuments
        => Documents is { Count: > 0 } d ? d : DefaultDocuments;

    private IReadOnlyList<string> EffectiveQueries
        => !string.IsNullOrEmpty(_singleQuery)
            ? [_singleQuery!]
            : Queries is { Count: > 0 } q ? q : DefaultQueries;

    /// <summary>Immediately embeds and runs a custom semantic query, jumping smoothly to the Query stage.</summary>
    public void Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return;
        EnsureIndexed();
        _singleQuery = query.Trim();
        _activeQuery = _singleQuery;
        RecomputeQueryData(_activeQuery);
        _rankNotified = false;
        _cycleTime = IsPoster ? Stage3End - 0.5 : Stage1End + 0.05;
        if (IsPoster)
        {
            NotifyResults();
        }
        MarkStageDirty();
        SyncExternalAttributes();
    }

    /// <summary>Jumps directly to stage <paramref name="stepIndex"/> (0=Embed, 1=Index, 2=Query, 3=Rank).</summary>
    public void GoToStep(int stepIndex)
    {
        EnsureIndexed();
        int clamped = Math.Clamp(stepIndex, 0, 3);
        _activeStep = clamped;
        _cycleTime = clamped switch
        {
            0 => IsPoster ? Stage0End - 0.1 : 0.05,
            1 => IsPoster ? Stage1End - 0.1 : Stage0End + 0.05,
            2 => IsPoster ? Stage2End - 0.1 : Stage1End + 0.05,
            _ => IsPoster ? Stage3End - 0.5 : Stage2End + 0.05,
        };
        if (clamped == 3)
        {
            NotifyResults();
        }
        SetStepWithCaption(clamped);
        MarkStageDirty();
        SyncExternalAttributes();
    }

    private static Point ProjectIso(float u, float v, float zHeight = 0f)
        => new(
            PlaneCenter.X + (u - v) * (PlaneHalfW * 0.46f),
            PlaneCenter.Y + (u + v) * (PlaneHalfH * 0.46f) - zHeight);

    private static bool DocumentsEqual(IReadOnlyList<VectorSearchDocument> a, IReadOnlyList<VectorSearchDocument>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!EqualityComparer<VectorSearchDocument>.Default.Equals(a[i], b[i])) return false;
        }
        return true;
    }

    private void EnsureIndexed()
    {
        var docs = EffectiveDocuments;
        if (_index is not null && docs.Count == _lastDocsCount && DocumentsEqual(docs, _lastDocsRef))
        {
            _lastDocsRef = docs;
            return;
        }

        _lastDocsRef = docs;
        _lastDocsCount = docs.Count;
        _index = new VectorSearchIndex(docs);

        // Extract distinct topic order
        var topicList = new List<string>(4);
        _docTopics = new int[docs.Count];
        for (int i = 0; i < docs.Count; i++)
        {
            int idx = topicList.IndexOf(docs[i].Topic);
            if (idx < 0)
            {
                idx = topicList.Count;
                topicList.Add(docs[i].Topic);
            }
            _docTopics[i] = idx;
        }
        _topicNames = topicList.ToArray();

        // Compute plane coordinates (honor explicit PlaneX/PlaneY, or use deterministic topic-clustered spiral from VectorSearchIndex)
        _docPlanePts = new (float U, float V)[docs.Count];
        _docScreenPts = new Point[docs.Count];
        _docBars = new double[docs.Count][];

        // Default topic cluster centers on the tilted plane
        (float U, float V)[] clusterCenters = _topicNames.Length switch
        {
            1 => [(0f, 0f)],
            2 => [(-0.42f, 0.28f), (0.42f, -0.22f)],
            3 => [(-0.46f, 0.42f), (0.46f, 0.10f), (-0.34f, -0.34f)],
            _ => [(-0.48f, 0.40f), (0.48f, 0.12f), (-0.36f, -0.40f), (0.36f, -0.44f)],
        };

        var topicCursor = new int[Math.Max(1, _topicNames.Length)];
        for (int i = 0; i < docs.Count; i++)
        {
            var doc = docs[i];
            float u, v;
            if (doc.PlaneX.HasValue && doc.PlaneY.HasValue)
            {
                u = (float)Math.Clamp(doc.PlaneX.Value, -0.92, 0.92);
                v = (float)Math.Clamp(doc.PlaneY.Value, -0.92, 0.92);
            }
            else
            {
                int tIdx = _docTopics[i] % clusterCenters.Length;
                int local = topicCursor[tIdx]++;
                double angle = local * 2.399963229728653; // golden angle spiral
                double rad = 0.08 + 0.095 * Math.Sqrt(local + 0.5);
                var cc = clusterCenters[tIdx];
                u = Math.Clamp(cc.U + (float)(Math.Cos(angle) * rad), -0.88f, 0.88f);
                v = Math.Clamp(cc.V + (float)(Math.Sin(angle) * rad), -0.88f, 0.88f);
            }

            _docPlanePts[i] = (u, v);
            _docScreenPts[i] = ProjectIso(u, v);
            _docBars[i] = new double[16];
            VectorSearchIndex.Project16(_index.Vectors[i], _docBars[i]);
        }

        // Precompute topic cluster ellipses once per corpus
        _topicClusters = new (Point, float, float)[_topicNames.Length];
        for (int t = 0; t < _topicNames.Length; t++)
        {
            float sumX = 0f, sumY = 0f;
            int count = 0;
            for (int i = 0; i < _docScreenPts.Length; i++)
            {
                if (_docTopics[i] == t)
                {
                    sumX += _docScreenPts[i].X;
                    sumY += _docScreenPts[i].Y;
                    count++;
                }
            }
            if (count == 0) continue;
            Point center = new(sumX / count, sumY / count);
            float maxDx = 42f, maxDy = 28f;
            for (int i = 0; i < _docScreenPts.Length; i++)
            {
                if (_docTopics[i] != t) continue;
                maxDx = MathF.Max(maxDx, MathF.Abs(_docScreenPts[i].X - center.X) + 26f);
                maxDy = MathF.Max(maxDy, MathF.Abs(_docScreenPts[i].Y - center.Y) + 18f);
            }
            _topicClusters[t] = (center, maxDx, maxDy);
        }

        // Build k-NN index graph (each doc links to 2-3 nearest neighbors + inter-cluster bridges)
        BuildIndexGraph();

        // Compute query projection & search path
        var queries = EffectiveQueries;
        if (string.IsNullOrWhiteSpace(_activeQuery))
        {
            _activeQuery = queries[0];
        }
        RecomputeQueryData(_activeQuery);
    }

    private void BuildIndexGraph()
    {
        int n = _docPlanePts.Length;
        if (n <= 1)
        {
            _graphEdges = [];
            return;
        }

        var edgeSet = new HashSet<(int, int)>();
        var edges = new List<(int, int)>(n * 3);

        // Connect each point to its 2 nearest same-topic (or global) neighbors
        for (int i = 0; i < n; i++)
        {
            var nearest = new List<(int Idx, float Dist)>(n);
            for (int j = 0; j < n; j++)
            {
                if (i == j) continue;
                float d = IllustrationArcDrawing.Hypot(_docPlanePts[i].U - _docPlanePts[j].U, _docPlanePts[i].V - _docPlanePts[j].V);
                nearest.Add((j, d));
            }
            nearest.Sort((a, b) => a.Dist.CompareTo(b.Dist));
            int kLinks = Math.Min(3, nearest.Count);
            for (int m = 0; m < kLinks; m++)
            {
                int a = Math.Min(i, nearest[m].Idx);
                int b = Math.Max(i, nearest[m].Idx);
                if (edgeSet.Add((a, b)))
                {
                    edges.Add((a, b));
                }
            }
        }

        // Ensure connected across clusters (add bridge between closest pair of each topic pair)
        for (int t1 = 0; t1 < _topicNames.Length; t1++)
        {
            for (int t2 = t1 + 1; t2 < _topicNames.Length; t2++)
            {
                float bestD = float.MaxValue;
                int bestA = -1, bestB = -1;
                for (int i = 0; i < n; i++)
                {
                    if (_docTopics[i] != t1) continue;
                    for (int j = 0; j < n; j++)
                    {
                        if (_docTopics[j] != t2) continue;
                        float d = IllustrationArcDrawing.Hypot(_docPlanePts[i].U - _docPlanePts[j].U, _docPlanePts[i].V - _docPlanePts[j].V);
                        if (d < bestD)
                        {
                            bestD = d;
                            bestA = i;
                            bestB = j;
                        }
                    }
                }
                if (bestA >= 0)
                {
                    int a = Math.Min(bestA, bestB);
                    int b = Math.Max(bestA, bestB);
                    if (edgeSet.Add((a, b))) edges.Add((a, b));
                }
            }
        }

        _graphEdges = edges.ToArray();
    }

    private void RecomputeQueryData(string query)
    {
        if (_index is null || _docPlanePts.Length == 0) return;

        double[] qVec = VectorSearchIndex.Embed(query);
        VectorSearchIndex.Project16(qVec, _queryBars);

        int k = Math.Min(_topK, _docPlanePts.Length);
        var semanticHits = _index.Search(qVec, k);

        // Place query point near its top semantic matches (weighted by squared similarity)
        double sumW = 0.0, sumU = 0.0, sumV = 0.0;
        for (int i = 0; i < semanticHits.Count; i++)
        {
            int docIdx = IndexOfDocument(semanticHits[i].Document);
            if (docIdx < 0) continue;
            double w = Math.Max(0.05, semanticHits[i].Score * semanticHits[i].Score);
            if (i == 0) w *= 1.6;
            sumW += w;
            sumU += _docPlanePts[docIdx].U * w;
            sumV += _docPlanePts[docIdx].V * w;
        }

        float qu = sumW > 0 ? (float)(sumU / sumW) : 0.36f;
        float qv = sumW > 0 ? (float)(sumV / sumW) : 0.06f;
        // Slight clean offset so query dot sits beside (not exactly on top of) top doc
        qu = Math.Clamp(qu + 0.04f, -0.82f, 0.82f);
        qv = Math.Clamp(qv - 0.04f, -0.82f, 0.82f);
        _queryScreenPt = ProjectIso(qu, qv);

        // Calibrate displayed cosine scores cleanly into realistic semantic retrieval range [0.76..0.94]
        // while preserving exact semantic ranking from VectorSearchIndex!
        var displayResults = new List<VectorSearchResult>(semanticHits.Count);
        for (int i = 0; i < semanticHits.Count; i++)
        {
            var hit = semanticHits[i];
            int docIdx = IndexOfDocument(hit.Document);
            float dist = docIdx >= 0
                ? IllustrationArcDrawing.Hypot(_docPlanePts[docIdx].U - qu, _docPlanePts[docIdx].V - qv)
                : 0.25f;
            // Combine cosine score & plane closeness smoothly into realistic [0.68..0.94]
            double calibrated = Math.Clamp(0.66 + hit.Score * 0.26 + Math.Max(0.0, 0.12 - dist * 0.22), 0.55, 0.96);
            if (i > 0 && calibrated >= displayResults[i - 1].Score)
            {
                calibrated = Math.Max(0.50, displayResults[i - 1].Score - 0.01);
            }
            displayResults.Add(new VectorSearchResult(hit.Document, Math.Round(calibrated, 2), i + 1));
        }
        _results = displayResults;
        _resultDocIndices = new int[displayResults.Count];
        _resultScoreStrings = new string[displayResults.Count];
        float maxMatchRadius = 52f;
        for (int i = 0; i < displayResults.Count; i++)
        {
            int idx = IndexOfDocument(displayResults[i].Document);
            _resultDocIndices[i] = idx;
            _resultScoreStrings[i] = displayResults[i].Score.ToString("0.00", CultureInfo.InvariantCulture);
            if (idx >= 0)
            {
                float d = IllustrationArcDrawing.Hypot(_docScreenPts[idx].X - _queryScreenPt.X, (_docScreenPts[idx].Y - _queryScreenPt.Y) * 1.75f);
                if (d + 10f > maxMatchRadius) maxMatchRadius = d + 10f;
            }
        }
        _maxMatchRadius = maxMatchRadius;

        // Find farthest document from query as graph entry point & shortest path to top match
        int targetDoc = _resultDocIndices.Length > 0 && _resultDocIndices[0] >= 0 ? _resultDocIndices[0] : 0;

        int startDoc = 0;
        float maxDist = -1f;
        for (int i = 0; i < _docPlanePts.Length; i++)
        {
            float d = IllustrationArcDrawing.Hypot(_docPlanePts[i].U - qu, _docPlanePts[i].V - qv);
            if (d > maxDist)
            {
                maxDist = d;
                startDoc = i;
            }
        }

        _hopPath = ComputeShortestPath(startDoc, targetDoc);
    }

    private int[] ComputeShortestPath(int start, int target)
    {
        int n = _docPlanePts.Length;
        if (start == target || n <= 1) return [start];

        var adj = new List<int>[n];
        for (int i = 0; i < n; i++) adj[i] = new List<int>(4);
        for (int i = 0; i < _graphEdges.Length; i++)
        {
            var (a, b) = _graphEdges[i];
            adj[a].Add(b);
            adj[b].Add(a);
        }

        var dist = new float[n];
        var prev = new int[n];
        var visited = new bool[n];
        Array.Fill(dist, float.MaxValue);
        Array.Fill(prev, -1);
        dist[start] = 0f;

        for (int iter = 0; iter < n; iter++)
        {
            int u = -1;
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (!visited[i] && dist[i] < best)
                {
                    best = dist[i];
                    u = i;
                }
            }
            if (u < 0 || u == target) break;
            visited[u] = true;

            foreach (int v in adj[u])
            {
                if (visited[v]) continue;
                float w = IllustrationArcDrawing.Hypot(_docPlanePts[u].U - _docPlanePts[v].U, _docPlanePts[u].V - _docPlanePts[v].V);
                if (dist[u] + w < dist[v])
                {
                    dist[v] = dist[u] + w;
                    prev[v] = u;
                }
            }
        }

        if (prev[target] < 0)
        {
            return [start, target];
        }

        var path = new List<int>(8);
        for (int cur = target; cur >= 0; cur = prev[cur])
        {
            path.Add(cur);
        }
        path.Reverse();
        return path.ToArray();
    }

    private int IndexOfDocument(VectorSearchDocument doc)
    {
        var docs = EffectiveDocuments;
        for (int i = 0; i < docs.Count; i++)
        {
            if (ReferenceEquals(docs[i], doc) || string.Equals(docs[i].Title, doc.Title, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private void NotifyResults()
    {
        if (_rankNotified) return;
        _rankNotified = true;
        ResultsChanged?.Invoke(this, new VectorSearchResultsChangedEventArgs(_activeQuery, _results));
        OnResultsChanged?.Invoke(_activeQuery, _results);
    }

    protected override void SyncSubclassProps()
    {
        _ = _labels is null ? VectorSearchLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureIndexed();
    }

    internal override void OnOfficialRestart()
    {
        EnsureIndexed();
        _rateScale = 1.0;
        _rateVel = 0.0;
        _rankNotified = false;
        _queryCursor = 0;
        _activeQuery = EffectiveQueries[0];
        RecomputeQueryData(_activeQuery);

        if (IsPoster)
        {
            _cycleTime = Stage3End - 0.4;
            _activeStep = 3;
            NotifyResults();
            SetOfficialStep(3, EffectiveLabels.Summary);
            SetOfficialPhase(1f);
        }
        else
        {
            _cycleTime = 0.0;
            _activeStep = 0;
            SetStepWithCaption(0);
            SetOfficialPhase(0f);
        }
    }

    internal override void OnOfficialTick(double dt)
    {
        EnsureIndexed();
        double targetRate = _hoveredDoc >= 0 ? 0.35 : 1.0;
        IllustrationArcDrawing.StepCriticallyDampedSpring(ref _rateScale, ref _rateVel, targetRate, omega: 9.0, dt: dt);
        _cycleTime += dt * _rateScale;

        if (_cycleTime >= CycleDuration)
        {
            _cycleTime %= CycleDuration;
            _rankNotified = false;
            var queries = EffectiveQueries;
            if (queries.Count > 1)
            {
                _queryCursor = (_queryCursor + 1) % queries.Count;
                _activeQuery = queries[_queryCursor];
                RecomputeQueryData(_activeQuery);
            }
        }

        int stage = _cycleTime < Stage0End ? 0
            : _cycleTime < Stage1End ? 1
            : _cycleTime < Stage2End ? 2
            : 3;
        _activeStep = stage;

        if (stage == 3 && _cycleTime >= Stage2End + 1.8)
        {
            NotifyResults();
        }

        SetStepWithCaption(stage);
        SetOfficialPhase((float)(_cycleTime / CycleDuration));
    }

    private string GetRankCaption(VectorSearchLabels labels)
    {
        if (_cachedRankCaptionStr is not null && _cachedRankCaptionK == _topK && ReferenceEquals(labels, _cachedRankCaptionLabels))
        {
            return _cachedRankCaptionStr;
        }
        _cachedRankCaptionK = _topK;
        _cachedRankCaptionLabels = labels;
        _cachedRankCaptionStr = labels.RankCaption(_topK);
        return _cachedRankCaptionStr;
    }

    private void SetStepWithCaption(int stage)
    {
        var labels = EffectiveLabels;
        if (stage == _lastCaptionStep
            && stage == Step
            && _topK == _lastCaptionTopK
            && ReferenceEquals(labels, _lastCaptionLabels))
        {
            return;
        }
        _lastCaptionStep = stage;
        _lastCaptionTopK = _topK;
        _lastCaptionLabels = labels;
        string cap = stage switch
        {
            0 => labels.EmbedCaption,
            1 => labels.IndexCaption,
            2 => labels.QueryCaption,
            _ => GetRankCaption(labels),
        };
        SetOfficialStep(stage, cap);
    }

    internal override void OnOfficialHover(Point? scenePoint)
    {
        EnsureIndexed();
        _hoveredScrubberStep = -1;
        _playBtnHovered = false;
        _hoveredDoc = -1;
        if (scenePoint is not { } pt) return;

        if (_controls)
        {
            if (_playBtnRect.Width > 0 && _playBtnRect.Inflate(4f).Contains(pt))
            {
                _playBtnHovered = true;
                return;
            }
            for (int i = 0; i < _stepRects.Length; i++)
            {
                if (_stepRects[i].Width > 0 && _stepRects[i].Inflate(2f).Contains(pt))
                {
                    _hoveredScrubberStep = i;
                    return;
                }
            }
        }

        for (int i = 0; i < _docScreenPts.Length; i++)
        {
            if (IllustrationArcDrawing.Hypot(_docScreenPts[i].X - pt.X, _docScreenPts[i].Y - pt.Y) <= 13f)
            {
                _hoveredDoc = i;
                return;
            }
        }
    }

    internal override bool IsOfficialPointInteractive(Point scenePoint)
    {
        if (_controls)
        {
            if (_playBtnRect.Width > 0 && _playBtnRect.Inflate(4f).Contains(scenePoint)) return true;
            for (int i = 0; i < _stepRects.Length; i++)
                if (_stepRects[i].Width > 0 && _stepRects[i].Inflate(2f).Contains(scenePoint)) return true;
        }
        for (int i = 0; i < _docScreenPts.Length; i++)
        {
            if (IllustrationArcDrawing.Hypot(_docScreenPts[i].X - scenePoint.X, _docScreenPts[i].Y - scenePoint.Y) <= 13f) return true;
        }
        return false;
    }

    internal override void OnOfficialClick(Point scenePoint)
    {
        EnsureIndexed();
        if (_controls)
        {
            if (_playBtnRect.Width > 0 && _playBtnRect.Inflate(4f).Contains(scenePoint))
            {
                TogglePlay();
                return;
            }
            for (int i = 0; i < _stepRects.Length; i++)
            {
                if (_stepRects[i].Width > 0 && _stepRects[i].Inflate(2f).Contains(scenePoint))
                {
                    GoToStep(i);
                    return;
                }
            }
        }

        // Clicking any document dot runs a live semantic search for that document's title!
        for (int i = 0; i < _docScreenPts.Length; i++)
        {
            if (IllustrationArcDrawing.Hypot(_docScreenPts[i].X - scenePoint.X, _docScreenPts[i].Y - scenePoint.Y) <= 13f)
            {
                Search(EffectiveDocuments[i].Title);
                return;
            }
        }
    }

    internal override bool OnOfficialKeyDown(KeyEvent e)
    {
        if (e.PhysicalKey == PhysicalKey.ArrowRight || e.Key == "ArrowRight")
        {
            GoToStep((_activeStep + 1) % 4);
            e.PreventDefault();
            return true;
        }
        if (e.PhysicalKey == PhysicalKey.ArrowLeft || e.Key == "ArrowLeft")
        {
            GoToStep((_activeStep + 3) % 4);
            e.PreventDefault();
            return true;
        }
        if (e.PhysicalKey == PhysicalKey.Home || e.Key == "Home")
        {
            GoToStep(0);
            e.PreventDefault();
            return true;
        }
        if (e.PhysicalKey == PhysicalKey.End || e.Key == "End")
        {
            GoToStep(3);
            e.PreventDefault();
            return true;
        }
        return false;
    }

    private Color TopicColor(int topicIndex, ArcDesignTokens tokens) => (topicIndex % 4) switch
    {
        0 => Color.FromRgb(124, 58, 237),   // Billing: Violet (#7C3AED)
        1 => Color.FromRgb(217, 119, 6),    // Access: Amber (#D97706)
        2 => Color.FromRgb(13, 148, 136),   // Deploys: Teal (#0D9488)
        _ => tokens.Series4,
    };

    internal override bool RenderOfficialArcStage(DrawingContext dc, TextEngine? textEngine, Rect box, double scale)
    {
        EnsureIndexed();
        var pal = RendererPalette;
        var tokens = ArcThemeManager.PeekTokens();
        var labels = EffectiveLabels;
        Color accent = ResolveAccent(tokens);
        Color fg = pal.ColorOf(IllustrationInk.Foreground);
        Color secondary = pal.ColorOf(IllustrationInk.Secondary);
        Color muted = pal.ColorOf(IllustrationInk.Muted);
        Color line = pal.ColorOf(IllustrationInk.Line);
        Color strongLine = pal.ColorOf(IllustrationInk.StrongLine);
        Color surface = pal.ColorOf(IllustrationInk.Surface);
        Color surfaceMuted = pal.ColorOf(IllustrationInk.SurfaceMuted);

        double t = _cycleTime;
        int n = _docScreenPts.Length;

        // ---- 1. Top 4-Stage Interactive Step Bar (Embed, Index, Query, Rank) ----
        if (_controls)
        {
            ReadOnlySpan<string> stepLabels =
            [
                labels.EmbedStep,
                labels.IndexStep,
                labels.QueryStep,
                labels.RankStep,
            ];
            float stageProg = _activeStep switch
            {
                0 => (float)(t / Stage0End),
                1 => (float)((t - Stage0End) / (Stage1End - Stage0End)),
                2 => (float)((t - Stage1End) / (Stage2End - Stage1End)),
                _ => (float)((t - Stage2End) / (Stage3End - Stage2End)),
            };
            if (IsPoster) stageProg = 1f;

            var barRect = new Rect(200f, 18f, 540f, 38f);
            IllustrationArcDrawing.DrawStepScrubber(
                dc, pal, textEngine, barRect, stepLabels,
                activeStep: _activeStep,
                activeStepProgress: stageProg,
                isPlaying: CurrentlyPlaying,
                accentColor: fg,
                labelAboveBar: true,
                hidePlayButton: false,
                hoveredIndex: _hoveredScrubberStep,
                playBtnHovered: _playBtnHovered,
                playBtnOut: out _playBtnRect,
                stepRectsOut: _stepRects);
        }

        // ---- 2. Compute Stage Timings ----
        // How many documents have landed so far (during Stage 0: 0..3.8s)
        int embeddedCount = 0;
        int latestLandedDoc = 0;
        for (int i = 0; i < n; i++)
        {
            double dropStart = (i / (double)Math.Max(1, n)) * 3.45;
            double landAt = dropStart + 0.42;
            if (t >= landAt)
            {
                embeddedCount++;
                latestLandedDoc = i;
            }
        }
        if (t >= Stage0End || IsPoster)
        {
            embeddedCount = n;
            latestLandedDoc = Math.Max(0, n - 1);
        }

        // Cluster & index links progress (Stage 1: 4.5..8.5s)
        float clusterAlpha = t < Stage0End ? 0f
            : IllustrationArcDrawing.Clamp01((float)((t - Stage0End) / 0.85));
        float linksProgress = t < Stage0End + 0.4 ? 0f
            : IllustrationArcDrawing.Clamp01((float)((t - (Stage0End + 0.4)) / 2.4));
        int visibleLinks = (int)Math.Round(_graphEdges.Length * linksProgress);

        // Query typing & stem drop (Stage 2: 8.5..12.5s)
        bool inQueryOrRank = t >= Stage1End;
        float typeFrac = !inQueryOrRank ? 0f : IllustrationArcDrawing.Clamp01((float)((t - Stage1End) / 1.8));
        float stemDropFrac = t < Stage1End + 1.5 ? 0f
            : IllustrationArcDrawing.Clamp01((float)((t - (Stage1End + 1.5)) / 1.5));

        // Search signal hops along shortest path (Stage 3 first half: 12.5..14.6s)
        int totalHops = Math.Max(0, _hopPath.Length - 1);
        float hopTotalFrac = t < Stage2End ? 0f
            : IllustrationArcDrawing.Clamp01((float)((t - Stage2End) / 2.0));
        float hopFloat = hopTotalFrac * totalHops;
        int completedHops = (int)Math.Floor(hopFloat);
        if (hopTotalFrac >= 0.999f) completedHops = totalHops;

        // Widening search ring (Stage 3 second half: 14.5..16.2s)
        float ringStartT = (float)(Stage2End + 1.95);
        float ringRaw = t < ringStartT ? 0f : IllustrationArcDrawing.Clamp01((float)((t - ringStartT) / 1.45));
        float ringEased = IllustrationArcDrawing.EaseOutCubic(ringRaw);

        // Compute max radius needed to enclose Top-K matches (cached in RecomputeQueryData)
        float currentRingRx = ringEased * _maxMatchRadius;
        float currentRingRy = currentRingRx * 0.56f;

        // ---- 3. Draw Tilted 2.5D Isometric Embedding Plane ----
        DrawIsometricPlane(dc, pal, line, strongLine, surface, surfaceMuted);

        // ---- 4. Dashed Topic Clusters & Floating Topic Chips ----
        if (clusterAlpha > 0.01f)
        {
            DrawTopicClusters(dc, pal, textEngine, tokens, surface, line, fg, clusterAlpha);
        }

        // ---- 5. Index Graph Links ----
        if (visibleLinks > 0)
        {
            var edgeStroke = IllustrationArcDrawing.GetRoundStroke(1.05f);
            Color edgeCol = IllustrationArcDrawing.ScaleAlpha(strongLine, 0.72f);
            for (int i = 0; i < visibleLinks && i < _graphEdges.Length; i++)
            {
                var (a, b) = _graphEdges[i];
                dc.DrawLine(_docScreenPts[a], _docScreenPts[b], edgeCol, edgeStroke);
            }
        }

        // ---- 6. Shortest-Path Hop Trail & Arcing Search Signal ----
        if (t >= Stage2End && _hopPath.Length >= 2)
        {
            var hopStroke = IllustrationArcDrawing.GetRoundStroke(1.85f);
            var visitedRingStroke = IllustrationArcDrawing.GetPlainStroke(1.25f);
            // Dashed entry ring around starting node
            Point startPt = _docScreenPts[_hopPath[0]];
            IllustrationArcDrawing.DrawEllipseOutline(dc, startPt, 7.5f, 5.2f, fg, 1.15f, dashed: true, dashLen: 2.5f, gapLen: 2.5f);

            // Completed hop edges + visited node rings
            int segCount = Math.Min(totalHops, completedHops);
            for (int h = 0; h < segCount; h++)
            {
                Point pA = _docScreenPts[_hopPath[h]];
                Point pB = _docScreenPts[_hopPath[h + 1]];
                dc.DrawLine(pA, pB, fg, hopStroke);
                dc.StrokeCircle(pB, 6.2f, fg, visitedRingStroke);
            }

            // Active arcing hop segment
            if (hopTotalFrac < 0.999f && completedHops < totalHops)
            {
                float segF = hopFloat - completedHops;
                Point pA = _docScreenPts[_hopPath[completedHops]];
                Point pB = _docScreenPts[_hopPath[completedHops + 1]];
                Point mid = new((pA.X + pB.X) * 0.5f, (pA.Y + pB.Y) * 0.5f - 18f);
                Point sigPt = EvalQuad(pA, mid, pB, IllustrationArcDrawing.EaseInOutQuad(segF));

                // Draw partial hop arc up to signal (zero-alloc polyline)
                const int steps = 10;
                Span<Point> arcPts = stackalloc Point[steps + 1];
                arcPts[0] = pA;
                for (int s = 1; s <= steps; s++)
                {
                    float u = IllustrationArcDrawing.EaseInOutQuad(segF * (s / (float)steps));
                    arcPts[s] = EvalQuad(pA, mid, pB, u);
                }
                dc.DrawPolyline(arcPts, new Paint(fg), hopStroke);
                dc.FillCircle(sigPt, 5.5f, surface);
                dc.StrokeCircle(sigPt, 5.5f, fg, IllustrationArcDrawing.GetPlainStroke(1.8f));
                dc.FillCircle(sigPt, 2.5f, fg);
            }
            else
            {
                // Final short segment from last hop node to query point
                dc.DrawLine(_docScreenPts[_hopPath[^1]], _queryScreenPt, fg, hopStroke);
            }
        }

        // ---- 7. Widening Search Ring + Match Connecting Lines ----
        int revealedMatches = 0;
        if (ringRaw > 0.01f)
        {
            IllustrationArcDrawing.DrawEllipseOutline(
                dc, _queryScreenPt, currentRingRx, currentRingRy,
                IllustrationArcDrawing.ScaleAlpha(fg, 0.35f), 1.15f,
                dashed: true, dashLen: 3.5f, gapLen: 3.5f,
                fillColor: IllustrationArcDrawing.ScaleAlpha(fg, 0.03f));

            var matchLineStroke = IllustrationArcDrawing.GetRoundStroke(1.65f);
            for (int r = 0; r < _resultDocIndices.Length; r++)
            {
                int idx = _resultDocIndices[r];
                if (idx < 0) continue;
                float reqRadius = IllustrationArcDrawing.Hypot(_docScreenPts[idx].X - _queryScreenPt.X, (_docScreenPts[idx].Y - _queryScreenPt.Y) * 1.75f);
                if (currentRingRx >= reqRadius - 2f || ringRaw >= 0.98f)
                {
                    revealedMatches++;
                    dc.DrawLine(_queryScreenPt, _docScreenPts[idx], fg, matchLineStroke);
                }
            }
        }

        // ---- 8. Falling Document Pages & Folded Topic Points ----
        var strokePlain1 = IllustrationArcDrawing.GetPlainStroke(1f);
        var strokePlain1_1 = IllustrationArcDrawing.GetPlainStroke(1.1f);
        var strokePlain1_65 = IllustrationArcDrawing.GetPlainStroke(1.65f);
        for (int i = 0; i < n; i++)
        {
            double dropStart = (i / (double)Math.Max(1, n)) * 3.45;
            double landAt = dropStart + 0.42;
            Color tCol = TopicColor(_docTopics[i], tokens);
            Point pt = _docScreenPts[i];

            if (t < dropStart && !IsPoster)
            {
                continue;
            }
            if (t < landAt && !IsPoster)
            {
                // Falling tiny document page icon + ground shadow!
                float f = (float)((t - dropStart) / 0.42);
                float ease = IllustrationArcDrawing.EaseOutCubic(f);
                float z = (1f - ease) * 44f;
                Point pagePos = new(pt.X, pt.Y - z);
                dc.FillCircle(pt, 2.2f + ease * 1.8f, IllustrationArcDrawing.ScaleAlpha(fg, 0.14f * ease));

                var pageRect = new Rect(pagePos.X - 5.5f, pagePos.Y - 7f, 11f, 14f);
                dc.FillRoundRect(new RoundRect(pageRect, 2f), surface);
                dc.StrokeRoundRect(new RoundRect(pageRect, 2f), strongLine, strokePlain1);
                dc.DrawLine(new Point(pageRect.X + 2.5f, pageRect.Y + 4f), new Point(pageRect.Right - 2.5f, pageRect.Y + 4f), tCol, strokePlain1_1);
                dc.DrawLine(new Point(pageRect.X + 2.5f, pageRect.Y + 7f), new Point(pageRect.Right - 2.5f, pageRect.Y + 7f), muted, strokePlain1);
                dc.DrawLine(new Point(pageRect.X + 2.5f, pageRect.Y + 10f), new Point(pageRect.Right - 4f, pageRect.Y + 10f), muted, strokePlain1);
                continue;
            }

            // Landing ripple ring (fades over 0.55s after landing)
            double sinceLand = t - landAt;
            if (!IsPoster && sinceLand >= 0 && sinceLand < 0.55)
            {
                float rf = (float)(sinceLand / 0.55);
                IllustrationArcDrawing.DrawEllipseOutline(
                    dc, pt, 4f + rf * 14f, (4f + rf * 14f) * 0.56f,
                    IllustrationArcDrawing.ScaleAlpha(tCol, (1f - rf) * 0.55f), 1.1f);
            }

            bool isMatched = IsRevealedMatch(i, revealedMatches);
            bool isHov = _hoveredDoc == i;

            if (isMatched || isHov)
            {
                dc.FillCircle(pt, 7.2f, surface);
                dc.StrokeCircle(pt, 7.2f, fg, strokePlain1_65);
            }
            else
            {
                dc.FillCircle(pt, 5.4f, surface);
            }
            dc.FillCircle(pt, isMatched ? 4.2f : 3.9f, tCol);
        }

        // ---- 9. Query Stem + Query Chip + Floating Similarity Score Chips ----
        if (stemDropFrac > 0.01f)
        {
            if (t >= Stage1End + 1.5 && t < Stage2End)
            {
                // Hovering above plane on dashed vertical stem during Query stage
                float hoverH = IllustrationArcDrawing.Lerp(58f, 36f, IllustrationArcDrawing.EaseOutCubic(stemDropFrac));
                Point floatingPt = new(_queryScreenPt.X, _queryScreenPt.Y - hoverH);
                dc.DrawLine(_queryScreenPt, floatingPt, fg, s_stemDashedStroke);
                dc.FillCircle(floatingPt, 7.5f, surface);
                dc.StrokeCircle(floatingPt, 7.5f, fg, IllustrationArcDrawing.GetPlainStroke(1.5f));
                dc.FillCircle(floatingPt, 4.5f, fg);
                IllustrationArcDrawing.DrawStatusPill(
                    dc, pal, textEngine,
                    new Point(floatingPt.X, floatingPt.Y - 24f),
                    labels.QueryChip, fg, false, surface, strongLine, fg, fontSize: 12f, showDot: false);
            }
            else if (t >= Stage2End)
            {
                // Lowered onto the plane
                dc.FillCircle(_queryScreenPt, 7.8f, surface);
                dc.StrokeCircle(_queryScreenPt, 7.8f, fg, IllustrationArcDrawing.GetPlainStroke(1.6f));
                dc.FillCircle(_queryScreenPt, 4.8f, fg);
            }
        }

        // Floating similarity score pills beside each revealed match (offset away from query!)
        if (revealedMatches > 0)
        {
            for (int r = 0; r < revealedMatches && r < _resultDocIndices.Length; r++)
            {
                int idx = _resultDocIndices[r];
                if (idx < 0) continue;
                Point mp = _docScreenPts[idx];
                float dx = mp.X - _queryScreenPt.X;
                float dy = mp.Y - _queryScreenPt.Y;
                float len = MathF.Max(1f, IllustrationArcDrawing.Hypot(dx, dy));
                Point chipCenter = new(mp.X + (dx / len) * 32f, mp.Y + (dy / len) * 24f + (r == 0 ? 12f : -8f));
                IllustrationArcDrawing.DrawStatusPill(
                    dc, pal, textEngine, chipCenter,
                    _resultScoreStrings[r],
                    fg, false, surface, line, fg, fontSize: 11.5f, showDot: false);
            }
        }

        // ---- 10. Right-Side Readout Panel ----
        DrawRightReadoutPanel(
            dc, pal, textEngine, tokens, fg, secondary, muted, line, surface, surfaceMuted,
            embeddedCount, n, visibleLinks, completedHops,
            inQueryOrRank, typeFrac, latestLandedDoc, revealedMatches);

        // ---- 11. Hover Detail Tag on Document Dot ----
        if (_hoveredDoc >= 0 && _hoveredDoc < _docScreenPts.Length)
        {
            var doc = EffectiveDocuments[_hoveredDoc];
            IllustrationArcDrawing.DrawHoverTag(
                dc, pal, textEngine,
                new Point(_docScreenPts[_hoveredDoc].X, _docScreenPts[_hoveredDoc].Y - 10f),
                $"{doc.Title} · {doc.Topic}",
                LogicalW, above: true);
        }

        return true;
    }

    private bool IsRevealedMatch(int docIndex, int revealedMatches)
    {
        for (int r = 0; r < revealedMatches && r < _resultDocIndices.Length; r++)
        {
            if (_resultDocIndices[r] == docIndex) return true;
        }
        return false;
    }

    private static void DrawIsometricPlane(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        Color line,
        Color strongLine,
        Color surface,
        Color surfaceMuted)
    {
        Point top = new(PlaneCenter.X, PlaneCenter.Y - PlaneHalfH);
        Point right = new(PlaneCenter.X + PlaneHalfW, PlaneCenter.Y);
        Point bottom = new(PlaneCenter.X, PlaneCenter.Y + PlaneHalfH);
        Point left = new(PlaneCenter.X - PlaneHalfW, PlaneCenter.Y);

        Color topFill = pal.IsDark ? IllustrationArcDrawing.BlendColor(surface, Color.White, 0.03f) : surface;
        Color leftFill = pal.IsDark ? IllustrationArcDrawing.BlendColor(surface, Color.White, 0.07f) : surfaceMuted;
        Color rightFill = pal.IsDark ? IllustrationArcDrawing.BlendColor(surface, Color.White, 0.05f) : IllustrationArcDrawing.BlendColor(surfaceMuted, line, 0.45f);

        IllustrationArcDrawing.DrawIsoSlab(dc, top, right, bottom, left, PlaneThickness, topFill, leftFill, rightFill, line, 1f);

        // 8x8 isometric grid on top surface (zero-alloc DrawLine with cached stroke)
        Color gridColor = IllustrationArcDrawing.ScaleAlpha(line, pal.IsDark ? 0.45f : 0.65f);
        const int grid = 8;
        for (int i = 1; i < grid; i++)
        {
            float f = i / (float)grid;
            dc.DrawLine(
                new Point(IllustrationArcDrawing.Lerp(top.X, left.X, f), IllustrationArcDrawing.Lerp(top.Y, left.Y, f)),
                new Point(IllustrationArcDrawing.Lerp(right.X, bottom.X, f), IllustrationArcDrawing.Lerp(right.Y, bottom.Y, f)),
                gridColor, s_gridStroke);
            dc.DrawLine(
                new Point(IllustrationArcDrawing.Lerp(top.X, right.X, f), IllustrationArcDrawing.Lerp(top.Y, right.Y, f)),
                new Point(IllustrationArcDrawing.Lerp(left.X, bottom.X, f), IllustrationArcDrawing.Lerp(left.Y, bottom.Y, f)),
                gridColor, s_gridStroke);
        }
    }

    private void DrawTopicClusters(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? textEngine,
        ArcDesignTokens tokens,
        Color surface,
        Color line,
        Color fg,
        float alpha)
    {
        for (int t = 0; t < _topicClusters.Length; t++)
        {
            var (center, maxDx, maxDy) = _topicClusters[t];
            if (maxDx <= 0f) continue;

            Color col = TopicColor(t, tokens);
            IllustrationArcDrawing.DrawEllipseOutline(
                dc, center, maxDx, maxDy,
                IllustrationArcDrawing.ScaleAlpha(col, 0.55f * alpha), 1.15f,
                dashed: true, dashLen: 3f, gapLen: 3.5f,
                fillColor: IllustrationArcDrawing.ScaleAlpha(col, 0.065f * alpha));

            // Back/top cluster chip sits ABOVE, side/front clusters sit BELOW (matches official Arc!)
            bool chipAbove = center.Y < PlaneCenter.Y - 12f;
            Point chipPt = new(center.X, chipAbove ? center.Y - maxDy - 15f : center.Y + maxDy + 16f);
            IllustrationArcDrawing.DrawStatusPill(
                dc, pal, textEngine, chipPt,
                _topicNames[t], col, hollowDot: false,
                fillColor: surface, borderColor: line, textColor: fg,
                fontSize: 12f, opacity: alpha);
        }
    }

    private void DrawRightReadoutPanel(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? textEngine,
        ArcDesignTokens tokens,
        Color fg,
        Color secondary,
        Color muted,
        Color line,
        Color surface,
        Color surfaceMuted,
        int embeddedCount,
        int totalDocs,
        int visibleLinks,
        int completedHops,
        bool inQueryOrRank,
        float typeFrac,
        int latestLandedDoc,
        int revealedMatches)
    {
        var labels = EffectiveLabels;
        float y = 84f;

        // 1. Narrative caption (up to 2 lines)
        string narrative = _activeStep switch
        {
            0 => labels.EmbedCaption,
            1 => labels.IndexCaption,
            2 => labels.QueryCaption,
            _ => GetRankCaption(labels),
        };
        var capL = pal.GetTextSized(textEngine, narrative, 13.5f, FontWeight.Normal, maxWidth: PanelW, maxLines: 2);
        if (capL is not null)
        {
            IllustrationRendererPalette.DrawTextColor(dc, capL, new Point(PanelX, y), secondary);
        }
        y += 56f;

        // 2. 3-column metrics strip: Embedded | Links | Hops
        var lineStroke1 = IllustrationArcDrawing.GetPlainStroke(1f);
        dc.DrawLine(new Point(PanelX, y), new Point(PanelX + PanelW, y), line, lineStroke1);
        float colW = PanelW / 3f;
        float metricsH = 62f;
        if (embeddedCount != _cachedEmbCount || totalDocs != _cachedEmbTotal)
        {
            _cachedEmbCount = embeddedCount;
            _cachedEmbTotal = totalDocs;
            _cachedEmbStr = string.Create(CultureInfo.InvariantCulture, $"{embeddedCount}/{totalDocs}");
        }
        DrawMetricCell(dc, pal, textEngine, PanelX, y + 12f, labels.EmbeddedMetric, _cachedEmbStr, muted, fg);
        dc.DrawLine(new Point(PanelX + colW, y + 6f), new Point(PanelX + colW, y + metricsH - 6f), line, lineStroke1);
        DrawMetricCell(dc, pal, textEngine, PanelX + colW + 12f, y + 12f, labels.LinksMetric, IntStr(visibleLinks), muted, fg);
        dc.DrawLine(new Point(PanelX + colW * 2f, y + 6f), new Point(PanelX + colW * 2f, y + metricsH - 6f), line, lineStroke1);
        DrawMetricCell(dc, pal, textEngine, PanelX + colW * 2f + 12f, y + 12f, labels.HopsMetric, IntStr(completedHops), muted, fg);
        y += metricsH;
        dc.DrawLine(new Point(PanelX, y), new Point(PanelX + PanelW, y), line, lineStroke1);

        // 3. Embedding / Query Readout + 16-bar signed bipolar vector chart
        y += 18f;
        string heading = inQueryOrRank ? labels.QueryHeading : labels.EmbeddingHeading;
        if (_dimensions != _cachedDimsVal)
        {
            _cachedDimsVal = _dimensions;
            _cachedDimsStr = string.Create(CultureInfo.InvariantCulture, $"{_dimensions:N0} dims");
        }
        var headL = pal.GetTextSized(textEngine, heading, 12.5f, FontWeight.Normal);
        var dimsL = pal.GetTextSized(textEngine, _cachedDimsStr, 12.5f, FontWeight.Normal, tabular: true);
        if (headL is not null) IllustrationRendererPalette.DrawTextColor(dc, headL, new Point(PanelX, y), muted);
        if (dimsL is not null) IllustrationRendererPalette.DrawTextColor(dc, dimsL, new Point(PanelX + PanelW - dimsL.Width, y), muted);

        y += 26f;
        string itemText;
        double[] bars;
        Color barColor;
        if (inQueryOrRank)
        {
            int chars = IsPoster ? _activeQuery.Length : Math.Clamp((int)Math.Ceiling(_activeQuery.Length * typeFrac), 1, _activeQuery.Length);
            if (chars == _activeQuery.Length)
            {
                itemText = _activeQuery;
            }
            else
            {
                if (!ReferenceEquals(_activeQuery, _cachedTypedQuerySrc) || chars != _cachedTypedQueryLen)
                {
                    _cachedTypedQuerySrc = _activeQuery;
                    _cachedTypedQueryLen = chars;
                    _cachedTypedQueryStr = _activeQuery[..chars];
                }
                itemText = _cachedTypedQueryStr;
            }
            bars = _queryBars;
            barColor = fg;
        }
        else
        {
            int idx = Math.Clamp(latestLandedDoc, 0, Math.Max(0, totalDocs - 1));
            itemText = totalDocs > 0 ? EffectiveDocuments[idx].Title : string.Empty;
            bars = idx < _docBars.Length ? _docBars[idx] : _docBarsScratch;
            barColor = idx < _docTopics.Length ? TopicColor(_docTopics[idx], tokens) : fg;
        }

        var itemL = pal.GetTextSized(textEngine, itemText, 13.5f, FontWeight.SemiBold, maxWidth: PanelW);
        if (itemL is not null)
        {
            IllustrationRendererPalette.DrawTextColor(dc, itemL, new Point(PanelX, y), fg);
        }

        // 16-bar signed bipolar vector chart (positive bars go UP, negative bars go DOWN from baseline!)
        y += 38f;
        float barGap = 4f;
        float barW = (PanelW - barGap * 15f) / 16f;
        float maxBarH = 13f;
        double maxAbs = 0.08;
        for (int b = 0; b < 16 && b < bars.Length; b++)
        {
            double av = Math.Abs(bars[b]);
            if (av > maxAbs) maxAbs = av;
        }
        for (int b = 0; b < 16; b++)
        {
            double val = b < bars.Length ? bars[b] / maxAbs : 0.0;
            float signed = Math.Clamp((float)val, -1f, 1f);
            float mag = MathF.Max(2f, MathF.Abs(signed) * maxBarH);
            float bx = PanelX + b * (barW + barGap);
            float by = signed >= 0f ? y - mag : y;
            dc.FillRoundRect(new RoundRect(new Rect(bx, by, barW, mag), 1.5f), barColor);
        }

        y += 34f;
        dc.DrawLine(new Point(PanelX, y), new Point(PanelX + PanelW, y), line, lineStroke1);

        // 4. Nearest documents ranked list
        y += 18f;
        var resHeadL = pal.GetTextSized(textEngine, labels.ResultsHeading, 12.5f, FontWeight.Normal);
        if (resHeadL is not null)
        {
            IllustrationRendererPalette.DrawTextColor(dc, resHeadL, new Point(PanelX, y), muted);
        }
        y += 28f;

        int rows = Math.Min(_topK, _results.Count);
        for (int r = 0; r < rows; r++)
        {
            var res = _results[r];
            bool shown = r < revealedMatches || IsPoster;

            // Rank numeral
            var rankL = pal.GetTextSized(textEngine, IntStr(r + 1), 12.5f, FontWeight.Normal, tabular: true);
            if (rankL is not null)
            {
                IllustrationRendererPalette.DrawTextColor(dc, rankL, new Point(PanelX, y + 1f), muted);
            }

            // Source brand mark
            IllustrationArcDrawing.DrawBrandMark(
                dc, pal, res.Document.SourceMark,
                new Rect(PanelX + 18f, y + 1f, 15f, 15f),
                muted, opacity: shown ? 1f : 0.45f);

            if (shown)
            {
                var docL = pal.GetTextSized(textEngine, res.Document.Title, 13f, FontWeight.Medium, maxWidth: PanelW - 92f);
                var scoreL = pal.GetTextSized(textEngine, _resultScoreStrings[r], 12.5f, FontWeight.Normal, tabular: true);
                if (docL is not null)
                {
                    IllustrationRendererPalette.DrawTextColor(dc, docL, new Point(PanelX + 42f, y), fg);
                }
                if (scoreL is not null)
                {
                    IllustrationRendererPalette.DrawTextColor(dc, scoreL, new Point(PanelX + PanelW - scoreL.Width, y + 0.5f), fg);
                }
            }
            else
            {
                // Clean skeleton placeholder bar before Rank stage reaches this match
                dc.FillRoundRect(new RoundRect(new Rect(PanelX + 42f, y + 2f, 118f, 13f), 6.5f), surfaceMuted);
            }

            // Bottom score track & fill underline
            float trackY = y + 25f;
            dc.FillRoundRect(new RoundRect(new Rect(PanelX, trackY, PanelW, 2.2f), 1.1f), line);
            if (shown)
            {
                float fillW = PanelW * (float)Math.Clamp(res.Score, 0.1, 1.0);
                dc.FillRoundRect(new RoundRect(new Rect(PanelX, trackY, fillW, 2.2f), 1.1f), fg);
            }

            y += 40f;
        }
    }

    private static void DrawMetricCell(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? engine,
        float x,
        float y,
        string label,
        string value,
        Color muted,
        Color fg)
    {
        var lblL = pal.GetTextSized(engine, label, 12f, FontWeight.Normal);
        var valL = pal.GetTextSized(engine, value, 16f, FontWeight.SemiBold, tabular: true);
        if (lblL is not null) IllustrationRendererPalette.DrawTextColor(dc, lblL, new Point(x, y), muted);
        if (valL is not null) IllustrationRendererPalette.DrawTextColor(dc, valL, new Point(x, y + 20f), fg);
    }

    private static Point EvalQuad(Point p0, Point p1, Point p2, float t)
    {
        float u = 1f - t;
        return new Point(
            u * u * p0.X + 2f * u * t * p1.X + t * t * p2.X,
            u * u * p0.Y + 2f * u * t * p1.Y + t * t * p2.Y);
    }
}
