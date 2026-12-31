using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Special.Ai;

public sealed partial class ImageGeneration
{
    private readonly Ref<Element>[] _thumbnailRefs = [new(), new(), new(), new()];
    private readonly Ref<Element>[] _thumbnailButtons = [new(), new(), new(), new()];
    private readonly Ref<Element> _progressRef = new();
    private readonly ImageGenerationTextCache _filmText = new();

    private float _filmWidth = 600;

    private void MeasureFilmstrip(float measured)
    {
        // The probe is inside the 1 px border and the two 8 px gutters.
        if (measured <= 0) return;
        float width = measured + 18;
        if (MathF.Abs(_filmWidth - width) < .5f) return;
        _filmWidth = width;
        if (IsMounted) Invalidate();
    }

    private float ThumbnailSize => _filmWidth switch
    {
        < 459 => 44,
        < 519 => 48,
        _ => Math.Clamp((_filmWidth - 351) / 4, 42f, 48f),
    };

    private static string FilmChipClass(bool active, bool aspect = false) =>
        "inline-flex h-[30px] shrink-0 items-center gap-1.5 rounded-pill text-xs font-medium cursor-pointer transition-colors focus-visible:ring-2 focus-visible:ring-focus-ring " +
        (aspect ? "px-2.5 " : "px-[7px] ") +
        (active ? "bg-accent/10 text-accent" : "text-secondary hover:bg-surface-muted hover:text-foreground");

    private string FilmDescription(ImageGenerationTileEngine tile)
    {
        var labels = EffectiveLabels;
        int number = tile.Index + 1;
        return tile.State switch
        {
            ImageGenerationTileState.Running => labels.ImageRunning(number),
            ImageGenerationTileState.Failed => labels.ImageFailed(number),
            ImageGenerationTileState.Stopped => labels.ImageStopped(number),
            _ => labels.Image(number, tile.Image?.Description),
        };
    }

    private void ShowFrame(int index)
    {
        if (_isUpscaling || !_hasBatch) return;
        _touched = true;
        _displayIndex = index;
        SelectCore(index);
    }

