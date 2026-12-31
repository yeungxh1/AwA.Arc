using System;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class ProviderKeys
{
    private bool _example;
    private bool _touch;
    private bool _tight;
    private readonly Ref<Element> _headerAdd = new();

    /// <summary>Five offline providers with fictitious demo values, a sample action and simulated connection checks.</summary>
    public static ProviderKeys CreateExample() => new()
    {
        _example = true,
        Title = "Provider keys",
        Description = "Demo keys only",
        Footer = null,
        Providers =
        [
            new("anthropic", "Anthropic", "sk-ant-"),
            new("openai", "OpenAI", "sk-proj-"),
            new("google", "Google AI", "AIza"),
            new("mistral", "Mistral", ""),
            new("xai", "xAI", "xai-"),
        ],
        Keys =
        [
            new("anthropic", ProviderKeyStatus.Connected, "sk-ant-api03-demo-only-offline-not-valid-4f2a", LastUsed: "Used 2 min ago"),
            new("openai", ProviderKeyStatus.Connected, "sk-proj-demo-only-9c1e", LastUsed: "Used 14 min ago"),
            new("google", ProviderKeyStatus.Connected, "AIza-demo-only-Qk7w", LastUsed: "Used yesterday"),
            new("mistral", ProviderKeyStatus.Invalid, "mistral-demo-only-h7Qd", LastUsed: "Rejected 3 days ago",
                Error: "401 Unauthorized, the key was revoked"),
        ],
        Simulation = new ProviderKeysSimulation { Delay = TimeSpan.FromMilliseconds(850) },
        ConnectedHold = TimeSpan.FromMilliseconds(900),
    };

    private static string ConsoleName(RowState row) => row.Provider.Id switch
    {
        "anthropic" => "console.anthropic.com",
        "openai" => "platform.openai.com",
        "google" => "aistudio.google.com",
        "mistral" => "console.mistral.ai",
        "xai" => "console.x.ai",
        _ => row.Provider.Name,
    };

    private static string ExampleHint(RowState row) => row.FormMode == ProviderKeySaveMode.Rotate && row.Key is { } key
        ? $"Replaces {ProviderKey.Mask(key, row.Provider)} once the new key connects"
        : "Create one at " + ConsoleName(row);

    private static string ExamplePlaceholder(RowState row) => row.Provider.Id == "anthropic"
        ? "sk-ant-api03-…" : row.Provider.KeyPrefix + "…";

    private RowState? NextUnset() => _rows.Find(r => r.Key is null && r.PendingRemoval is null);

    private void RefreshAddButton()
    {
        if (!_example || _headerAdd.Current is not { } add) return;
        var target = NextUnset();
        bool disabled = _isLoading || target is null;
        add.SetStyleOverride("opacity", disabled ? "0.55" : "1");
        add.SetStyleOverride("pointer-events", disabled ? "none" : "auto");
        add.SetAttributeOverride("aria-disabled", disabled ? "true" : "false");
        add.SetAttributeOverride("aria-expanded", target is { FormPhase: not ProviderKeysFormPhase.Closed } ? "true" : "false");
    }

    private Div BuildExampleHeader()
    {
        var add = new UIButton
        {
            Ref = _headerAdd,
            Class = ExampleAddClass,
            OnClick = _ =>
            {
                if (NextUnset() is { } row) OpenForm(row, ProviderKeySaveMode.Add, _headerAdd);
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Plus, "size-4 shrink-0 pointer-events-none"),
                new UIText(EffectiveLabels.AddKey),
            ],
        };
        add.Attributes["data-slot"] = "arc-provider-keys-add-first";
        return new Div
        {
            Ref = _headerRef,
            Class = _touch ? "flex h-[79px] items-center gap-2 border-b border-border-subtle px-5"
                : "flex h-[71px] items-center gap-2 border-b border-border-subtle px-5",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col",
                    Children =
                    [
                        new UIText(_title ?? "") { Ref = _titleTextRef, Class = "text-sm font-medium leading-5" },
                        new UIText(_description ?? "") { Ref = _descTextRef, Class = "text-xs leading-4 text-secondary" },
                    ],
                },
                add,
            ],
        };
    }

    private string ExampleAddClass => (_touch ? "h-11 " : "h-8 ") +
        "inline-flex shrink-0 items-center justify-center gap-2 rounded-[12px] border border-border-subtle px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted cursor-pointer";

    private Div BuildStackedExampleRow(RowState row, DrawingSurface info, Node status, Div actions)
    {
        var meta = new DrawingSurface(row.PaintMeta!)
        {
            Ref = row.MetaSurfaceRef,
            Class = _touch ? "h-10 min-w-0 flex-1 pointer-events-none" : "h-9 min-w-0 flex-1 pointer-events-none",
            Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? MathF.Max(0, ctx.AvailableWidth) : 80f, _touch ? 40 : 36),
        };
        meta.Attributes["data-slot"] = "arc-provider-keys-meta";
        return new Div
        {
            Class = "relative flex flex-col gap-1",
            Children =
            [
                new Div { Class = "flex h-[42px] items-center", Children = [info] },
                status,
                new Div
                {
                    Class = "ml-8 flex items-center gap-3",
                    Children = [meta, actions],
                },
            ],
        };
    }

    private void UseSample(RowState row)
    {
        if (row.FormPhase != ProviderKeysFormPhase.Editing || _testKey is not null || EffectiveSimulation is null) return;
        // An intentionally non-secret dummy. Never pass example values to a caller-supplied checker.
        string suffix = row.Key?.DisplayLast4 == "FmFw" ? "vX2p" : "FmFw";
        string value = row.Provider.KeyPrefix + "demo-only-offline-" + suffix;
        HandleDraftInput(row, value);
        row.EditorRevision.Value = row.EditorRevision.Peek() + 1;
    }

    private Node BuildExampleForm(RowState row, Node keyInput, UIButton cancel, UIButton save, DrawingSurface helper)
    {
        var sample = new UIButton
        {
            Ref = row.SampleRef,
            Class = "h-8 shrink-0 rounded-[12px] px-2 text-xs text-secondary underline hover:bg-surface-muted cursor-pointer",
            OnClick = _ => UseSample(row),
            Children = [new UIText("Use sample key")],
        };
        sample.Attributes["data-slot"] = "arc-provider-keys-sample";
        cancel.Class = "inline-flex h-8 items-center justify-center rounded-[6px] px-2.5 text-[13px] font-medium text-secondary hover:bg-surface cursor-pointer";
        save.Class = "inline-flex h-8 w-[118px] items-center justify-center rounded-[6px] bg-accent text-[13px] font-medium text-accent-foreground cursor-pointer";
        helper.Class = _isNarrow ? "h-[22px] w-full pointer-events-none" : "h-[22px] min-w-0 flex-1 pointer-events-none";
        if (_isNarrow)
        {
            string height = _touch ? "h-11 " : "h-8 ";
            sample.Class = height + "inline-flex min-w-0 max-w-[98px] flex-1 items-center justify-center rounded-[12px] px-1 text-xs text-secondary underline hover:bg-surface cursor-pointer";
            sample.Children = [new UIText("Use sample key") { Class = "min-w-0 truncate" }];
            cancel.Class = height + "inline-flex w-[52px] shrink-0 items-center justify-center rounded-[6px] px-1 text-[13px] font-medium text-secondary hover:bg-surface cursor-pointer";
            save.Class = height + (_tight ? "w-[74px] " : "w-[88px] ") +
                "inline-flex shrink-0 items-center justify-center rounded-[6px] bg-accent text-[13px] font-medium text-accent-foreground cursor-pointer";
            return new Div
            {
                Class = "flex flex-col gap-1.5 rounded-[16px] bg-surface-muted p-[10px]",
                Children =
                [
                    keyInput,
                    helper,
                    new Div
                    {
                        Class = "flex items-center justify-between gap-1",
                        Children = [sample, cancel, save],
                    },
                ],
            };
        }
        var controls = new Div
        {
            Class = "flex shrink-0 items-center justify-end gap-2",
            Children = [cancel, save],
        };
        return new Div
        {
            Class = "flex flex-col gap-2 rounded-[16px] bg-surface-muted p-[10px]",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children = [keyInput, controls],
                },
                new Div
                {
                    Class = "flex h-8 items-center gap-1 pl-1",
                    Children = [helper, sample],
                },
            ],
        };
    }

    private sealed partial class KeyEditor : Component
    {
        public required RowState Row { get; init; }
        public required Func<AwAUI.UI.Input> CreateField { get; init; }

        protected override Node Build()
        {
            _ = Row.EditorRevision.Value;
            return CreateField();
        }
    }
}
