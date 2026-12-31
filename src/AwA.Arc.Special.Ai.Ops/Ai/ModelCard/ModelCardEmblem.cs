using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>A 28 by 28 mark. A diagonal sweep replaces individual dots without restarting the card.</summary>
internal sealed partial class ModelCardEmblem : Component
{
    private const int Side = 28;
    private readonly Ref<Element> _surface = new();
    private readonly Dot[] _from = new Dot[Side * Side];
    private readonly Dot[] _to = new Dot[Side * Side];
    private float _phase = 1;
    private readonly record struct Dot(float Size, Color Ink);

    public required ModelCardModel Model { get; init; }
    public required ArcMotionLevel Motion { get; init; }
    public bool Small { get; init; }

    protected override Node Build()
    {
        var model = Model;
        var theme = ArcThemeManager.Current;
        UseEffect(() =>
        {
            Array.Copy(_to, _from, _to.Length);
            Sample(model.Mark, ArcThemeManager.PeekTokens().Foreground);
            _phase = 1;
            void Repaint() => (_surface.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (Root?.Clock is not { } clock || Motion != ArcMotionLevel.Full)
            {
                Repaint();
                return null;
            }

            var start = clock.Now;
            IDisposable? timer = null;
            void Advance()
            {
                _phase = Math.Clamp((float)(clock.Now - start).TotalSeconds / .62f, 0, 1);
                Repaint();
                if (_phase < 1) timer = clock.Schedule(TimeSpan.FromMilliseconds(16), Advance);
            }
            Advance();
            return () => timer?.Dispose();
        }, model.Id, model.Mark, theme.Appearance, Motion);

        var node = new DrawingSurface(Draw)
        {
            Ref = _surface,
            Role = Role.Image,
            AriaLabel = model.Provider ?? model.Name,
            Class = Small ? "block size-20 shrink-0" : "block size-28 shrink-0",
        };
        node.Attributes["data-slot"] = "arc-model-card-emblem";
        return node;
    }

    private void Draw(DrawingSurfacePaintContext ctx)
    {
        if (Model.Mark is { } mark && mark != AiMarks.Claude && mark != AiMarks.OpenAi && mark != AiMarks.Gemini)
        {
            mark.Draw(ctx.DrawingContext, new Rect(0, 0, ctx.ContentBox.Width, ctx.ContentBox.Height),
                new SvgRenderOptions { CurrentColor = Model.MarkColor ?? ArcThemeManager.PeekTokens().Foreground });
            return;
        }
        float pitch = ctx.ContentBox.Width / Side;
        for (int y = 0; y < Side; y++)
        for (int x = 0; x < Side; x++)
        {
            int index = y * Side + x;
            float progress = Math.Clamp((_phase - (x + y) / 84f) * 3, 0, 1);
            Dot dot = progress < .5f ? _from[index] : _to[index];
            float radius = dot.Size * pitch * .47f * MathF.Abs(progress * 2 - 1);
            if (radius > .04f)
                ctx.DrawingContext.FillCircle(new Point((x + .5f) * pitch, (y + .5f) * pitch), radius, dot.Ink);
        }
    }

    private void Sample(SvgDocument? mark, Color foreground)
    {
        var orange = Color.FromRgb(217, 119, 87);
        for (int j = 0; j < Side; j++)
        for (int i = 0; i < Side; i++)
        {
            float x = (i - 13.5f) * 4f;
            float y = (j - 13.5f) * 4f;
            float d = MathF.Sqrt(x * x + y * y);
            float weight = 0;
            var ink = foreground;
            if (mark == AiMarks.Claude)
            {
                ink = orange;
                // Each ray has a different length and taper.
                ReadOnlySpan<int> angles = [-153, -115, -109, -81, -48, -13, 10, 39, 68, 99, 123, 147, 180];
                ReadOnlySpan<int> lengths = [51, 55, 53, 48, 51, 49, 50, 48, 51, 51, 47, 49, 52];
                for (int k = 0; k < angles.Length; k++)
                {
                    float a = MathF.PI / 180 * angles[k];
                    float t = Math.Clamp((x * MathF.Cos(a) + y * MathF.Sin(a)) / lengths[k], 0, 1);
                    float dx = x - lengths[k] * t * MathF.Cos(a);
                    float dy = y - lengths[k] * t * MathF.Sin(a);
                    float width = (k is 2 or 3 or 8 or 10 or 12 ? 3.8f : 5.5f) + (.5f - t) * 1.6f;
                    weight = Math.Max(weight, .5f + (width - MathF.Sqrt(dx * dx + dy * dy)) * .25f);
                }
            }
            else if (mark == AiMarks.Gemini)
            {
                float dx = 58 - MathF.Abs(x), dy = 58 - MathF.Abs(y);
                weight = (MathF.Sqrt(dx * dx + dy * dy) - 56) * .32f;
                var blue = Color.FromRgb(49, 133, 255);
                var edge = x < -6 && y > -14 && y < 7 ? Color.FromRgb(249, 171, 0)
                    : y < 0 ? Color.FromRgb(255, 60, 69) : Color.FromRgb(0, 179, 83);
                float amount = Math.Clamp((d - 4 * x / 3 - 9) / 35, 0, 1);
                ink = new Color(blue.R + (edge.R - blue.R) * amount, blue.G + (edge.G - blue.G) * amount,
                    blue.B + (edge.B - blue.B) * amount, 1f);
            }
            else if (mark == AiMarks.OpenAi)
            {
                for (int k = 0; k < 6; k++)
                {
                    float a = k * MathF.PI / 3;
                    float u = x * MathF.Cos(a) - y * MathF.Sin(a);
                    float v = x * MathF.Sin(a) + y * MathF.Cos(a);
                    float dx = u + 6.77f, dy = v + 25.67f;
                    float dist = dy <= 0 && dx <= -dy * 1.04f
                        ? Math.Abs(MathF.Sqrt(dx * dx + dy * dy) - 25.9f)
                        : float.MaxValue;
                    if (v is >= -26 and <= 0) dist = Math.Min(dist, Math.Abs(u + 32.67f));
                    if (u is >= -33 and <= 0) dist = Math.Min(dist, Math.Abs(v * .866f - (u + 32.67f) * .5f));
                    weight = Math.Max(weight, (5.2f - dist) / 3);
                }
            }
            else if (mark is null)
            {
                weight = (4f - Math.Abs(d - 40)) / 3;
            }
            _to[j * Side + i] = new Dot(Math.Clamp(weight, 0, 1), ink);
        }
    }
}
