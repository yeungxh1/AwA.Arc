using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class CrmContactsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("en-US")]
    [InlineData("en-us")]
    [InlineData("invalid!locale")]
    public void Amounts_UseDefaultGroupingEvenWithoutNamedCultures(string? locale)
    {
        Assert.Equal("-$12,345", CrmFormatting.FormatMoney(-12345m, "USD", locale));
    }

    [Fact]
    public void Amounts_RespectAnAvailableLocale()
    {
        var culture = ArcCulture.Get("de-DE");
        Assert.Equal("€" + 12345m.ToString("N0", culture), CrmFormatting.FormatMoney(12345m, "EUR", "de-DE"));
    }

    [Theory]
    [InlineData(1440f, 900f, false)]
    [InlineData(1440f, 900f, true)]
    [InlineData(960f, 800f, false)]
    [InlineData(960f, 800f, true)]
    [InlineData(560f, 800f, false)]
    [InlineData(560f, 800f, true)]
    public void HeadlessRender_WideMediumCompact_LightAndDark_ZeroAW1005(float width, float height, bool dark)
    {
        using var host = new BlocksAndMobileHost(width: width, height: height);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        if (dark)
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        }

        CrmContacts? screen = null;
        host.Mount(new CrmContacts
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        Assert.NotNull(host.FindBySlot("arc-screen-crm-contacts"));
        Assert.Equal(1, screen!.BuildCount);

        var clear = dark ? Color.FromRgba(12, 12, 14, 255) : Color.White;
        using var bmp = host.RenderBitmap(clear);
        int painted = BlocksAndMobileHost.CountNonColorPixels(bmp, clear);
        Assert.True(painted > 1500, $"Expected meaningful rendered content at {width}x{height} (dark={dark}), got {painted} pixels.");

        // Responsive breakpoint checks:
        var sidebar = host.FindBySlot("arc-crm-sidebar");
        var recordPanel = host.FindBySlot("arc-crm-record-panel");
        var menuBtn = host.FindBySlot("arc-crm-menu-btn");
        Assert.NotNull(sidebar);
        Assert.NotNull(recordPanel);
        Assert.NotNull(menuBtn);

        if (width >= 1080f)
        {
            Assert.True(GetRect(recordPanel!).Width >= 280f, "Docked record panel should be visible at >= 1080px.");
            Assert.True(GetRect(sidebar!).Width >= 200f, "Docked sidebar should be visible at >= 900px.");
        }
        else if (width >= 900f)
        {
            Assert.True(GetRect(sidebar!).Width >= 200f, "Docked sidebar should be visible at 960px.");
            Assert.True(GetRect(recordPanel!).Width <= 1f, "Docked record panel should hide below 1080px.");
            // Opening record sheet on medium viewport
            var openBtn = host.FindBySlot("arc-crm-open-record-btn");
            Assert.NotNull(openBtn);
            host.Click(openBtn!);
            Assert.True(screen.RecordSheetOpen);
            var sheet = host.FindBySlot("arc-crm-record-sheet");
            Assert.NotNull(sheet);
            Assert.True(GetRect(sheet!).Width > 200f);
        }
        else
        {
            Assert.True(GetRect(sidebar!).Width <= 1f, "Docked sidebar should hide below 900px.");
            Assert.True(GetRect(menuBtn!).Width >= 20f, "Menu button should be visible below 900px.");
            // Compact two-line mobile row visible below 600px
            var compactRows = host.FindAllBySlot("arc-crm-row-compact");
            Assert.NotEmpty(compactRows);
            Assert.True(GetRect(compactRows[0]).Height >= 40f);
            // Open sidebar sheet behind menu button
            host.Click(menuBtn!);
            Assert.True(screen.NarrowSidebarOpen);
            Assert.NotNull(host.FindBySlot("arc-crm-sidebar-overlay"));
        }

        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void SavedViews_StatusOwnerFilters_ColumnSortAndResize_WorkCleanly()
    {
        using var host = new BlocksAndMobileHost(width: 1440f, height: 900f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        CrmContacts? screen = null;
        host.Mount(new CrmContacts
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
        });

        Assert.NotNull(screen);
        Assert.Equal("all", screen!.ActiveView);
        Assert.Equal(12, screen.GetFilteredContacts().Count);

        // Saved view: My contacts
        var mineTab = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-view-trigger", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-tab-value"), "mine", StringComparison.Ordinal)).Single();
        host.Click(mineTab);
        AdvanceFrames(host, 40);
        Assert.Equal("mine", screen.ActiveView);
        Assert.All(screen.GetFilteredContacts(), c => Assert.Equal("Ryan Sullivan", c.Owner));

        // Saved view: Favorites
        var favTab = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-view-trigger", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-tab-value"), "starred", StringComparison.Ordinal)).Single();
        host.Click(favTab);
        AdvanceFrames(host, 40);
        Assert.Equal("starred", screen.ActiveView);
        Assert.NotEmpty(screen.GetFilteredContacts());
        Assert.All(screen.GetFilteredContacts(), c => Assert.True(c.Starred));

        // Saved view: Going cold (>= 14 days untouched from 2026-11-12)
        var coldTab = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-view-trigger", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-tab-value"), "cold", StringComparison.Ordinal)).Single();
        host.Click(coldTab);
        AdvanceFrames(host, 40);
        Assert.Equal("cold", screen.ActiveView);
        Assert.Equal(4, screen.GetFilteredContacts().Count);

        // Back to All
        var allTab = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-view-trigger", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-tab-value"), "all", StringComparison.Ordinal)).Single();
        host.Click(allTab);
        Assert.Equal(12, screen.GetFilteredContacts().Count);

        // Status filter menu -> At risk
        host.Click(host.FindBySlot("arc-crm-filter-status")!);
        host.Click(host.FindBySlot("arc-crm-menu-status-at-risk")!);
        Assert.Equal("At risk", screen.StatusFilter);
        Assert.Equal(2, screen.GetFilteredContacts().Count);
        Assert.All(screen.GetFilteredContacts(), c => Assert.Equal("At risk", c.Tag));

        // Reset filters
        host.Click(host.FindBySlot("arc-crm-filter-reset")!);
        Assert.Equal("all", screen.StatusFilter);
        Assert.Equal(12, screen.GetFilteredContacts().Count);

        // Owner filter menu -> Hannah Walsh
        host.Click(host.FindBySlot("arc-crm-filter-owner")!);
        var hannahOpt = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-menu-owner-item", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-value"), "Hannah Walsh", StringComparison.Ordinal)).Single();
        host.Click(hannahOpt);
        Assert.Equal("Hannah Walsh", screen.OwnerFilter);
        Assert.All(screen.GetFilteredContacts(), c => Assert.Equal("Hannah Walsh", c.Owner));

        host.Click(host.FindBySlot("arc-crm-filter-reset")!);

        // Column sort -> Name ascending then descending + aria-sort check
        host.Click(host.FindBySlot("arc-crm-sort-name")!);
        Assert.Equal("name", screen.SortKey);
        Assert.Equal(1, screen.SortDir);
        var nameHeader = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-col"), "name", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("role"), "columnheader", StringComparison.Ordinal)).Single();
        Assert.Equal("ascending", nameHeader.GetAttribute("aria-sort"));
        Assert.Equal("Amara Okafor", screen.GetFilteredContacts()[0].Name);

        host.Click(host.FindBySlot("arc-crm-sort-name")!);
        Assert.Equal(-1, screen.SortDir);
        nameHeader = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-col"), "name", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("role"), "columnheader", StringComparison.Ordinal)).Single();
        Assert.Equal("descending", nameHeader.GetAttribute("aria-sort"));

        // Column resize via keyboard on separator
        int beforeWidth = screen.GetColumnWidth("company");
        var companyResize = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-col-resize", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-col"), "company", StringComparison.Ordinal)).Single();
        companyResize.Focus();
        DispatchKey(host, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(beforeWidth + 16, screen.GetColumnWidth("company"));

        // Column visibility toggle
        host.Click(host.FindBySlot("arc-crm-filter-columns")!);
        host.Click(host.FindBySlot("arc-crm-menu-col-source")!);
        Assert.Empty(host.FindAll(e =>
            string.Equals(e.GetAttribute("data-col"), "source", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("role"), "columnheader", StringComparison.Ordinal)));

        Assert.Equal(1, screen.BuildCount);
        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void RowSelection_BulkActions_DeleteAndUndo_FireOnContactsChange_WithoutTableShift()
    {
        using var host = new BlocksAndMobileHost(width: 1440f, height: 900f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        CrmContacts? screen = null;
        var snapshots = new List<IReadOnlyList<CrmContact>>();

        host.Mount(new CrmContacts
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
            OnContactsChange = next => snapshots.Add(next),
        });

        Assert.NotNull(screen);
        var gridBefore = GetRect(host.FindBySlot("arc-crm-grid")!);

        // Check two rows
        var elenaCheck = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-row-check", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-contact-id"), "elena-rostova", StringComparison.Ordinal)).Single();
        var danielCheck = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-row-check", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-contact-id"), "daniel-kim", StringComparison.Ordinal)).Single();

        host.Click(elenaCheck);
        host.Click(danielCheck);
        Assert.Equal(2, screen!.CheckedIds.Count);

        // Bulk bar is active in same slot -> table top does NOT shift!
        var bulkBar = host.FindBySlot("arc-crm-bulk-bar");
        var filterBar = host.FindBySlot("arc-crm-filter-bar");
        Assert.Equal("false", bulkBar!.GetAttribute("aria-hidden"));
        Assert.Equal("true", filterBar!.GetAttribute("aria-hidden"));
        var gridAfter = GetRect(host.FindBySlot("arc-crm-grid")!);
        Assert.True(MathF.Abs(gridBefore.Top - gridAfter.Top) <= 0.5f, "Checking rows must not vertically shift the table.");

        // Bulk status change -> Partner
        host.Click(host.FindBySlot("arc-crm-bulk-status")!);
        host.Click(host.FindBySlot("arc-crm-bulk-status-partner")!);
        Assert.Single(snapshots);
        Assert.Equal("Partner", screen.CurrentContacts.Single(c => c.Id == "elena-rostova").Tag);
        Assert.Equal("Partner", screen.CurrentContacts.Single(c => c.Id == "daniel-kim").Tag);

        // Copy CSV
        host.Click(host.FindBySlot("arc-crm-bulk-csv")!);
        Assert.NotNull(screen.LastCopiedCsv);
        Assert.Contains("Elena Rostova", screen.LastCopiedCsv!, StringComparison.Ordinal);
        Assert.Contains("Daniel Kim", screen.LastCopiedCsv!, StringComparison.Ordinal);

        // Bulk delete -> fires OnContactsChange and shows Undo toast
        host.Click(host.FindBySlot("arc-crm-bulk-delete")!);
        Assert.Equal(10, screen.CurrentContacts.Count);
        Assert.Equal(2, snapshots.Count);
        Assert.Empty(screen.CheckedIds);

        var undoBtn = host.FindBySlot("arc-crm-toast-undo");
        Assert.NotNull(undoBtn);
        host.Click(undoBtn!);
        Assert.Equal(12, screen.CurrentContacts.Count);
        Assert.Equal(3, snapshots.Count);
        Assert.Contains(screen.CurrentContacts, c => c.Id == "elena-rostova");

        Assert.Equal(1, screen.BuildCount);
        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void RecordPanel_Selection_LogCall_SaveNote_DealStage_And_KeyboardNavigation_Work()
    {
        using var host = new BlocksAndMobileHost(width: 1440f, height: 900f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        CrmContacts? screen = null;
        var selectedIds = new List<string>();
        var contactUpdates = new List<IReadOnlyList<CrmContact>>();

        host.Mount(new CrmContacts
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = s => screen = s,
            OnSelectedChange = id => selectedIds.Add(id),
            OnContactsChange = next => contactUpdates.Add(next),
        });

        Assert.NotNull(screen);

        // Click Claire Dubois row -> updates record panel & fires OnSelectedChange
        var claireRow = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-row", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-contact-id"), "claire-dubois", StringComparison.Ordinal)).Single();
        host.Click(claireRow);
        Assert.Equal("claire-dubois", screen!.CurrentSelectedId);
        Assert.Contains("claire-dubois", selectedIds);
        var panel = host.FindBySlot("arc-crm-record-panel");
        Assert.Equal("claire-dubois", panel!.GetAttribute("data-contact-id"));

        // Copy email quick action
        host.Click(host.FindBySlot("arc-crm-action-copy-email")!);
        Assert.Equal("claire.dubois@spotify.com", screen.LastCopiedEmail);

        // Log call -> appends call entry to timeline & fires OnContactsChange
        int beforeActCount = screen.CurrentContacts.Single(c => c.Id == "claire-dubois").Activity.Count;
        host.Click(host.FindBySlot("arc-crm-action-log-call")!);
        var claireAfterCall = screen.CurrentContacts.Single(c => c.Id == "claire-dubois");
        Assert.Equal(beforeActCount + 1, claireAfterCall.Activity.Count);
        Assert.Equal("call", claireAfterCall.Activity[0].Kind);
        Assert.Equal("2026-11-12", claireAfterCall.LastContactAt);
        Assert.Equal("timeline", screen.ActiveRecordTab);

        // Save note -> switches to Notes, sets draft, presses Ctrl+Enter to save
        host.Click(host.FindBySlot("arc-crm-action-add-note")!);
        Assert.Equal("notes", screen.ActiveRecordTab);
        screen.SetNoteDraft("Legal approved redlines for section 8.");
        host.Frame();
        var noteInput = host.FindAll(e => string.Equals(e.Id, "arc-crm-note-input", StringComparison.Ordinal)).Single();
        Assert.NotNull(noteInput);
        noteInput.Focus();
        DispatchKey(host, PhysicalKey.Enter, "Enter", KeyModifiers.Control);

        var claireAfterNote = screen.CurrentContacts.Single(c => c.Id == "claire-dubois");
        Assert.Equal(beforeActCount + 2, claireAfterNote.Activity.Count);
        Assert.Equal("note", claireAfterNote.Activity[0].Kind);
        Assert.Contains("Legal approved redlines", claireAfterNote.Activity[0].Body ?? "", StringComparison.Ordinal);

        // Move deal stage to Won (index 3) inside Deals tab of record panel
        var dealsTab = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-record-tab-trigger", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-tab-value"), "deals", StringComparison.Ordinal)).Single();
        host.Click(dealsTab);
        Assert.Equal("deals", screen.ActiveRecordTab);

        var wonSeg = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-deal-stage-seg", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-deal-id"), "d-spot-1", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-stage-index"), "3", StringComparison.Ordinal)).Single();
        host.Click(wonSeg);

        var claireAfterDeal = screen.CurrentContacts.Single(c => c.Id == "claire-dubois");
        Assert.Equal(3, claireAfterDeal.Deals.Single(d => d.Id == "d-spot-1").Stage);

        // Verify Deals page reflects the newly Won $56,000 deal (228k + 56k = 284k)
        var dealsNav = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-nav-item", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-page"), "deals", StringComparison.Ordinal)).Single();
        host.Click(dealsNav);
        Assert.Equal("deals", screen.ActivePage);
        var targetCard = host.FindBySlot("arc-crm-monthly-target");
        Assert.NotNull(targetCard);
        Assert.Contains("100%", targetCard!.TextContent, StringComparison.Ordinal);

        // Switch back to People and exercise keyboard navigation (Home, J, Space, S, End)
        var peopleNav = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-nav-item", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-page"), "people", StringComparison.Ordinal)).Single();
        host.Click(peopleNav);

        var grid = host.FindBySlot("arc-crm-grid")!;
        grid.Focus();
        DispatchKey(host, PhysicalKey.Home, "Home");
        var firstId = screen.GetFilteredContacts()[0].Id;
        Assert.Equal(firstId, screen.CurrentSelectedId);

        DispatchKey(host, PhysicalKey.KeyJ, "j");
        var secondId = screen.GetFilteredContacts()[1].Id;
        Assert.Equal(secondId, screen.CurrentSelectedId);

        DispatchKey(host, PhysicalKey.Space, " ");
        Assert.Contains(secondId, screen.CheckedIds);

        bool wasStarred = screen.CurrentContacts.Single(c => c.Id == secondId).Starred;
        DispatchKey(host, PhysicalKey.KeyS, "s");
        Assert.Equal(!wasStarred, screen.CurrentContacts.Single(c => c.Id == secondId).Starred);

        DispatchKey(host, PhysicalKey.End, "End");
        Assert.Equal(screen.GetFilteredContacts()[^1].Id, screen.CurrentSelectedId);

        // Record panel left-edge resize via keyboard on separator
        int beforeRecWidth = screen.RecordPanelWidth;
        var recResize = host.FindBySlot("arc-crm-record-resize")!;
        recResize.Focus();
        DispatchKey(host, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(beforeRecWidth + 20, screen.RecordPanelWidth);

        // Inline editable Status & Owner in record panel
        host.Click(host.FindBySlot("arc-crm-record-status")!);
        var statusCustomer = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-record-status-opt", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-value"), "Customer", StringComparison.Ordinal)).Single();
        host.Click(statusCustomer);
        Assert.Equal("Customer", screen.CurrentContacts.Single(c => c.Id == screen.CurrentSelectedId).Tag);

        host.Click(host.FindBySlot("arc-crm-record-owner")!);
        var ownerMarcus = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-record-owner-opt", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-value"), "Marcus Johnson", StringComparison.Ordinal)).Single();
        host.Click(ownerMarcus);
        Assert.Equal("Marcus Johnson", screen.CurrentContacts.Single(c => c.Id == screen.CurrentSelectedId).Owner);

        // Cmd/Ctrl+K focuses sidebar search, and Escape clears search
        DispatchKey(host, PhysicalKey.KeyK, "k", KeyModifiers.Control);
        screen.SetSearchQuery("Stripe");
        host.Frame();
        Assert.Equal(2, screen.GetFilteredContacts().Count);
        DispatchKey(host, PhysicalKey.Escape, "Escape");
        Assert.Equal("", screen.SearchQuery);
        Assert.Equal(12, screen.GetFilteredContacts().Count);

        Assert.NotEmpty(contactUpdates);
        Assert.Equal(1, screen.BuildCount);
        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void Pages_Companies_Deals_Tasks_FollowUps_And_NewPersonModal_StayInSync()
    {
        using var host = new BlocksAndMobileHost(width: 1440f, height: 900f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        CrmContacts? screen = null;
        var taskUpdates = new List<IReadOnlyList<CrmTask>>();
        var contactUpdates = new List<IReadOnlyList<CrmContact>>();

        host.Mount(new CrmContacts
        {
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = s => screen = s,
            OnTasksChange = next => taskUpdates.Add(next),
            OnContactsChange = next => contactUpdates.Add(next),
        });

        Assert.NotNull(screen);

        // 1. Companies page aggregates Stripe (2 members) and drills into member on click
        ClickNav(host, "companies");
        Assert.Equal("companies", screen!.ActivePage);
        Assert.NotNull(host.FindBySlot("arc-crm-page-companies"));
        var stripeCard = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-company-card", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-company"), "Stripe", StringComparison.Ordinal)).Single();
        Assert.Contains("Elena Rostova", stripeCard.TextContent, StringComparison.Ordinal);
        Assert.Contains("Lucas Meyer", stripeCard.TextContent, StringComparison.Ordinal);

        // 2. Deals page: advance a deal directly from board
        ClickNav(host, "deals");
        Assert.Equal("deals", screen.ActivePage);
        Assert.NotNull(host.FindBySlot("arc-crm-page-deals"));
        var advanceBtn = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-deal-advance", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-deal-id"), "d-stripe-2", StringComparison.Ordinal)).Single();
        host.Click(advanceBtn);
        Assert.Equal(3, screen.CurrentContacts.Single(c => c.Id == "elena-rostova").Deals.Single(d => d.Id == "d-stripe-2").Stage);
        Assert.NotEmpty(contactUpdates);

        // 3. Tasks page: check off a task & add a new task -> fires OnTasksChange
        ClickNav(host, "tasks");
        Assert.Equal("tasks", screen.ActivePage);
        Assert.NotNull(host.FindBySlot("arc-crm-page-tasks"));

        var t1Check = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-task-check", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-task-id"), "t-1", StringComparison.Ordinal)).Single();
        host.Click(t1Check);
        Assert.True(screen.CurrentTasks.Single(t => t.Id == "t-1").Done);
        Assert.Single(taskUpdates);

        screen.SetNewTaskTitle("Confirm Stripe renewal call");
        host.Frame();
        host.Click(host.FindBySlot("arc-crm-task-add-btn")!);
        Assert.Equal(2, taskUpdates.Count);
        Assert.Contains(screen.CurrentTasks, t => t.Title == "Confirm Stripe renewal call" && !t.Done);

        // 4. Sidebar Follow up click opens linked person's record
        var followUp = host.FindAllBySlot("arc-crm-followup-item").First();
        string followUpContactId = followUp.GetAttribute("data-contact-id")!;
        host.Click(followUp);
        Assert.Equal("people", screen.ActivePage);
        Assert.Equal(followUpContactId, screen.CurrentSelectedId);

        // 5. New person modal creates contact & selects it
        host.Click(host.FindBySlot("arc-crm-new-person-btn")!);
        Assert.True(screen.NewPersonModalOpen);
        Assert.NotNull(host.FindBySlot("arc-crm-new-person-modal"));
        screen.SetDraftField("name", "Avery Brooks");
        screen.SetDraftField("company", "Anthropic");
        screen.SetDraftField("role", "Head of Enterprise");
        screen.SetDraftField("email", "avery@anthropic.com");
        host.Frame();
        host.Click(host.FindBySlot("arc-crm-create-submit")!);
        Assert.False(screen.NewPersonModalOpen);
        Assert.Equal(13, screen.CurrentContacts.Count);
        Assert.Contains(screen.CurrentContacts, c => c.Name == "Avery Brooks" && c.Company == "Anthropic");

        Assert.Equal(1, screen.BuildCount);
        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    private static void ClickNav(BlocksAndMobileHost host, string pageId)
    {
        var nav = host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-crm-nav-item", StringComparison.Ordinal)
            && string.Equals(e.GetAttribute("data-page"), pageId, StringComparison.Ordinal)).Single();
        host.Click(nav);
    }

    private static Rect GetRect(Element el)
    {
        var r = el.BoundingRect;
        if (!r.IsFinite || (r.Width <= 0f && r.Height <= 0f)) r = el.GetBoundingClientRect();
        return r;
    }

    private static void AdvanceFrames(BlocksAndMobileHost host, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
    }

    private static void DispatchKey(BlocksAndMobileHost host, PhysicalKey physical, string logical, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.Clock.Advance(TimeSpan.FromMilliseconds(16));
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down,
            physical,
            modifiers,
            isRepeat: false,
            nativeCode: 0,
            host.Clock.Now,
            logical));
        host.Frame();
    }
}
