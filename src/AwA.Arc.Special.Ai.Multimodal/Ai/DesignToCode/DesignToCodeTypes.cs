using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Pipeline phase of a <see cref="DesignToCode"/> conversion.</summary>
public enum DesignToCodePhase
{
    /// <summary>No design yet: the design side shows the drop zone.</summary>
    Empty,

    /// <summary>A design is in place and nothing has been generated for it yet.</summary>
    Ready,

    /// <summary>The scan line crosses the design and its layout regions appear.</summary>
    Analyzing,

    /// <summary>Code streams in beside the design, region by region.</summary>
    Writing,

    /// <summary>The code is finished.</summary>
    Done,

    /// <summary>The person stopped the run; the partial code is kept.</summary>
    Stopped,

    /// <summary>The run failed; the status names the problem and the fix.</summary>
    Error,
}

/// <summary>Output tab shown on the right side of <see cref="DesignToCode"/>.</summary>
public enum DesignToCodeView
{
    /// <summary>The generated code.</summary>
    Code,

    /// <summary>The live preview of the generated code.</summary>
    Preview,
}

/// <summary>Where a <see cref="DesignToCodeSource"/> came from.</summary>
public enum DesignToCodeSourceKind
{
    /// <summary>A sample design, such as a simulation's.</summary>
    Sample,

    /// <summary>A screenshot dropped on the card or chosen with a file picker.</summary>
    File,

    /// <summary>A frame imported from a design file.</summary>
    DesignFile,
}

/// <summary>Model or agent identity credited in the output header of <see cref="DesignToCode"/>.</summary>
public sealed record DesignToCodeModel(
    string Name,
    SvgDocument? Mark = null,
    Color? MarkColor = null)
{
    public override string ToString() => Name;
}

/// <summary>The theme colors, font stack, and corner radius a <see cref="DesignToCodeSketch"/> draws with.</summary>
public sealed class DesignToCodeSketchPalette
{
    public DesignToCodeSketchPalette(
        Color paper,
        Color well,
        Color ink,
        Color mutedInk,
        Color line,
        Color accent,
        Color accentSubtle,
        Color accentForeground,
        string[] fontFamilies,
        float cornerRadius)
    {
        Paper = paper;
        Well = well;
        Ink = ink;
        MutedInk = mutedInk;
        Line = line;
        Accent = accent;
        AccentSubtle = accentSubtle;
        AccentForeground = accentForeground;
        FontFamilies = fontFamilies;
        CornerRadius = cornerRadius;
    }

    public Color Paper { get; }
    public Color Well { get; }
    public Color Ink { get; }
    public Color MutedInk { get; }
    public Color Line { get; }
    public Color Accent { get; }
    public Color AccentSubtle { get; }
    public Color AccentForeground { get; }
    public string[] FontFamilies { get; }
    public float CornerRadius { get; }
}

/// <summary>
/// Draws a design in code on the design side of <see cref="DesignToCode"/> (a mockup or wireframe), in
/// <paramref name="bounds"/> with the card's theme colors so it follows Light and Dark automatically.
/// </summary>
public delegate void DesignToCodeSketch(
    DrawingContext context,
    Rect bounds,
    TextEngine textEngine,
    DesignToCodeSketchPalette palette);

/// <summary>
/// The design a <see cref="DesignToCode"/> card turns into code: a name, where it came from, and either a rendered
/// <see cref="Image"/> bitmap or a <see cref="Sketch"/> drawn in the card's theme colors.
/// </summary>
public sealed class DesignToCodeSource
{
    public DesignToCodeSource()
    {
    }

    public DesignToCodeSource(string name, Bitmap? image = null, DesignToCodeSourceKind kind = DesignToCodeSourceKind.File)
    {
        Name = name;
        Image = image;
        Kind = kind;
    }

    /// <summary>The file or frame name shown on the design side ("pricing-card.png").</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Where the design came from.</summary>
    public DesignToCodeSourceKind Kind { get; init; } = DesignToCodeSourceKind.File;

