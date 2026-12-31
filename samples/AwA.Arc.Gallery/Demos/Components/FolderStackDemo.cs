using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class FolderStackDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-galleries",
            "FolderStack",
            new SpecialDemoItem(
                "FolderStack",
                "Tactile folder pocket with 3D-hinged frosted glass flap, staggered arc fan-out springs, hover lift & neighbor nudge, and blurred fly-out preview.",
                static () => new FolderStackShowcase()));
    }
}

/// <summary>
/// Faithful 1:1 recreation of official ArcGallery <c>Demos/Galleries/FolderStack/Preview.axaml</c>
/// and <c>Preview.axaml.cs</c>: seven Moodboard photos peeking over the frosted glass flap, interactive
/// hover/click/keyboard fan-out and fly-out preview, live status text, and an "Open folder" / "Close folder"
/// Ghost button.
/// </summary>
public sealed partial class FolderStackShowcase : Component
{
    private const string DefaultStatus = "Hover or click the folder to fan its photos. Click any card to preview.";

    private static readonly IReadOnlyList<FolderStackItem> s_moodboardFiles =
    [
        new FolderStackItem { Id = "lounge-chair", Title = "lounge-chair.jpg", Alt = "Oak lounge chair", SceneIndex = 0, AccentColor = Hex(0xC96A4B) },
        new FolderStackItem { Id = "ceramic-lamp", Title = "ceramic-lamp.jpg", Alt = "Ceramic lamp", SceneIndex = 1, AccentColor = Hex(0x2E4A7D) },
        new FolderStackItem { Id = "terracotta-waves", Title = "terracotta-waves.jpg", Alt = "Terracotta waves", SceneIndex = 8, AccentColor = Hex(0xD49B3E) },
        new FolderStackItem { Id = "linen-throw", Title = "linen-throw.jpg", Alt = "Linen throws", SceneIndex = 3, AccentColor = Hex(0xB89F8D) },
        new FolderStackItem { Id = "stoneware-cups", Title = "stoneware-cups.jpg", Alt = "Stoneware cups", SceneIndex = 5, AccentColor = Hex(0x3D7A68) },
        new FolderStackItem { Id = "bedroom", Title = "bedroom.jpg", Alt = "Oak headboard bedroom", SceneIndex = 6, AccentColor = Hex(0x5C8AA6) },
        new FolderStackItem { Id = "sunroom", Title = "sunroom.jpg", Alt = "Sunroom dining table", SceneIndex = 7, AccentColor = Hex(0x7A4978) },
    ];

    private readonly State<bool> _isOpen = new(false);
    private readonly State<FolderStackItem?> _selected = new((FolderStackItem?)null);
    private readonly State<string> _status = new(DefaultStatus);

    protected override Node Build()
    {
        bool open = _isOpen.Value;
        var selected = _selected.Value;

        var statusText = new UIText(_status.Value)
        {
            Class = "min-w-0 flex-1 text-xs text-muted",
        };
        statusText.Attributes["data-slot"] = "folder-stack-demo-status";

        var toggleButton = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            OnClick = _ =>
            {
                bool next = !_isOpen.Peek();
                _isOpen.Value = next;
                if (!next)
                {
                    _selected.Value = null;
                    _status.Value = DefaultStatus;
                }
                else
                {
                    _status.Value = "Click any fanned card to preview, or use Left/Right arrows.";
                }
            },
            Children = [new UIText(open ? "Close folder" : "Open folder")],
        };

        var footer = new Div
        {
            Class = "flex w-full items-center justify-between gap-3",
            Children = [statusText, toggleButton],
        };

        var folder = new FolderStack
        {
            Key = "folder-stack-preview",
            Label = "Moodboard",
            StageHeight = 400f,
            StageBackground = ArcThemeManager.Tokens.Surface,
            MaxVisible = 5,
            OpenOnHover = true,
            Items = s_moodboardFiles,
            IsOpen = open,
            SelectedItem = selected,
            OnOpenChange = isOpen =>
            {
                _isOpen.Value = isOpen;
                if (!isOpen)
                {
                    _selected.Value = null;
                    _status.Value = DefaultStatus;
                }
                else if (_selected.Peek() is null)
                {
                    _status.Value = "Click any fanned card to preview, or use Left/Right arrows.";
                }
            },
            OnSelectionChanged = (_, newItem) =>
            {
                _selected.Value = newItem;
                if (newItem is { } item)
                {
                    _status.Value = $"Previewing {item.Title} — click outside or press Escape to return.";
                }
                else if (_isOpen.Peek())
                {
                    _status.Value = "Click any fanned card to preview, or use Left/Right arrows.";
                }
                else
                {
                    _status.Value = DefaultStatus;
                }
            },
        };

        return new Div
        {
            Class = "flex w-full justify-center rounded-panel border border-border-subtle bg-surface px-4 py-4",
            Children =
            [
                new Div
                {
                    Style = "max-width: 520px;",
                    Class = "flex w-full flex-col gap-3",
                    Children = [folder, footer],
                },
            ],
        };
    }

    private static Color Hex(uint rgb) =>
        new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
}
