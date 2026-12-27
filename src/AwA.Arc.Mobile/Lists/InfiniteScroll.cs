using System;
using System.Threading.Tasks;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Mobile infinite-scroll list container with loading indicator, sentinel/load-more touch button,
/// retry-on-error footer, and end-of-list state.
/// </summary>
public sealed partial class InfiniteScroll : Component
{
    private readonly ControllableState<bool> _loading = new();

    public bool? IsLoading { get; set; }
    public bool DefaultIsLoading { get; set; }
    public Action<bool>? IsLoadingChanged { get; set; }
    public bool HasMore { get; set; } = true;
    public bool HasError { get; set; }
    public string LoadingText { get; set; } = "Loading more…";
    public string EndText { get; set; } = "No more items";
    public string LoadMoreText { get; set; } = "Load more";
    public string ErrorText { get; set; } = "Failed to load. Tap to retry.";
    public Action? OnLoadMore { get; set; }
    public Func<Task>? OnLoadMoreAsync { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Starts loading the next page when enabled, idle, and <see cref="HasMore"/> is true.</summary>
    public bool TryLoadMore()
    {
        if (Disabled || !HasMore || (IsLoading ?? _loading.Value))
        {
            return false;
        }

        _loading.Set(true);
        Haptics.Trigger(HapticKind.Light);
        OnLoadMore?.Invoke();
        if (OnLoadMoreAsync is { } asyncLoader)
        {
            _ = RunAsyncLoad(asyncLoader);
        }
        return true;
    }

    private async Task RunAsyncLoad(Func<Task> loader)
    {
        try
        {
            await loader().ConfigureAwait(false);
        }
        finally
        {
            if (IsMounted && IsLoading is null)
            {
                _loading.Set(false);
            }
        }
    }

    protected override Node Build()
    {
        bool loading = _loading.Sync(IsLoading, DefaultIsLoading, IsLoadingChanged);
        bool hasMore = HasMore;
        bool hasError = !loading && HasError;

        string state = loading
            ? "loading"
            : hasError
                ? "error"
                : hasMore
                    ? "idle"
                    : "finished";

        var itemsContainer = new Div
        {
            Class = "flex flex-col",
            Children = Children ?? new NodeList(),
        };
        itemsContainer.Attributes["data-slot"] = "arc-mobile-infinite-scroll-content";

        string loadingText = string.Equals(LoadingText, "Loading more…", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.InfiniteScroll.Loading", "Loading more…")
            : LoadingText;
        string endText = string.Equals(EndText, "No more items", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.InfiniteScroll.End", "No more items")
            : EndText;
        string loadMoreText = string.Equals(LoadMoreText, "Load more", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.InfiniteScroll.LoadMore", "Load more")
            : LoadMoreText;
        string errorText = string.Equals(ErrorText, "Failed to load. Tap to retry.", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.InfiniteScroll.Error", "Failed to load. Tap to retry.")
            : ErrorText;

        Node footer;
        if (loading)
        {
            var loadingRow = new Div
            {
                Class = "flex min-h-[44px] items-center justify-center gap-2 px-4 py-3 text-xs font-medium text-secondary",
                Children =
                [
                    new ArcSpinner { Class = "size-4 shrink-0 text-accent pointer-events-none" },
                    new UIText(loadingText),
                ],
            };
            loadingRow.Attributes["data-slot"] = "arc-mobile-infinite-scroll-footer";
            loadingRow.Attributes["role"] = "status";
            loadingRow.Attributes["aria-live"] = "polite";
            footer = loadingRow;
        }
        else if (hasError)
        {
            var retryBtn = new UIButton
            {
                Disabled = Disabled,
                Class = "arc-mobile-press flex w-full min-h-[44px] items-center justify-center gap-2 border-0 bg-transparent px-4 py-3 text-xs font-semibold text-danger cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45",
                Children =
                [
                    MobileParts.Glyph(ArcIcons.RefreshCw, "size-4 shrink-0 pointer-events-none"),
                    new UIText(errorText),
                ],
                OnClick = e =>
                {
                    if (!Disabled) TryLoadMore();
                },
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-mobile-infinite-scroll-footer";
            MobileParts.TouchTarget(retryBtn);
            footer = retryBtn;
        }
        else if (hasMore)
        {
            var loadBtn = new UIButton
            {
                Disabled = Disabled,
                Class = "arc-mobile-press flex w-full min-h-[44px] items-center justify-center gap-2 border-0 bg-transparent px-4 py-3 text-sm font-medium text-accent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45",
                Children = [new UIText(loadMoreText)],
                OnClick = e =>
                {
                    if (!Disabled) TryLoadMore();
                },
            };
            loadBtn.Attributes["type"] = "button";
            loadBtn.Attributes["data-slot"] = "arc-mobile-infinite-scroll-sentinel";
            MobileParts.TouchTarget(loadBtn);
            footer = loadBtn;
        }
        else
        {
            var endRow = new Div
            {
                Class = "flex min-h-[44px] items-center justify-center px-4 py-3 text-xs text-muted",
                Children = [new UIText(endText)],
            };
            endRow.Attributes["data-slot"] = "arc-mobile-infinite-scroll-footer";
            footer = endRow;
        }

        var root = new Div
        {
            Children = [itemsContainer, footer],
        };
        root.Attributes["data-state"] = state;
        root.Attributes["data-has-more"] = hasMore ? "true" : "false";

        return MobileParts.Style(
            root,
            "arc-mobile-infinite-scroll",
            "flex w-full flex-col overflow-y-auto",
            Class,
            Rest);
    }
}