    /// <summary>The rendered design bitmap; null draws <see cref="Sketch"/> when provided.</summary>
    public Bitmap? Image { get; init; }

    /// <summary>Draws the design in code in the card's theme colors when <see cref="Image"/> is null.</summary>
    public DesignToCodeSketch? Sketch { get; init; }

    /// <summary>The sketch's natural size: the design preserves its aspect ratio (240 × 300 by default).</summary>
    public Size SketchSize { get; init; } = new(240f, 300f);

    /// <summary>Optional source file path.</summary>
    public string? FilePath { get; init; }

    /// <summary>The file's size in bytes, when known.</summary>
    public long? Size { get; init; }

    internal bool IsSketch => Image is null;

    public override string ToString() => Name;
}

/// <summary>
/// Detected UI region on the design canvas of <see cref="DesignToCode"/>.
/// Accepts either normalized <c>0..1</c> coordinates (legacy AwA.Arc API) or <c>0..100</c> percent coordinates
/// (official <c>TKCode.Arc</c> API via <see cref="FromPercent"/> or values &gt; 1).
/// </summary>
public sealed record DesignToCodeRegion(
    string Id,
    string Label,
    float X,
    float Y,
    float W,
    float H)
{
    /// <summary>Optional explicit coordinate mode; null auto-detects (<c>&lt;= 1</c> as normalized fraction, otherwise percent).</summary>
    public bool? IsPercent { get; init; }

    /// <summary>Alias for <see cref="W"/> matching official <c>TKCode.Arc</c>.</summary>
    public float Width => W;

    /// <summary>Alias for <see cref="H"/> matching official <c>TKCode.Arc</c>.</summary>
    public float Height => H;

    /// <summary>Creates a region using official <c>TKCode.Arc</c> percent coordinates (<c>0..100</c>).</summary>
    public static DesignToCodeRegion FromPercent(string id, string label, double x, double y, double width, double height)
        => new(id, label, (float)x, (float)y, (float)width, (float)height) { IsPercent = true };

    /// <summary>The box as fractions of the design (<c>0..1</c>), clamped to the design bounds.</summary>
    internal Rect Fraction
    {
        get
        {
            bool percent = IsPercent ?? (MathF.Max(MathF.Abs(X), MathF.Max(MathF.Abs(Y), MathF.Max(W, H))) > 1.0001f);
            if (percent)
            {
                float x = Math.Clamp(X, 0f, 100f) / 100f;
                float y = Math.Clamp(Y, 0f, 100f) / 100f;
                float w = Math.Clamp(W, 0f, 100f - x * 100f) / 100f;
                float h = Math.Clamp(H, 0f, 100f - y * 100f) / 100f;
                return new Rect(x, y, w, h);
            }
            else
            {
                float x = Math.Clamp(X, 0f, 1f);
                float y = Math.Clamp(Y, 0f, 1f);
                float w = Math.Clamp(W, 0f, 1f - x);
                float h = Math.Clamp(H, 0f, 1f - y);
                return new Rect(x, y, w, h);
            }
        }
    }

    public override string ToString() => Label;
}

/// <summary>
/// Context passed to <see cref="DesignToCode.Generator"/>: a cancellation token, <see cref="AddRegion"/> for each
/// detected layout region, and <see cref="Write"/> for each streamed code chunk. Calls after the run ends are ignored.
/// </summary>
public sealed class DesignToCodeContext
{
    private readonly DesignToCode _owner;
    private readonly int _run;

    internal DesignToCodeContext(DesignToCode owner, int run, System.Threading.CancellationToken cancellationToken)
    {
        _owner = owner;
        _run = run;
        CancellationToken = cancellationToken;
    }

    /// <summary>Cancelled when the run is stopped or replaced.</summary>
    public System.Threading.CancellationToken CancellationToken { get; }

    /// <summary>Adds a detected layout region (replaces any existing region with the same id).</summary>
    public void AddRegion(DesignToCodeRegion region)
    {
        ArgumentNullException.ThrowIfNull(region);
        _owner.AcceptRegion(_run, region);
    }

