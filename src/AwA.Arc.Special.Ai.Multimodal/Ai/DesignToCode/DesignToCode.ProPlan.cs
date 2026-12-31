using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class DesignToCode
{
    private bool ProPlan => EffectiveSimulation?.ProPlan == true;

    /// <summary>Creates the React and Tailwind demo with a 4:3 design and an interactive billing preview.</summary>
    public static DesignToCode CreatePricingCard() => new()
    {
        Simulation = DesignToCodeSimulation.CreateProPlan(),
        AutoPlay = true,
        ShowTargetTabs = false,
        Labels = new DesignToCodeLabels
        {
            Import = "Import from Figma",
            Sample = "1440 × 1080",
            DesignFile = "Figma",
            StatusReady = "Ready to generate",
            PlaceholderReady = static file => $"Generate to write {file}.",
            PreviewPending = "Preview renders when the code is done.",
        },
    };
}

public sealed partial class DesignToCodeSimulation
{
    internal bool ProPlan { get; init; }
    internal static readonly string[] ProFeatures = ["Unlimited projects", "Up to 20 seats", "Priority support", "SSO and audit log"];

    internal static DesignToCodeSimulation CreateProPlan() => new()
    {
        ProPlan = true,
        Source = new DesignToCodeSource("pricing-card.png", null, DesignToCodeSourceKind.Sample)
        {
            Sketch = DrawProDesign,
            SketchSize = new Size(1440, 1080),
        },
        Model = new DesignToCodeModel("Claude Sonnet 5.5", AiMarks.Claude),
        FileName = "PricingCard.tsx",
        Language = "tsx",
        FrameName = "Pricing / Pro card",
        PreviewAction = static preview => preview.IsYearly = true,
        // The mock and its hit areas share a 320 × 240 design grid.
        Regions =
        [
            ProRegion("header", "Header", 14, 24),
            ProRegion("billing", "Billing", 42, 29),
            ProRegion("price", "Price", 76, 32),
            ProRegion("features", "Features", 112, 74),
            ProRegion("cta", "Button", 191, 33),
        ],
        Parts =
        [
            new("""
                import { useState } from "react";

                export function PricingCard() {
                  const [yearly, setYearly] = useState(false);
                  return (
                    <section className="w-full max-w-xs space-y-4 rounded-2xl border bg-white p-5 text-neutral-950">

                """, null),
            new("""
                      <header className="flex items-center justify-between">
                        <h2 className="text-xl font-semibold">Pro</h2>
                        <span className="rounded-full bg-neutral-100 px-2 py-1 text-xs">Most popular</span>
                      </header>

                """, "header"),
            new("""
                      <div className="flex rounded-full bg-neutral-100 p-1">
                        {["Monthly", "Yearly"].map((label, index) => {
                          const active = yearly === (index === 1);
                          return (
                            <button key={label} type="button" aria-pressed={active}
                              className={"flex-1 rounded-full py-1 text-sm " + (active ? "bg-white shadow-sm" : "")}
                              onClick={() => setYearly(index === 1)}>
                              {label}
                            </button>
                          );
                        })}
                      </div>

                """, "billing"),
            new("""
                      <p className="text-sm text-neutral-500">
                        <strong className="mr-2 text-3xl tabular-nums text-neutral-950">
                          ${yearly ? 19 : 24}
                        </strong>
                        per seat / month
                      </p>

                """, "price"),
            new("""
                      <ul className="space-y-1 text-sm">
                        {["Unlimited projects", "Up to 20 seats", "Priority support", "SSO and audit log"].map(feature =>
                          <li key={feature}><span aria-hidden="true">✓ </span>{feature}</li>
                        )}
                      </ul>

                """, "features"),
            new("""
                      <button type="button" className="w-full rounded-full bg-black py-2 text-sm font-medium text-white">
                        Start 14-day trial
                      </button>
                    </section>
                  );
                }

                """, "cta"),
        ],
    };

    private static DesignToCodeRegion ProRegion(string id, string label, float y, float height)
        => new(id, label, 78f / 320, y / 240, 164f / 320, height / 240);

