using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Model and app marks for the bundled simulations. The drawings work offline.</summary>
internal static class AiMarks
{
    private static SvgDocument Mark(string content) =>
        SvgDocument.Parse($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24'>{content}</svg>");

    internal static SvgDocument Aws => field ??= Mark(
        "<g fill='none' stroke='currentColor' stroke-width='1.35' stroke-linecap='round' stroke-linejoin='round'>" +
        "<path d='M2 7q1-1 2.8-1 2.2 0 2.2 2v5m0-3.8C2 7.8 1 10 1.5 11.7c.6 2 4 1.4 5.5-.3M9 6l1.9 7 1.8-7 1.9 7 1.8-7m6 1c-2.7-2-5.8.3-3.8 1.7 1.2.9 4.7.7 3.5 3.1-.6 1.2-2.7 1.5-4.4.4'/>" +
        "<path d='M1.4 15q9 7 19.3 1.3m-1.8-1 3.6-.4-.8 3.5'/></g>");

    internal static SvgDocument Qwen => field ??= Mark(
        "<path fill='#8567f9' d='M8 6 11 1h2l3 5h5l2 3-3 5 2 4-2 2h-5l-2 4h-2l-3-5H3l-2-3 3-5L1 7l1-1zm1 1H3l6 11h6l-2-4h-3L7 9h10l2 4 2-4-2-2h-6l-2-4zm7 10h3l-3-6h-5l1 2h2z' fill-rule='evenodd'/>");

    internal static SvgDocument Dataset => field ??= Mark(
        "<path fill='currentColor' d='M2 13a10 10 0 1 1 20 0l-4-3-2 3 2 3-6 5-6-5 2-3-2-3zm5-5v2h2V8zm8 0v2h2V8zM9 12q3 5 6 0z' fill-rule='evenodd'/>" +
        "<path fill='currentColor' d='M1 17l3 1-2-4 1-1 3 3-1-4 1-1 5 8-3 3H4L0 18zm22 0-3 1 2-4-1-1-3 3 1-4-1-1-5 8 3 3h4l4-4z'/>");

    internal static SvgDocument Anthropic => field ??= Mark(
        "<path fill='currentColor' fill-rule='evenodd' d='M0 20.5 6.6 3.5h4.5l6.6 17h-4l-1.4-3.7H5.5L4 20.5H0ZM6.6 13.6h4.5L8.9 7.5Zm6.7-10.1h4.1l6.6 17h-4.1z'/>");

    internal static SvgDocument Xai => field ??= Mark(
        "<path fill='currentColor' d='M2 4h4.3l6 9L19 2h3L12 18zm.2 16 5-7.3L9.4 16l-2.9 4zm15.6-10.4L21.5 4v18h-3.7zM8.3 13l2.2-3.4 6.8-10h4L12.7 13zm1.2 1.5 2.3-3.5 6 9h-4.3z'/>");

    internal static SvgDocument Mistral => field ??= Mark(
        "<path fill='#ffcf00' d='M4 4h4v4H4zm12 0h4v4h-4z'/><path fill='#ffad00' d='M4 8h7v3H4zm9 0h7v3h-7z'/>" +
        "<path fill='#ff7b00' d='M4 11h16v3H4z'/><path fill='#ff4800' d='M4 14h4v3H4zm6 0h4v3h-4zm6 0h4v3h-4z'/>" +
        "<path fill='#f20b0b' d='M0 17h11v3H0zm13 0h11v3H13z'/>");

    internal static SvgDocument Drive => field ??= Mark(
        "<path fill='#00a344' d='M8.1 1.7H16L8 16l-4 6.3L0 16z'/>" +
        "<path fill='#ffba00' d='M8 1.7h8L24 16l-4 6.3L16 16z'/>" +
        "<path fill='#267dff' d='M0 16h24l-4 6.3H4z'/><path fill='#00822d' d='M8 1.7h8L12 9z'/>" +
        "<path fill='#0066d9' d='M0 16h8l-4 6.3z'/><path fill='#f43b17' d='M16 16h8l-4 6.3z'/>");

    internal static SvgDocument Jira => field ??= Mark(
        "<path fill='#1769ed' d='M11 0h11a2 2 0 0 1 2 2v11a6 6 0 0 1-6-6V6h-1a6 6 0 0 1-6-6ZM5.5 5.5h11a2 2 0 0 1 2 2v11a6 6 0 0 1-6-6v-1h-1a6 6 0 0 1-6-6ZM0 11h11a2 2 0 0 1 2 2v11a6 6 0 0 1-6-6v-1H6a6 6 0 0 1-6-6Z'/>");

    internal static SvgDocument Salesforce => field ??= Mark(
        "<path fill='#00a3e8' d='M3 11a5.1 5.1 0 0 1 8-6 4.6 4.6 0 0 1 7 1 5.5 5.5 0 1 1-1 11 4 4 0 0 1-5 1 4 4 0 0 1-7-1A4 4 0 0 1 3 11Z'/>");

    internal static SvgDocument HubSpot => field ??= Mark(
        "<g fill='#ff724b'><circle cx='17' cy='3' r='2.5'/><circle cx='3' cy='3' r='2.4'/><circle cx='9' cy='21' r='2'/></g>" +
        "<g stroke='#ff724b' fill='none' stroke-width='2.35'><circle cx='17' cy='14' r='5'/><path d='m3 3 10 8m4-2V4m-4 13-4 4'/></g>");

    internal static SvgDocument DeepSeek => field ??= Mark(
        "<path fill='#526bfc' d='M22.8 6.5q-3 .1-4.4 2c-.4-1.7-.1-2.5.2-3.5-1.7.4-2.7 2-2.6 3.4a10 10 0 0 0-8.8-1.6c-5 1.4-6.1-1-6.3-1C.1 12.3 4.8 19 11.6 19c3 0 5.1-1.2 6.1-2.8L21 18q.5-1.9-1.4-4.2c.5-1.1.7-2.4.6-3.6 1.7-.9 2.2-2.2 2.6-3.7Z'/>" +
        "<path fill='white' d='M5 9c2.8.4 4.3 5.7 9.3 6.9C9 18 5.8 14 5 9Z'/><circle cx='13' cy='10' r='.9' fill='white'/>");

    internal static SvgDocument Northwind => field ??= Mark(
        "<path fill='currentColor' d='M12 3 5 21l7-4 7 4z'/><path fill='white' opacity='.32' d='M12 3 5 21l7-4z'/>");

    internal static SvgDocument Intercom => field ??= Mark(
        "<rect x='1' y='1' width='22' height='22' rx='3' fill='currentColor'/>" +
        "<path fill='none' stroke='white' stroke-width='1.25' stroke-linecap='round' d='M5 7v6m3.5-8v9M12 4v11m3.5-10v9M19 7v6M5 17q7 4 14 0'/>");

    internal static SvgDocument Headset => field ??= Mark(
        "<path fill='none' stroke='currentColor' stroke-width='1.65' stroke-linecap='round' d='M3 16v-4a9 9 0 0 1 18 0v4M3 13h3q2 0 2 2v3q0 2-2 2h-1q-2 0-2-2zM21 13h-3q-2 0-2 2v3q0 2 2 2h1q2 0 2-2z'/>");

    internal static SvgDocument Assistant => field ??= Mark(
        "<g stroke='currentColor' stroke-width='1.6' fill='none'><rect x='4' y='7' width='16' height='14' rx='4'/><path d='M12 7V3H9m0 9v3m6-3v3M1 13h3m16 0h3m-14 4h6'/></g>");

    internal static SvgDocument Meet => field ??= Mark(
        "<path fill='#00ac47' d='M8 13h6v3l3 3v3H8zM17 10l6-5v14l-6-5z'/>" +
        "<path fill='#00832d' d='M14 10h3v9l-3-3z'/><path fill='#ffba00' d='M8 2h7l2 2v3H8z'/>" +
        "<path fill='#ea4335' d='M2 7l6-5v5z'/><path fill='#2684fc' d='M2 7h6v10H2z'/>" +
        "<path fill='#0066da' d='M2 17h6v5H4l-2-2z'/>");

    internal static SvgDocument Zoom => field ??= Mark(
        "<rect x='1' y='1' width='22' height='22' rx='6' fill='#2d8cff'/>" +
        "<path fill='white' d='M4 7h8q2 0 2 2v8H6q-2 0-2-2zM15 10l5-3v10l-5-3z'/>");

    internal static SvgDocument Claude => field ??= Mark(
        "<path fill='none' stroke='#d97757' stroke-width='2.1' stroke-linecap='round' d='M2 8 22 15M5 4 19 20M9 2 15 22M14 2 10 22M19 4 5 20M22 8 2 16M22 12 2 12'/>");

    internal static SvgDocument Gemini => field ??= Mark(
        "<path fill='#4285f4' d='M12 0Q13 11 24 12Q13 13 12 24Q11 13 0 12Q11 11 12 0'/>" +
        "<path fill='#34a853' d='M12 0Q13 11 24 12H12Z'/><path fill='#ea4335' d='M0 12Q11 11 12 0V12Z'/>");

    private const string Loop = "M12 16.04 5 12V6.5A5.55 5.55 0 0 1 14.55 2.65";

    internal static SvgDocument OpenAi => field ??= Mark(
        "<g fill='none' stroke='currentColor' stroke-width='1.65' stroke-linejoin='round'>" +
        $"<path d='{Loop}'/><path d='{Loop}' transform='rotate(60 12 12)'/>" +
        $"<path d='{Loop}' transform='rotate(120 12 12)'/><path d='{Loop}' transform='rotate(180 12 12)'/>" +
        $"<path d='{Loop}' transform='rotate(240 12 12)'/><path d='{Loop}' transform='rotate(300 12 12)'/></g>");

    internal static SvgDocument Grok => field ??= Mark(
        "<path fill='currentColor' d='M1 23 9.5 12.5 23 1 14.5 11.5Z'/>" +
        "<path fill='none' stroke='currentColor' stroke-width='2.2' d='M5 17A8.5 8.5 0 0 1 16 4.5M19 7A8.5 8.5 0 0 1 8 19.5'/>");

    internal static SvgDocument Figma => field ??= Mark(
        "<path fill='#f24e1e' d='M12 0v8H8a4 4 0 0 1 0-8Z'/><path fill='#ff7262' d='M12 0h4a4 4 0 0 1 0 8h-4Z'/>" +
        "<path fill='#a259ff' d='M12 8v8H8a4 4 0 0 1 0-8Z'/><circle cx='16' cy='12' r='4' fill='#1abcfe'/>" +
        "<path fill='#0acf83' d='M12 16v4a4 4 0 1 1-4-4Z'/>");

    internal static SvgDocument Retool => field ??= Mark(
        "<g fill='currentColor'><rect width='13' height='5' y='1' rx='1.8'/>" +
        "<rect width='24' height='8' y='8' rx='1.8'/><rect x='11' width='13' height='5' y='18' rx='1.8'/></g>");

    internal static SvgDocument LinearMono => field ??= Mark(
        "<path fill='currentColor' d='M4 3A12 12 0 0 1 21 20ZM3 4 20 21l-2 1.3L1.7 6ZM.9 8 16 23l-3 .9L.1 11ZM.1 13l11 10.9A12 12 0 0 1 .1 13Z'/>");

    internal static SvgDocument Linear => field ??= Mark(
        "<path fill='#6366d9' d='M4 3A12 12 0 0 1 21 20ZM3 4 20 21l-2 1.3L1.7 6ZM.9 8 16 23l-3 .9L.1 11ZM.1 13l11 10.9A12 12 0 0 1 .1 13Z'/>");

    internal static SvgDocument Kimi => field ??= Mark(
        "<path fill='currentColor' d='M1 7Q8 -4 20 3L23 8Q12 2 1 7M0 11Q6 5 24 11L23 14Q11 8 0 14M1 15Q12 12 22 17L20 20Q12 15 3 19M5 20Q13 18 18 22Q11 26 5 20'/>");

    // Same CC0 Simple Icons mark as the CRM gallery.
    internal static SvgDocument GitHub => field ??= Mark(
        "<path fill='currentColor' d='M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12'/>");

    internal static SvgDocument Stripe => field ??= Mark(
        "<path fill='#635bff' d='M19 2v6Q14 5 11 6Q7 7 13 9Q21 11 20 17Q20 24 11 24Q6 24 3 22v-6Q10 20 13 18Q15 17 9 15Q2 13 3 7Q4 -2 19 2'/>");

    internal static SvgDocument Mdn => field ??= Mark(
        "<path stroke='currentColor' fill='none' stroke-width='2.5' d='M1 22 7 2h2v20L16 2h2v20M21 2v20'/>");

    internal static SvgDocument Wikipedia => field ??= Mark(
        "<path fill='currentColor' d='M0 4h6v1H4l6 13 1.8-4.1L7.5 5H6V4h6v1h-2.3l3.2 6.7L16 5h-2V4h4.5v1h-1.3l-3.8 8 2.5 5.2L21 5h-2V4h5v1h-1.6L16 21h-.8l-2.9-6.1L9.6 21h-.8L1.5 5H0Z'/>");

    internal static SvgDocument StackOverflow => field ??= Mark(
        "<path fill='none' stroke='#f48024' stroke-width='2' d='M5 20h14M5 16l14 1M6 11l13 3M8 7l12 5M11 3l10 7'/>" +
        "<path fill='none' stroke='currentColor' stroke-width='2' d='M2 16v7h20v-7'/>");

    internal static SvgDocument Vercel => field ??= Mark(
        "<path fill='currentColor' d='M12 2 24 23H0Z'/>");

    internal static SvgDocument Postgres => field ??= Mark(
        "<g stroke='#4169e1' stroke-linecap='round' stroke-linejoin='round' stroke-width='1.4' fill='none'>" +
        "<path d='M12 2C-5 -2 2 16 5 17L9 13Q5 3 13 3Q17 3 18 8L16 9L18 16Q20 18 23 15Q23 18 17 19Q16 25 12 22L12 16Q6 20 5 17M11 2Q26 -2 20 14M9 13Q14 16 13 9M10 8h.5M16 7h.5'/></g>");

    internal static SvgDocument Regenerate => field ??= Mark(
        "<g fill='none' stroke='currentColor' stroke-width='1.6' stroke-linecap='round' stroke-linejoin='round'>" +
        "<path d='M3 8a9.5 9.5 0 0 1 17.9 1M3 4v4h4M21.4 12v.7M20.5 16l-.35.63M18 19l-.62.48M14.2 21.2l-.7.15M10 21.3l-.7-.18M6.2 19.4l-.53-.46M3.6 16.3l-.32-.72M2.5 12.4V12'/></g>");

    internal static SvgDocument MailMono => field ??= Mark(
        "<path fill='#ea4335' d='M0 19V5.5Q0 1.8 3.9 3.5L12 9.4 20.1 3.5Q24 1.8 24 5.5V19Q24 21 22 21H19V10.5L12 15.8 5 10.5V21H2Q0 21 0 19Z'/>");

    internal static SvgDocument Gmail => field ??= Mark(
        "<path fill='#4285f4' d='M0 7v12q0 2 2 2h3V10Z'/><path fill='#34a853' d='M24 7v12q0 2-2 2h-3V10Z'/>" +
        "<path fill='#ea4335' d='M5 4l7 5.3L19 4v6.5l-7 5.3L5 10.5Z'/><path fill='#c5221f' d='M5 4Q0 .6 0 5.8V7l5 3.5Z'/>" +
        "<path fill='#fbbc04' d='M19 4q5-3.4 5 1.8V7l-5 3.5Z'/>");

    internal static SvgDocument Calendar => field ??= Mark(
        "<path fill='#4285f4' d='M1 6V3q0-2 2-2h15v5Z'/><path fill='#4285f4' d='M1 6h5v12H1Z'/>" +
        "<path fill='#fbbc04' d='M18 1h3q2 0 2 2v15h-5Z'/><path fill='#34a853' d='M1 18h17v5H3q-2 0-2-2Z'/>" +
        "<path fill='#ea4335' d='M18 18h5l-5 5Z'/><path fill='none' stroke='#4285f4' stroke-width='1.5' d='M8 10c2-3 5 1 2 2 3 1 0 5-2 2M13 10l2-1v7'/>");

    internal static SvgDocument Notion => field ??= Mark(
        "<path fill='none' stroke='currentColor' stroke-width='1.8' stroke-linejoin='round' d='M2 3 19 1 22 4v17L6 23l-4-4ZM2 3l4 4 16-3M6 7v16M10 19V9l8 9V8M8 19h4M16 8h4'/>");

    internal static SvgDocument Zendesk => field ??= Mark(
        "<path fill='currentColor' d='M1 3a5 5 0 0 0 10 0ZM1 21h10V8ZM13 3h10L13 16ZM13 21a5 5 0 0 1 10 0Z'/>");

    internal static SvgDocument Slack => field ??= Mark(
        "<g fill='none' stroke-width='4.5' stroke-linecap='round'>" +
        "<path stroke='#36c5f0' d='M3 9h6M9 3h.01'/><path stroke='#2eb67d' d='M15 3v6M21 9h.01'/>" +
        "<path stroke='#ecb22e' d='M21 15h-6M15 21h.01'/><path stroke='#e01e5a' d='M9 21v-6M3 15h.01'/></g>");
}