    /// <summary>Appends a streamed code chunk, optionally linked to <paramref name="regionId"/>.</summary>
    public void Write(string chunk, string? regionId = null)
    {
        if (string.IsNullOrEmpty(chunk))
        {
            return;
        }
        _owner.AcceptChunk(_run, chunk, regionId);
    }
}

/// <summary>Completion payload for <see cref="DesignToCode.OnCompletedArgs"/>.</summary>
public sealed record DesignToCodeCompletedEventArgs(
    string Code,
    DesignToCodeSource Design,
    int LineCount,
    TimeSpan Elapsed);

/// <summary>One part of the code of a <see cref="DesignToCodeSimulation"/>: its text and the region it implements.</summary>
public sealed class DesignToCodeSimulationPart
{
    public DesignToCodeSimulationPart()
    {
    }

    public DesignToCodeSimulationPart(string text, string? regionId = null)
    {
        Text = text;
        RegionId = regionId;
    }

    public string Text { get; set; } = string.Empty;
    public string? RegionId { get; set; }
}

/// <summary>Output framework/target preset shown in the optional target tabs bar (e.g. React/Tailwind, AwAUI C#, HTML/CSS).</summary>
public sealed record DesignToCodeTarget(
    string Id,
    string Label,
    string FileName,
    string Language,
    IReadOnlyList<DesignToCodeSimulationPart>? Parts = null);

/// <summary>
/// A design and the code a model could write for it, played by <see cref="DesignToCode"/> when no
/// <see cref="DesignToCode.Generator"/> is set. Includes <see cref="CreateDefault"/> for the official 1:1
/// Arc Pricing Card simulation (sketch, 5 regions, React/Tailwind TSX + AwAUI C# + HTML/CSS targets, and live interactive preview).
/// </summary>
public sealed partial class DesignToCodeSimulation
{
    public DesignToCodeSource? Source { get; set; }
    public IList<DesignToCodeRegion>? Regions { get; set; }
    public IList<DesignToCodeSimulationPart>? Parts { get; set; }
    public DesignToCodeModel? Model { get; set; }
    public string? FileName { get; set; }
    public string? Language { get; set; }
    public string? FrameName { get; set; }
    public IReadOnlyList<DesignToCodeTarget>? Targets { get; set; }
    public Func<string, DesignToCodeSource, Node?>? PreviewFactory { get; set; }
    public Action<DesignToCodePricingPreview>? PreviewAction { get; set; }

    internal string JoinParts(IReadOnlyList<DesignToCodeSimulationPart>? parts = null)
    {
        var list = parts ?? (IReadOnlyList<DesignToCodeSimulationPart>?)Parts;
        if (list is null || list.Count == 0) return string.Empty;
        int total = 0;
        for (int i = 0; i < list.Count; i++)
        {
            total += list[i]?.Text.Length ?? 0;
        }
        return string.Create(total, list, static (span, items) =>
        {
            int pos = 0;
            for (int i = 0; i < items.Count; i++)
            {
                var t = items[i]?.Text;
                if (string.IsNullOrEmpty(t)) continue;
                t.AsSpan().CopyTo(span.Slice(pos, t.Length));
                pos += t.Length;
            }
        });
    }

    // ---- Official 1:1 Arc Pricing Card sample simulation ----

    internal const float DefaultSketchWidth = 240f;
    internal const float DefaultSketchHeight = 300f;
    internal const string SampleBadge = "Pro";
    internal const string SampleTitle = "Pro plan";
    internal const string SampleSubtitle = "For growing teams";
    internal const string SampleMonthly = "Monthly";
    internal const string SampleYearly = "Yearly";
    internal const int SampleMonthlyPrice = 24;
    internal const int SampleYearlyPrice = 19;
    internal const string SamplePerMonth = "/month";
    internal const string SampleCta = "Start free trial";
    internal static readonly string[] SampleFeatures = ["Unlimited projects", "Shared workspaces", "Priority support"];

    private static readonly Dictionary<(string Text, int SizeTenths, int Weight, uint ColorKey), TextLayout> s_sketchTextCache = new(32);
    private static TextEngine? s_sketchTextEngine;

