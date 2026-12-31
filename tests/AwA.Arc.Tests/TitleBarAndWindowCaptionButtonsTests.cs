using System;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed partial class TitleBarAndWindowCaptionButtonsTests
{
    [Theory]
    [InlineData(WindowCaptionStyle.Windows, "windows")]
    [InlineData(WindowCaptionStyle.MacOS, "macos")]
    public void TitleBar_Defaults_EmitWindowRegionsAndNormalState_InBothStyles(
        WindowCaptionStyle style,
        string expectedStyleAttr)
    {
        using var host = new ArcTestHost(width: 720f, height: 120f);
        host.Mount(new TitleBar
        {
            Title = "AwA Arc",
            Subtitle = "workspace",
            CaptionStyle = style,
        });

        var titleBar = host.FindBySlot("arc-title-bar");
        Assert.NotNull(titleBar);
        Assert.Equal("caption", titleBar!.GetAttribute("data-window-region"));
        Assert.Equal("normal", titleBar.GetAttribute("data-window-state"));
        Assert.Equal("false", titleBar.GetAttribute("data-compact"));

        var captions = host.FindBySlot("arc-window-caption-buttons");
        Assert.NotNull(captions);
        Assert.Equal(expectedStyleAttr, captions!.GetAttribute("data-caption-style"));

        var minBtn = host.FindBySlot("arc-caption-minimize");
        var maxBtn = host.FindBySlot("arc-caption-maximize");
        var closeBtn = host.FindBySlot("arc-caption-close");
        Assert.NotNull(minBtn);
        Assert.NotNull(maxBtn);
        Assert.NotNull(closeBtn);

        Assert.Equal("minimize", minBtn!.GetAttribute("data-window-region"));
        Assert.Equal("maximize", maxBtn!.GetAttribute("data-window-region"));
        Assert.Equal("close", closeBtn!.GetAttribute("data-window-region"));
        Assert.Equal("Maximize window", maxBtn.GetAttribute("aria-label"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Theory]
    [InlineData(WindowCaptionStyle.Windows)]
    [InlineData(WindowCaptionStyle.MacOS)]
    public void TitleBar_DisablingWindowRegionFlags_OmitsExpectedAttributes(WindowCaptionStyle style)
    {
        using var host = new ArcTestHost(width: 720f, height: 120f);
        var enableTitleRegion = new State<bool>(false);
        var enableButtonsRegion = new State<bool>(true);

        host.Mount(new DynamicTitleBarHost(
            style,
            enableTitleRegion,
            enableButtonsRegion,
            new State<bool>(false)));

        // Title bar region off, caption button regions still on.
        var titleBar = host.FindBySlot("arc-title-bar");
        Assert.NotNull(titleBar);
        Assert.Null(titleBar!.GetAttribute("data-window-region"));
        Assert.Equal("minimize", host.FindBySlot("arc-caption-minimize")!.GetAttribute("data-window-region"));
        Assert.Equal("maximize", host.FindBySlot("arc-caption-maximize")!.GetAttribute("data-window-region"));
        Assert.Equal("close", host.FindBySlot("arc-caption-close")!.GetAttribute("data-window-region"));

        // Title bar region on, caption button regions off.
        enableTitleRegion.Value = true;
        enableButtonsRegion.Value = false;
        host.Frame();

        titleBar = host.FindBySlot("arc-title-bar");
        Assert.Equal("caption", titleBar!.GetAttribute("data-window-region"));
        Assert.Null(host.FindBySlot("arc-caption-minimize")!.GetAttribute("data-window-region"));
        Assert.Null(host.FindBySlot("arc-caption-maximize")!.GetAttribute("data-window-region"));
        Assert.Null(host.FindBySlot("arc-caption-close")!.GetAttribute("data-window-region"));

        // Both off.
        enableTitleRegion.Value = false;
        enableButtonsRegion.Value = false;
        host.Frame();

        Assert.Null(host.FindBySlot("arc-title-bar")!.GetAttribute("data-window-region"));
        Assert.Null(host.FindBySlot("arc-caption-minimize")!.GetAttribute("data-window-region"));
        Assert.Null(host.FindBySlot("arc-caption-maximize")!.GetAttribute("data-window-region"));
        Assert.Null(host.FindBySlot("arc-caption-close")!.GetAttribute("data-window-region"));
    }

    [Theory]
    [InlineData(WindowCaptionStyle.Windows)]
    [InlineData(WindowCaptionStyle.MacOS)]
    public void WindowCaptionButtons_EnableWindowRegion_EmitsOrOmitsRegionAttributes(WindowCaptionStyle style)
    {
        using var host = new ArcTestHost(width: 320f, height: 80f);
        var enableRegion = new State<bool>(true);

        host.Mount(new DynamicCaptionButtonsHost(style, enableRegion));

        Assert.Equal("minimize", host.FindBySlot("arc-caption-minimize")!.GetAttribute("data-window-region"));
        Assert.Equal("maximize", host.FindBySlot("arc-caption-maximize")!.GetAttribute("data-window-region"));
        Assert.Equal("close", host.FindBySlot("arc-caption-close")!.GetAttribute("data-window-region"));

        enableRegion.Value = false;
        host.Frame();

        Assert.Null(host.FindBySlot("arc-caption-minimize")!.GetAttribute("data-window-region"));
        Assert.Null(host.FindBySlot("arc-caption-maximize")!.GetAttribute("data-window-region"));
        Assert.Null(host.FindBySlot("arc-caption-close")!.GetAttribute("data-window-region"));
    }

    [Fact]
    public void TitleBar_ForwardsCanMinimizeCanMaximizeCanClose_ToWindowCaptionButtons()
    {
        using (var host = new ArcTestHost(width: 720f, height: 120f))
        {
            host.Mount(new TitleBar
            {
                Title = "Dialog Window",
                CanMinimize = false,
                CanMaximize = false,
                CanClose = true,
            });

            Assert.Null(host.FindBySlot("arc-caption-minimize"));
            Assert.Null(host.FindBySlot("arc-caption-maximize"));
            Assert.NotNull(host.FindBySlot("arc-caption-close"));
        }

        using (var host = new ArcTestHost(width: 720f, height: 120f))
        {
            host.Mount(new TitleBar
            {
                Title = "Mac Sheet",
                CaptionStyle = WindowCaptionStyle.MacOS,
                CanMinimize = true,
                CanMaximize = false,
                CanClose = false,
            });

            Assert.NotNull(host.FindBySlot("arc-caption-minimize"));
            Assert.Null(host.FindBySlot("arc-caption-maximize"));
            Assert.Null(host.FindBySlot("arc-caption-close"));
        }

        using (var host = new ArcTestHost(width: 720f, height: 120f))
        {
            host.Mount(new TitleBar
            {
                Title = "No Captions",
                ShowCaptionButtons = false,
            });

            Assert.Null(host.FindBySlot("arc-window-caption-buttons"));
            Assert.Null(host.FindBySlot("arc-caption-minimize"));
            Assert.Null(host.FindBySlot("arc-caption-maximize"));
            Assert.Null(host.FindBySlot("arc-caption-close"));
        }
    }

    [Fact]
    public void TitleBar_UseHostWindowActions_FallbackAndExplicitOverridePrecedence()
    {
        // Unit verification of callback resolution precedence.
        Action explicitCallback = () => { };
        Action hostFallback = () => { };

        Assert.Same(explicitCallback, TitleBar.ResolveCaptionAction(explicitCallback, useHostWindowActions: true, hostFallback));
        Assert.Same(explicitCallback, TitleBar.ResolveCaptionAction(explicitCallback, useHostWindowActions: false, hostFallback));
        Assert.Same(hostFallback, TitleBar.ResolveCaptionAction(null, useHostWindowActions: true, hostFallback));
        Assert.Null(TitleBar.ResolveCaptionAction(null, useHostWindowActions: false, hostFallback));

        // Headless (HostWindow == null): clicking with UseHostWindowActions = true or false is safe.
        using (var host = new ArcTestHost(width: 720f, height: 120f))
        {
            host.Mount(new TitleBar
            {
                Title = "Headless Fallback",
                UseHostWindowActions = true,
            });

            host.Click(host.FindBySlot("arc-caption-minimize")!);
            host.Click(host.FindBySlot("arc-caption-maximize")!);
            host.Click(host.FindBySlot("arc-caption-close")!);
            Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
        }

        using (var host = new ArcTestHost(width: 720f, height: 120f))
        {
            host.Mount(new TitleBar
            {
                Title = "No Host Fallback",
                UseHostWindowActions = false,
            });

            host.Click(host.FindBySlot("arc-caption-minimize")!);
            host.Click(host.FindBySlot("arc-caption-maximize")!);
            host.Click(host.FindBySlot("arc-caption-close")!);
            Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
        }

        // Explicit callbacks always take precedence when UseHostWindowActions = true.
        using (var host = new ArcTestHost(width: 720f, height: 120f))
        {
            int minCount = 0;
            int maxCount = 0;
            int closeCount = 0;

            host.Mount(new TitleBar
            {
                Title = "Explicit Overrides",
                UseHostWindowActions = true,
                OnMinimize = () => minCount++,
                OnMaximizeRestore = () => maxCount++,
                OnClose = () => closeCount++,
            });

            host.Click(host.FindBySlot("arc-caption-minimize")!);
            host.Click(host.FindBySlot("arc-caption-maximize")!);
            host.Click(host.FindBySlot("arc-caption-close")!);

            Assert.Equal(1, minCount);
            Assert.Equal(1, maxCount);
            Assert.Equal(1, closeCount);
        }

        // Partial override: explicit OnClose still runs while unspecified actions safely fall back.
        using (var host = new ArcTestHost(width: 720f, height: 120f))
        {
            int closeCount = 0;

            host.Mount(new TitleBar
            {
                Title = "Partial Override",
                UseHostWindowActions = true,
                OnClose = () => closeCount++,
            });

            host.Click(host.FindBySlot("arc-caption-minimize")!);
            host.Click(host.FindBySlot("arc-caption-maximize")!);
            host.Click(host.FindBySlot("arc-caption-close")!);

            Assert.Equal(1, closeCount);
        }
    }

    [Fact]
    public void TitleBar_IsMaximizedAndHostWindowStateSync_UpdateDataWindowStateAndRestoreIcon()
    {
        using var host = new ArcTestHost(width: 720f, height: 120f);
        var isMaximizedProp = new State<bool>(false);
        TitleBar? captured = null;

        host.Mount(new DynamicTitleBarHost(
            WindowCaptionStyle.Windows,
            new State<bool>(true),
            new State<bool>(true),
            isMaximizedProp,
            tb => captured ??= tb));

        Assert.NotNull(captured);

        // Initial normal state.
        var titleBar = host.FindBySlot("arc-title-bar");
        var maxBtn = host.FindBySlot("arc-caption-maximize");
        Assert.Equal("normal", titleBar!.GetAttribute("data-window-state"));
        Assert.Equal("Maximize window", maxBtn!.GetAttribute("aria-label"));
        Assert.Equal("maximize", maxBtn.GetAttribute("data-window-region"));

        using var normalBmp = host.RenderBitmap(Color.White);
        Assert.True(ArcTestHost.CountNonColorPixels(normalBmp, Color.White) > 200);

        // HostWindow maximizes -> syncs into _hostIsMaximized and updates UI automatically.
        captured!.SyncHostWindowMaximized(true);
        host.Frame();

        Assert.Equal("maximized", host.FindBySlot("arc-title-bar")!.GetAttribute("data-window-state"));
        Assert.Equal("Restore window", host.FindBySlot("arc-caption-maximize")!.GetAttribute("aria-label"));
        Assert.Equal("maximize", host.FindBySlot("arc-caption-maximize")!.GetAttribute("data-window-region"));

        using var maximizedBmp = host.RenderBitmap(Color.White);
        Assert.True(ArcTestHost.CountDifferentPixels(normalBmp, maximizedBmp) > 0);

        // HostWindow restores -> returns to normal.
        captured.SyncHostWindowMaximized(false);
        host.Frame();

        Assert.Equal("normal", host.FindBySlot("arc-title-bar")!.GetAttribute("data-window-state"));
        Assert.Equal("Maximize window", host.FindBySlot("arc-caption-maximize")!.GetAttribute("aria-label"));

        // Explicit IsMaximized = true keeps maximized state even when host state is normal.
        isMaximizedProp.Value = true;
        host.Frame();

        Assert.Equal("maximized", host.FindBySlot("arc-title-bar")!.GetAttribute("data-window-state"));
        Assert.Equal("Restore window", host.FindBySlot("arc-caption-maximize")!.GetAttribute("aria-label"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void ArcWindow_ForwardsCaptionCapabilitiesAndWindowRegionFlags_ToTitleBar()
    {
        using var host = new ArcTestHost(width: 720f, height: 420f);
        host.Mount(new ArcWindow
        {
            Title = "Settings",
            CanMinimize = false,
            CanMaximize = false,
            CanClose = true,
            EnableWindowRegion = false,
            EnableCaptionButtonsWindowRegion = false,
            Children = [new UIText("Preferences")],
        });

        var titleBar = host.FindBySlot("arc-title-bar");
        Assert.NotNull(titleBar);
        Assert.Null(titleBar!.GetAttribute("data-window-region"));
        Assert.Equal("normal", titleBar.GetAttribute("data-window-state"));

        Assert.Null(host.FindBySlot("arc-caption-minimize"));
        Assert.Null(host.FindBySlot("arc-caption-maximize"));

        var closeBtn = host.FindBySlot("arc-caption-close");
        Assert.NotNull(closeBtn);
        Assert.Null(closeBtn!.GetAttribute("data-window-region"));

        host.Click(closeBtn);
        Assert.Null(host.FindBySlot("arc-window"));
    }

    private sealed partial class DynamicTitleBarHost(
        WindowCaptionStyle captionStyle,
        State<bool> enableWindowRegion,
        State<bool> enableCaptionButtonsWindowRegion,
        State<bool> isMaximized,
        Action<TitleBar>? onCreated = null) : Component
    {
        protected override Node Build()
        {
            var bar = new TitleBar
            {
                Title = "Dynamic TitleBar",
                CaptionStyle = captionStyle,
                EnableWindowRegion = enableWindowRegion.Value,
                EnableCaptionButtonsWindowRegion = enableCaptionButtonsWindowRegion.Value,
                IsMaximized = isMaximized.Value,
            };
            onCreated?.Invoke(bar);
            return bar;
        }
    }

    private sealed partial class DynamicCaptionButtonsHost(
        WindowCaptionStyle styleMode,
        State<bool> enableWindowRegion) : Component
    {
        protected override Node Build() => new WindowCaptionButtons
        {
            StyleMode = styleMode,
            EnableWindowRegion = enableWindowRegion.Value,
        };
    }
}
