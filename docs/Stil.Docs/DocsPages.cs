using Stil.Blazor.Components;

namespace Stil.Docs;

/// <summary>Who a component page is for; a guide has none.</summary>
public enum DocsAudience
{
    /// <summary>Works with Stil CSS alone (with stil.js where it says so), and with Stil for Blazor.</summary>
    CssAndBlazor,

    /// <summary>Needs Stil for Blazor: its state or behaviour is in .NET.</summary>
    BlazorOnly,
}

/// <summary>A page in the docs navigation.</summary>
/// <param name="Keywords">Words that find the page in the docs search but are not in its title, such as "modal" for dialogs.</param>
public sealed record DocsPage(string Title, string Href, string? Icon = null, DocsAudience? Audience = null, string? Keywords = null);

/// <summary>A titled group of pages in the docs navigation.</summary>
public sealed record DocsSection(string Title, string Icon, IReadOnlyList<DocsPage> Pages);

/// <summary>Every docs page, in reading order. The sidebar and the previous/next links use it.</summary>
public static class DocsPages
{
    public static readonly IReadOnlyList<DocsSection> Sections =
    [
        new("Get started", StilIcons.Home,
        [
            new("Introduction", "", Keywords: "home start overview"),
            new("Why Stil?", "why-stil", Keywords: "reasons compare choose benefits"),
            new("Install CSS", "get-started/css", Keywords: "npm cdn setup stylesheet"),
            new("Install for Blazor", "get-started", Keywords: "nuget package setup AddStil"),
            new("New app", "new-app", Keywords: "template dotnet new wizard starter project"),
            new("Theming", "theming", Keywords: "tokens colors brand dark mode light mode fonts variables custom properties"),
            new("Localization", "localization", Keywords: "languages translation culture i18n swedish norwegian danish finnish"),
            new("Theme builder", "theme-builder", Keywords: "colors palette brand generator"),
            new("AI assistants", "ai-assistants", Keywords: "llms.txt mcp ai assistant agent"),
        ]),
        new("Stil CSS", StilIcons.File,
        [
            new("Utilities", "css/utilities", Keywords: "spacing margin padding flex display text color helpers classes"),
            new("stil.js", "css/javascript", Keywords: "script static html dropdown toggle"),
            new("From Bootstrap", "css/from-bootstrap", Keywords: "migrate migration"),
        ]),
        new("Components", StilIcons.Menu,
        [
            new("Buttons and badges", "components/buttons", Audience: DocsAudience.CssAndBlazor, Keywords: "button badge pill chip link"),
            new("Copy and share", "components/copy-and-share", Audience: DocsAudience.CssAndBlazor, Keywords: "copy clipboard button link share copied social whatsapp linkedin facebook qr e-mail"),
            new("Icons", "components/icons", Audience: DocsAudience.CssAndBlazor, Keywords: "svg icon"),
            new("Layout", "components/layout", Audience: DocsAudience.CssAndBlazor, Keywords: "grid columns container stack cluster row responsive breakpoints"),
            new("Cards and alerts", "components/cards", Audience: DocsAudience.CssAndBlazor, Keywords: "card alert callout notice message panel"),
            new("Lists", "components/lists", Audience: DocsAudience.CssAndBlazor, Keywords: "list group items"),
            new("Tables", "components/tables", Audience: DocsAudience.CssAndBlazor, Keywords: "table striped rows"),
            new("Forms", "components/forms", Audience: DocsAudience.CssAndBlazor, Keywords: "input text box textbox field validation checkbox radio select switch label"),
            new("Pickers and uploads", "components/pickers", Audience: DocsAudience.BlazorOnly, Keywords: "date picker time datepicker date range file upload combobox autocomplete dropzone"),
            new("More inputs", "components/inputs", Audience: DocsAudience.CssAndBlazor, Keywords: "slider range rating color numeric number mask tags"),
            new("Navigation", "components/navigation", Audience: DocsAudience.CssAndBlazor, Keywords: "navbar menu breadcrumbs pagination sidebar links"),
            new("Tabs, dropdowns and tooltips", "components/menus", Audience: DocsAudience.CssAndBlazor, Keywords: "tab dropdown menu tooltip popover accordion"),
            new("Dialogs, drawers and toasts", "components/dialogs", Audience: DocsAudience.CssAndBlazor, Keywords: "modal dialog drawer offcanvas toast notification snackbar confirm"),
            new("Layout and media", "components/media", Audience: DocsAudience.CssAndBlazor, Keywords: "skeleton splitter carousel image cropper pdf viewer avatar video"),
            new("Progress and spinners", "components/progress", Audience: DocsAudience.CssAndBlazor, Keywords: "progress bar spinner loading loader"),
        ]),
        new("Data", StilIcons.Folder,
        [
            new("Data grid", "components/data-grid", Audience: DocsAudience.BlazorOnly, Keywords: "table grid sort sorting filter paging pagination edit export csv group virtualization columns"),
            new("Forms from JSON", "components/json-form", Audience: DocsAudience.BlazorOnly, Keywords: "form json data survey questionnaire builder editor settings dynamic schema conditions show when steps wizard validation server rules answers"),
            new("Filter and sort builder", "components/filter-builder", Audience: DocsAudience.BlazorOnly, Keywords: "filter sort query search conditions rules and or builder saved views json link url share bookmark"),
            new("Tree grid", "components/tree-grid", Audience: DocsAudience.BlazorOnly, Keywords: "hierarchy nested rows table"),
            new("Tree view", "components/tree-view", Audience: DocsAudience.BlazorOnly, Keywords: "tree hierarchy folders nested"),
            new("File manager", "components/file-manager", Audience: DocsAudience.BlazorOnly, Keywords: "files folders explorer upload"),
            new("Calendar and planner", "components/calendar", Audience: DocsAudience.BlazorOnly, Keywords: "calendar week planner agenda schedule scheduler events appointments recurring"),
            new("Compare versions", "components/diff", Audience: DocsAudience.CssAndBlazor, Keywords: "diff compare changes versions history revisions audit approval before after text json track changes"),
            new("Stat cards", "components/stat-cards", Audience: DocsAudience.CssAndBlazor, Keywords: "kpi metrics dashboard statistics numbers"),
            new("Weather", "components/weather", Audience: DocsAudience.CssAndBlazor, Keywords: "weather forecast temperature celsius fahrenheit rain snow sun wind smhi hourly"),
            new("Charts", "components/charts", Audience: DocsAudience.BlazorOnly, Keywords: "chart graph bar line pie donut area scatter gauge heat map sparkline plot"),
            new("Maps", "components/maps", Audience: DocsAudience.BlazorOnly, Keywords: "map geojson floor plan sales district municipality pin marker place office shop find us bubble zoom choropleth geography country region county län fylke world europe nordic sweden"),
        ]),
        new("Capture", StilIcons.Camera,
        [
            new("QR codes and barcodes", "components/codes", Audience: DocsAudience.BlazorOnly, Keywords: "qr barcode generator"),
            new("Scanning", "components/scanning", Audience: DocsAudience.BlazorOnly, Keywords: "camera scanner scan qr barcode"),
            new("Signature", "components/signature", Audience: DocsAudience.BlazorOnly, Keywords: "sign draw signature pad"),
            new("Drawing", "components/drawing", Audience: DocsAudience.BlazorOnly, Keywords: "draw drawing sketch pen highlighter eraser canvas whiteboard ink freehand paint annotate annotation screenshot photo markup arrow marker bug report damage svg"),
            new("Activity log and timeline", "components/activity-log", Audience: DocsAudience.CssAndBlazor, Keywords: "activity history feed audit events log"),
            new("Chat and comments", "components/chat", Audience: DocsAudience.BlazorOnly, Keywords: "chat messages comments thread conversation"),
        ]),
        new("Writing", StilIcons.Pencil,
        [
            new("Markdown", "components/markdown", Audience: DocsAudience.BlazorOnly, Keywords: "markdown editor preview md"),
            new("Rich text", "components/rich-text", Audience: DocsAudience.BlazorOnly, Keywords: "wysiwyg editor html formatting"),
            new("E-mails", "components/emails", Audience: DocsAudience.BlazorOnly, Keywords: "email mail template templates newsletter transactional sign-in code one-time password otp invitation receipt smtp outlook gmail html text send"),
        ]),
        new("Website", StilIcons.Globe,
        [
            new("Sections and heroes", "blocks/sections", Audience: DocsAudience.CssAndBlazor, Keywords: "landing page hero section website blocks features"),
            new("Pricing, testimonials and FAQ", "blocks/selling", Audience: DocsAudience.CssAndBlazor, Keywords: "pricing plans testimonials faq questions quotes"),
            new("Header, footer and contact", "blocks/frame", Audience: DocsAudience.CssAndBlazor, Keywords: "header footer contact form website"),
            new("Blog", "blocks/blog", Audience: DocsAudience.CssAndBlazor, Keywords: "posts articles"),
            new("Pages as data", "blocks/pages-as-data", Audience: DocsAudience.BlazorOnly, Keywords: "json pages cms content"),
            new("Block editor", "blocks/block-editor", Audience: DocsAudience.BlazorOnly, Keywords: "editor cms blocks content"),
            new("SEO and sharing", "blocks/seo", Audience: DocsAudience.BlazorOnly, Keywords: "seo meta tags open graph sitemap robots structured data"),
            new("Themes and languages", "blocks/themes-and-languages", Audience: DocsAudience.BlazorOnly, Keywords: "site theme languages multilingual"),
        ]),
        new("Boards", StilIcons.Menu,
        [
            new("Kanban board", "components/kanban", Audience: DocsAudience.BlazorOnly, Keywords: "kanban board cards drag tasks columns"),
            new("Command palette", "components/command-palette", Audience: DocsAudience.BlazorOnly, Keywords: "search ctrl k command quick open"),
            new("Notification center", "components/notifications", Audience: DocsAudience.BlazorOnly, Keywords: "notifications bell alerts inbox"),
            new("Gantt chart", "components/gantt", Audience: DocsAudience.BlazorOnly, Keywords: "gantt timeline project schedule tasks dependencies"),
        ]),
    ];

    public static IEnumerable<DocsPage> All => Sections.SelectMany(s => s.Pages);

    /// <summary>The page at an address relative to the site, such as "components/buttons".</summary>
    public static DocsPage? Find(string href) => All.FirstOrDefault(p => p.Href == href);

    /// <summary>The pages before and after the given one, for the links at the end of a page.</summary>
    public static (DocsPage? Previous, DocsPage? Next) Around(string href)
    {
        var pages = All.ToList();
        var index = pages.FindIndex(p => p.Href == href);
        return index < 0
            ? (null, null)
            : (index > 0 ? pages[index - 1] : null, index < pages.Count - 1 ? pages[index + 1] : null);
    }
}

/// <summary>The looks of a DocsSearchLink.</summary>
public enum DocsSearchKind
{
    /// <summary>A field-like link with its shortcut, for the navbar on large screens.</summary>
    Wide,

    /// <summary>An icon button, beside the menu button on small screens.</summary>
    Icon,

    /// <summary>A large field-like link, for the home page.</summary>
    Large,
}