    /// <summary>Official 240 × 300 Pricing Card sketch rendered in the card's Light/Dark theme colors (cached TextLayouts).</summary>
    public static void DefaultPricingSketch(DrawingContext dc, Rect bounds, TextEngine textEngine, DesignToCodeSketchPalette palette)
    {
        float s = bounds.Width / DefaultSketchWidth;
        float radius = palette.CornerRadius;
        Rect R(float x, float y, float w, float h) => new(bounds.X + x * s, bounds.Y + y * s, w * s, h * s);

        // Card paper + border
        dc.FillRoundRect(new RoundRect(bounds, radius), palette.Paper);
        dc.StrokeRoundRect(new RoundRect(bounds.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f)), palette.Line, new Stroke(1f));

        // Header: badge, title, subtitle
        var badge = R(20f, 20f, 34f, 16f);
        dc.FillRoundRect(new RoundRect(badge, badge.Height * 0.5f), palette.AccentSubtle);
        DrawSketchText(dc, textEngine, palette.FontFamilies, s, SampleBadge, 9f, FontWeight.SemiBold, palette.Accent, badge, center: true);
        DrawSketchText(dc, textEngine, palette.FontFamilies, s, SampleTitle, 17f, FontWeight.SemiBold, palette.Ink, R(20f, 42f, 200f, 22f));
        DrawSketchText(dc, textEngine, palette.FontFamilies, s, SampleSubtitle, 10.5f, FontWeight.Normal, palette.MutedInk, R(20f, 66f, 200f, 14f));

        // Billing toggle: well + raised Monthly thumb
        var well = R(20f, 94f, 200f, 24f);
        dc.FillRoundRect(new RoundRect(well, well.Height * 0.5f), palette.Well);
        var thumb = R(22f, 96f, 98f, 20f);
        dc.FillRoundRect(new RoundRect(thumb, thumb.Height * 0.5f), palette.Paper);
        dc.StrokeRoundRect(new RoundRect(thumb.Inflate(-0.5f), MathF.Max(0f, thumb.Height * 0.5f - 0.5f)), palette.Line, new Stroke(1f));
        DrawSketchText(dc, textEngine, palette.FontFamilies, s, SampleMonthly, 10f, FontWeight.Medium, palette.Ink, thumb, center: true);
        DrawSketchText(dc, textEngine, palette.FontFamilies, s, SampleYearly, 10f, FontWeight.Medium, palette.MutedInk, R(120f, 96f, 98f, 20f), center: true);

        // Price
        float priceW = DrawSketchText(dc, textEngine, palette.FontFamilies, s, "$24", 30f, FontWeight.SemiBold, palette.Ink, R(20f, 128f, 120f, 38f));
        DrawSketchText(dc, textEngine, palette.FontFamilies, s, SamplePerMonth, 10.5f, FontWeight.Normal, palette.MutedInk,
            new Rect(bounds.X + 20f * s + priceW + 4f * s, bounds.Y + 147f * s, 80f * s, 14f * s));

        // Features: check dots + text
        for (int i = 0; i < SampleFeatures.Length; i++)
        {
            float y = 184f + i * 20f;
            var dot = R(20f, y + 2f, 10f, 10f);
            dc.FillEllipse(dot, palette.AccentSubtle);
            float cx = dot.X + dot.Width * 0.5f;
            float cy = dot.Y + dot.Height * 0.5f;
            float r = 2.2f * s;
            dc.FillEllipse(new Rect(cx - r, cy - r, r * 2f, r * 2f), palette.Accent);
            DrawSketchText(dc, textEngine, palette.FontFamilies, s, SampleFeatures[i], 10.5f, FontWeight.Normal, palette.Ink, R(38f, y, 180f, 14f));
        }