    private static void DrawProDesign(DrawingContext dc, Rect bounds, TextEngine engine, DesignToCodeSketchPalette palette)
    {
        float scale = bounds.Width / 320f;
        Rect Box(float x, float y, float w, float h) => new(bounds.X + x * scale, bounds.Y + y * scale, w * scale, h * scale);
        void Label(string text, float size, FontWeight weight, Color color, Rect box, bool center = false)
            => DrawSketchText(dc, engine, palette.FontFamilies, scale, text, size, weight, color, box, center);
        Point Pt(float x, float y) => new(bounds.X + x * scale, bounds.Y + y * scale);

        Rect card = Box(68, 4, 184, 230);
        dc.FillRoundRect(new RoundRect(card, 14 * scale), palette.Paper);
        dc.StrokeRoundRect(new RoundRect(card.Inflate(-.5f), 14 * scale), palette.Line, new Stroke(1f));
        Label("Pro", 16, FontWeight.SemiBold, palette.Ink, Box(82, 14, 50, 24));
        Rect popular = Box(169, 17, 69, 18);
        dc.FillRoundRect(new RoundRect(popular, 9 * scale), palette.AccentSubtle);
        Label("Most popular", 9, FontWeight.Medium, palette.Accent, popular, true);
        Rect well = Box(81, 44, 158, 25);
        dc.FillRoundRect(new RoundRect(well, 13 * scale), palette.Well);
        Rect monthly = Box(83, 46, 77, 21);
        dc.FillRoundRect(new RoundRect(monthly, 11 * scale), palette.Paper);
        dc.StrokeRoundRect(new RoundRect(monthly.Inflate(-.5f), 11 * scale), palette.Line, new Stroke(1f));
        Label(SampleMonthly, 10, FontWeight.Medium, palette.Ink, monthly, true);
        Label(SampleYearly, 10, FontWeight.Medium, palette.MutedInk, Box(160, 46, 77, 21), true);
        Label("$24", 24, FontWeight.SemiBold, palette.Ink, Box(82, 76, 50, 32));
        Label("per seat / month", 10, FontWeight.Normal, palette.MutedInk, Box(134, 89, 100, 14));
        for (int i = 0; i < ProFeatures.Length; i++)
        {
            float y = 114 + i * 18;
            dc.DrawLine(Pt(83, y + 9), Pt(86, y + 12), palette.Accent, new Stroke(1.35f * scale));
            dc.DrawLine(Pt(86, y + 12), Pt(92, y + 5), palette.Accent, new Stroke(1.35f * scale));
            Label(ProFeatures[i], 11, FontWeight.Normal, palette.Ink, Box(99, y, 140, 17));
        }
        Rect trial = Box(81, 193, 158, 29);
        dc.FillRoundRect(new RoundRect(trial, 15 * scale), palette.Accent);
        Label("Start 14-day trial", 11, FontWeight.Medium, palette.AccentForeground, trial, true);
    }
}

public sealed partial class DesignToCodePricingPreview
{
    internal bool ProPlan { get; init; }
    internal ArcMotionLevel Motion { get; init; }

    private Node BuildProPlan(bool yearly)
    {
        var rows = new NodeList();
        foreach (string feature in DesignToCodeSimulation.ProFeatures)
        {
            rows.Add(new Div
            {
                Class = "flex h-5 items-center gap-2 text-xs text-foreground",
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-3.5 text-accent"), new UIText(feature)],
            });
        }

        Node Price(string text, bool active, int offset)
        {
            var number = new UIText(text)
            {
                Class = ArcSpecialAiParts.Cn("absolute inset-0 text-2xl font-semibold tabular-nums",
                    Motion == ArcMotionLevel.Full ? "transition-all duration-150" : null),
                Style = $"opacity:{(active ? 1 : 0)};transform:translateY({(active ? 0 : offset)}px);",
            };
            number.Attributes["aria-hidden"] = active ? "false" : "true";
            return number;
        }

        var preview = new Div
        {
            Class = "flex w-full flex-col gap-2 rounded-[16px] border border-border bg-surface p-3.5 text-foreground",
            Style = "max-width:252px;",
            Children =
            [
                new Div
                {
                    Class = "flex h-6 items-center justify-between",
                    Children =
                    [
                        new UIText("Pro") { Class = "text-base font-semibold" },
                        new UIText("Most popular") { Class = "rounded-full bg-accent-subtle px-2 py-0.5 text-[11px] font-medium text-accent-strong" },
                    ],
                },
                new SegmentedControl
                {
                    Options = [new("monthly", "Monthly"), new("yearly", "Yearly")],
                    Value = yearly ? "yearly" : "monthly",
                    ValueChanged = value => _yearly.Value = value == "yearly",
                    FullWidth = true,
                    Size = ControlSize.Small,
                    UseRovingFocus = true,
                    Rest = new AttributeDictionary { ["aria-label"] = "Billing interval" },
                },
                new Div
                {
                    Class = "flex h-8 items-center gap-1.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "relative h-8 w-12 shrink-0",
                            Children = [Price("$24", !yearly, -2), Price("$19", yearly, 2)],
                        },
                        new UIText("per seat / month") { Class = "text-xs text-muted" },
                    ],
                },
                new Div { Class = "flex flex-col", Children = rows },
                new UIButton("Start 14-day trial")
                {
                    Class = "h-8 w-full rounded-control border-0 bg-accent px-2 text-xs font-medium text-accent-foreground hover:opacity-90",
                },
            ],
        };
        preview.Attributes["data-slot"] = "arc-design-to-code-pricing-preview";
        preview.Attributes["data-billing"] = yearly ? "yearly" : "monthly";
        return preview;
    }
}