    private Node FilmFrame(ImageGenerationTileEngine tile, bool thumbnail)
    {
        int index = tile.Index;
        bool selected = index == _displayIndex;
        bool retry = tile.State is ImageGenerationTileState.Failed or ImageGenerationTileState.Stopped;
        var surface = new DrawingSurface(ctx =>
            tile.PaintFilm(ctx.DrawingContext, ctx.ContentBox, _tokens, _effectiveMotionLevel, thumbnail))
        {
            Ref = thumbnail ? _thumbnailRefs[index] : _gridSurfaceRef,
            Class = "absolute inset-0 block h-full w-full pointer-events-none",
            PaintVersion = _gridPaintVersion,
        };
        if (thumbnail || retry) surface.Attributes["aria-hidden"] = "true";
        if (thumbnail)
        {
            var button = new UIButton
            {
                Key = $"image-{index}",
                Ref = _thumbnailButtons[index],
                Style = FormattableString.Invariant($"width:{ThumbnailSize:0.##}px;height:{ThumbnailSize:0.##}px;"),
                Class = "relative shrink-0 rounded-[12px] cursor-pointer transition-opacity focus-visible:ring-2 focus-visible:ring-focus-ring " +
                    (selected ? "ring-2 ring-accent" : "hover:opacity-80"),
                AriaLabel = FilmDescription(tile),
                TabIndex = selected ? 0 : -1,
                Disabled = _isUpscaling || !_hasBatch,
                OnClick = _ => ShowFrame(index),
                OnKeyDown = e => HandleChipGroupKey(e, index, BatchSize, next =>
                {
                    ShowFrame(next);
                    _thumbnailButtons[next].Current?.Focus();
                }),
                Children = [surface],
            };
            if (retry)
            {
                button.Children.Add(new Div
                {
                    Class = "absolute inset-0 flex items-center justify-center pointer-events-none",
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-3.5 text-danger")],
                });
            }
            button.Attributes["type"] = "button";
            button.Attributes["data-slot"] = "arc-image-generation-thumbnail";
            button.Attributes["aria-pressed"] = selected ? "true" : "false";
            return button;
        }

        var aspect = _batchAspect ?? EffectiveAspect;
        double ratio = 1 / aspect.HeightOverWidth;
        var stage = new Div
        {
            Class = "relative w-full self-center overflow-hidden rounded-[12px] bg-surface-muted",
            Style = FormattableString.Invariant($"max-width:{440 * ratio:0.##}px;aspect-ratio:{ratio:0.######}"),
            Children = [surface],
        };
        stage.Attributes["data-slot"] = "arc-image-generation-frame";
        if (retry)
        {
            var retryButton = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-2 rounded-[12px] border border-border bg-surface px-3 text-[13px] font-medium cursor-pointer hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring",
                AriaLabel = EffectiveLabels.Retry,
                OnClick = _ => RetryTile(index),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText(EffectiveLabels.Retry)],
            };
            retryButton.Attributes["data-slot"] = "arc-image-generation-retry";
            stage.Children.Add(new Div
            {
                Class = "absolute inset-0 flex flex-col items-center justify-center gap-2",
                Children =
                [
                    new UIText(tile.State == ImageGenerationTileState.Failed ? EffectiveLabels.Failed : EffectiveLabels.Stopped)
                    {
                        Class = "text-xs text-secondary",
                    },
                    retryButton,
                ],
            });
        }
        else
        {
            surface.Role = Role.Image;
            surface.AriaLabel = FilmDescription(tile);
        }

        const string chip = "absolute inline-flex h-6 items-center justify-center gap-1.5 rounded-pill border border-border bg-surface/90 px-2 font-mono text-xs text-secondary";
        int w = tile.Image?.Width ?? aspect.EffectiveWidth;
        int h = tile.Image?.Height ?? aspect.EffectiveHeight;
        stage.Children.Add(new Div
        {
            Class = chip + " top-2 right-2",
            Children = [new UIText($"{w} × {h}") { Style = "font-family: Geist Mono, Menlo, monospace" }],
        });
        if (tile.State == ImageGenerationTileState.Running || _isUpscaling)
        {
            stage.Children.Add(new Div
            {
                Class = chip + " bottom-2 left-2",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 text-accent"),
                    new UIText(_isUpscaling ? EffectiveLabels.Upscaling : EffectiveLabels.InProgress)
                    {
                        Class = "font-sans text-xs font-medium text-accent",
                    },
                    new DrawingSurface(ctx =>
                    {
                        double fraction = _isUpscaling ? tile.SweepShown : tile.Shown;
                        var layout = _filmText.GetPercentLayout(ctx.TextEngine, (int)Math.Floor(fraction * 100));
                        var box = ctx.ContentBox;
                        layout.Paint(ctx.DrawingContext, new Point(box.Right - layout.Width, box.Y + (box.Height - layout.Height) / 2),
                            new Paint(_tokens.TextSecondary));
                    })
                    {
                        Class = "block h-4 w-[34px]",
                        Ref = _progressRef,
                        PaintVersion = _gridPaintVersion,
                    },
                ],
            });
        }
        else if (tile.Image is { } image)
        {
            string info = tile.IsUpscaled ? EffectiveLabels.Upscaled + "  2×" : EffectiveLabels.Seed + " " + image.Seed;
            if (!tile.IsUpscaled && image.Duration is { } duration)
                info += FormattableString.Invariant($" · {duration.TotalSeconds:0.0}s");
            stage.Children.Add(new Div { Class = chip + " bottom-2 left-2", Children = [new UIText(info) { Style = "font-family: Geist Mono, Menlo, monospace" }] });
        }
        return stage;
    }

    private UIButton FilmAction(string slot, string text, SvgDocument icon, Action action, bool enabled)
    {
        bool iconOnly = _filmWidth < 519;
        var button = new UIButton
        {
            Disabled = !enabled,
            AriaLabel = text,
            Style = iconOnly ? "width:34px;padding:0;" : slot == "vary" ? "width:77px;" : "width:108px;",
            Class = "inline-flex h-8 shrink-0 items-center justify-center gap-1.5 rounded-pill px-3 text-[13px] font-medium text-secondary hover:bg-surface hover:text-foreground cursor-pointer transition-colors disabled:cursor-default disabled:opacity-70 focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => action(),
            Children = [ArcSpecialAiParts.Glyph(icon, "size-3.5 shrink-0 pointer-events-none")],
        };
        if (iconOnly) button.Attributes["title"] = text;
        else button.Children.Add(new UIText(text));
        button.Attributes["data-slot"] = "arc-image-generation-" + slot;
        button.Attributes["type"] = "button";
        return button;
    }

    private Node BuildFilmstrip(UITextArea prompt, Div models, Div aspects, UIButton generate)
    {
        var labels = EffectiveLabels;
        var tile = _grid.Tiles[_displayIndex];
        bool available = tile.Image is not null && !_isUpscaling;
        var film = new Div
        {
            Class = "flex shrink-0 items-center p-[3px]",
            Style = _filmWidth < 459 ? "gap:5px;" : "gap:6px;",
            Role = Role.Group,
            AriaLabel = ComposeGridAccessibleName(),
        };
        foreach (var item in _grid.Tiles) film.Children.Add(FilmFrame(item, true));
        string upscale = _isUpscaling ? labels.Upscaling : tile.IsUpscaled ? labels.Upscaled : labels.Upscale;
        var actions = new Div
        {
            Class = "flex shrink-0 max-w-full items-center overflow-x-auto rounded-pill gap-0.5 border border-border-subtle bg-surface-muted p-px",
            Children =
            [
                FilmAction("upscale", upscale, tile.IsUpscaled ? ArcIcons.Check : ArcIcons.ZoomIn, Upscale, available && !tile.IsUpscaled),
                FilmAction("vary", labels.Vary, ArcIcons.RefreshCw, Vary, available && !_isGenerating),
                FilmAction("download", _isSaved ? labels.Saved : labels.Download, _isSaved ? ArcIcons.Check : ArcIcons.Download, Download, available),
            ],
        };
        var row = new Div
        {
            Class = _filmWidth < 333
                ? "flex w-full flex-col items-center gap-2"
                : "flex w-full items-center justify-between gap-2",
            Children = [film, actions],
        };
        bool narrow = _filmWidth < 459;
        int promptHeight = _filmWidth < 328 ? 54 : 52;
        prompt.Class = "block w-full shrink-0 bg-transparent leading-5 text-foreground placeholder:text-muted outline-none";
        prompt.Style = FormattableString.Invariant($"min-height:0;height:{promptHeight}px;padding:12px 14px 2px;font-size:{(narrow ? 16 : 13)}px;resize:none");
        models.Class = "flex max-w-full shrink-0 items-center";
        aspects.Class = "flex shrink-0 items-center justify-center";
        int extraWidth = EffectiveModel.Id == "gpt" ? 0 : 16;
        bool stackButton = _filmWidth < 307 + extraWidth;
        generate.Class = "inline-flex h-[34px] items-center justify-center gap-2 rounded-pill text-[13px] font-medium cursor-pointer disabled:opacity-50 focus-visible:ring-2 focus-visible:ring-focus-ring " +
            (narrow ? stackButton ? "w-full " : "min-w-0 flex-1 " : "ml-auto w-[107px] shrink-0 ") +
            (_isGenerating ? "border border-border bg-surface text-foreground" : "bg-accent text-accent-foreground");
        if (_isGenerating)
        {
            int done = CountState(ImageGenerationTileState.Done);
            generate.Children =
            [
                new Div { Class = "size-2 rounded-[2px] bg-foreground" },
                new UIText(labels.Stop),
                new UIText($"{done}/{BatchSize}") { Class = "font-mono text-xs text-secondary" },
            ];
        }
        var controls = new Div
        {
            Class = "flex w-full flex-col gap-1",
            Style = "padding:4px 6px 6px 8px;",
        };
        if (narrow)
        {
            controls.Children.Add(new Div
            {
                Class = stackButton ? "flex w-full flex-col items-center gap-1" : "flex w-full items-center gap-1.5",
                Children = [models, generate],
            });
            controls.Children.Add(aspects);
        }
        else
        {
            var chips = new Div { Class = "flex items-center gap-1", Children = [models, aspects] };
            controls.Class = _filmWidth < 487 + extraWidth
                ? "flex w-full flex-col items-start gap-1.5" : "flex w-full items-center gap-1";
            controls.Children.Add(chips);
            controls.Children.Add(generate);
        }
        controls.Attributes["data-slot"] = "arc-image-generation-controls";
        var editor = new Div
        {
            Class = "relative flex w-full flex-col rounded-[12px] bg-surface-muted focus-within:ring-1 focus-within:ring-border-strong",
            Children =
            [
                prompt, controls,
                new Div { Class = "pointer-events-none absolute inset-0 rounded-[12px] border border-border-subtle" },
            ],
        };
        var announcer = new Div
        {
            Ref = _announcerRef, Class = "sr-only", Role = Role.Status, Children = [new UIText(_lastAnnouncement)],
        };
        announcer.Attributes["aria-live"] = "polite";
        var root = new Div
        {
            Ref = _rootRef,
            Children =
            [
                new DrawingSurface
                {
                    Class = "absolute inset-x-2 top-0 h-px pointer-events-none",
                    OnContentBoxChanged = (box, _) => MeasureFilmstrip(box.Width),
                },
                FilmFrame(tile, false), row, editor, announcer,
            ],
        };
        root.Attributes["data-generating"] = _isGenerating ? "true" : "false";
        root.Attributes["data-layout"] = "filmstrip";
        return ArcSpecialAiParts.Style(root, "arc-image-generation",
            "relative flex w-full max-w-[600px] flex-col gap-2 rounded-[20px] border border-border bg-surface p-2 text-foreground", Class, Rest);
    }
}