        // Call to action button
        var cta = R(20f, 252f, 200f, 30f);
        dc.FillRoundRect(new RoundRect(cta, 9f * s), palette.Accent);
        DrawSketchText(dc, textEngine, palette.FontFamilies, s, SampleCta, 11f, FontWeight.SemiBold, palette.AccentForeground, cta, center: true);
    }

    private static float DrawSketchText(
        DrawingContext dc,
        TextEngine engine,
        string[] fontFamilies,
        float scale,
        string text,
        float size,
        FontWeight weight,
        Color color,
        Rect box,
        bool center = false)
    {
        if (!ReferenceEquals(s_sketchTextEngine, engine))
        {
            s_sketchTextEngine = engine;
            s_sketchTextCache.Clear();
        }
        float px = MathF.Max(1f, size * scale);
        int sizeTenths = (int)MathF.Round(px * 10f);
        uint colorKey = DesignToCodeToken.PackRgba(color);
        var key = (text, sizeTenths, weight.Value, colorKey);
        if (!s_sketchTextCache.TryGetValue(key, out var layout))
        {
            if (s_sketchTextCache.Count > 128)
            {
                s_sketchTextCache.Clear();
            }
            var style = new TextStyle
            {
                FontFamilies = fontFamilies,
                FontSize = sizeTenths * 0.1f,
                FontWeight = weight,
                Color = color,
            };
            var para = new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            };
            layout = engine.CreateLayout(text, para, float.PositiveInfinity);
            s_sketchTextCache[key] = layout;
        }

        float x = center ? box.X + (box.Width - layout.Width) * 0.5f : box.X;
        float y = box.Y + (box.Height - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(x, y));
        return layout.Width;
    }

    public static DesignToCodeSource DefaultSource { get; } = new("pricing-card.png", null, DesignToCodeSourceKind.Sample)
    {
        Sketch = DefaultPricingSketch,
        SketchSize = new Size(DefaultSketchWidth, DefaultSketchHeight),
    };

    public static DesignToCodeModel DefaultModel { get; } = new("Claude Sonnet · Vision", ArcIcons.Sparkles);

    public static DesignToCodeRegion[] DefaultRegions { get; } =
    [
        DesignToCodeRegion.FromPercent("header", "Header", 7.5, 6, 85, 21.5),
        DesignToCodeRegion.FromPercent("billing", "Billing toggle", 7.5, 30.5, 85, 9.5),
        DesignToCodeRegion.FromPercent("price", "Price", 7.5, 42.5, 52, 14.5),
        DesignToCodeRegion.FromPercent("features", "Features", 7.5, 59, 85, 22),
        DesignToCodeRegion.FromPercent("cta", "Button", 7.5, 83, 85, 12),
    ];

    public static DesignToCodeSimulationPart[] DefaultReactParts { get; } =
    [
        new(
            "import { useState } from \"react\";\n" +
            "import { Check } from \"./icons\";\n" +
            "\n" +
            "const features = [\"Unlimited projects\", \"Shared workspaces\", \"Priority support\"];\n" +
            "\n" +
            "export function PricingCard() {\n" +
            "  const [yearly, setYearly] = useState(false);\n" +
            "  const price = yearly ? 19 : 24;\n" +
            "\n" +
            "  return (\n" +
            "    <section className=\"w-full max-w-sm rounded-2xl border bg-white p-6 shadow-sm\">\n" +
            "\n",
            null),
        new(
            "      <header className=\"space-y-1\">\n" +
            "        <span className=\"rounded-full bg-indigo-50 px-2 py-0.5 text-xs font-medium text-indigo-600\">\n" +
            "          Pro\n" +
            "        </span>\n" +
            "        <h2 className=\"text-lg font-semibold\">Pro plan</h2>\n" +
            "        <p className=\"text-sm text-gray-500\">For growing teams</p>\n" +
            "      </header>\n" +
            "\n",
            "header"),
        new(
            "      <div role=\"radiogroup\" className=\"mt-4 grid grid-cols-2 rounded-full bg-gray-100 p-1 text-sm\">\n" +
            "        {[\"Monthly\", \"Yearly\"].map((label, i) => (\n" +
            "          <button\n" +
            "            key={label}\n" +
            "            role=\"radio\"\n" +
            "            aria-checked={yearly === (i === 1)}\n" +
            "            onClick={() => setYearly(i === 1)}\n" +
            "            className=\"rounded-full py-1.5 aria-checked:bg-white aria-checked:shadow-sm\"\n" +
            "          >\n" +
            "            {label}\n" +
            "          </button>\n" +
            "        ))}\n" +
            "      </div>\n" +
            "\n",
            "billing"),
        new(
            "      <p className=\"mt-5 flex items-baseline gap-1\">\n" +
            "        <span className=\"text-4xl font-semibold tabular-nums\">${price}</span>\n" +
            "        <span className=\"text-sm text-gray-500\">/month</span>\n" +
            "      </p>\n" +
            "\n",
            "price"),
        new(
            "      <ul className=\"mt-5 space-y-2 text-sm\">\n" +
            "        {features.map(feature => (\n" +
            "          <li key={feature} className=\"flex items-center gap-2\">\n" +
            "            <Check className=\"size-4 text-indigo-600\" />\n" +
            "            {feature}\n" +
            "          </li>\n" +
            "        ))}\n" +
            "      </ul>\n" +
            "\n",
            "features"),
        new(
            "      <button className=\"mt-6 w-full rounded-xl bg-indigo-600 py-2.5 text-sm font-medium text-white\">\n" +
            "        Start free trial\n" +
            "      </button>\n" +
            "\n",
            "cta"),
        new(
            "    </section>\n" +
            "  );\n" +
            "}\n",
            null),
    ];

    public static DesignToCodeSimulationPart[] DefaultAwAUIParts { get; } =
    [
        new(
            "using AwAUI;\n" +
            "using AwAUI.UI;\n" +
            "\n" +
            "public sealed partial class PricingCard : Component\n" +
            "{\n" +
            "    private readonly State<bool> _yearly = new(false);\n" +
            "    private static readonly string[] s_features = [\"Unlimited projects\", \"Shared workspaces\", \"Priority support\"];\n" +
            "\n" +
            "    protected override Node Build()\n" +
            "    {\n" +
            "        int price = _yearly.Value ? 19 : 24;\n" +
            "        return new Div\n" +
            "        {\n" +
            "            Class = \"w-full max-w-[300px] rounded-[18px] border border-border bg-surface p-5 shadow-resting\",\n" +
            "            Children = [\n",
            null),
        new(
            "                new Div\n" +
            "                {\n" +
            "                    Class = \"flex flex-col gap-1\",\n" +
            "                    Children = [\n" +
            "                        new Span(\"Pro\") { Class = \"self-start rounded-full bg-accent-subtle px-2 py-0.5 text-[11px] font-semibold text-accent\" },\n" +
            "                        new Text(\"Pro plan\") { Class = \"text-lg font-semibold text-foreground\" },\n" +
            "                        new Text(\"For growing teams\") { Class = \"text-xs text-muted\" },\n" +
            "                    ],\n" +
            "                },\n",
            "header"),
        new(
            "                new Div\n" +
            "                {\n" +
            "                    Class = \"mt-4 grid grid-cols-2 rounded-full bg-surface-muted p-0.5 text-xs\",\n" +
            "                    Children = [\n" +
            "                        new Button(\"Monthly\") { OnClick = _ => _yearly.Value = false },\n" +
            "                        new Button(\"Yearly\") { OnClick = _ => _yearly.Value = true },\n" +
            "                    ],\n" +
            "                },\n",
            "billing"),
        new(
            "                new Div\n" +
            "                {\n" +
            "                    Class = \"mt-5 flex items-baseline gap-1\",\n" +
            "                    Children = [\n" +
            "                        new Text($\"${price}\") { Class = \"text-4xl font-semibold tabular-nums text-foreground\" },\n" +
            "                        new Text(\"/month\") { Class = \"text-xs text-muted\" },\n" +
            "                    ],\n" +
            "                },\n",
            "price"),
        new(
            "                new Div\n" +
            "                {\n" +
            "                    Class = \"mt-4 flex flex-col gap-2 text-xs text-foreground\",\n" +
            "                    Children = [..s_features.Select(f => new Text($\"✓ {f}\"))],\n" +
            "                },\n",
            "features"),
        new(
            "                new Button(\"Start free trial\")\n" +
            "                {\n" +
            "                    Class = \"mt-5 w-full rounded-xl bg-accent py-2.5 text-xs font-semibold text-accent-foreground\",\n" +
            "                },\n",
            "cta"),
        new(
            "            ],\n" +
            "        };\n" +
            "    }\n" +
            "}\n",
            null),
    ];

    public static DesignToCodeSimulationPart[] DefaultHtmlParts { get; } =
    [
        new(
            "<article class=\"pricing-card\" data-billing=\"monthly\">\n",
            null),
        new(
            "  <header class=\"pricing-header\">\n" +
            "    <span class=\"badge\">Pro</span>\n" +
            "    <h2>Pro plan</h2>\n" +
            "    <p>For growing teams</p>\n" +
            "  </header>\n\n",
            "header"),
        new(
            "  <div class=\"billing-toggle\" role=\"radiogroup\">\n" +
            "    <button role=\"radio\" aria-checked=\"true\">Monthly</button>\n" +
            "    <button role=\"radio\" aria-checked=\"false\">Yearly</button>\n" +
            "  </div>\n\n",
            "billing"),
        new(
            "  <p class=\"price-row\">\n" +
            "    <strong class=\"amount\">$24</strong>\n" +
            "    <span class=\"unit\">/month</span>\n" +
            "  </p>\n\n",
            "price"),
        new(
            "  <ul class=\"features\">\n" +
            "    <li>Unlimited projects</li>\n" +
            "    <li>Shared workspaces</li>\n" +
            "    <li>Priority support</li>\n" +
            "  </ul>\n\n",
            "features"),
        new(
            "  <button class=\"cta-button\">Start free trial</button>\n",
            "cta"),
        new(
            "</article>\n",
            null),
    ];

    public static DesignToCodeTarget[] DefaultTargets { get; } =
    [
        new("tsx", "React / Tailwind", "PricingCard.tsx", "tsx", DefaultReactParts),
        new("awaui", "AwAUI C#", "PricingCard.cs", "cs", DefaultAwAUIParts),
        new("html", "HTML / CSS", "pricing-card.html", "html", DefaultHtmlParts),
    ];

    /// <summary>Creates the official default Arc Pricing Card simulation.</summary>
    public static DesignToCodeSimulation CreateDefault() => new()
    {
        Source = DefaultSource,
        Regions = [.. DefaultRegions],
        Parts = [.. DefaultReactParts],
        Model = DefaultModel,
        FileName = "PricingCard.tsx",
        Language = "tsx",
        FrameName = "Pricing / Pro card",
        Targets = DefaultTargets,
        PreviewAction = static preview => preview.IsYearly = true,
    };
}

