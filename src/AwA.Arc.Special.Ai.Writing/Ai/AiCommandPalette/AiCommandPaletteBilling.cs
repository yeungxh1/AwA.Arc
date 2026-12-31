namespace AwA.Arc.Special.Ai;

public sealed partial class AiCommandPaletteSimulation
{
    internal bool IsBilling { get; init; }

    /// <summary>Simulates a failed first attempt. Retry runs the same request successfully.</summary>
    public bool SimulateFailures { get; set; }

    /// <summary>Compact command palette for a billing workspace. Navigation, data
    /// sources and follow-up actions are local simulations.</summary>
    public static AiCommandPaletteSimulation CreateBilling() => new()
    {
        IsBilling = true,
        SearchQuery = "inv",
        Questions =
        [
            "Why did EU invoices fail last night?",
            "Which invoices are overdue?",
            "Who owns the webhooks service?",
        ],
        Items =
        [
            new("dashboard", "Dashboard", "Pages", Shortcut: "G D", Keywords: "home overview") { IsSuggested = true, Icon = ArcIcons.LayoutGrid },
            new("invoices", "Invoices", "Pages", Shortcut: "G I", Keywords: "billing unpaid receipts") { IsSuggested = true, Icon = ArcIcons.FileText },
            new("customers", "Customers", "Pages", Shortcut: "G C", Keywords: "contacts accounts") { IsSuggested = true, Icon = ArcIcons.Users },
            new("payouts", "Payouts", "Pages", Shortcut: "G P", Keywords: "balance transfers") { Icon = ArcIcons.CreditCard },
            new("webhooks", "Webhooks", "Pages", "Developers", Keywords: "endpoints integration") { Icon = ArcIcons.Link },
            new("keys", "API keys", "Pages", "Developers", Keywords: "secret tokens") { Icon = ArcIcons.Key },
            new("audit", "Audit log", "Pages", "Settings", Keywords: "history activity") { Icon = ArcIcons.List },
            new("billing", "Billing settings", "Pages", "Settings", Keywords: "plan subscription") { Icon = ArcIcons.Settings },
            new("create", "Create invoice", "Actions", Shortcut: "C", Keywords: "new billing") { IsSuggested = true, Icon = ArcIcons.Plus },
            new("invite", "Invite teammate", "Actions", Shortcut: "⌘ ⇧ I", Keywords: "add member") { IsSuggested = true, Icon = ArcIcons.Users },
            new("refund", "Refund a payment", "Actions", Keywords: "return money") { Icon = ArcIcons.RotateCcw },
            new("export", "Export invoices as CSV", "Actions", Keywords: "download report") { Icon = ArcIcons.Download },
            new("copy", "Copy page link", "Actions", Shortcut: "⌘ ⇧ C", Keywords: "url") { Icon = ArcIcons.Link2 },
            new("theme", "Switch theme", "Actions", Shortcut: "⌘ ⇧ L", Keywords: "dark light mode") { IsSuggested = true, Icon = ArcIcons.SunMoon },
            new("linear", "Search Linear issues", "Connected apps", "Billing team", Keywords: "tickets") { IsSuggested = true, Icon = AiMarks.Linear },
            new("notion", "Open Notion", "Connected apps", "Acme wiki", Keywords: "documents") { IsSuggested = true, Icon = AiMarks.Notion },
            new("github", "acme/billing-api", "Connected apps", "GitHub", Keywords: "repository") { IsSuggested = true, Icon = AiMarks.GitHub },
            new("channel", "#eng-billing", "Connected apps", "Slack", Keywords: "channel") { IsSuggested = true, Icon = AiMarks.Slack },
            new("stripe", "Stripe dashboard", "Connected apps", "Live mode", Keywords: "payments") { Icon = AiMarks.Stripe },
        ],
        Answers =
        [
            new()
            {
                Keywords = "eu fail night renewal decline 212 3-d secure sca",
                Sources =
                [
                    new("212 declines", "Stripe") { Id = "declines", Description = "Stripe events, 27 Oct 02:00 to 02:40 CET, authentication_required", Mark = AiMarks.Stripe },
                    new("billing-api #1893", "GitHub") { Id = "pr", Description = "Pull request merged 26 Oct to skip 3-D Secure for saved cards", Mark = AiMarks.GitHub },
                    new("#eng-billing", "Slack") { Id = "billing", Description = "Maya Chen at 08:15, flag disabled and retry queued for 14:00", Mark = AiMarks.Slack },
                    new("Failed renewals", "Notion") { Id = "runbook", Description = "Failed renewals and dunning runbook", Mark = AiMarks.Notion },
                ],
                Text = "Between 02:00 and 02:40 CET, Stripe declined 212 of 1,348 EU renewals with authentication_required[1]. Version 4.12 of billing-api skipped 3-D Secure for saved cards. EU issuers still require it under SCA, so the nightly retry attempted to charge the saved cards without an authentication challenge[2]. At 08:15 Maya Chen disabled the flag and queued all 212 invoices for 14:00 today[3]. Dunning emails are paused and no customers have been notified[4].",
                Actions =
                [
                    new("linear", "Create issue in Linear", "Billing team, links 4 sources", AiMarks.Linear, "Created ENG-2481"),
                    new("notion", "Open doc in Notion", "Failed renewals runbook", AiMarks.Notion, "Opened the runbook"),
                    new("slack", "Post summary to #eng-billing", "As you, with sources", AiMarks.Slack, "Posted to #eng-billing"),
                ],
            },
            new()
            {
                Keywords = "overdue past due late northwind aging invoice",
                Sources =
                [
                    new("Aging report", "Invoices") { Id = "aging", Description = "Open invoices past due as of 09:30 today", Mark = ArcIcons.FileText },
                    new("Northwind Logistics", "Customers") { Id = "northwind", Description = "3 open invoices, last payment 6 October", Mark = ArcIcons.Users },
                ],
                Text = "At 09:30 today, 41 past-due invoices total $63,920[1]. The 212 EU renewals scheduled for 14:00 are still within terms and excluded. Northwind Logistics has the largest balance at $8,400 across 3 invoices. Its oldest invoice is 21 days late[2].",
                Actions =
                [
                    new("remind", "Send reminders to 41 customers", "Uses the friendly reminder template", ArcIcons.MessageCircle, "Sent 41 reminders"),
                    new("csv", "Export overdue invoices as CSV", "41 rows", ArcIcons.Download, "Exported 41 invoices"),
                ],
            },
            new()
            {
                Keywords = "webhook service own codeowners priya on-call",
                Sources =
                [
                    new("CODEOWNERS", "GitHub") { Id = "codeowners", Description = "acme/billing-api · services/webhooks/ @priya-r @tomas-k", Mark = AiMarks.GitHub },
                    new("On-call rota", "Notion") { Id = "rota", Description = "Payments platform on call, week 44", Mark = AiMarks.Notion },
                ],
                Text = "Payments platform owns the webhooks service. The CODEOWNERS entry for services/webhooks names Priya Raman and Tomás Kovač[1]. Priya is on call until Sunday 1 November[2].",
                Actions =
                [
                    new("message", "Message Priya Raman in Slack", "Direct message", AiMarks.Slack, "Messaged Priya Raman"),
                    new("owners", "Open CODEOWNERS on GitHub", "acme/billing-api", AiMarks.GitHub, "Opened CODEOWNERS"),
                ],
            },
            new()
            {
                Text = "I found no reference to “{question}” in Stripe, GitHub, Slack or Notion. Try a customer name, an invoice number or a date, or ask the billing team.",
                Actions = [new("ask", "Ask in #eng-billing", "Posts your question as you", AiMarks.Slack, "Asked in #eng-billing")],
            },
        ],
    };
}
