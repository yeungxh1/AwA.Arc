using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class MetricCardTests
{
    [Fact]
    public void MetricCard_RendersPrefixValueAndSuffix_WithSubordinateTypography()
    {
        using var host = new ArcTestHost(width: 480f, height: 320f);

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-4 w-[320px]",
            Children =
            [
                new MetricCard
                {
                    Label = "Quality",
                    Value = "100",
                    Suffix = "/100",
                },
                new MetricCard
                {
                    Label = "MRR",
                    Prefix = "$",
                    Value = "12,400",
                    Delta = "+14.2%",
                    DeltaPositive = true,
                },
            ],
        });

        var cards = host.FindAllBySlot("arc-metric-card");
        Assert.Equal(2, cards.Count);

        var qualityValue = host.FindAllBySlot("arc-metric-value")[0];
        var qualityNumber = host.FindAllBySlot("arc-metric-number")[0];
        var qualitySuffix = host.FindBySlot("arc-metric-suffix");
        Assert.NotNull(qualitySuffix);
        Assert.Equal("100/100", qualityValue.TextContent);
        Assert.Equal("100", qualityNumber.TextContent);
        Assert.Equal("/100", qualitySuffix!.TextContent);
        Assert.True(
            qualitySuffix.ComputedStyle!.FontSize < qualityValue.ComputedStyle!.FontSize,
            $"Expected suffix font size ({qualitySuffix.ComputedStyle.FontSize}) to be smaller than primary value ({qualityValue.ComputedStyle.FontSize}).");

        var mrrValue = host.FindAllBySlot("arc-metric-value")[1];
        var mrrPrefix = host.FindBySlot("arc-metric-prefix");
        Assert.NotNull(mrrPrefix);
        Assert.Equal("$12,400", mrrValue.TextContent);
        Assert.Equal("$", mrrPrefix!.TextContent);
        Assert.True(
            mrrPrefix.ComputedStyle!.FontSize < mrrValue.ComputedStyle!.FontSize,
            $"Expected prefix font size ({mrrPrefix.ComputedStyle.FontSize}) to be smaller than primary value ({mrrValue.ComputedStyle.FontSize}).");
    }

    [Fact]
    public void MetricCard_AdaptsPaddingAndFontSize_AcrossContainerWidths()
    {
        using var host = new ArcTestHost(width: 140f, height: 260f);

        host.Mount(new Div
        {
            Class = "w-full",
            Children =
            [
                new MetricCard
                {
                    Label = "Quality",
                    Value = "100",
                    Suffix = "/100",
                },
            ],
        });

        var body = host.FindBySlot("arc-metric-body")!;
        var value = host.FindBySlot("arc-metric-value")!;

        double narrowFont = value.ComputedStyle!.FontSize;
        double narrowPadding = body.ComputedStyle!.PaddingLeft.Resolve(0);

        host.Layout(200f, 260f);
        double mediumFont = value.ComputedStyle!.FontSize;
        double mediumPadding = body.ComputedStyle!.PaddingLeft.Resolve(0);

        host.Layout(280f, 260f);
        double wideFont = value.ComputedStyle!.FontSize;
        double widePadding = body.ComputedStyle!.PaddingLeft.Resolve(0);

        Assert.True(narrowFont < mediumFont && mediumFont < wideFont,
            $"Expected container-responsive font sizes narrow({narrowFont}) < medium({mediumFont}) < wide({wideFont}).");
        Assert.True(narrowPadding < mediumPadding && mediumPadding < widePadding,
            $"Expected container-responsive padding narrow({narrowPadding}) < medium({mediumPadding}) < wide({widePadding}).");
    }

    [Fact]
    public void MetricCard_SideBySideNarrowPanel_KeepsUniformTypographyWithoutOverflow()
    {
        using var host = new ArcTestHost(width: 310f, height: 260f);

        var stepsCard = new MetricCard
        {
            Label = "Steps",
            Value = "3",
        };
        var scoreCard = new MetricCard
        {
            Label = "Quality",
            Value = "100",
            Suffix = "/100",
        };

        host.Mount(new Div
        {
            Class = "w-full p-4 bg-white",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 flex-row gap-2",
                    Children =
                    [
                        new Div { Class = "min-w-0 flex-1 basis-0", Children = [stepsCard] },
                        new Div { Class = "min-w-0 flex-1 basis-0", Children = [scoreCard] },
                    ],
                },
            ],
        });

        var cards = host.FindAllBySlot("arc-metric-card");
        var values = host.FindAllBySlot("arc-metric-value");
        Assert.Equal(2, cards.Count);
        Assert.Equal(2, values.Count);

        Assert.Equal(values[0].ComputedStyle!.FontSize, values[1].ComputedStyle!.FontSize, 0.01);
        Assert.Equal(1f, stepsCard.AppliedScale, 0.001f);
        Assert.Equal(1f, scoreCard.AppliedScale, 0.001f);
        Assert.False(scoreCard.IsTruncated);

        var c0 = cards[0].BoundingRect;
        var c1 = cards[1].BoundingRect;
        var v0 = values[0].BoundingRect;
        var v1 = values[1].BoundingRect;
        Assert.True(
            MathF.Abs(c0.Height - c1.Height) <= 1f,
            $"Card heights diverged: c0={c0} (v0={v0}), c1={c1} (v1={v1}).");

        // Visual verification: zero non-white pixels painted to the right of the score card border.
        using var bmp = host.RenderBitmap(Color.White);
        var scoreRect = cards[1].BoundingRect;
        int leaked = CountNonWhitePixels(bmp, (int)MathF.Ceiling(scoreRect.Right) + 2, (int)MathF.Floor(scoreRect.Top), bmp.Width, (int)MathF.Ceiling(scoreRect.Bottom));
        Assert.Equal(0, leaked);
    }

    [Fact]
    public void MetricCard_ScalesDownOverwideValue_NeverScalesUpShortValue_AndRestoresWhenWidened()
    {
        using var host = new ArcTestHost(width: 310f, height: 260f);

        var shortCard = new MetricCard
        {
            Label = "Steps",
            Value = "3",
        };
        var longCard = new MetricCard
        {
            Label = "Revenue",
            Prefix = "$",
            Value = "123,456",
        };

        host.Mount(new Div
        {
            Class = "w-full p-3 bg-white",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 flex-row gap-2",
                    Children =
                    [
                        new Div { Class = "min-w-0 flex-1 basis-0", Children = [shortCard] },
                        new Div { Class = "min-w-0 flex-1 basis-0", Children = [longCard] },
                    ],
                },
            ],
        });

        Assert.Equal(1f, shortCard.AppliedScale, 0.001f);
        Assert.InRange(longCard.AppliedScale, MetricCard.MinValueScale, 0.999f);
        Assert.False(longCard.IsTruncated);

        var longCardEl = host.FindAllBySlot("arc-metric-card")[1];
        var longValueEl = host.FindAllBySlot("arc-metric-value")[1];
        var longBodyEl = host.FindAllBySlot("arc-metric-body")[1];
        float innerAvail = longBodyEl.BoundingRect.Width - (float)(longBodyEl.ComputedStyle!.PaddingLeft.Resolve(0) + longBodyEl.ComputedStyle.PaddingRight.Resolve(0));
        Assert.True(longValueEl.BoundingRect.Width * longCard.AppliedScale <= innerAvail + 1.5f,
            $"Expected scaled visual width ({longValueEl.BoundingRect.Width * longCard.AppliedScale}) <= inner width ({innerAvail}).");

        using (var bmp = host.RenderBitmap(Color.White))
        {
            var r = longCardEl.BoundingRect;
            int leaked = CountNonWhitePixels(bmp, (int)MathF.Ceiling(r.Right) + 2, (int)MathF.Floor(r.Top), bmp.Width, (int)MathF.Ceiling(r.Bottom));
            Assert.Equal(0, leaked);
        }

        // Widening restores scale back to 1.0 cleanly.
        host.Layout(720f, 260f);
        Assert.Equal(1f, longCard.AppliedScale, 0.001f);
        Assert.False(longCard.IsTruncated);
    }

    [Fact]
    public void MetricCard_ClampsExtremeValueAtMinScale_ShowsTooltipOnHover_AndRecoversOnResize()
    {
        using var host = new ArcTestHost(width: 140f, height: 260f);
        const string extremePrefix = "$";
        const string extremeNumber = "987,654,321,098.76";
        const string fullDisplay = extremePrefix + extremeNumber;

        var card = new MetricCard
        {
            Label = "Total Volume",
            Prefix = extremePrefix,
            Value = extremeNumber,
        };

        host.Mount(new Div
        {
            Class = "w-full p-2 bg-white",
            Children = [card],
        });

        Assert.True(card.IsTruncated);
        Assert.Equal(MetricCard.MinValueScale, card.AppliedScale, 0.001f);

        var viewport = host.FindBySlot("arc-metric-value-viewport")!;
        Assert.Equal("true", viewport.GetAttribute("data-truncated"));

        var cardEl = host.FindBySlot("arc-metric-card")!;
        using (var bmp = host.RenderBitmap(Color.White))
        {
            var r = cardEl.BoundingRect;
            int leaked = CountNonWhitePixels(bmp, (int)MathF.Ceiling(r.Right) + 2, (int)MathF.Floor(r.Top), bmp.Width, (int)MathF.Ceiling(r.Bottom));
            Assert.Equal(0, leaked);
        }

        var trigger = host.FindBySlot("arc-tooltip-trigger");
        Assert.NotNull(trigger);
        host.MoveTo(trigger!);
        host.AdvanceClock(300);

        var tooltip = host.FindBySlot("arc-tooltip-content");
        Assert.NotNull(tooltip);
        Assert.Contains(fullDisplay, tooltip!.TextContent, StringComparison.Ordinal);

        // Dismiss tooltip and widen container so full value fits without truncation.
        host.MoveTo(new Point(1f, 1f));
        host.AdvanceClock(300);
        host.Layout(680f, 260f);

        Assert.False(card.IsTruncated);
        Assert.Equal(1f, card.AppliedScale, 0.001f);
        Assert.Null(host.FindBySlot("arc-tooltip-trigger"));
    }

    [Fact]
    public void MetricCard_DynamicValueChange_ResetsScaleAndTruncationCleanly()
    {
        using var host = new ArcTestHost(width: 140f, height: 260f);
        var valueState = new State<string>("987,654,321,098.76");
        MetricCard? liveCard = null;

        host.Mount(() =>
        {
            liveCard = new MetricCard
            {
                Label = "Dynamic",
                Prefix = "$",
                Value = valueState.Value,
            };
            return new Div
            {
                Class = "w-full p-2 bg-white",
                Children = [liveCard],
            };
        });

        Assert.True(host.FindBySlot("arc-metric-value-viewport")!.GetAttribute("data-truncated") == "true");
        Assert.NotNull(host.FindBySlot("arc-tooltip-trigger"));

        // Switch to a short value: truncation, tooltip, and scale-down must clear immediately.
        valueState.Value = "42";
        host.Frame();

        Assert.Null(host.FindBySlot("arc-metric-value-viewport")!.GetAttribute("data-truncated"));
        Assert.Null(host.FindBySlot("arc-tooltip-trigger"));
        Assert.Equal("$42", host.FindBySlot("arc-metric-value")!.TextContent);
    }

    [Fact]
    public void MetricCard_TruncatedSibling_MatchesNonTruncatedSiblingHeight()
    {
        using var host = new ArcTestHost(width: 220f, height: 240f);
        var shortCard = new MetricCard { Label = "Steps", Value = "3" };
        var extremeCard = new MetricCard { Label = "Total Volume", Prefix = "$", Value = "987,654,321,098.76" };

        host.Mount(new Div
        {
            Class = "w-full p-2 bg-white",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 flex-row gap-2",
                    Children =
                    [
                        new Div { Class = "min-w-0 flex-1 basis-0", Children = [shortCard] },
                        new Div { Class = "min-w-0 flex-1 basis-0", Children = [extremeCard] },
                    ],
                },
            ],
        });

        Assert.False(shortCard.IsTruncated);
        Assert.True(extremeCard.IsTruncated);

        var cards = host.FindAllBySlot("arc-metric-card");
        Assert.Equal(2, cards.Count);
        Assert.True(
            MathF.Abs(cards[0].BoundingRect.Height - cards[1].BoundingRect.Height) <= 1f,
            $"Truncated sibling card height ({cards[1].BoundingRect.Height}) diverged from normal sibling ({cards[0].BoundingRect.Height}).");
    }

    [Fact]
    public void MetricCard_ContainerResponsiveTypographyAndPadding_SurviveLateUtilityStylesheet()
    {
        using var host = new ArcTestHost(width: 140f, height: 260f);
        // Simulate a downstream package or host app stylesheet registering plain utilities after AwA.Arc.Primitives.
        host.Pipeline.AddStyleSheet(
            "@layer utilities { .text-xl { font-size: 1.25rem; } .p-3 { padding: 0.75rem; } }",
            "late-downstream-package.css");

        host.Mount(new Div
        {
            Class = "w-full",
            Children =
            [
                new MetricCard
                {
                    Label = "Quality",
                    Value = "100",
                    Suffix = "/100",
                },
            ],
        });

        var body = host.FindBySlot("arc-metric-body")!;
        var value = host.FindBySlot("arc-metric-value")!;

        double narrowFont = value.ComputedStyle!.FontSize;
        double narrowPadding = body.ComputedStyle!.PaddingLeft.Resolve(0);

        host.Layout(200f, 260f);
        double mediumFont = value.ComputedStyle!.FontSize;
        double mediumPadding = body.ComputedStyle!.PaddingLeft.Resolve(0);

        host.Layout(280f, 260f);
        double wideFont = value.ComputedStyle!.FontSize;
        double widePadding = body.ComputedStyle!.PaddingLeft.Resolve(0);

        Assert.True(narrowFont < mediumFont && mediumFont < wideFont,
            $"Expected container-responsive font sizes to resist late utility sheets: narrow({narrowFont}) < medium({mediumFont}) < wide({wideFont}).");
        Assert.True(narrowPadding < mediumPadding && mediumPadding < widePadding,
            $"Expected container-responsive padding to resist late utility sheets: narrow({narrowPadding}) < medium({mediumPadding}) < wide({widePadding}).");
    }

    private static int CountNonWhitePixels(Bitmap bmp, int x0, int y0, int x1, int y1)
    {
        int sx = Math.Clamp(x0, 0, bmp.Width);
        int ex = Math.Clamp(x1, 0, bmp.Width);
        int sy = Math.Clamp(y0, 0, bmp.Height);
        int ey = Math.Clamp(y1, 0, bmp.Height);
        int count = 0;
        for (int y = sy; y < ey; y++)
        {
            var row = bmp.GetRow(y);
            for (int x = sx; x < ex; x++)
            {
                int i = x * 4;
                if (row[i] < 252 || row[i + 1] < 252 || row[i + 2] < 252)
                {
                    count++;
                }
            }
        }
        return count;
    }
}