/// <summary>
/// Interactive live preview of the official Arc Pricing Card (Monthly $24 ↔ Yearly $19 billing toggle,
/// Pro badge, features list, and Start free trial CTA). Controlled both by user clicks and by
/// <see cref="DesignToCodeSimulation.PreviewAction"/> during the autoplay loop.
/// </summary>
public sealed partial class DesignToCodePricingPreview : Component
{
    private readonly State<bool> _yearly = new(false);

    /// <summary>Whether the Yearly billing option ($19/month) is active.</summary>
    public bool IsYearly
    {
        get => _yearly.Peek();
        set => _yearly.Value = value;
    }

    /// <summary>Currently displayed price (24 for Monthly, 19 for Yearly).</summary>
    public int ShownPrice => _yearly.Peek() ? DesignToCodeSimulation.SampleYearlyPrice : DesignToCodeSimulation.SampleMonthlyPrice;

    /// <summary>Optional callback fired when the preview mounts so the host can invoke <c>PreviewAction</c>.</summary>
    public Action<DesignToCodePricingPreview>? OnReady { get; set; }

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
    }

    protected override Node Build()
    {
        bool yearly = _yearly.Value;
        int price = yearly ? DesignToCodeSimulation.SampleYearlyPrice : DesignToCodeSimulation.SampleMonthlyPrice;

        if (ProPlan) return BuildProPlan(yearly);

        var monthlyBtn = new UIButton(DesignToCodeSimulation.SampleMonthly)
        {
            Class = ArcSpecialAiParts.Cn(
                "flex-1 h-7 rounded-full border-0 text-xs font-medium transition-colors cursor-pointer",
                !yearly ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => _yearly.Value = false,
        };
        monthlyBtn.Attributes["type"] = "button";
        monthlyBtn.Attributes["role"] = "radio";
        monthlyBtn.Attributes["aria-checked"] = !yearly ? "true" : "false";
        monthlyBtn.Attributes["data-slot"] = "arc-design-to-code-preview-monthly";

        var yearlyBtn = new UIButton(DesignToCodeSimulation.SampleYearly)
        {
            Class = ArcSpecialAiParts.Cn(
                "flex-1 h-7 rounded-full border-0 text-xs font-medium transition-colors cursor-pointer",
                yearly ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-muted hover:text-foreground"),
            OnClick = _ => _yearly.Value = true,
        };
        yearlyBtn.Attributes["type"] = "button";
        yearlyBtn.Attributes["role"] = "radio";
        yearlyBtn.Attributes["aria-checked"] = yearly ? "true" : "false";
        yearlyBtn.Attributes["data-slot"] = "arc-design-to-code-preview-yearly";

        var featureNodes = new NodeList(DesignToCodeSimulation.SampleFeatures.Length);
        for (int i = 0; i < DesignToCodeSimulation.SampleFeatures.Length; i++)
        {
            string feat = DesignToCodeSimulation.SampleFeatures[i];
            featureNodes.Add(new Div
            {
                Key = FormattableString.Invariant($"feat-{i}"),
                Class = "flex items-center gap-2 text-xs text-foreground",
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex size-4 shrink-0 items-center justify-center rounded-full bg-accent-subtle text-accent",
                        Children = [ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-2.5 pointer-events-none")],
                    },
                    new UIText(feat),
                ],
            });
        }

        var cta = new UIButton(DesignToCodeSimulation.SampleCta)
        {
            Class = "mt-4 inline-flex h-9 w-full items-center justify-center rounded-[10px] border-0 bg-accent px-3 text-xs font-semibold text-accent-foreground transition-colors hover:bg-accent-strong cursor-pointer",
        };
        cta.Attributes["type"] = "button";
        cta.Attributes["data-slot"] = "arc-design-to-code-preview-cta";

        var card = new Div
        {
            Class = "mx-auto flex w-full max-w-[300px] flex-col rounded-[18px] border border-border bg-surface-raised p-[22px] shadow-resting text-foreground",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new Span(DesignToCodeSimulation.SampleBadge)
                        {
                            Class = "self-start rounded-full bg-accent-subtle px-2 py-0.5 text-[10px] font-semibold text-accent",
                        },
                        new UIText(DesignToCodeSimulation.SampleTitle) { Class = "mt-1 text-base font-semibold tracking-tight text-foreground" },
                        new UIText(DesignToCodeSimulation.SampleSubtitle) { Class = "text-xs text-muted" },
                    ],
                },
                new Div
                {
                    Class = "mt-3.5 flex h-[34px] items-center rounded-full bg-surface-muted p-[3px]",
                    Children = [monthlyBtn, yearlyBtn],
                },
                new Div
                {
                    Class = "mt-4 flex items-baseline gap-1",
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"${price}")) { Class = "text-3xl font-semibold tracking-tight tabular-nums text-foreground" },
                        new UIText(DesignToCodeSimulation.SamplePerMonth) { Class = "text-xs text-muted" },
                    ],
                },
                new Div
                {
                    Class = "mt-3.5 flex flex-col gap-2",
                    Children = featureNodes,
                },
                cta,
            ],
        };
        card.Attributes["data-slot"] = "arc-design-to-code-preview-card";
        card.Attributes["data-billing"] = yearly ? "yearly" : "monthly";
        return card;
    }
}
