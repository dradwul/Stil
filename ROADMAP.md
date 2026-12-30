# Stil roadmap

Goal: a themeable CSS class library that can replace Bootstrap or Tailwind,
plus a complete Blazor component library built on it. Each phase ends with
something usable.

## Overview

| Phase | Content | Status |
| --- | --- | --- |
| 0 | Decisions and groundwork | ✅ Done |
| 1 | Tokens and theming engine | ✅ Done |
| 2 | Stil CSS 1.0 (Bootstrap replacement) | ✅ Done |
| 3 | Stil for Blazor core (forms, dialogs, toasts) | ✅ Done |
| 4 | Stil for Blazor: a component for every Stil CSS component | ✅ Done |
| 5 | Data components | ✅ Done |
| 6 | 1.0 release and ecosystem | ✅ Done |
| 7 | Time and planning: calendar, week planner, agenda | ✅ Done |
| 8 | Language and localization | ✅ Done |
| 9 | Forms 2: popover, time, slider, wizard, rating, color, masks | ✅ Done |
| 10 | Layout and media: skeleton, splitter, carousel, image cropper, PDF viewer | ✅ Done |
| 11 | Data grid 2, in five parts: totals and export ✅, column layout ✅, grouping ✅, inline editing ✅, tree grid ✅ | Done |
| 12 | Capture and records: QR codes, scanner, signature, activity log, chat | Done |
| 13 | Boards and workspace: kanban, command palette, notifications, recurring events, resources, Gantt | Done |
| 14 | Markdown, rich text and charts 2: Markdown editor and view, rich text editor, scatter, gauge, heat map, combined | ✅ Done |
| 15 | Project wizard: features and starters in `dotnet new stil-app`, and a wizard on the docs site | Done |
| 16 | Stil 1.0: API review, a public API baseline, migration notes and the 1.0.0 release | ✅ Done (`1.0.0` released 2026-11-12) |
| V2 | Version 2, Stil Sites: section blocks and page model (open source), a visual page builder and content tools (a hosted product) | V2.1 and V2.2 done, in `1.1.0`; V2.3 and V2.4 are the hosted product, outside this repository |
| 17 | Reach and polish: a docs site that search engines can read, and the CSS backlog | ✅ Done (released in `1.2.0`) |
| 18 | AI assistants: `llms.txt` on the docs site and `Stil.Mcp`, an MCP server that knows Stil's components, classes and tokens | In progress (18.1, 18.2 and the docs of 18.3 done, released in `1.3.0`; the templates and the trial are on hold) |
| 19 | Two ways in: a home page and docs that separate Stil CSS from Stil for Blazor, with every example as Razor or HTML | ✅ Done (on the docs site from `main`; the READMEs reach npm and nuget.org with the next release) |
| 20 | A file manager: `StilFileManager`, folders and files from a source you choose, on top of the tree view and the data grid | ✅ Done (released in `1.4.0`) |
| 21 | Keyboard and load polish: arrow keys between data grid rows, and docs code panels that stay open when WebAssembly starts | ✅ Done (released in `1.4.1`) |
| 22 | Why Stil?: a docs page on what Stil does differently, with proof for every claim, and when it is not the right choice | ✅ Done (in the READMEs from `1.5.0`) |
| 23 | Filter and sort builder: filters with AND and OR groups and sorting on several columns, in the data grid, saved and shared as links | ✅ Done (released in `1.5.0`, with the weather detour) |
| 24 | Maps without a map service: regions colored by data, points and bubbles, in a new package `Stil.Maps` | ✅ Done (released in `1.6.0`) |
| 25 | Drawing and image annotation: a drawing pad, and arrows, boxes and text on a photo or screenshot | ✅ Done (released in `1.7.0`) |
| 26 | Forms from JSON: forms as data, validated on both sides, with a generated editor | ✅ Done (released in `1.8.0`) |
| 27 | Compare versions: what changed in a text, a JSON document or a record | 27.1 done |
| 28 | Guided tour: steps that show a new user around an app | Planned |
| 29 | More charts: funnel, radar, treemap and sankey | Planned |
| 30 | Org charts and flows: an org chart, and a flow editor with boxes and arrows | Planned |
| 31 | Accessibility statement: how Stil meets EN 301 549, tested by hand as well as automatically | Planned (docs only) |
| 32 | A live demo: the demo app as WebAssembly on GitHub Pages | Planned |
| 33 | More languages: Icelandic, German, French, Spanish, Dutch, Polish and Estonian | Planned |
| 34 | E-mail templates: the e-mails an app sends as Razor components, with a text version | Built; the owner tries them in the e-mail apps before the release |
| 35 | Copy and share: a copy button, and a share button with the device's own menu or Stil's | Built; the owner tries it on phones before the release |

A phase is done when every item in it is checked. Items that need the
repository owner, and polish with no date yet, are listed separately at the
end, so they never keep a phase open.

## Where we are (1.8.0, Phases 0–17 and 19–26, V2.1 and V2.2 done, 18 in part)

Every package is published: `Stil`, `Stil.Charts`, `Stil.Maps`,
`Stil.Markdown`, `Stil.RichText`, `Stil.Mcp` and `Stil.Templates` on
nuget.org, at `1.8.0` once its tag is pushed, and `stil-css` on npm, still at
`1.4.1` (see the owner tasks). The docs site is hosted at
<https://dradwul.github.io/Stil/> as static pages rendered by
`docs/Stil.Docs.Host`, with a sitemap, and as Markdown for AI assistants
(`llms.txt`). Its "AI assistants" page shows how to use that and `Stil.Mcp`,
the MCP server for AI assistants. Its home page offers two ways in, Stil CSS or
Stil for Blazor, each with its own installation page; every example shows its
code as Razor or as HTML; each component page says whether it works with CSS
alone; and a "Stil CSS" section has the utilities, `stil.js` and the Bootstrap
migration guide. A "Why Stil?" page says what Stil does differently, with a
link to check each point, and when it may not be the right choice.

- **Stil CSS:** an npm package (`stil-css`). It is built with Lightning CSS
  from partials into `dist/stil.css` and `stil.min.css` (about 26 kB
  gzipped), plus the optional `stil.js` (24 kB gzipped) and the opt-in
  `stil-blocks.css` for websites (4 kB gzipped) and `stil-weather.css` for
  the weather (1.3 kB gzipped). The default font is Geologica (free, from
  Google Fonts). It has:
  - cascade layers;
  - a full `--stil-*` token set;
  - light and dark mode;
  - derived colors that stay WCAG AA for any brand color;
  - a scoped reset and base;
  - a 12-column grid;
  - Bootstrap-equivalent components;
  - about 900 utility classes;
  - a [Bootstrap migration guide](src/Stil.Css/MIGRATING-FROM-BOOTSTRAP.md).
- **Stil for Blazor:**
  - About 95 components, with a Blazor counterpart for every Stil CSS
    component:
    - Buttons, icons and badges.
    - Lists, tables, cards, alerts and accordions.
    - Form fields with EditForm validation and add-ons.
    - Navigation: navbar, nav, nav groups, breadcrumbs, pagination, tabs and
      dropdowns.
    - Layout, dialogs, drawers and toasts.
    - Data: a data grid, autocomplete, multi-select, date range, file upload,
      tree view, a file manager (with sources in memory and in a folder on
      the server) and KPI cards. A grid's clickable rows are one tab stop,
      with the arrow keys between them.
    - Weather: `StilWeather` in a line and `StilWeatherForecast` for days
      or hours, with weather icons, texts in the five languages and
      `StilWeatherCodes` for SMHI, WMO (Open-Meteo) and MET Norway codes,
      in the opt-in `stil-weather.css`.
    - Filters and sorts as data (`StilFilter`, `StilSort`), run as
      expression trees on `IQueryable`, saved as JSON and shared in a link
      (`StilFilterLink`), with a filter builder and a sort builder to make
      them, also in the data grid. The demo has an "Order views" page.
  - `IStilDialogService` and `IStilToastService`.
  - Theming with `AddStil()`, `StilTheme`, `StilHead` and
    `StilThemeProvider`.
  - Built-in texts in English, Swedish, Norwegian, Danish and Finnish,
    `AddStilLocalization()` for the app's own JSON texts, `StilLanguageSelector`
    and right-to-left support.
  - Forms 2: time and date-time pickers, sliders, rating, color picker,
    masked and PIN inputs, popover, stepper and wizard.
  - Layout and media: skeleton, splitter, carousel, image cropper, camera
    and PDF viewer.
  - Capture and records: QR codes and barcodes, scanning with the camera or
    a handheld scanner, signature pad, activity log and timeline, chat and
    comments; a drawing pad and an image annotator, whose drawings are images
    and data (`StilDrawing`).
  - Forms from JSON: a form as data (`StilFormData`, `StilFormJson`) with
    steps and conditions, shown by `StilJsonForm`, built with
    `StilFormEditor` and checked on the server by `StilFormValidator`.
  - Boards and workspace: kanban board, command palette, notification
    center, recurring events, resource schedule and Gantt chart.
  - Websites (`Stil.Blazor.Blocks`): page blocks (hero, sections, features,
    logos, stats, pricing, testimonials, FAQ, team, call to action, mega menu,
    footer, contact, post list and article); pages and sites as data
    (`StilPageJson`, `StilPage`, a generated `StilBlockEditor`, a site's
    theme and languages); and SEO (`StilSeo`, structured data, a sitemap and
    robots.txt).
  - 1551 bUnit tests in `Stil.Blazor.Tests`, and a public API baseline that
    the build guards.
- **Stil.Charts:** SVG line, area, bar (also with a line and a second value
  axis), donut, scatter, bubble and sparkline charts, heat maps and gauges
  that follow the theme, with 84 bUnit tests.
- **Stil.Maps:** maps drawn as SVG on the server, without a map service: the
  world, Europe, the Nordic countries and their regions, one country, or an
  app's own GeoJSON, with regions by value or category, pins and bubbles,
  clusters, zoom and a table, with 130 bUnit tests.
- **Stil.Markdown:** a Markdown view and editor on Markdig, with 12 bUnit
  tests.
- **Stil.RichText:** a rich text editor and view that store sanitized HTML or
  Markdown, on AngleSharp, with 22 bUnit tests.
- **Stil.Templates:** `dotnet new stil-app` (features, starters and a theme),
  and `dotnet new stil-site`, a website whose pages are JSON in a SQLite
  database, with a sitemap and robots.txt.
- **Docs:** `docs/Stil.Docs`, a documentation site with live examples, API
  tables (parameters and methods) and a theme builder. A test fails when a
  public component has no API table. Its search (Ctrl+K or "/") finds every page
  and the sections of each, and a list of all pages works without
  JavaScript.
- **Samples:**
  - `samples/Stil.Html/index.html` shows every CSS class.
  - `samples/Stil.Html/admin.html` is a dashboard built only with Stil CSS.
  - `samples/Stil.Html/site.html`, `blog.html` and `article.html` are a
    product site and a blog built only from the page blocks.
  - `samples/Stil.Demo` is an interactive Blazor app with a component
    gallery and an orders CRUD page built on `StilDataGrid`, with a
    dashboard and the week's delivery weather, a page with stores on a
    map, one that marks damage on a van, and a survey whose questions can be
    changed.
- **Groundwork:** [CONTRIBUTING.md](CONTRIBUTING.md) holds the conventions.
  CI checks the CSS build and contrast, then builds, tests and packs. It also
  tests the templates and runs the axe checks. Playwright screenshot tests run
  locally. [CHANGELOG.md](CHANGELOG.md) lists the changes in every package.
  A version tag publishes the NuGet packages, `stil-css` and a GitHub
  release; every push to `main` deploys the docs site.

### Known issues found in the first review

All ten are fixed.

| # | Issue | Fixed in |
| --- | --- | --- |
| 1 | Every component set its own `.stil-scope`, so a theme on a wrapper element never reached the components. | Phase 0: tokens are on `:root`, and components no longer add `.stil-scope`. |
| 2 | Token names had no prefix (`--primary-color`). | Phase 0: all tokens are `--stil-*`. |
| 3 | White text had 1.5–2.1:1 contrast on every default color except danger. | Phase 1: text on colors is picked automatically (at least 4.58:1), and CI checks every token pair. |
| 4 | Variant names were mixed (`error`, `alert`, `warning`, "Danger"). | Phase 0: `primary`, `secondary`, `success`, `danger`, `warning` and `info` everywhere. |
| 5 | Neutral colors were hard-coded, so dark mode was impossible. | Phase 1: all colors are tokens, and neutrals use `light-dark()`. |
| 6 | Links inside `.stil-scope` had padding, so inline links shifted. | Phase 2: links are underlined and have no padding. |
| 7 | There were no cascade layers, so app CSS had to win on specificity. | Phase 1: every rule is in a `stil.*` layer. |
| 8 | `StilCard` always rendered an `<h2>`, and `StilAlert` always used `role="alert"`. | Phase 3: `HeadingLevel`, and `role` is set by severity. |
| 9 | The Blazor demo copied the HTML showcase by hand. | Phase 3: the HTML showcase covers the CSS, and the Blazor demo covers the components. |
| 10 | There was no CI, and nobody had checked the package names. | Phase 0: CI was added. `Stil` (NuGet) and `stil-css` (npm) are free. |

---

## Phase 0: Decisions and groundwork ✅ Done

- [x] Naming rules:
  - `stil-` class prefix (`bttn` became `stil-btn`).
  - `--stil-` token prefix.
  - One variant vocabulary.
  - Blazor components named `Stil{Component}`, which render `stil-{component}`.
- [x] Scope model: `stil-*` classes work anywhere. Base element styles are
  opt-in with `.stil-scope` (on `<body>` for a whole app).
- [x] Browser support: the latest two versions of Chrome, Edge, Firefox and
  Safari.
- [x] GitHub Actions: build, test, pack, and verify the package contents.
- [x] Package names checked: NuGet `Stil` and npm `stil-css` are free.

## Phase 1: Tokens and theming engine ✅ Done

- [x] A full token set on `:root`:
  - Semantic colors, with optional `--stil-color-{variant}-contrast` and
    `--stil-color-accent` overrides.
  - Neutrals.
  - Font sizes, spacing, radius, shadow, focus ring, z-index and motion.
    Motion is off under `prefers-reduced-motion`.
- [x] Derived colors are computed where they are used, so a theme on any
  wrapper reaches them: automatic text color on colored backgrounds, an
  accent for links and focus rings, and hover shades.
- [x] Every rule is in `@layer stil.tokens, stil.reset, stil.base,
  stil.components, stil.utilities`.
- [x] Light and dark mode through `data-stil-theme="light|dark|auto"` and
  `light-dark()`. Stil defaults to light.
- [x] `tools/check-contrast.mjs` checks every token pair and the derived
  colors for WCAG AA in CI.
- [x] There are no hard-coded colors in components or showcases.

**Verified:** switching the palette (two tokens) and the mode re-themes both
showcases in light and dark mode.

## Phase 2: Stil CSS 1.0 (Bootstrap replacement) ✅ Done

- [x] The sources are split into partials and built with Lightning CSS into a
  committed `dist/`. CI fails if `dist/` is out of date.
- [x] A scoped reset and a new base (typography, underlined links, code,
  `kbd`, `hr`, `blockquote`, `mark`).
- [x] Layout: container, a 12-column grid with responsive columns, stack,
  cluster and sidebar layout.
- [x] About 900 utilities with Bootstrap names and responsive variants.
- [x] Components:
  - Buttons (solid, outline, ghost, sizes, icon, loading, toggle, group,
    close).
  - Forms (field, input, select, check, radio, switch, input group,
    validation).
  - Card, alert, badge, avatar and table.
  - Nav, navbar, breadcrumb, pagination and tabs.
  - Dialog, dropdown, tooltip, progress, spinner and toast.
- [x] A [Bootstrap migration guide](src/Stil.Css/MIGRATING-FROM-BOOTSTRAP.md).
- [x] The npm package is prepared (`src/Stil.Css/package.json`, name
  `stil-css`). Publishing it is an owner task (see the end of this file).

**Verified:** `samples/Stil.Html/admin.html` is a full dashboard built only
with Stil CSS, with no custom CSS. It was checked in light and dark mode,
narrow and wide.

**Changes from the plan:**

- The dropdown uses `<details>` instead of the Popover API, because CSS
  anchor positioning is not yet in every target browser.
- The tooltip is pure CSS.

## Phase 3: Stil for Blazor core ✅ Done

- [x] `AddStil()`, a global `StilTheme` written by `<StilHead />`, and
  `StilThemeProvider` for part of a page.
- [x] `StilButton`, `StilBadge`, and the shared `StilVariant`/`StilSize`
  enums.
- [x] Form fields with a label, hint, validation messages,
  `aria-describedby` and `aria-invalid`, inside or outside `EditForm`:
  - `StilTextBox`, `StilTextArea`, `StilNumeric`, `StilDatePicker`.
  - `StilSelect`, `StilCheckbox`, `StilSwitch`, `StilRadioGroup`.
  - `StilField`.
- [x] `StilCard`, `StilAlert`, `StilList` and `StilListItem` (a row with
  title, description and status badge).
- [x] `StilTabs`, `StilDropdown`, `StilTooltip`, `StilProgress`,
  `StilSpinner`.
- [x] `StilDialog` with `IStilDialogService`, and toasts with
  `IStilToastService`.
- [x] `stil.js`, which Blazor loads automatically. It makes dropdowns close
  on an outside click or Escape, also in static SSR.
- [x] 366 bUnit tests covering parameters, ARIA and keyboard behaviour. The
  render-mode support is documented in the Blazor README.

**Verified:** the orders CRUD page in `samples/Stil.Demo`:

- It lists orders with status badges and filters them with tabs.
- It creates and edits orders in a validated dialog form.
- It deletes through a confirm dialog.
- It shows a toast after each action.

All of this was tested in the browser, in light and dark mode.

**Changes from the plan:**

- The form fields wrap Blazor's built-in inputs instead of reimplementing
  `InputBase<T>`.
- `StilIcon` moved to Phase 4, because the icon strategy is still open.

---

## Phase 4: A Blazor component for every Stil CSS component ✅ Done

Goal: everything Stil CSS can render also has a Blazor component, so Blazor
users rarely need to write `stil-*` classes by hand.

- [x] **Icons:**
  - About 25 built-in icons, drawn by Stil (see the icon strategy below), in
    `src/Stil.Css/src/icons.json`. That file generates the `stil-icon-*` CSS
    classes and is embedded in the Blazor assembly.
  - `StilIcon` (`Name`, `Size`, `Label`, or child content) and
    `StilIcons` name constants.
  - `IStilIconProvider` for other icon sets, plus
    `StilLigatureIconProvider` for fonts such as Material Symbols.
- [x] **Navigation:**
  - `StilBreadcrumbs` (`Items` or `StilBreadcrumbItem` children).
  - `StilPagination` (`@bind-Page`, `PageCount` or `TotalItems`/`PageSize`,
    ellipses, `ShowFirstLast`, `HrefTemplate` for links in static SSR).
  - `StilNav`/`StilNavLink` (wraps `NavLink`; `Icon`, `Badge`).
  - `StilNavbar` with a mobile menu (`CollapseBelow`; new
    `stil-navbar-expand-*` CSS and `data-stil-toggle` in stil.js).
- [x] **Tabs, extended:** `@bind-ActiveId` with `StilTab Id`,
  `Appearance=Pills` (new `stil-tabs-pills` CSS), `KeepAlive`.
- [x] **Dropdown, extended:**
  - `@bind-Open`, which stays in sync when stil.js closes the menu, through
    the new `onstiltoggle` event.
  - `Items` with `StilMenuItem`.
  - `Disabled` and `DropUp` (new `stil-dropdown-menu-up` CSS).
  - Arrow keys, Home and End in the menu, from stil.js, so this also works in
    plain HTML.
- [x] **Content and layout:**
  - `StilTable<TItem>` + `StilColumn` (`Field`/`Format` or `Template`, `Align`,
    `Striped`, `Hover`, `Compact`, `Bordered`, `Responsive`, `Caption`,
    `EmptyContent`, `OnRowClick`, `RowClass`).
  - `StilAvatar`.
  - `StilAccordion` + `StilAccordionItem` (new `stil-accordion` CSS, one open
    at a time through `<details name>`, no JavaScript).
  - `StilGrid`/`StilCol`, `StilStack`, `StilCluster`, `StilSidebarLayout`.
- [x] **Forms and actions:**
  - `Prepend`/`Append` and `PrependText`/`AppendText` on `StilTextBox`,
    `StilNumeric`, `StilSelect` and `StilDatePicker`.
  - Fields also work without `@bind-Value`.
  - `StilButtonGroup` and `StilCloseButton`.
- [x] **Drawer:** `StilDrawer` (new `stil-drawer` CSS; `Position`, `Width`).
  It shares its modal logic with `StilDialog` through `StilModalBase`.

**Done when:**

- [x] Every component in Stil CSS has a Blazor counterpart. Utility classes
  are the exception: they are meant to be used as `class` on any component.
  The Blazor README has a table mapping each CSS class to its component.
- [x] The demo gallery shows every component, and the HTML showcase shows
  the new CSS (icons, lists, accordion, drawer, collapsing navbar, pill tabs,
  drop-up menus).
- [x] bUnit tests cover the parameters, ARIA and keyboard behaviour: 449
  tests.

**Verified in the browser:**

- The mobile navbar opens and closes, and closes after navigating.
- The drawer is modal, and Escape closes it.
- Pagination updates its binding.
- The dropdown's `@bind-Open` stays in sync when stil.js closes the menu on
  an outside click or after an item is chosen.
- The arrow keys move between the dropdown items and skip disabled ones.
- Only one accordion item is open at a time.
- The table pages and its rows are clickable.
- Input add-ons render next to the control.

**Changes from the plan:**

- Link tabs (`StilTab Href`) were dropped. Tabs switch content within a page;
  to navigate between pages, use `StilNav` (with `Pills`), which gives the
  correct semantics (`aria-current`).
- The dropdown has `AlignEnd` and `DropUp` instead of a `Placement` enum.
- `StilAvatar` has no `Alt`. `Name` is the accessible name, and the image is
  decorative.
- `StilButtonGroup` has no `Size`. Set `Size` on its buttons.
- The icon provider is `StilOptions.IconProvider`.

### Icon strategy (decided 2026-10-15)

- **Built-in set:** about 25 icons drawn by Stil, MIT-licensed like the rest
  of the project.
  - Inline SVG on a 24 × 24 grid with a 2px round stroke in `currentColor`,
    so the icons follow themes and dark mode.
  - No icon font, no external dependency, no third-party license to ship.
  - To add an icon, add it to `src/Stil.Css/src/icons.json` and add a
    constant to `StilIcons`. A test checks that the two match.
- **Plug in any set:** register an `IStilIconProvider`
  (`AddStil(o => o.IconProvider = …)`) or put markup inside `StilIcon`.
  Material Symbols (Apache 2.0), Lucide (ISC), Bootstrap Icons (MIT) and
  Heroicons (MIT) all allow commercial use. The app brings the set it wants,
  along with that set's license.
- **Plain CSS:** the same SVGs are `stil-icon-*` CSS mask classes.

## Phase 5: Data components ✅ Done

- [x] `StilDataGrid`, with `StilDataGridColumn` (bound to a property
  expression) and `StilDataGridTemplateColumn`:
  - [x] Column templates, formats, alignment and widths.
  - [x] Sorting by clicking a header (ascending, descending, none), with
    `aria-sort` and `InitialSort`.
  - [x] Paging with `StilPagination`, a row summary and a page-size choice.
  - [x] A filter row: "contains" for text (debounced), a choice for enums and
    bools.
  - [x] Single and multiple selection, with a select-all checkbox for the page
    and `ItemKey` to keep the selection across reloads.
  - [x] Virtualization with a sticky header.
  - [x] Server-side data through `ItemsProvider`. `StilDataGridRequest`
    can apply the grid's filters and sorting to an `IQueryable` (EF Core).
  - [x] Toolbar, caption, empty and loading states, `OnRowClick`,
    `RowClass` and `RefreshAsync()`.
- [x] `StilAutocomplete` (combo box) and `StilMultiSelect`, following the
  WAI-ARIA combobox pattern, with in-memory or debounced async search and
  EditForm validation.
- [x] `StilDateRangePicker`, which reports an end before the start as a
  validation error.
- [x] `StilFileUpload`: a drop zone with type, size and count checks.
- [x] `StilTreeView` (the WAI-ARIA tree pattern) and `StilNavGroup` for
  nested menus in a vertical nav. A group opens by itself when one of its
  links is the current page.
- [x] `StilStatCard`, a KPI card with a trend badge.
- [x] `stil.js` stops the keys that trees, tabs and pickers handle from also
  scrolling the page, submitting a form or closing a dialog.
- [x] Charts: decided to build them as a separate package in Phase 6, so the
  core stays small. Until then, use a chart library next to Stil.
- [x] CSS for every new component (`stil-data-grid`, `stil-combobox`,
  `stil-chip`, `stil-dropzone`, `stil-date-range`, `stil-stat`,
  `stil-tree`, `stil-nav-group`), shown in `samples/Stil.Html`, and the
  `file`, `folder` and `upload` icons.
- [x] Docs: the Blazor and CSS READMEs.

**Done when:** a typical business app screen (the demo's orders page) can be
built only with Stil.

## Phase 6: 1.0 release and ecosystem ✅ Done

- [x] A documentation site, `docs/Stil.Docs` (Blazor WebAssembly):
  - A page for every component group, each with live examples whose code is
    the exact source that runs, and API tables generated from the XML docs.
  - Get started, theming and render-mode guidance.
  - `docs.yml` builds and publishes the site to a folder in CI. It is not
    deployed anywhere.
- [x] An interactive theme builder: edit tokens live, then copy the CSS or the
  C# `StilTheme`.
- [x] Playwright tests in `tests/Stil.Visual`, run with the installed Edge:
  - Screenshots of every showcase section, the admin page, every demo gallery
    section, the orders page and open dialogs, menus and listboxes, in light
    and dark mode, on desktop and phone viewports.
  - axe-core checks (WCAG 2.1 AA) of the samples and the demo in both modes.
    They run in CI; the screenshot baselines are made on Windows.
- [x] A `dotnet new stil-app` template (`Stil.Templates`) with `Primary`,
  `ColorMode`, `Interactivity` (Server or None) and `IncludeSampleContent`.
  `templates/test-templates.mjs` builds five option combinations with
  `-warnaserror` from an isolated template hive, also in CI.
- [x] `Stil.Charts`, a separate package: line, area, bar (grouped, stacked,
  horizontal), donut and sparkline charts as SVG.
  - They render in static SSR and follow the `--stil-chart-*` tokens and dark
    mode.
  - Each chart is a `<figure>` with an `<svg role="img">`, a generated
    summary, a data table and native tooltips.
  - 67 bUnit tests.
- [x] Package metadata (authors, repository, icon, Source Link, symbols, XML
  docs), one shared version in `Directory.Build.props`, and a changelog.
  Publishing came later: a version tag publishes to NuGet (see the release
  flow below and in CONTRIBUTING.md).

**Verified in the browser,** in light and dark mode:

- The new docs pages: dialogs, drawer, toasts, progress, data grid
  (filters, selection, server-side data, virtualization), tree view keyboard,
  stat cards and charts.
- The charts on a phone: crowded labels are thinned and there is no sideways
  scrolling.
- The demo's new charts section.
- Apps generated with `dotnet new stil-app` were built (five option
  combinations) but not run in a browser.

**Changes from the plan:**

- The docs site is its own WebAssembly app instead of being built from the
  demo. The demo stays the place for the visual tests.
- Bool columns in `StilDataGrid` now show `TrueText` and `FalseText` in their
  cells too, not only in the filter.
- The showcase's code blocks can be focused, so keyboard users can scroll
  them. This was the one axe finding.

## Phase 7: Time and planning ✅ Done

Goal: a calendar, a week planner and an agenda that are easy to understand,
calm to use and look like the rest of Stil. What makes them stand out is
showing at a glance how busy a period is and where the free time is.

**Ideas that set it apart:**

- **Load at a glance:** every day in the month view gets a light tint by how
  full it is (the same tokens as Stil.Charts). Free and fully booked days show
  without a click.
- **Free time visible:** the week view shows a "now" line in the accent color
  and marks free blocks quietly. Clicking a free block creates an event there.
- **Calm density:** overlapping events cascade in the week, so every title
  stays readable. A busy day shows "+N more" in the month, and dots in a
  narrow month.
- **Nordic defaults that follow the culture:** the first day of the week, ISO
  week numbers and the 24-hour clock come from `CultureInfo`.

**Plan:**

- [x] An HTML example, `samples/Stil.Html/calendar.html`: a planner with a
  month, week and agenda view, a mini month, free time and calendar filters.
  On a phone it opens in the agenda; the chosen view is remembered.
- [x] Stil CSS: `stil-event`, `stil-calendar`, `stil-week` and `stil-agenda`.
  - Event colors are variants (`stil-event-{variant}`) or an own color
    (`--stil-event-color`).
  - The week shows any number of days and hours (`--stil-week-days`,
    `--stil-week-first-hour`, `--stil-week-hours`); the working day for load
    and free time is set by the page (08–17 in the example).
  - Tokens: `--stil-calendar-hour`, and `--stil-calendar-load` to override
    the busy tint.
  - `stil.js` adds the WAI-ARIA grid keyboard pattern to the month and fires
    `stilcalendaredge` at the edges. In a week with `data-stil-editable` it
    drags events to move, resize and create them and fires `stilweekedit`.
  - `stil-week-auto` turns a narrow week into an agenda of the same days.
  - A showcase section, Playwright baselines and axe checks of
    `calendar.html`.
- [x] `StilCalendar`: a month view that picks dates and shows events as chips,
  or dots in a narrow container. The keyboard moves past the edges of the
  month; changing months works with links in static SSR (`HrefTemplate`).
  `Mini` and `RangeStart`/`RangeEnd` give a small month next to a planner.
- [x] `StilWeekPlanner`: day, week and work-week views on a time grid, a
  cascade layout for overlapping events, free blocks, a now line, and drag to
  create, move and resize (`Editable`, interactive render modes). Clicking a
  free block also creates an event, so dragging is never required.
- [x] `StilAgenda`: events grouped by day, with the free gaps between them. A
  planner shows its days as an agenda in a narrow container, such as a phone;
  `AgendaWhenNarrow="false"` keeps the time grid.
- [x] One data model for all three, like the data grid: `Items`, plus
  `Start`, `End`, `Title`, `Variant`, `Color`, `Details` and `Draft`
  selectors. No event class of its own.
- [x] bUnit tests, a docs page, a demo section and Playwright baselines.

**Not in the first version:** recurring events (the app expands them into
occurrences) and time zone conversion (the calendar shows the times it gets).

## Phase 8: Language and localization ✅ Done

Goal: one setting makes every Stil component speak the app's language,
the app can translate its own texts with the same package, and users can
switch language themselves. Today about 100 built-in texts
(`PreviousText`, `FreeText`, `EmptyText` and so on, in 42 components) are
English defaults that an app has to override one by one. Dates, times and
week days already follow `CultureInfo`.

**Ideas that set it apart:**

- **Nordic languages built in:** English, Swedish, Norwegian (Bokmål),
  Danish and Finnish ship in the package, so a Nordic app needs no
  translation work.
- **Zero config:** the texts follow `CultureInfo.CurrentUICulture`. An app
  that already sets its culture gets translated components without touching
  Stil.
- **Parameters still win:** a text set on a component always beats the
  translation, so existing apps keep working.
- **App texts without resx:** the app's own texts live in plain JSON files
  and are read through the standard `IStringLocalizer<T>`. There is no
  Stil-specific API to learn, and code written against it keeps working
  with resx if the app ever moves away from Stil.
- **One package:** everything ships in `Stil`. The only new dependency is
  Microsoft's small `Microsoft.Extensions.Localization.Abstractions`, which comes along
  transitively.

**Plan:**

- [x] `IStilLocalizer`, with a default implementation backed by embedded
  JSON files for en, sv, nb, da and fi. JSON instead of resx means no
  satellite assemblies, which keeps WebAssembly and trimming simple. The
  text parameters default to `null` and fall back to the localizer. Format
  texts such as `HoursFormat` and `BookedFormat` are included, and so are the
  charts' generated summaries.
  - `AddStil(o => o.Texts.Add(…))` rewords texts or adds a language; an own
    `IStilLocalizer` can read them from anywhere, for example resx files.
  - The keys are listed on the docs page, and a test checks that every
    built-in language has every key with the same placeholders.
- [x] `AddStilLocalization()`, an opt-in JSON-based `IStringLocalizer` for
  the app's own texts:
  - It reads `Locales/**/*.json`, which the package embeds in the app
    (`build/Stil.targets`), so the same files work in Server, static SSR and
    WebAssembly.
  - Keys can be shared (`sv.json`) or per type (`Pages/Home.sv.json` for
    `IStringLocalizer<Home>`). Lookups fall back from the specific culture
    to the parent culture (`sv-FI` to `sv`) and then to the default language.
  - A missing key shows the key itself and logs one warning.
  - Format arguments work as usual (`L["Hello {0}", name]`), and keys under
    `"Stil"` override Stil's own texts.
- [x] `StilLanguageSelector`: a menu of the app's cultures (`Cultures`),
  each shown by its own name ("Svenska", "Suomi"). No flags, because flags
  are countries, not languages.
  - `stil.js` stores the choice in the standard ASP.NET Core culture cookie
    and in local storage, then reloads. The server reads the cookie with
    `UseRequestLocalization()`; WebAssembly apps call
    `StilCulture.ApplyStoredAsync()` before rendering.
  - Without the script, each link shows the page once in its language
    through `?culture=`.
- [x] Culture checks: numbers and dates in the data grid, the calendar and
  the charts' axes, tables and summaries follow the current culture; ARIA
  values and SVG coordinates stay invariant.
- [x] Right-to-left: everything works under `dir="rtl"`.
  - The switch knob uses a logical inset; drawers slide in from the right
    side, and tree and nav group chevrons turn the other way.
  - Tabs and tree views swap the left and right arrow keys in right-to-left
    cultures, and `stil.js` does the same in the calendar grid.
  - Arrow and chevron icons flip (`stil-icon-directional`).
  - An RTL section in the HTML showcase and the demo, with Playwright
    baselines.
- [x] The language selector in the docs site and the demo, translated demo
  texts through `AddStilLocalization()`, a docs page on localization, and a
  `Culture` option in `dotnet new stil-app` that sets up the localizer and
  a `Locales` folder.
- [x] bUnit tests for the fallback order (parameter, options, app texts,
  built-in language, English), the selector, the WebAssembly helper and the
  right-to-left keys. Unit tests for the JSON localizer: shared and per-type
  files, culture fallback, missing keys, format arguments and invalid JSON.

**Verified in the browser:** in the demo, choosing Svenska sets the cookie
and reloads with Swedish component texts, Swedish app texts and a Swedish
calendar; العربية turns the whole page right to left. In the docs site
(WebAssembly) the choice is kept in local storage and applied at startup.

**Changes from the plan:**

- No `MapStilCulture()` endpoint. It would need the ASP.NET Core shared
  framework, which a WebAssembly app cannot reference. `stil.js` writes the
  same cookie in the browser instead, which works in every render mode.
- The app's JSON files are embedded instead of read from disk or `wwwroot`,
  so there is one way that works everywhere.
- In Blazor components the arrow keys follow the UI culture's direction, not
  the `dir` attribute, since the server cannot see the DOM. Set `dir` from
  the same culture (`StilCulture.Direction()`).
- The tooltip keeps `left: 50%`: it centers the bubble, which is the same in
  both directions.
- A stacked bar chart's summary says "Totals range from …" in every language
  instead of building the word from `TotalText`.
- To hide a file upload text, set it to `""`; `null` now means the
  localized default.

**Not in the first version:**

- Languages beyond the five built-in ones (apps add them through
  `AddStil`).
- Plural rules: use separate keys or format strings.
- Reloading JSON files while the app runs.
- Translating the docs site itself.

## Detour: Lexend as the default font ✅ Done

A small change outside the phase plan: `--stil-font-family` is now
`'Lexend', sans-serif` instead of Didact Gothic.

- [x] The token in `tokens.css`, and the font link in the HTML samples, the
  demo and the docs site: `https://fonts.cdnfonts.com/css/lexend`. As before,
  the stylesheet never fetches fonts itself.
- [x] The docs (theming page, theme builder, CSS README).
- [x] Before and after screenshots, approved by the owner.

The logo keeps Didact Gothic: its text is drawn as outlines. The Playwright
baselines are unchanged, because the tests block external fonts and render
with the fallback font.

## Detour: Choosing a font ✅ Done

A small change outside the phase plan: pick the app's font when you create it
or in `AddStil()`, from a short list or any font on cdnfonts.com or Google
Fonts.

- [x] `StilFont` (a family and its stylesheet), with `StilFont.CdnFonts("…")`
  and `StilFont.Google("…")`, and `StilFonts`: Lexend, BR Cobane, BR Segma,
  BR Sonoma, BR Shape, Averral, Sukplena, TASA Explorer, Halcom, Utara,
  Geologica, and the display fonts BLOWREPH, Taster and WARM STORIES. A new ready-made font is one line in `StilFonts`; the
  theme builder lists it by itself.
- [x] `options.Font`: `<StilHead />` links the stylesheet and sets
  `--stil-font-family`. A theme's `FontFamily` still wins.
- [x] `dotnet new stil-app --Font …` (Lexend by default, `system` for none)
  and `--GoogleFont "…"`.
- [x] The theme builder previews the fonts; `samples/Stil.Html/fonts.html`
  shows them side by side.
- [x] The docs: the theming page, the Blazor, CSS and template READMEs.

The stylesheet still never fetches fonts itself. Each font's license is on
cdnfonts.com; some are free for personal use only, so the docs say to check
it.

## Detour: A free default font ✅ Done

A small change outside the phase plan. For a while the default was BR Shape,
but the BR fonts are commercial, and the copies on cdnfonts.com are not
clearly licensed for use in a product. A default that every app gets must be
free for any use, so the default is Lexend again (SIL Open Font License).

- [x] `StilFonts.Lexend` and the font link in the HTML samples, the demo and
  the docs site load Lexend from Google Fonts in weights 400 and 600.
  cdnfonts.com serves Lexend only in weight 400, so semibold was synthesized.
- [x] `--stil-font-family`, `dotnet new stil-app --Font`, the theme builder
  and `fonts.html` default to Lexend. BR Shape stays in `StilFonts`.
- [x] The docs and READMEs say the BR fonts are commercial.

The Playwright baselines are unchanged, because the tests block external fonts.

## Detour: Popups in the top layer ✅ Done

A fix outside the phase plan: an open list or menu was cut off by any parent
with `overflow`, such as a docs example, a scrolling card or a dialog.

- [x] stil.js moves open dropdown menus (`details.stil-dropdown`) and combobox
  lists (`.stil-combobox-popup` without `hidden`) to the top layer with
  `popover="manual"`, places them under their toggle or field (above when
  there is no room), and follows it on scroll and resize. Stil still opens
  and closes them; the DOM stays the same, so clicks and keys work as before.
- [x] It covers `StilDropdown`, `StilAutocomplete`, `StilMultiSelect` and
  `StilTimePicker` without changes to the components. Without stil.js the
  popups open in place, as before.
- [x] The docs workaround (examples that let popups overflow) is gone.

The date pickers use the browser's own picker, which is never clipped.

---

## Phase 9: Forms 2 ✅ Done

Goal: the inputs that business forms still lack, built on the same field
model as Phase 3 (label, hint, validation, `@bind-Value`, EditForm), and
following the culture from Phase 8.

**Plan:**

- [x] `StilPopover`: a panel anchored to a button, for pickers and rich
  hints. It uses the Popover API (so it works without JavaScript and in
  static SSR), and `stil.js` places it under or above the button. CSS
  `stil-popover`.
- [x] `StilTimePicker` (`TimeOnly`) and `StilDateTimePicker` (`DateTime`):
  typed input ("1430", "930") with a list of times in steps (`Step`),
  `Min`/`Max`, and the culture's clock.
- [x] `StilSlider` and `StilRangeSlider` (`@bind-Start`/`@bind-End`): steps,
  a formatted value label and min and max marks, as native
  `input type="range"`, so they work with the keyboard and in static SSR.
- [x] `StilStepper` and `StilWizard`: steps with a state (done, current,
  error), and a wizard that validates only the current step's fields before
  moving on.
- [x] `StilRating`: stars or another icon, read-only or editable, as a radio
  group.
- [x] `StilColorPicker`: the native color input, the hex code and swatches
  (Stil's palette by default), with a WCAG contrast hint.
- [x] `StilMaskedInput` (`Mask="00000000-0000"`, formatted while typing by
  `stil.js`) and `StilPinInput` (a one-time code).
- [x] CSS for all of them (`inputs.css`), built-in texts in the five
  languages, 34 bUnit tests, a docs page, a demo section and a showcase
  section.

**Done when:** a booking form (date, time, duration slider, rating) and a
three-step sign-up wizard can be built only with Stil. ✅

**Verified in the browser:** the popover opens under its button and closes
on an outside click; typed times and steps follow the culture; the masked
input and the code field format while typing, and `OnComplete` fires; the
wizard stops on a step with errors and marks it in the stepper; the section
works at phone width.

**Changes from the plan:**

- The PIN input is one field drawn as cells, not separate boxes, so paste,
  autofill and screen readers work as usual.
- The range is its own component, `StilRangeSlider`, so `StilSlider` keeps
  the plain field model (`@bind-Value`, EditForm validation).
- The color picker's contrast hint is computed in C# (black or white text,
  with the ratio) instead of reusing `derived.css`.
- The popover has no `@bind-Open`: opening it from code would need
  JavaScript. `OnToggle` reports its state.

## Phase 10: Layout and media ✅ Done

Goal: the layout pieces and media components that make an app feel
finished. Most are small, and several (skeleton, splitter) are used by the
later phases.

**Plan:**

- [x] `StilSkeleton`: placeholder shapes (text lines, a circle, a block) with
  a calm shimmer that stops under reduced motion. The data grid shows
  skeleton lines while its first rows load.
- [x] `StilSplitter`: two panes with a draggable separator, horizontal or
  vertical (nest them for more), min and max sizes, Enter to collapse and
  restore, keyboard resizing (the WAI-ARIA window splitter pattern), and
  `@bind-Size` to save the layout. The resizing is in `stil.js`, so it also
  works in static SSR.
- [x] `StilCarousel`: slides with previous and next buttons, dots, swipe,
  optional autoplay with a pause button that pauses on hover and focus and
  never runs under reduced motion. CSS scroll snap, so it also works without
  JavaScript.
- [x] `StilImageCropper`: crop and turn an image to a fixed aspect ratio
  (round for avatars), with zoom, keyboard nudging, and the result as a
  `StilImageData` (a data URL and bytes). `StilCameraCapture` takes a photo
  with the device camera into the same flow, or lets the user choose one.
- [x] `StilPdfViewer`: a PDF in the browser's own viewer inside a Stil frame
  (download, open in a new tab, print), with a clear message where the
  browser cannot show PDFs, and `ChildContent` for an own renderer.
- [x] CSS (`media.css`: `stil-skeleton`, `stil-splitter`, `stil-carousel`,
  `stil-cropper`, `stil-camera`, `stil-pdf`), the `camera` and `download`
  icons, built-in texts in the five languages, 14 bUnit tests, a docs page,
  a demo section and a showcase section.

**Done when:** the demo has a mail-like layout (splitter with a list and a
reading pane, skeletons while loading), a carousel, and an avatar that is
cropped and turned into an image to upload. ✅

**Verified in the browser:** the splitter resizes with the keyboard and
collapses with Enter, and the size is bound; the carousel's buttons and dots
work in the demo and in plain HTML; the cropper shows a round frame and
`CropAsync` returns a 256 × 256 PNG; the docs show a PDF in the browser's
viewer.

**Changes from the plan:**

- Cards and charts have no `Loading` parameter yet; wrap `StilSkeleton` in
  them. The data grid has it built in.
- The cropper keeps a fixed frame and moves and zooms the image behind it,
  the usual way for avatars, instead of a free frame. Free cropping can come
  later.
- The result of a round crop is a square image; show it round with CSS.
- The camera was checked in code and tests only: the preview browser has no
  camera. The fallback (choose a photo) is covered by a test.

## Phase 11: Data grid 2 ✅ Done

Goal: the data grid features that larger apps expect, without making the
simple grid harder to use. The phase is split into five parts that each end
with something usable, in this order, because later parts build on earlier
ones (group sums use the aggregates, editing uses the column layout).

**Done when (all parts):** the demo's orders page groups by status, edits a
row in place, exports CSV and remembers its column layout.

### Phase 11.1: Totals and export ✅ Done

- [x] Aggregates per column (`Aggregate="StilAggregate.Sum"`: sum, average,
  count, min, max, or `AggregateValue` for a total of your own) in a footer
  row over every filtered row, formatted like the column's cells.
- [x] `ExportCsvAsync()` and an export button in the toolbar (`ShowExport`):
  the filtered and sorted rows of every page, in the culture's list
  separator, with a byte order mark so Excel opens it right. Numbers have no
  thousands separators, and text that would start a formula is defused.
- [x] Server-side data: `StilDataGridRequest.Aggregates` lists the totals and
  `ComputeAggregates` computes them from the columns' properties (in the
  database with EF Core); the export pages through `ItemsProvider` 500 rows
  at a time.

**Done when:** the orders page shows the total amount under the grid and
exports the filtered orders to a CSV that opens correctly in Excel. ✅ (12
bUnit tests; the CSV was checked in tests, not opened in Excel.)

**Changes from the plan:** numbers are exported without the cell format's
thousands separators, so spreadsheets read them as numbers; dates and other
values keep the cell format.

### Phase 11.2: Column layout ✅ Done

- [x] Column resizing by dragging the header edge, and with the keyboard
  (arrow keys, Shift for bigger steps, Home and End), within `MinWidth` and
  `MaxWidth` (`ResizableColumns`, or `Resizable` per column).
- [x] Reordering by dragging a header (`ReorderableColumns`, or
  `Reorderable` per column); with the keyboard in the column chooser.
- [x] Frozen first and last columns (`Frozen="StilFrozen.Start"` or `End`),
  which stay in view while the grid scrolls sideways; the selection column
  stays with the frozen start columns.
- [x] A column chooser in the toolbar (`ShowColumnChooser`) that shows, hides
  and moves columns, and resets the layout (`Hideable` per column).
- [x] `@bind-Layout` (`StilDataGridLayout`: order, widths, hidden columns,
  sort), which serializes to JSON, so an app can save and restore it.

**Done when:** the orders page keeps its column widths, order and hidden
columns after a reload. ✅ (It saves the layout in local storage; checked in
the browser, with 8 bUnit tests.)

**Changes from the plan:** moving a column with the keyboard is done in the
column chooser (move earlier, move later) instead of on the header, so the
header keeps its keys for sorting.

### Phase 11.3: Grouping ✅ Done

- [x] Grouping by one or more columns (`@bind-GroupBy`, or the group chooser
  in the toolbar, `ShowGroupChooser`), with group headers that show the
  value and the count.
- [x] Group headers collapse and expand with the mouse and keyboard (Enter,
  Space, the left and right arrow keys); all groups at once from the toolbar.
- [x] Group sums from the column aggregates (11.1) in each group header,
  under their columns.
- [x] Paging counts groups' rows, and virtualization works with groups.
- [x] Server-side data: `StilDataGridRequest` carries the grouping
  (`GroupBy`), and `ItemsProvider` can return groups with their counts and
  sums (`ComputeGroups`).

**Done when:** the orders page groups by status with the count and the total
amount per status. ✅ (Checked in the browser, with 9 bUnit tests.)

**Changes from the plan:** the group menu is in the toolbar
(`ShowGroupChooser`), not in each header, so the headers keep their keys for
sorting and resizing. Paging counts the rows that show: a group that continues
on the next page repeats its header there, and the rows of a collapsed group
leave the pages.

### Phase 11.4: Inline editing ✅ Done

- [x] Row editing: an edit button (`StilDataGridEditColumn`), a double
  click, Enter or F2 turns a row's cells into Stil fields (text, number, date,
  choice, switch, or an `EditTemplate`), with Save and Cancel.
- [x] Validation with an EditContext and data annotations per row, with the
  messages next to the fields; Escape cancels.
- [x] `OnRowSave` (return false to keep editing, for example after a server
  error) and `OnRowCancel`; a new row at the top with `AddRowAsync()`.
- [x] Optional cell editing (`EditMode="Cell"`): click a cell, edit, and
  leave it (or press Enter) to save.

**Done when:** the orders page edits a customer and an amount in place, with
validation, and adds a new order as a row. ✅ (Checked in the browser, with 8
bUnit tests.)

**Changes from the plan:** the row's fields share an EditContext without an
EditForm, since a form cannot wrap table cells. The grid validates only the
fields of the edited columns, so a required property that the grid does not
show cannot block a save. The item is edited in place, and Cancel puts its
public properties back from a copy taken when editing started.

### Phase 11.5: Tree grid ✅ Done

- [x] `StilTreeGrid<TItem>`: the data grid's columns, sorting and formats
  for items with children (`ChildrenSelector`), with expand and collapse in
  the first column.
- [x] The WAI-ARIA treegrid pattern: `aria-level`, `aria-expanded`, and the
  arrow keys to move, expand and collapse.
- [x] Children loaded on demand (`LoadChildren`), with a loading state.
- [x] Aggregates (11.1) that roll up from children to parents.

**Done when:** the demo shows a cost-centre budget as a tree grid where
departments roll up into divisions. ✅ (The Budget page, with 10 bUnit tests.)

**Changes from the plan:** `StilTreeGrid` derives from `StilDataGrid`, so
it also filters (a match keeps the rows above and below it), edits and
exports. A parent's totals cover the rows below it that have no children of
their own, so its own values do not count twice. It has no grouping or
`ItemsProvider`; `LoadChildren` loads from a server instead. Playwright
checks of the treegrid were left out for now.

## Phase 12: Capture and records ✅ Done

Goal: components for apps that register things on the spot: check-ins at a
reception, deliveries in a warehouse, visits, inspections. Few component
libraries cover this, and it fits Stil's focus on calm, practical business
screens. The phase is split into six parts that each end with something
usable; the scanner demo needs codes to scan, and chat builds on the
activity log's data model.

**Done when (all parts):** the check-in demo works on a phone (camera), on a
desktop with a USB scanner, and with only a keyboard.

### Phase 12.1: QR codes and barcodes ✅ Done

- [x] `StilQrCode` and `StilBarcode`: generate QR codes and Code 128 / EAN-13 /
  EAN-8 barcodes as SVG in C#, with no dependency, so they render in static
  SSR, print sharply and follow the theme.
- [x] The encoders are public (`StilCodes`), for codes on a PDF or a label
  printer.
- [x] CSS (`stil-qr-code`, `stil-barcode`), built-in texts, bUnit tests and
  docs.

**Done when:** a QR code and each barcode format scan with a phone and print
sharply. ✅ (Every format and QR level decoded with ZXing, QR up to 2 000
characters with UTF-8 text; 19 bUnit tests.)

**Changes from the plan:** a value the format cannot hold shows a short
localized message instead of throwing, since codes often come from data.

### Phase 12.2: Scanning ✅ Done

- [x] `StilScanner`: reads barcodes and QR codes with the camera. It uses the
  browser's `BarcodeDetector` where it exists (Chromium, Android) and an
  optional decoder that the app registers elsewhere, so Stil ships no
  third-party code. Torch and camera switching, a scan sound, and
  `OnScan(code, format)`.
- [x] `StilScanInput`: an input that recognizes handheld barcode scanners
  (fast keystrokes ending in Enter), so a USB or Bluetooth scanner works
  without a camera. It works in every browser, and also as a plain text
  field.

**Done when:** a code from 12.1 scans with the camera on a phone and with a
USB scanner on a desktop. ✅ In a desktop browser: the scanner's fallback, and
fast (scanner) and slow (typed) keys told apart; 6 bUnit tests. The camera
and a USB scanner are checked on real devices by the owner.

**Changes from the plan:** the scanner has a field under the camera for a
typed code or a handheld scanner, so it also works without a camera or
`BarcodeDetector`. The docs show a ZXing decoder for Safari, Firefox and
desktop Chrome on Windows and Linux.

### Phase 12.3: Signature pad ✅ Done

- [x] `StilSignaturePad`: draw a signature with a finger, pen or mouse
  (pointer events, pressure where available). `Clear`, undo, and output as
  SVG, PNG and the points, with EditForm validation ("signature required").
  A typed name is the keyboard alternative. The docs state that it is a
  drawn signature, not a qualified electronic signature.

**Done when:** a form requires a signature, drawn or typed, and saves it.
✅ (The docs example: drawn with the mouse in the browser, saved as SVG and
PNG; 5 bUnit tests.)

**Changes from the plan:** the value is a `StilSignature` (strokes or typed
name, with the area's size) that is null until signed. SVG comes from C#, so
it also works on the server; PNG is drawn by the browser.

### Phase 12.4: Activity log and timeline ✅ Done

- [x] `StilActivityLog<TItem>`: a log of anything that happens (check-ins,
  status changes, comments, system events), from `Items` and selectors like
  the calendar: `Time`, `Title`, `Actor`, `Variant`, `Icon`, `Details`.
  - Grouped by day with relative times ("2 minutes ago", localized), filters
    by type and actor, search, and virtualization for long logs.
  - Live: new entries appear at the top without the list jumping, and are
    announced politely to screen readers.
- [x] `StilTimeline` is the compact form, for an order's history in a side
  panel.

**Done when:** an order's history shows as a timeline, and a live log takes
new entries without jumping. ✅ (The docs: an order's history, and a
reception log that takes new check-ins; 6 bUnit tests.)

**Changes from the plan:** `Time` is a local `DateTime`, like the
calendar's. The log keeps its place with the browser's scroll anchoring
(`overflow-anchor`) rather than script. `Now` fixes the clock.

### Phase 12.5: Chat and comments ✅ Done

- [x] `StilChat` and `StilComments`: a conversation or a comment thread on
  top of the activity log's data model, with avatars, own and others'
  messages, day separators, a composer (Enter sends, Shift+Enter breaks the
  line), attachments through `StilFileUpload`, and "is typing". Transport is
  the app's (SignalR or anything else); Stil only renders and raises
  `OnSend`.

**Done when:** two browser windows chat through the demo's own transport.
✅ In part: the docs chat with a simulated reply (typing, then an answer),
sent with Enter in the browser; 4 bUnit tests. Two windows over a real
transport come with the check-in demo (12.6).

**Changes from the plan:** `Title` is the message text, so the same items
work in the log and the chat. `StilComments` is `StilChat` in thread form,
where Ctrl+Enter posts. Attachments use Blazor's `InputFile` behind an
"Attach" button rather than the full `StilFileUpload` drop zone.

### Phase 12.6: Check-in demo ✅ Done

- [x] A demo page that combines them: a check-in desk that scans a badge or
  a QR code, asks for a signature, and writes the visit to the log.
- [x] CSS (`stil-scanner`, `stil-signature`, `stil-log`, `stil-timeline`),
  built-in texts in the five languages, bUnit tests and docs for every part.

**Done when:** the phase's own "done when" above. ✅ The demo's Check-in page
(`/check-in`, and `/check-in?as=host` for a host): with only a keyboard
(a typed code, a typed signature) in the browser, and in two windows that
share the log and the chat, with "is typing", through the app's own shared
service. The camera on a phone and a USB scanner on a desktop are checked by
the owner on real devices.

**Changes from the plan:** the chat between the reception and a host is part
of the demo, so 12.5's two windows are covered here. The page lists today's
visitors with their QR codes, to scan from the screen with a phone.

## Phase 13: Boards and workspace ✅ Done

Goal: the building blocks of planning and internal tools beyond forms and
grids. The phase is split into six parts that each end with something usable;
the resource view and the Gantt view build on the recurring events.

**Done when (all parts):** the demo has a task board, a command palette and a
resource schedule for meeting rooms.

### Phase 13.1: Kanban board ✅ Done

- [x] `StilKanban<TItem>`: columns of cards that move by dragging (stil.js,
  like the week planner) and with the keyboard (Space picks a card up, the
  arrow keys move it, Space drops it, Escape puts it back), announced to
  screen readers.
- [x] WIP limits per column, collapsible columns, and `OnCardMove` with a
  helper that applies the move to the app's list.

**Done when:** the demo has a task board where cards move by mouse, touch and
keyboard. ✅ The demo's Tasks page (`/tasks`): dragged with the mouse and
moved with the keyboard in the browser; 6 bUnit tests. Touch uses the same
pointer events, but is checked on a real device by the owner.

**Changes from the plan:** the board never changes the cards' DOM while
dragging; a copy follows the pointer and a line marks where the card lands,
so Blazor's rendering stays in step. The app applies the move
(`StilKanbanMove.ApplyTo`).

### Phase 13.2: Command palette ✅ Done

- [x] `StilCommandPalette`: Ctrl+K search over pages and actions, with
  groups, keyboard navigation and recent choices.

**Done when:** the demo opens a palette with Ctrl+K that goes to any page.
✅ (Opened with Ctrl+K in the browser, found Tasks by a keyword and went
there; 5 bUnit tests.)

**Changes from the plan:** the recent choices are kept in the browser's
local storage (`RecentKey`), so they survive a reload.

### Phase 13.3: Notification center ✅ Done

- [x] `StilNotificationCenter`: a bell with a list of unread items, built on
  `IStilToastService`, so a toast can also be kept for later.

**Done when:** a toast in the demo can be found again in the bell. ✅ (A
check-in's toast is kept under the bell in the navbar, checked in the
browser; 5 bUnit tests.)

**Changes from the plan:** the notifications live in a service of their own,
`IStilNotificationService`, which the toast service feeds (`keep: true` or
`KeepToasts`) and the app can add to directly. The panel is a native
popover, so it sits above everything and closes on an outside click.

### Phase 13.4: Recurring events ✅ Done

- [x] Recurring events in the calendar, agenda and planner: RRULE-style rules
  (daily, weekly on given days, monthly, with an end date or a count, and
  exceptions) expanded by Stil.

**Done when:** a weekly meeting shows in every view, with one occurrence
moved. ✅ (bUnit: a weekly series with one occurrence moved, in the agenda and
the month view, and one dragged in the week planner; 6 tests. The docs show a
daily standup and a team meeting every other week.)

**Changes from the plan:** a moved occurrence is the app's: `OnItemChange`
gives its original start (`Occurrence`), and the app adds the day to the
rule's `Exceptions` and a one-off item at the new time, as iCalendar does with
EXDATE and an override. Monthly rules repeat on the start's day of the month;
rules like "the second Tuesday" are left for later.

### Phase 13.5: Resource view ✅ Done

- [x] A resource view of the planner: rooms or people as rows over time, with
  the same dragging as the week planner.

**Done when:** the demo books meeting rooms in a resource schedule. ✅ The
demo's Rooms page (`/rooms`): a booking dragged to another room and time and
a new one dragged on an empty row, in the browser; the week planner's
dragging still works; 4 bUnit tests.

**Changes from the plan:** a component of its own, `StilResourcePlanner`, on
the calendar's data model, for one day at a time. stil.js's week dragging
takes a time axis across, so both views share it and its `stilweekedit`
event (the row's index in `Day`).

### Phase 13.6: Gantt view ✅ Done

- [x] A simple Gantt view with dependencies between tasks.

**Done when:** a small project plan shows as a Gantt chart with its
dependencies. ✅ The demo's Project page (`/project`) and the docs; 4 bUnit
tests.

**Changes from the plan:** `StilGantt` is a component of its own with days
as `DateOnly` (the end included), not a view of the planner. It shows the
plan and does not edit it; dragging bars is left for later.

## Phase 14: Markdown, rich text and charts 2 ✅ Done

Goal: writing formatted text and showing more kinds of data, both in the Stil
look and without large dependencies. Markdown comes first: it is smaller, it
is easier to store, compare and search than HTML, and the rich text editor
reuses its toolbar. The phase is split into five parts that each end with
something usable.

**Done when (all parts):** the demo's order page has notes written in
Markdown, a product description written in the rich text editor, and its
dashboard shows a gauge, a heat map of orders per hour, and revenue as bars
with a margin line.

### Phase 14.1: Markdown ✅ Done

- [x] `Stil.Markdown`, a package of its own on top of Markdig (BSD licence,
  the standard .NET Markdown library), so the core `Stil` package stays
  free of dependencies, as `Stil.Charts` does.
- [x] `StilMarkdown`: renders Markdown safely (raw HTML off, safe links) with
  Stil's typography: headings, lists, tables, code blocks, quotes, task
  lists. It works in static SSR.
- [x] `StilMarkdownEditor`: a text area with a Stil toolbar (bold, italic,
  heading, lists, link, code, quote) and keyboard shortcuts, and a preview
  beside it or in a tab. `@bind-Value`, EditForm validation (required, max
  length), and images through `StilFileUpload` (the app stores them and
  returns the URL).

**Done when:** a form saves notes written in Markdown and shows them safely.
✅ (The docs: notes written with the toolbar and Ctrl+B, previewed, saved
and shown; 11 tests, among them HTML, script and javascript: links kept out.)

**Changes from the plan:** the formatting lives in stil.js
(`textarea[data-stil-markdown]`), so it needs no round trip to the server and
Ctrl+Z undoes it. The typography is a new Stil CSS class, `stil-prose`, which
the rich text view will share. Markdig 1.4.2, the newest release that is at
least two weeks old.

### Phase 14.2: Rich text ✅ Done

- [x] `StilRichTextEditor`: bold, italic, headings, lists, links, quotes and
  code, with a Stil toolbar and keyboard shortcuts, on top of
  `contenteditable`. The output is sanitized HTML (an allow-list of tags), or
  Markdown. Works in EditForm (`@bind-Value`, required, max length) and pastes
  cleanly from Word and web pages.
- [x] `StilRichTextView`: renders saved HTML or Markdown safely, with Stil's
  typography.

**Done when:** a product description is written, pasted into from a web page,
saved and shown safely. ✅ (The docs: a product description formatted with
the toolbar, a web page pasted in, saved and shown; 22 tests, among them
Word and Google Docs pastes, scripts, event attributes and javascript: links
kept out.)

**Changes from the plan:** a package of its own, `Stil.RichText`, on
AngleSharp 1.8.1 (MIT) for parsing and on `Stil.Markdown` for Markdown, so
the core package stays free of dependencies. The sanitizer writes the HTML
anew from the parsed document and runs on the server for everything the
editor sends and the view shows; stil.js also cleans pastes in the browser
(`cleanRichText`). A clear formatting button was added to the toolbar.
`StilMarkdownRenderer.IsSafeUrl` is now public, so both packages share one
link check.

### Phase 14.3: Scatter and gauge ✅ Done

- [x] `StilScatterChart`, also as a bubble chart, in Stil.Charts with the same
  accessibility as today (summary, data table, tooltips).
- [x] `StilGauge`, for a value against a target, as an arc or a bar.

**Done when:** the docs show a scatter, a bubble chart and both gauges. ✅
(The charts page: stores by visitors and revenue in three groups, products
by price, margin and units sold, and gauges as half circles and bars with
targets and ranges; 8 new tests, 76 in Stil.Charts.)

**Changes from the plan:** the scatter chart takes `X`, `Y`, `Size` and
`Group` on the chart instead of series, since each item is one point; its
groups become series, so the legend, colors and empty state are shared with
the other charts. Its summary also tells whether Y tends to rise or fall with
X. The gauge is a `role="meter"` rather than an image, and `Ranges` (for
example poor, fair, good) color the value. Bubbles get room at the ends of
the axes, but never past zero.

### Phase 14.4: Heat map and combined charts ✅ Done

- [x] `StilHeatMap`, for example activity by weekday and hour (it can show the
  calendar's load).
- [x] Combined charts: bars and a line in one chart, with a second value axis.

**Done when:** the docs show orders per hour as a heat map and revenue as bars
with a margin line. ✅ (The charts page: four weeks of web shop orders by
weekday and hour, and revenue per month as bars with the margin as a line on
a percent axis; 8 new tests, 84 in Stil.Charts.)

**Changes from the plan:** no new chart type for the combination: a series in
`StilBarChart` takes `Line="true"`, and any series in a vertical line or bar
chart can take `SecondaryAxis="true"`, so line charts get the second axis
too. Stacked totals count the bars only, and stacked bars stay on the main
axis. The heat map is an HTML grid rather than SVG, so it fills any width; its
cells are tinted from 8% to 75% of the color, which keeps text in them
readable in light and dark mode. Without a `Value` it counts the items.

### Phase 14.5: Demo and docs ✅ Done

- [x] The order page's Markdown notes and rich text product description, and
  the dashboard's gauge, heat map and combined chart.
- [x] Docs, demo sections and bUnit tests for every part.

**Done when:** the phase's own "done when" above. ✅ (The demo's orders page:
the edit dialog has notes in a Markdown editor and a product description in
the rich text editor, a new Details dialog shows both, and above the grid
revenue per week has a margin line on a second axis, a gauge shows the share
delivered against a 60% target, and a heat map shows orders by weekday and
time of day. The gallery's charts section has a bubble chart. Docs and bUnit
tests came with each part.)

**Changes from the plan:** the orders have three-hour time slots in the heat
map rather than single hours, since 64 orders would leave most hourly cells
empty. An order's new time, cost and texts come from a second seeded
generator, so the existing demo orders are unchanged.

## Phase 15: Project wizard ✅ Done

Goal: starting a Stil app is choosing what it needs, not reading through
ninety components. Stil now has a project template, three extra packages
(`Stil.Charts`, `Stil.Markdown`, `Stil.RichText`), a theme builder and many
larger components (Gantt, kanban, calendar, chat, signature). A wizard puts
them together: pick a starter such as "finance" or "monitoring", tick the
features you want, set the theme, and get an app that already has them set up
with an example page each.

The wizard only fills in options of `dotnet new stil-app`, so the command line
and the wizard give exactly the same app, and the template stays the one place
that knows how a Stil app is set up. Whole websites built from blocks, in the
way of a site builder, are Version 2 below; the wizard is where they will
start too (V2.1).

**Done when (all parts):** an app made from the wizard's monitoring starter
with the Gantt chart and the Markdown editor added builds without warnings,
runs, and shows every chosen feature on a page of its own.

### Phase 15.1: Features in the template ✅ Done

- [x] `dotnet new stil-app --Features charts markdown richtext gantt kanban
  calendar …` (a multi-choice option; the option can also be repeated). Each
  feature adds what it needs and no more: the package reference, the
  stylesheet link, the `@using`, an item in the navbar's Features menu and one
  example page in `Components/Pages/Features/` that shows it with sample data.
- [x] The feature list covers the extra packages and the larger components:
  `charts`, `markdown`, `richtext`, `datagrid`, `calendar` (the week
  planner), `schedule` (the resource planner), `kanban`, `gantt`, `chat`
  (chat and comments), `activity`, `scanner`, `signature`, `commands` (a
  command palette in the navbar that finds every page) and `notifications` (a
  bell in the navbar), and `all`.
- [x] With `--Interactivity None`, the feature pages and the bell and palette
  get `@rendermode InteractiveServer` of their own, so every combination works.
- [x] `templates/test-templates.mjs` builds every feature on its own (and
  checks that nothing of the others is there) and all of them together, with
  and without interactivity, with `-warnaserror`; `--only` runs some cases.

**Done when:** every feature can be added on its own, and an app with all of
them builds and runs.

### Phase 15.2: Starters ✅ Done

- [x] `--Starter` with a few complete apps, each a set of features plus a
  layout, a menu and pages with realistic sample data:
  - `blank` (the default): today's app.
  - `admin`: lists and forms on the data grid, with export and an activity log.
  - `dashboard`: KPI cards, line and bar charts, a donut and sparklines.
  - `monitoring`: gauges, a heat map, sparklines, notifications and the
    activity log, refreshed on a timer.
  - `finance`: a budget, transactions in a grid with totals and export, bars
    with a margin line, and Markdown notes.
  - `planner`: calendar, kanban, Gantt and the resource schedule.
- [x] The sample data sits behind small interfaces (`IOrderService`,
  `ISalesService`, `IMonitoringService`, `IFinanceService`), registered in
  `Program.cs`, so an app swaps in real data without touching the pages. The
  planner's four pages keep their sample data in a list on the page, like the
  feature pages.
- [x] Each starter is checked with axe in light and dark mode, on every page
  and in the admin's edit dialog. It found one bug in a package: the task
  list checkboxes in `StilMarkdown` had no name (fixed).
- [x] `templates/test-templates.mjs` builds every starter with and without
  interactivity, and a starter with extra features.

**Done when:** each starter builds, runs and passes axe, and its pages work on
a phone.

### Phase 15.3: The wizard ✅ Done

- [x] A wizard on the docs site (New app, `/new-app`), built with `StilWizard`,
  in four steps: a starter (cards with a drawing of each), features (grouped,
  each with a line on what it adds and which package it brings; what the
  starter already has is ticked and locked), the theme (brand color, font,
  corners and color mode, with a live preview), and the project (name,
  interactivity and language, and a summary of the pages and packages).
- [x] The last step shows the `dotnet new install` and `dotnet new stil-app`
  commands with every choice that is not the default, ready to copy. The
  corner radius became a template option (`--Radius`), so the command carries
  the whole theme. Stil has no density setting, so there is nothing to carry.
- [x] A link to the wizard with the choices in its address, so a setup can be
  shared and opened again; it opens on the last step.
- [x] The wizard's example (the monitoring starter with the Gantt chart and the
  Markdown editor, and a theme) is a case in `templates/test-templates.mjs`;
  it builds without warnings, and it was run with every chosen feature on a
  page of its own. Every step passes axe in light and dark mode.

**Done when:** the phase's own "done when" above.

**Later, not in this phase:** downloading the app as a zip from the wizard. It
needs the template run outside the browser, so it waits for a server.

## Phase 16: Stil 1.0 ✅ Done

Goal: a `1.0.0` that apps can build on without surprises. Phase 6 prepared
the release flow, but the packages are still `0.1` previews, and before `1.0`
a minor version may break things. After `1.0`, breaking changes wait for
`2.0` (Semantic Versioning), so names and APIs are settled here, once.

**Done when (all parts):** `1.0.0` of every package is on nuget.org, the
public API baseline is checked in CI, and the migration notes cover every
breaking change since `0.1.0`.

### Phase 16.1: API review ✅ Done

- [x] Every public component, parameter, service and type, in all packages
  (211 types, read from the assemblies): the names follow a few rules, now
  written in the Stil for Blazor README, and the ones that broke them are
  changed together, as one list in the changelog (eight renames in .NET).
  Members that are public only for stil.js are hidden from IntelliSense; a
  Razor component cannot be internal, so `StilConfirmDialogContent` is hidden
  the same way.
- [x] The same review for Stil CSS: the class names follow
  `stil-{component}-{part}`, and the tokens `--stil-{group}-{name}`; the
  backdrop color and the variables that place events got such names. The
  stil.js exports that are public API are listed in the Stil CSS README; the
  others are Stil for Blazor's and may change.
- [x] Nothing was obsolete. `[Experimental]` makes every use a compiler error
  until it is suppressed, which is too much for a component; the device
  components (camera, scanner, signature), which are not yet checked on real
  devices, are marked experimental in the docs instead.
- [x] Kept as they are, on purpose: `Size` is a length on pictures and charts
  (`StilIcon`, `StilQrCode`, `StilGauge`), and `Min`/`Max` follow the input
  (a string on `StilDatePicker` and `StilNumeric`, which accept month, week and
  any number type; `DateOnly` and `TimeOnly` on the pickers built on them).

**Done when:** the list of breaking changes is in the changelog and every
package builds and passes its tests with them.

### Phase 16.2: Guard the API ✅ Done

- [x] A public API baseline per package (`PublicAPI.Shipped.txt` and
  `PublicAPI.Unshipped.txt` with the public API analyzers, set up for every
  package in `src/Directory.Build.props`), so CI fails when the public API
  changes without the baseline being updated: a missing or a vanished entry
  is a build error. The `0.1` previews never shipped a baseline, so all 3,000
  entries are in Unshipped until `1.0.0` moves them to Shipped (a release
  step in CONTRIBUTING.md). `tools/update-public-api.mjs` updates the lists
  from the command line.
- [x] A size budget in CI for `stil.min.css`, `stil.js` and the chart
  stylesheet, so they cannot grow by accident: `tools/check-size.mjs`, on the
  gzipped size, in `npm run check` (25, 24 and 4.5 KiB; today 23.0, 21.4 and
  3.8).
- [x] Migration notes from `0.1` to `1.0`: every rename and removal, with the
  new name next to the old, in `MIGRATING-TO-1.0.md`. Nothing was removed.
  The notes warn that an old parameter name still compiles (a component
  passes unknown attributes on to its element), and give one search for all
  the old names.

**Done when:** a renamed public parameter makes CI fail, and the migration
notes are linked from the README. ✅

### Phase 16.3: Release ✅ Done

- [x] A last accessibility pass. axe runs on every docs page (38 pages, light
  and dark) in CI now (`tests/Stil.Visual/tests/docs.spec.ts`). It found a
  chat time below 4.5:1 and scrolling boxes the keyboard could not reach,
  both fixed, and a docs page that never loaded (it showed itself as its own
  example). Every focus stop on every docs page was tabbed through: all have
  a name, and the PIN field and the PDF frame got the focus ring they lacked.
  Forms (validation), dialogs (focus in and back), the data grid (sorting,
  paging), the calendar (arrow keys), charts (names) and the editors
  (Ctrl+B) were checked with the keyboard only, in Edge and WebKit. A run
  with a real screen reader is an owner task (below): the names, roles and
  states were checked in the accessibility tree instead.
- [x] Browser check of the samples and the demo in Edge, Chrome and WebKit
  (Safari's engine), light and dark, desktop and phone: no script errors, and
  the drawers, dialogs, menus and grid editing work. On a phone, a closed
  menu, a hidden tooltip, a table and a toast example made pages scroll
  sideways; fixed. Playwright's Firefox does not start on the machine this
  was checked on, so Firefox is an owner task (below). WebKit on Windows
  draws Lexend's weight 600 as 400 (it ignores the weight axis of the
  variable font); Safari on macOS does not.
- [x] Version `1.0.0` in `Directory.Build.props` (and `stil-css` and the
  template's default `Stil` version), the changelog section, and the README
  status notes changed from "early preview" to stable. The public API
  baseline moved to `PublicAPI.Shipped.txt`. The screenshot baselines,
  stale since earlier phases (CI runs only the axe checks), were brought up
  to date after a review of every difference.

**Done when:** the phase's own "done when" above. Publishing the CSS to npm,
hosting the docs and pushing the tag are owner tasks (see the end).

---

## Version 2: Stil Sites (after 1.0)

Goal: Stil builds whole websites, not only apps and dashboards: marketing
pages, product sites and content pages, made from Stil blocks and edited
visually. Few Blazor libraries offer this. It is a product rather than a
component, so it comes in four steps that are each useful on their own, and it
starts once Phase 16 has released `1.0`.

Blocks and the page model (V2.1, V2.2) are open source and belong in `Stil`,
under the same MIT license as the rest. The builder and the content tools
(V2.3, V2.4) are a hosted product, Stil Sites, and are not developed in this
repository; they are listed here because they decide what the blocks and the
page model must support. Nothing released under MIT moves behind it.

### Phase V2.1: Section blocks ✅ Done

- [x] Ready-made page sections in CSS and Blazor: hero, feature grid, pricing
  table, testimonials, logo cloud, call to action, FAQ (on the accordion),
  stats band, team, contact, footer, a header with a mega menu, a blog list
  and an article layout.
- [x] Each block follows the theme and dark mode, works in static SSR, loads
  fast (no JavaScript where none is needed), and meets WCAG AA.
- [x] A starter template (`dotnet new stil-site`) for a product site, also
  offered as a "website" starter in the project wizard (Phase 15).

**Done when:** a product site with a home, pricing, blog and contact page can
be built from the blocks without custom CSS. ✅ `dotnet new stil-site` makes
one, and its `site.css` has no rules.

The blocks are opt-in: their CSS is a separate stylesheet,
`stil-blocks.css` (built next to `stil.css`, in the npm package and served
by the `Stil` package as `_content/Stil/stil-blocks.css`), so apps that do
not need them never load it. The Blazor blocks are in the `Stil` package,
namespace `Stil.Blazor.Blocks`. V2.1 comes in five parts:

#### V2.1.1: Sections and the first blocks ✅ Done

- [x] `stil-blocks.css` and `stil-blocks.min.css`, with a size budget (8 KiB
  gzipped for all of V2.1; 1.4 KiB now), served by the `Stil` package,
  added by `<StilHead Blocks />`, in the npm package (`stil-css/blocks`)
  and in the GitHub release.
- [x] Page sections (`stil-section`, muted and brand backgrounds, a section
  header with an eyebrow, title and lead), a hero (centered, or split with a
  picture), a feature grid, a call to action, a stats band and a logo cloud,
  in CSS and as Blazor components. Each section is a container, so the
  blocks size their type and columns to it, not to the window (they also
  fit a docs example or, later, the builder's preview). On the brand color,
  links, focus rings and buttons take colors that read on it; axe passes
  with all four sample palettes in light and dark mode.
- [x] A plain-HTML sample page built from them (`samples/Stil.Html/site.html`,
  in the CI axe checks), and a Website section in the docs (Sections and
  heroes).

#### V2.1.2: Selling ✅ Done

- [x] Pricing table (plans, a highlighted plan, a monthly/yearly switch),
  testimonials, an FAQ on the accordion, and a team grid, in CSS and as
  Blazor components. The switch is two radio buttons and `:has()`, so it
  works in static SSR and plain HTML; its texts are in all five languages.
  A card on the brand color (a plan, a testimonial, an accordion, a
  stil-card) keeps the page's colors inside. The sample site has all four,
  and axe passes in every palette, in light and dark mode, on both periods
  (2.2 KiB of the blocks' 8 KiB budget).

#### V2.1.3: Header, footer and contact ✅ Done

- [x] A site header with a mega menu (on the navbar and dropdowns, with the
  keyboard and on a phone), a footer with link columns, and a contact block
  (form, address and map link), in CSS and as Blazor components. The mega
  menu is a stil-dropdown, so Escape, outside clicks and the arrow keys work
  as in any dropdown; in a collapsed navbar stil.js now opens any dropdown in
  place inside the menu. The contact block's labels are translated, and
  three icons (mail, phone, map pin) were added for it. Checked with the
  keyboard in Edge and WebKit, on a phone, and with axe in every palette in
  light and dark mode with the menu open (2.7 KiB of the 8 KiB budget).

#### V2.1.4: Blog ✅ Done

- [x] A blog list (cards with picture, date, author and tags, and paging)
  and an article layout (title, meta, picture, `stil-prose` body, a table of
  contents and related posts), in CSS and as Blazor components. A card is a
  link as a whole (its title's link covers it), with a focus ring around the
  card; paging uses StilPagination with an HrefTemplate; related posts are a
  post list in a section. The table of contents sits beside the text and
  stays in view on a wide article (container query). The sample site has a
  blog and an article (`blog.html`, `article.html`), in the axe checks, and
  axe passes in every palette in light and dark mode (3.3 KiB of the 8 KiB
  budget).

#### V2.1.5: The site template ✅ Done

- [x] `dotnet new stil-site`: a product site with a home, pricing, blog and
  contact page built from the blocks, and a "website" starter in the docs
  wizard. The site renders on the server without interactivity: the blog
  pages through `?page=`, an unknown post answers 404, and the contact form
  is a server-checked form post. It takes the theme options of `stil-app`.
  Generated and run: every page passes axe in light and dark mode, works on
  a phone (the mega menu opens in place), and has one `h1`. Two template
  test cases build it with no warnings. The focus ring Blazor's
  FocusOnNavigate left on the `h1` is now hidden by Stil itself, for every
  app.

### Phase V2.2: Page model ✅ Done

- [x] Pages as data: a list of blocks with their settings, stored as JSON.
  `StilPage` renders a page from it, and blocks describe their settings so
  editors can be generated.
- [x] SEO and sharing: title, description, Open Graph and canonical links
  (`StilSeo`), a sitemap and robots endpoint, and structured data for
  articles.
- [x] A theme per site (`StilTheme` stored with the pages), and pages per
  language with the localization from Phase 8.

**Done when:** the starter site's pages come from JSON in a database and
score well in a Lighthouse SEO check.

Like the blocks, the page model is in the `Stil` package (namespace
`Stil.Blazor.Blocks`), with no server dependency, so it works in static SSR,
interactive Server and WebAssembly alike. V2.2 comes in five parts:

#### V2.2.1: Pages as data ✅ Done

- [x] A JSON page format (`StilPageData`, a versioned list of `StilBlockData`
  with each block's settings and items), read and written with
  `StilPageJson`.
- [x] A definition per block (`StilBlockDefinition`) that describes its
  settings and items (text, long text, choice, icon, image, link, list…), for
  every V2.1 block, in a `StilBlockCatalog` that apps add their own blocks
  to.
- [x] `StilPage` renders a page from its data, and `StilBlockView` one block.
  Twelve built-in types (the V2.1 blocks, a text section, and a contact block
  with an optional form post), your own types through `DynamicComponent`, and
  an unknown type renders nothing. Verified with 16 bUnit tests (JSON round
  trip, version refusal, every type rendered in order) and axe on the docs
  page in light and dark mode.

#### V2.2.2: Generated editors ✅ Done

- [x] `StilBlockEditor`: a form for one block's settings and items,
  generated from its definition (add, remove and reorder items), the
  ground the builder (V2.3) stands on. Every setting kind has its control;
  required settings are marked once emptied or with `ShowValidation`, and
  `IsComplete` checks a block. Verified with 12 bUnit tests, all twelve
  built-in types in the docs page's live preview, the focus by keyboard
  (move, add, remove), and axe in light and dark mode.

#### V2.2.3: SEO and sharing ✅ Done

- [x] `StilSeo` (title, description, canonical, Open Graph, robots) and
  structured data for articles, FAQs and the organization; a sitemap and
  robots.txt builder that a site maps to its endpoints. `stil-site` uses
  `StilSeo` on every page; its server-rendered HTML was checked as a
  crawler gets it (title, canonical with `?page=`, article dates, JSON-LD,
  `noindex` on the 404). Verified with 17 bUnit tests, among them JSON-LD
  that cannot close its script and robots.txt values that cannot add a
  rule.

#### V2.2.4: Theme and languages ✅ Done

- [x] A site's theme stored with its pages (`StilTheme` as JSON) and applied
  by `StilPage`; pages per language with `hreflang` alternates and the
  localization of Phase 8. `StilSiteData` with its theme, font and pages;
  `<StilHead Theme Font />` for the document; a page's built-in texts
  follow its language through a cascading culture. Verified with 8 bUnit
  tests (round trip, refused CSS injection, alternates, culture) and the
  docs page's site in two languages, with axe in light and dark mode.

#### V2.2.5: The starter site from a database ✅ Done

- [x] `dotnet new stil-site` renders its pages from JSON in a database, with
  the sitemap and robots endpoints, and passes a Lighthouse SEO check. The
  home page and pricing are page JSON in SQLite (Microsoft.Data.Sqlite),
  filled from `Data/site.json` on the first run and rendered by a
  catch-all `Page.razor`; the blog and the contact form keep their own
  routes. Blocks got a "page title (h1)" setting for a page without a hero.
  Generated and run: a page changed in the database changes on the site,
  `/sitemap.xml` lists the pages and posts, `/robots.txt` names it, and
  Lighthouse 13.6 scores 100 for SEO on the home page, pricing, the blog, a
  post and contact. The template's internal source name is now `StilWeb`,
  so it no longer rewrites Stil's own `StilSite…` names.

### Phase V2.3: The builder

- [ ] A visual editor: a canvas with the page, blocks dragged
  in from a library and reordered, and a settings panel generated from each
  block's settings (text, Markdown, images, colors, links).
- [ ] Undo and redo, a desktop and phone preview, drafts and publishing, and
  a history of published versions.
- [ ] Pages saved in the page model's JSON (V2.2), so a site made in the
  builder can also be rendered by any app with `StilPage`.
- [ ] Built with Stil's own components: splitter, wizard, popover, image
  cropper and the Markdown editor.

**Done when:** someone who does not code can build and publish the starter
site's home page in the builder.

### Phase V2.4: Content

- [ ] A media library: upload, crop, alt texts and reuse of images.
- [ ] A form builder: contact and sign-up forms from fields, with submissions
  in the activity log (Phase 12) and e-mail through a service the app plugs in.
- [ ] Blog posts and pages written in Markdown, with authors, tags and
  publishing dates.

**Done when:** the starter site has a blog and a contact form that are run
entirely from the builder.

---

## Phase 17: Reach and polish ✅ Done

Goal: Stil can be found, and its docs load fast. Today the docs site is a
WebAssembly app: a search engine sees an empty page, every address except
the home page answers with HTTP 404 (GitHub Pages serves `404.html`, which
is the app), and a first visit downloads the .NET runtime before it shows any
text. The fix keeps everything free: GitHub Pages and GitHub Actions, no
server. The phase also takes the small CSS items that have waited in the
backlog.

**Done when (all parts):** every docs page is static HTML with its content,
served with status 200 from GitHub Pages, and its live examples still work;
Lighthouse scores 100 for SEO and at least 90 for performance on the docs
home page and a component page; axe passes on every docs page in light and
dark mode; and the CSS items of 17.4 are in Stil CSS and Stil for Blazor with
tests and docs. Released as `1.2.0` (new classes and parameters, nothing
renamed).

### Phase 17.1: Roadmap housekeeping ✅ Done

- [x] The items of Phase V2.1 checked (the phase is done), `1.1.0` among the
  owner tasks, and "Where we are" brought up to `1.1.0` (the packages and
  `stil-css` are published, the docs site is hosted).
- [x] The CSS backlog's item "Carousel and popover" removed: Phases 9 and 10
  built both.

### Phase 17.2: Docs rendered on the server ✅ Done

- [x] The docs site as a Blazor Web App: each page is rendered to HTML on the
  server first, and the live examples become interactive with WebAssembly, as
  they are today. `dotnet run` still starts it locally.
- [x] JavaScript only after the first render (the theme, the language, the
  copy buttons, the examples that use `stil.js`), so rendering on the server
  never calls it. The language picked in the navbar still applies once
  WebAssembly starts; the HTML itself is English.
- [x] The Playwright docs test and its axe check run against it, as before.
  `docs/Stil.Docs.Host` renders the pages of `docs/Stil.Docs` (now its
  WebAssembly half) with the global render mode `InteractiveWebAssembly`.
  All 45 routes render on the server with status 200 and their `h1`, an
  unknown address answers 404, the language cookie picks the first render's
  language, and axe passes on all of them in light and dark mode. Until
  17.3, `docs.yml` exports only the home page (`tools/export-docs.mjs`,
  which also writes the files the server answers only as endpoints, such as
  the resource collection WebAssembly starts from); a static copy served as
  Pages serves it was checked: a deep link starts the site and its example
  works.

### Phase 17.3: A static export for GitHub Pages ✅ Done

- [x] `docs.yml` runs the site, fetches every route in `DocsPages` and writes
  each one as `path/index.html` under the `/Stil/` base, beside the
  WebAssembly files, so every page is a real file with status 200. `404.html`
  becomes a real not-found page, for unknown addresses only.
- [x] Every docs page gets a `StilSeo` (its title, its lead as the
  description, and its canonical address), and the export writes
  `sitemap.xml` and `robots.txt` with `StilSitemap` and `StilRobots`: Stil
  documents itself with its own SEO tools.
- [x] The exported site, served locally as Pages serves it, passes the docs
  axe test and Lighthouse (SEO 100, performance at least 90).
  Every page is written as `<path>.html` (Pages serves `/Stil/components/buttons`
  from it); the pages to export come from the sitemap the host builds from
  its routes. Rendering every page in WebAssembly at once scored 34–43 for
  performance, since WebAssembly drew the page again, so the runtime now
  starts on the visitor's first scroll, pointer move, key, touch or focus;
  the font shows only if it arrives in time (`display=optional`), which
  ended a layout shift. Measured on the home page, buttons, the data grid
  and the block editor: SEO 100, performance 94–98 on a phone and 100 on a
  desktop, no layout shift; axe passes on all 46 pages in light and dark
  mode, and no longer flakes while WebAssembly redraws. A page's lead is its
  `DocsHeader`'s `Description`, and `StilSeo` takes child content for the
  head elements a page adds. The static pages showed three faults that the
  redraw had hidden: the navbar brand was a link inside a link (fixed in the
  docs layout), `stil.js` loaded only with WebAssembly (the docs now load it
  first), and a data grid's resize handles took focus before they had a
  value (fixed in Stil: they take focus once `stil.js` has measured them).

### Phase 17.4: The CSS backlog ✅ Done

- [x] A neutral "on-color" button variant for buttons on colored bars and
  brand sections, in Stil CSS and as a `StilButton` option, with AA contrast
  on every palette.
- [x] A max-width scale (`stil-mw-*`: text, form, card and page widths) and
  a token for the offset of sticky elements under a sticky navbar.
- [x] Striped and animated progress bars (`stil-progress-striped`, still when
  the user prefers reduced motion), and the same as `StilProgress` options.
- [x] Left in the backlog: tooltips on elements that already use `::after`
  (they wait for anchor positioning in every target browser) and a 50–900
  scale per brand color (only if the utilities need one).
  The on-color button reads the surface's colors from `--_on` and
  `--_on-bg`, which `stil-bg-{variant}` now hands down like the brand
  sections, so its contrast is the surface's own in every palette (checked in
  the screenshots of the purple and sunset palettes too). A sticky navbar
  stays at the top while `stil-sticky-top` elements stop
  `--stil-sticky-offset` below it. The stripes are left out under a shown
  value, which needs the plain color. Verified with bUnit tests, axe on the
  showcase and the docs pages, and the updated button and progress
  screenshots.

## Phase 18: AI assistants

Goal: an AI assistant writes correct Stil code. Stil is new, so the models
behind assistants such as Claude Code, GitHub Copilot and Cursor do not know
it: they invent parameter names and CSS classes, or fall back to Bootstrap.
Two free fixes, with no server and no hosting:

- `llms.txt`, a plain-text summary of the docs that many assistants and
  crawlers already read, written by the docs export to GitHub Pages.
- `Stil.Mcp`, an MCP (Model Context Protocol) server. An assistant starts it
  on the developer's machine and asks it about Stil's components, classes,
  tokens and examples. It is a NuGet package like the others: a .NET tool of
  the package type `McpServer`, with a `.mcp/server.json`, started with
  `dnx Stil.Mcp` from the .NET 10 SDK and spoken to over stdio. It is built
  on the official C# SDK (`ModelContextProtocol`, 2.x; the version is checked
  when 18.2 starts).

The answers come from the same sources as the docs, so they cannot drift from
the code: the API tables' reflection and XML documentation (`ApiDocs`), the
embedded examples, the wizard's options (`ProjectSetup`) and the built
`stil.css`.

**Done when (all parts):** the docs site serves `llms.txt` and
`llms-full.txt`; `Stil.Mcp` is packed and tested with the other packages, and
answers in a real MCP client; the docs show how to add it to Claude Code, VS
Code and Visual Studio; and an assistant with the server builds a page in a
new `stil-app` that compiles and uses only parameters and classes that exist.
Released as `1.3.0` (a new package and new files, nothing renamed).

### Phase 18.1: `llms.txt` ✅ Done

- [x] The `v1.2.0` tag among the owner tasks.
- [x] `tools/export-docs.mjs` writes `llms.txt` in the format of
  [llmstxt.org](https://llmstxt.org/): Stil in a few sentences, how to install
  it, and a link to every docs page with its description, grouped as in
  `DocsPages`.
- [x] It also writes `llms-full.txt`: every page's text as Markdown, with its
  code examples and its API tables, in reading order, so one file holds the
  whole docs.
- [x] The links point at the hosted pages, the export checks that each one
  was exported, and the two files' sizes are measured and noted.
  As llmstxt.org suggests, every page is also written as Markdown beside its
  HTML (`components/buttons.md`, `index.html.md` for the home page), and
  `llms.txt` links to those. `tools/html-to-markdown.mjs` turns a rendered
  page's `<main>` into Markdown without a package: the live previews are left
  out and their source kept, API tables become Markdown tables, and every
  tab's panel is kept under its tab's name. The sidebar gives the groups and
  the page names, each page's `StilSeo` its description. `llms.txt` is 9 kB
  and `llms-full.txt` 435 kB (about 110,000 tokens, more than most
  assistants read at once, which is what `Stil.Mcp` is for). They are not
  listed in `robots.txt`, which has no field for them; the README links to
  both, and 18.3's docs page will. The project wizard's later steps render
  only once WebAssembly runs, so its Markdown has the starters but not every
  option; `Stil.Mcp`'s `new_project` will cover them. The home page's numbers
  were out of date (16 kB and 60 components): now 24 kB and about 95.

### Phase 18.2: The MCP server ✅ Done

- [x] `src/Stil.Mcp`: a console app on `ModelContextProtocol`, packed as a
  .NET tool of the package type `McpServer` with `.mcp/server.json`, so
  `dnx Stil.Mcp --yes` starts it and nuget.org shows how to add it. It
  references the four libraries, embeds their XML documentation, the docs
  examples and the built `stil.css`, and shares `ApiDocs` and `ProjectSetup`
  with the docs site (linked files, so they stay one).
- [x] Tools, each with a description that tells the assistant when to use it:
  - `list_components`: every component with its package, namespace and a one-line summary.
  - `get_component`: a component's parameters (type, default, required, description), its docs page and its examples.
  - `search`: components, CSS classes, tokens and docs pages that match a word.
  - `list_css_classes`: the classes of Stil CSS, filtered by a prefix (`stil-btn`, `stil-mw-`).
  - `list_tokens`: the `--stil-*` tokens with their default values.
  - `get_example`: the source of a docs example.
  - `new_project`: the `dotnet new stil-app` or `stil-site` command for a starter and features, and what to add to `Program.cs` and `App.razor` in an existing app.
- [x] An instruction text the server sends when an assistant connects: use
  Stil components and `stil-*` classes, not Bootstrap or inline styles, and
  look a component up before using it.
- [x] `tests/Stil.Mcp.Tests`: every tool is called through the SDK's client
  against the server over stdio, and the answers are checked (a known
  component's parameters, an unknown name, a class prefix, a starter's
  command).
- [x] CI builds, tests and packs it, and `release.yml` publishes it with the
  other packages.
  The server is built on `ModelContextProtocol` 2.4.0 and needs only the .NET
  10 runtime, so it is one package (3.6 MB) for every OS rather than one per
  platform. It shares `DocsPages` with the docs site too, and reads each docs
  page's title, description, API tables and examples from its `.razor`
  source. Razor components have no type summary in the XML docs, so a
  component's summary is its docs page's description, and `list_components`
  groups them by page. Two tools were added: `get_type`, for the enums,
  options and services that components take (`StilVariant`, `StilTheme`,
  `IStilToastService`), and `add_to_existing_app`, the setup of an existing
  app, which reads the Installation page's snippets. `get_component` also
  lists the values of the enums a component takes, and suggests names for an
  unknown one. The answers are Markdown. 15 tests start the server and call
  every tool; the packed server was started with `dnx` from a local source
  and answered. Two fixes in `ApiDocs` show in the docs' API tables too: the
  names that `<paramref>` and `<see langword>` stand for are no longer left
  out of a description, and a `void` return is written as such. Running the
  server locally set off the security software on the owner's work computer,
  so the MCP tests now run only on GitHub Actions and are skipped elsewhere
  (`[ServerFact]`), and 18.3's trial in a real client needs a computer where
  that is allowed.

### Phase 18.3: Docs and a real trial

- [x] A docs page, "AI assistants": what the server and `llms.txt` do, and how
  to add the server to Claude Code (`claude mcp add`), VS Code
  (`.vscode/mcp.json`) and Visual Studio, with nothing to install but the
  .NET 10 SDK. It is under Get started (`ai-assistants`), covers Cursor too,
  lists the server's tools, and says to check with IT before running the
  server on a managed work computer.
- [ ] `stil-app` and `stil-site` get an `AGENTS.md` and a `.vscode/mcp.json`:
  the conventions of the app in a few lines, and the server already set up.
  The template tests check both.
- [ ] A trial in a real client: an assistant with the server builds a page in
  a new `stil-app` (a form and a data grid) and in a new `stil-site` (a page
  of blocks). The result compiles and uses only parameters and classes that
  exist; what went wrong is fixed in the tool descriptions and noted here.
- [x] README, the package README of `Stil.Mcp`, CHANGELOG and "Where we are".

On hold: the templates part and the trial are not done on the owner's work
computer. The template tests build the generated apps in the Temp folder, and
the trial starts the server, and either may set off its security software.
Both wait for a computer where that is allowed.

---

## Phase 19: Two ways in, CSS or Blazor ✅ Done

Goal: a visitor sees at once that Stil is two things, picks the one they came
for, and from then on reads only what applies to them. There are two paths,
not three: Stil for Blazor includes the CSS, so "both" is the Blazor path.

Today the docs site leans on Blazor. The home page has one "Get started"
button; the choice between CSS and Blazor sits in two cards below it, next to
four stat cards and a list. Every example shows its Razor code only, so a CSS
user sees a button but gets no HTML to copy. The utilities, the grid,
`stil.js` and the Bootstrap migration guide are documented only in the
`stil-css` README on GitHub.

The rule for every part: less on the page, not more. Something is added only
if it replaces something or saves a visitor a click.

**Done when (all parts):** the home page offers the two paths before anything
else; each path has its own installation; a CSS user can switch every example
to HTML once and copy it; every component page says whether it works with CSS
alone; and the CSS reference is on the site.

### Phase 19.1: The home page and installation ✅ Done

- [x] The hero offers two choices, side by side, before anything else:
  "Stil CSS: for HTML and any framework" and "Stil for Blazor: components
  that include the CSS". Each has one line on what it is, its install command
  (`npm install stil-css` or `dotnet add package Stil`) and a link to its
  installation. They replace today's buttons and the two cards below.
  The choices are two cards right under a shorter lead, each with a button
  ("Install Stil CSS", "Install for Blazor"); they stack on a phone.
- [x] The rest of the home page shrinks: the stat cards and the "What you get"
  list become one short row or go away. "Build a theme" stays as a link.
  Both went; one muted line is left: no dependencies, the contrast checks,
  MIT, and "Build a theme".
- [x] Installation is split into two pages in "Get started": "Blazor" keeps
  `get-started`, its snippets and their names (`Stil.Mcp`'s
  `add_to_existing_app` reads them), and "CSS" is a new page with npm, a CDN
  link, the release files, `stil-scope` and the cascade layers. Each links to
  the other in one line. The sidebar says "Install CSS"
  (`get-started/css`, first, since Blazor is built on it) and "Install for
  Blazor", right before "New app". The CSS page adds `stil.js` and theming in
  a short list.
- [x] The links to the Installation page (READMEs, the docs, the template
  READMEs) point at the right one of the two. The README's install table
  links to both pages, the navbar's "Docs" goes to the home page instead of
  the Blazor installation, and `llms.txt` and `Stil.Mcp`'s
  `add_to_existing_app` name the Blazor page. The template READMEs did not
  link to it.

### Phase 19.2: Examples as Razor or HTML ✅ Done

- [x] An example's code panel has a "Razor | HTML" switch. The choice applies
  to every example on the site and is remembered in the browser, so a CSS
  user switches once. `DocsCodeChoice`, a scoped service, holds it and keeps
  it in local storage; every `DocExample` follows it at once.
- [x] The HTML is made from the example's rendered markup, so it cannot drift
  from the example. Blazor's `HtmlRenderer`, part of the framework, renders
  it; no new package. It is indented and cleaned up, and an id the component
  made up is kept short and stable. `ExampleHtml` renders it in the browser
  when HTML is chosen. A line that fits stays one line, a paragraph stays
  one line, and a block of elements gets a line for each. Ids from `StilIds`
  are numbered from 1 per example (`stil-tabs-1-tab-0`), and what only Blazor
  needs is left out: its internal event attributes, EditForm's `valid` and
  `modified` classes, the `action` it gives a form, a select's `value` and
  empty `class` attributes.
- [x] An example whose HTML needs `stil.js` (dropdowns, tabs, dismissible
  alerts) says so in one line under the code. An example that has no CSS
  equivalent (it keeps state, or uses a service such as toasts) has no HTML
  tab; the example says so with a parameter. The check reads the attributes
  and classes that `stil.js` acts on. The examples without HTML are one list
  in `ExampleHtml`, not a parameter on each example, so one file shows them
  all: whole folders (the data grid, calendar, charts, dialogs and toasts,
  pickers, and other components that are Blazor only) and some examples
  (tabs, whose hidden panels are empty until chosen, the time picker, the
  avatar cropper, the wizard and the live log). For those, the switch shows
  the Razor with "This example needs Stil for Blazor".
- [x] Some of the HTML is checked against `samples/Stil.Html`, which already
  uses the CSS on its own. The navbar, dropdowns and alerts match. 40
  examples on eight pages rendered without an error.
- [x] The Markdown copies for AI assistants keep the Razor code; whether the
  HTML goes into them too is decided by the size of `llms-full.txt` (435 kB
  today). The HTML is not added: it is rendered only in the browser, so the
  pages the export saves, and their Markdown, are as before.

### Phase 19.3: Which page is for whom, and the CSS reference ✅ Done

- [x] Every component page says under its title whether it works with CSS
  alone or needs Blazor ("CSS and Blazor", "Blazor only"), for example the
  data grid and the planner. One short label, from a parameter of
  `DocsHeader`, not a new section. The label is a badge ("Stil CSS and
  Blazor", "Blazor only"), and `DocsHeader` reads it from the page's entry in
  `DocsPages` (`DocsAudience`) rather than a parameter, so the 39 component
  and block pages are labeled in one list. 19 are CSS and Blazor and 20
  Blazor only. "Works with CSS alone" means without a script of your own,
  with `stil.js` where it says so: dialogs and drawers do (`<dialog>` and
  `data-stil-dialog-open`), so their page is CSS and Blazor and has a short
  "With Stil CSS alone" part with the HTML, since its examples are Blazor
  only. The examples of the Blazor-only block pages (pages as data, the
  block editor, themes and languages) joined `ExampleHtml`'s list.
- [x] A "Stil CSS" section in the sidebar with what is today only in the
  `stil-css` README: utilities, the layout grid, `stil.js` and its
  `data-stil-*` attributes, and the Bootstrap migration guide. The README then
  links to these pages instead of repeating them. The section, after "Get
  started", has three pages: "Utilities" (the breakpoints, the layout classes
  and the utilities), "stil.js" (every attribute, event and function, and
  what follows Semantic Versioning) and "From Bootstrap". The grid's
  examples stay on the Layout page. "From Bootstrap" shows
  `MIGRATING-FROM-BOOTSTRAP.md` itself, embedded and rendered with
  `StilMarkdown`, so the guide has one source; two facts in it were out of
  date (stil.js is 22 kB gzipped, not 3 kB, and Stil now has a carousel and
  popovers). The `stil-css` README went from 472 to 367 lines.
- [x] The search, the sidebar and the previous/next links include the new
  pages. The site has no search; the sidebar, the previous and next links,
  the sitemap, `llms.txt` and `Stil.Mcp` all read `DocsPages` or the pages.

### Phase 19.4: Docs and checks ✅ Done

- [x] The pages are checked in the docs dev server, on a phone width and in
  dark mode, and the Playwright docs test covers the switch in 19.2 (one
  test; it runs in CI). The test, "axe: docs example code as HTML", switches
  the first example on the Buttons page to HTML, checks its markup, that the
  next example follows, that axe finds nothing on the switched page, and that
  the Cards page opens with HTML. It is tagged `@a11y`, so CI's axe run
  includes it. It was not run on the owner's work computer; its steps were
  checked by hand in the dev server.
- [x] README, the `stil-css` README, CHANGELOG and "Where we are".
- [x] No package changes, so no release is needed: the docs site updates
  from `main`. `Stil.Mcp` reads the docs pages, so its next release has the
  new pages too. The `stil-css` README (shown on npm) and `Stil.Mcp`'s
  description of `add_to_existing_app` changed too, and reach npm and
  nuget.org with the next release.

---

## Phase 20: A file manager ✅ Done

Goal: an app shows, uploads and organizes files with one component, the way
people know from their computer: folders on the side, files in a list or as
tiles, breadcrumbs, and the usual actions. `StilFileManager` is built from
what Stil already has (the tree view, the data grid, the splitter,
breadcrumbs, the file upload, dialogs and toasts), and the files come from a
source the app chooses, so it works the same for files in a database, on
disk or anywhere else. Nothing to pay for: no cloud service and no new
package.

What is missing today: the tree view takes its children all at once, so a
big folder tree has to be read up front, and nothing ties the parts together
into a file manager with its keyboard, phone layout and errors.

The rules for the phase:

- **Blazor only.** The file manager keeps state and talks to a source, so its
  docs page is "Blazor only". Its CSS composes the existing classes; what is
  new stays small and fits the size budget of `stil.min.css` (25 KiB, 23.6
  used today), or goes in a file of its own as `stil-charts.css` does.
- **Every action works without a mouse:** dragging a file onto a folder has a
  "Move to" dialog beside it, and right-click is never the only way in.
- **The app decides what a user may do.** The file manager shows only the
  actions it allows, and the source has the last word, so a forbidden action
  fails safely even if the button was shown.
- **Not on this computer:** the template tests build apps in the Temp folder,
  so the phase adds no template feature. bUnit, the dev server and the docs
  are enough; the Playwright check of the docs page runs in CI.

**Done when (all parts):** an app can browse, open, preview, upload, create,
rename, move, delete and download files with the keyboard and with the mouse,
on a desktop and on a phone, from the source in memory and from a folder on
disk; bUnit covers each action and the errors; the docs page shows it with
the source in memory; and axe passes on it. Released as `1.4.0` (a new
component and new parameters, nothing renamed).

### Phase 20.1: The file source, and folders on demand ✅ Done

- [x] `IStilFileSource`, the one thing an app implements: list a folder,
  read a file, and create, rename, move, delete and upload. Every method is
  async, takes a `CancellationToken`, and reports a refusal or a missing
  file as a result the file manager can show, not as a crash.
  `StilFileEntry` describes a file or folder: path, name, folder or not,
  size, modified time and content type. Paths use `/`, and a name with `/`,
  `\`, `..` or a control character is refused. The result is
  `StilFileResult` (or `StilFileResult<T>` with a value): done, or a
  `StilFileProblem` (`NotFound`, `AlreadyExists`, `NotAllowed`,
  `InvalidName`, `TooLarge`, `Failed`) and a message. `StilFilePath` holds
  the rules every source shares: valid names (also not `.`, only spaces or
  longer than 255 characters), one form for a path (`/a/b`, or null for one
  with `..`, `//` or a trailing `/`), and `Combine`, `NameOf`, `FolderOf`,
  `IsInside` and `ContentTypeOf`. An upload never replaces a file.
- [x] `StilMemoryFileSource`, files kept in memory, for demos, the docs and
  tests. It is the reference for how a source behaves. Names are compared
  without regard to case, as on Windows and macOS. A list has the folders
  first, then the files, by name. It is set up with `AddFolder`, `AddFile`
  and `AddTextFile`, and has `ReadOnly` and `MaxFileSize` for trying out
  refusals. A rename or move keeps when a file was modified.
- [x] `StilTreeView` can load a folder's children when it is first expanded
  (a new parameter beside `Children`, such as `LoadChildren`), shows that it
  is loading, and keeps what it has loaded. The existing `Children` keeps
  working as before. The names and behaviour are the tree grid's:
  `LoadChildren`, `HasChildren` (whether an unloaded item gets a toggle) and
  `LoadingText`, with a spinner and `aria-busy` while it loads. Unlike the
  tree grid, `LoadChildren` may return null for "could not be loaded": the
  item stays collapsed and the next expand tries again, so a file manager
  can show its own message. Items in `ExpandedItems` are loaded too, so an
  app can open the tree down to a folder.
- [x] bUnit tests for the source rules (names, paths, refusals) and for the
  tree view's loading, including a load that fails. 50 new tests: 976 in
  `Stil.Blazor.Tests`.

### Phase 20.2: Browsing ✅ Done

- [x] `StilFileManager` with a folder tree and the files of the current
  folder side by side (a splitter), breadcrumbs, and a toolbar. On a phone
  the tree is in a drawer and the list fills the screen. The tree loads a
  folder's subfolders when it is opened (20.1) and opens itself down to the
  current folder; `@bind-Folder` follows and sets the folder. Without
  `@bind`, a new render of the app keeps the folder and view the user chose.
  Below `md` a "Folders" button opens the tree in a drawer, which closes when
  a folder is chosen.
- [x] The files as a list (the data grid: name with an icon, size, modified,
  sortable, with selection) or as tiles, with a thumbnail for images. The
  choice is a parameter and a switch in the toolbar. `View` with
  `@bind-View` (`StilFileView.List`, `Tiles`). Thumbnails are read from the
  source for up to 60 images in a folder, no larger than `MaxPreviewSize`.
  Sizes are B, KB, MB or GB in the culture's number format.
- [x] Opening a folder goes into it; opening a file raises `OnOpen`, and by
  default shows a preview in a drawer: images, PDF (`StilPdfViewer`) and
  text, with a download link for the rest. A row or tile opens with a click
  or Enter. `Preview="false"` leaves only `OnOpen`. A file over
  `MaxPreviewSize` (10 MB) is not read; the preview says so.
- [x] A search box filters the current folder; an empty folder and an empty
  search say so, and a folder that fails to load shows the error and a way to
  try again. The error is the problem in the user's language
  (`StilFileProblem` has a built-in text each). The file manager's 27 texts
  are in the five languages; `Label`, `RootText`, `SearchText`, `EmptyText`
  and `NoMatchesText` can be set.
- [x] The keyboard: the arrow keys move in the tree and the list, Enter
  opens, Backspace (or Alt+Up) goes to the parent folder, and focus is never
  lost after an action. The arrow keys move in the tree and between the
  tiles (one tab stop); in the list every row is a tab stop, as in any data
  grid with `OnRowClick`, so Tab moves between rows. After a folder opens,
  focus is on the files, and closing the preview returns it to the file.
- [x] Found on the way: a data grid row or cell got a focus, double-click or
  click handler with a null delegate when it did not need one (a row that is
  not in a tree grid, a cell that is not edited). Blazor gives such a handler
  an id anyway and throws when the browser fires it, so every click on a row
  of a grid with `OnRowClick` logged an error. The handlers are now added only
  when they are used.
- [x] A "Files" page in the demo app shows it with a source in memory. 15
  bUnit tests for the file manager and one for the grid fix: 992 in
  `Stil.Blazor.Tests`. The file manager's CSS is `files.css`, 0.4 KiB
  gzipped; `stil.min.css` is 24.0 of its 25 KiB.

### Phase 20.3: Changing files ✅ Done

- [x] New folder and rename, with the name checked as the source checks it;
  delete with a confirmation (`IStilDialogService`) that names what goes.
  The confirmation is the file manager's own dialog rather than
  `IStilDialogService`, so an app needs no `StilDialogHost` for it; the same
  dialog asks for a name, moves and uploads. A name the rules or the source
  refuse (not valid, taken) is shown at the field and the dialog stays open.
  Focus starts in the name, and Enter saves. The confirmation says
  "“readme.md” will be deleted", "The folder “Invoices” and everything in it
  will be deleted" or "3 items will be deleted".
- [x] Upload with `StilFileUpload`, or by dropping files on the list, with
  progress and the limits the app sets (size, type, count). `MaxUploadSize`
  (10 MB), `UploadAccept` and `MaxUploadFiles`; the progress is "Uploading 2
  of 5…". Files dragged from the computer over the files show a drop area,
  which is an `InputFile` laid over them, so the drop reaches it; it stays
  until the files are read.
- [x] Move by dragging files onto a folder in the tree, or with "Move to",
  a dialog with the folder tree. Download of a file. A selection is
  dragged together, and a folder in the list or the tiles takes a drop too;
  the folder under the drag is outlined. `stil.js` gets `data-stil-drag`,
  which gives a drag data, since Firefox does not start a drag without it.
  Download reads the file from the source and saves it with `stil.js`'s
  `downloadFile`, which now also takes bytes.
- [x] What a user may do is one parameter (such as `Actions`, with flags for
  upload, create, rename, move and delete); `ReadOnly` turns them all off.
  `StilFileActions` also has `Download`, which `ReadOnly` leaves on. Without
  an action that works on a selection, the list and tiles have no
  checkboxes. The selection's actions replace "New folder" and "Upload" in
  the toolbar ("2 selected · Move to · Delete"); Delete and F2 work on it
  from the keyboard.
- [x] A failed action (refused, missing, a name that is taken) shows a toast
  that says what happened, and leaves the list as the source has it. It is
  an alert at the top of the files rather than a toast, so it needs no
  `StilToastHost` and stays until it is closed; it lists each file that
  failed and why. What went well is announced in a live region ("2
  deleted."). After any change the folder is listed again and the tree is
  rebuilt from the source.
- [x] bUnit tests for each action, its keyboard path and its errors. 13 new
  tests: 1005 in `Stil.Blazor.Tests`. In the demo app, the folder, rename,
  move (with the dialog and by dragging), delete and both kinds of upload
  were tried in the browser.

### Phase 20.4: A folder on disk ✅ Done

- [x] `StilFolderFileSource`, for apps that run on a server: the files of
  one folder and below. No path can leave that folder: not with `..`, an
  absolute path, a link that points outside, or a name the OS treats
  specially. It takes size and type limits for uploads and never overwrites
  without being asked. Every part of a path must pass
  `StilFolderFileSource.IsSafeName` (the `StilFilePath` rules, and no device
  name such as `CON` or `nul.txt`, none of `<>:"|?*`, no trailing dot or
  space), the full path must be inside the folder, and no part may be a link
  (symbolic link or junction): links are not listed, and a path through one
  is `NotAllowed`. A delete removes links inside a folder without following
  them. Uploads have `MaxFileSize` and `AllowedExtensions`; an upload is
  written with `FileMode.CreateNew`, so a file that appears meanwhile is not
  replaced, and a refused or broken upload leaves nothing behind. Names
  compare as the OS does (without case on Windows and macOS, with case on
  Linux). Disk errors become problems: no access is `NotAllowed`, a missing
  part `NotFound`.
- [x] Tests for each way out of the folder, in a test folder the test makes
  in the repository's build output and removes afterwards (not in Temp).
  43 tests: 14 paths that try to leave the folder, 15 names the disk would
  treat specially, and the changes, limits and refusals. The test with links
  makes symbolic links, so it runs only on GitHub Actions (`[CiFact]`), like
  the MCP tests; the 42 others run here too. 1048 in `Stil.Blazor.Tests`.
- [x] The docs say plainly that a web app should not show a server's own
  folders to its users without its own sign-in and rules. The class's own
  documentation says it now, so it shows in an editor and in the API table;
  the docs page (20.5) says it too.

### Phase 20.5: Docs and release ✅ Done

- [x] A docs page "File manager" in the Data section, "Blazor only", with
  examples on the source in memory: browsing, the actions, a read-only view
  and a custom source in a few lines. API tables for the component, the
  source and the entry. Three live examples (browse and change, read-only
  tiles with `OnOpen`, uploads only with limits), a table of the source
  types (the docs' API tables list a component's parameters, so the source,
  entry, result and path rules are a table of their own), a folder on the
  server with the warning that the app decides who sees what, and a source
  over a database table. The examples work in WebAssembly on the docs site.
- [x] The Playwright docs test covers the page (axe, light and dark mode; it
  runs in CI). It reads the routes from the pages, so the page is in it
  without a change.
- [x] README, the `Stil` README, CHANGELOG and "Where we are". `Stil.Mcp`
  reads the docs pages, so it knows the file manager after the release.
- [x] Released as `1.4.0`; the owner pushes the tag. The version is `1.4.0`
  everywhere, the 153 lines of new public API moved to
  `PublicAPI.Shipped.txt`, and the changelog has its `1.4.0` section. The tag
  is among the owner tasks.

---

## Phase 21: Keyboard and load polish ✅ Done

Goal: two rough edges that phases 19 and 20 showed are smooth.

- **The data grid's rows.** A grid whose rows can be clicked (`OnRowClick`,
  single selection or row editing) puts every row in the tab order, so
  getting past a long list takes many presses of Tab, and the arrow keys do
  nothing. The tree grid already does it right: one row is a tab stop, and
  the arrow keys move between rows. The file manager's list is such a grid.
- **The docs' code panels.** The docs pages are rendered on the server, and
  WebAssembly starts on the first pointer move, scroll or key. When it starts
  it renders the examples again, so a code panel that a visitor opened
  before then closes again, and the page jumps. On a slow connection that is
  easy to run into.

The rules: no new package and nothing new on the owner's work computer;
bUnit, the dev servers and the docs build check it here, and the Playwright
docs test runs in CI.

**Done when (all parts):** Tab moves past the rows of a clickable data grid
in one step and the arrow keys move between them, in every mode that has
clickable rows, including the file manager's list; a code panel opened
before WebAssembly starts is still open after it; and bUnit and the docs
test cover both. Released as `1.4.1` (a change in behaviour, no new API).

### Phase 21.1: Arrow keys between data grid rows ✅ Done

- [x] In a data grid with clickable rows that is not a tree grid, one row is
  in the tab order: the focused row, else the selected one, else the first.
  ArrowUp and ArrowDown move to the row above and below, Home and End to the
  first and last row on the page, as the tree grid does. Enter still
  activates a row, and row editing's Enter and F2 still edit it. Unlike the
  tree grid, `stil.js` moves the focus in the browser at once and the grid
  follows it (a focus handler and the key keep `_focusedRow`), so fast
  presses on Blazor Server are not lost, and the grid never focuses a row
  itself, which could pull the focus back. Tried in the demo app: three
  quick presses of ArrowDown move three rows.
- [x] In a grid with several selected rows (`StilSelectionMode.Multiple`),
  Space on a focused row selects or deselects it, as its checkbox does.
  `stil.js` keeps Space and the arrow keys on a row from scrolling the page.
- [x] The keys work with paging, sorting, filtering and grouping (the rows
  shown), and with `Virtualize`. A cell being edited keeps its own keys.
  The rows are the shown ones (group headers are skipped); with `Virtualize`
  they are the rows the last load gave. While a row or cell is edited, the
  keys go to its editor.
- [x] The data grid docs say how the keyboard works; the file manager's
  keyboard text drops "every row is a tab stop". The file manager page and
  the `stil.js` page say it too.
- [x] bUnit tests for the tab stop, each key, Space and paging. Four new
  tests, and two older ones changed to the new rule (a clickable row now has
  a focus handler; one row is a tab stop): 1052 in `Stil.Blazor.Tests`.

### Phase 21.2: Code panels that stay open ✅ Done

- [x] A visitor's open code panels are remembered from the first render, and
  `DocExample` opens them again after WebAssembly renders the page. A panel
  that `ShowCode` opens stays open as before. Nothing the visitor sees closes
  by itself. The script in `App.razor` that starts WebAssembly also notes
  each example's panel as it opens and closes (by the example's name, in
  `data-example`), and `DocExample` asks for its own once, after its first
  render (`stilDocsCodeOpened`); from then on the panel is Blazor's, so
  going back to a page later does not open old panels. Between the new
  render and the answer the panel is closed for a moment, which Blazor
  rendering the page again makes hard to avoid. Tried in the dev server: a
  real click on "Code" before WebAssembly started, two panels opened from
  script, and leaving and coming back to a page.
- [x] The Playwright docs test opens a code panel before WebAssembly starts
  and checks that it is still open after (one test; it runs in CI). The
  Razor or HTML test from 19.4 no longer needs to open the panels again.
  The new test also runs axe with the panel open.

### Phase 21.3: Docs and release ✅ Done

- [x] CHANGELOG (the grid's keyboard under Changed) and "Where we are". The
  docs fix is under Fixed; the docs site has it from `main`, without the
  release.
- [x] Released as `1.4.1`; the owner pushes the tag. The version is `1.4.1`
  everywhere, and the changelog has its `1.4.1` section. No public API was
  added, so `PublicAPI.Unshipped.txt` had nothing to move. The tag is among
  the owner tasks.

---

## Phase 22: Why Stil? ✅ Done

Goal: a team that already uses an established component library, or is
choosing one, can see in a few minutes what Stil does differently, and when
it is not the right choice. Today the home page says what Stil is, but not
why someone would pick it over a library with years of use and a company
behind it.

The rules:
- The page names no other library. It says what Stil does, and shows it.
- Every claim links to where it can be checked: a docs page, an example, the
  theme builder, the CI checks or the changelog. No adjectives without
  proof.
- It is honest about what Stil is not yet: a young project with one
  maintainer, no paid support and .NET 10 only. Trust comes from saying it.
- Only docs: no new package, no new component and no release. The docs site
  has it from `main`; the README links reach npm and nuget.org with the next
  release.

**Done when (all parts):** a "Why Stil?" page is on the docs site, linked from
the home page and the README, it passes axe in light and dark mode, and
`llms.txt` has it.

### Phase 22.1: The page ✅ Done

- [x] A page "Why Stil?" (`/why-stil`) in "Get started", after
  "Introduction". Its sections, each short, each with a link to the proof:
  - **One design, two ways in.** Stil CSS works with plain HTML and any
    framework; Stil for Blazor is built on it. An app, its website and an
    older part in another stack can look the same.
  - **Your brand in a few tokens.** A handful of `--stil-*` properties
    theme everything, in light and dark mode, and the derived colors keep
    WCAG AA contrast for any brand color (the theme builder).
  - **Accessibility you can check.** The contrast checks in CI, axe on every
    docs page in both modes, keyboard rules (one tab stop per widget, arrow
    keys inside it) and the ARIA the components set.
  - **Lives next to other CSS.** Cascade layers, a `stil-` prefix and a
    scope, so Stil can come in one page at a time. The size budgets that CI
    guards.
  - **Texts in five languages.** English, Swedish, Norwegian, Danish and
    Finnish built in, the app's own texts in JSON, and right-to-left.
  - **Apps and websites.** Page blocks, pages and sites as JSON, and SEO, in
    the same design as the app.
  - **Works with AI assistants.** `llms.txt` and `Stil.Mcp`, so an assistant
    writes Stil's real components and classes.
  - **Free and stable.** MIT, no paid tier and no paid themes; Semantic
    Versioning, a public API baseline that CI guards, and a changelog for
    every release.
  - **When Stil may not be for you.** Stil is young (`1.0` in November 2026)
    and has one maintainer, with no paid support; fixes go into the newest
    version. It needs .NET 10. An app that works well with another library
    may gain little from a move; Stil's scope lets you try it on one new
    page first.
  - The two ways to start, as on the home page.

  Each section ends with "Check it:" and its links: docs pages, the theme
  builder, an example as Razor or HTML, and on GitHub the contrast checks,
  the axe test, the changelog and the source. Every claim was checked
  against the code first: the contrast checks cover the default colors in
  both modes and the derived colors for a range of brand colors, and CI runs
  them and axe on every push and pull request. Not every component page has
  an accessibility section, so the page says that the Blazor tests check the
  ARIA instead. Tried in the docs dev server: every internal link and anchor
  answers, no console errors, and no sideways scroll at 375 pixels.
- [x] The figures (sizes, components, languages, checks) are the ones the
  home page and the READMEs use, so they say the same thing: about 24 kB
  gzipped, about 900 utilities, about 95 components, 163 contrast checks and
  five languages.

### Phase 22.2: Links and checks ✅ Done

- [x] The home page links to the page (next to the two ways in), and so do
  the README and the `Stil` and `stil-css` READMEs. The home page has it in
  its line of facts, and the Introduction's "Next" link leads to it. The
  README and the `stil-css` README said "about 23 kB"; they now say 24, as
  the home page, the new page and the size check (24.1 KiB) do.
- [x] The Playwright docs test covers it (it reads the routes from the
  pages; axe in light and dark mode, in CI), and `llms.txt` and the sitemap
  have it. Checked with the docs export (`tools/export-docs.mjs`): 52 pages,
  the page in `sitemap.xml` and in `llms.txt` after "Introduction", and its
  Markdown copy (`why-stil.md`) has every section and link.
- [x] Tried in the docs dev server: the page, its links and its look on a
  narrow screen. CHANGELOG under Unreleased, and "Where we are".

---

## Detour: search on the docs site ✅ Done

A small change outside the phase plan, done between 23.2 and 23.3. The docs
site has 60 pages and no search: to reach the charts you scroll the sidebar.
Stil already has the tool for it, `StilCommandPalette` (Ctrl+K, recent
choices, keywords), and the docs site does not use it. The same detour puts
the filter and sort builders on the docs site, so they can be tried there
before the data grid takes them in 23.3.

The rules:
- No new package and no search service: nothing leaves the reader's
  browser, it costs nothing, and it works on GitHub Pages and offline.
- It is the docs site's own feature, built from Stil's components; Stil's
  packages change only if the work finds something missing in the palette,
  and then that is a change of its own, with tests.
- The keyboard, a screen reader and a narrow screen work as well as the
  mouse.

**Done when:** a key and a few letters reach any page of the docs site, and
any section once the headings are in; the builders can be tried on the docs
site; checked in the docs dev server and in the exported site. No release:
the docs site deploys from `main`.

### Detour D1: Search the pages ✅ Done

- [x] A search button in the docs navbar that looks like a search field on
  large screens ("Search the docs…" and the shortcut) and is an icon button
  on small ones. It opens `StilCommandPalette` with every page in
  `DocsPages`, grouped by section, with the recent ones first. Ctrl+K
  (Cmd+K on a Mac) and "/" open it from anywhere. The palette (`DocsSearch`)
  sits outside the navbar, whose folded part would hide the dialog on small
  screens, and the icon (`DocsSearchLink`) sits beside the menu button, the
  same size, in a top bar that sticks as a whole.
- [x] Keywords on the pages (`DocsPage.Keywords`): the words people search
  for that are not in the title, so "table", "grid" and "sort" find the
  data grid, "chart" finds every chart, and "modal" finds dialogs. The
  palette's own text match is used; nothing is fuzzy unless it is needed.
- [x] A large search field on the home page that opens the same palette:
  in the hero, above the two ways in, where it is seen first.
- [x] The first click works before WebAssembly has started (the pages are
  prerendered, and WebAssembly starts on the first interaction): the
  palette opens when it is ready, and the keys typed meanwhile are kept.
  Without JavaScript the button is a link to a new prerendered page that
  lists every page, which search engines can read too. A click with no
  pointer or key before it (a screen reader's) starts WebAssembly itself;
  if that takes over eight seconds, the list of all pages opens; and the
  focus goes back to the link when the search is closed.
- [x] No two pages share a title, and the all-pages list links to every
  page: the docs export checks both and fails otherwise, so CI checks them
  on every push (the docs have no test project; the palette is built from
  `DocsPages`, so every page is in it). Tried in the docs dev server with
  the mouse, the keyboard and at 375 px, in light and dark mode, and the
  export run here (53 pages).

### Detour D2: Search the headings ✅ Done

- [x] The docs export writes `search-index.json`: each sidebar page's h2
  and h3 headings with their anchors (403 headings, 6 kB gzipped), read
  from the prerendered HTML in `<main>`, without the examples' live
  previews, the theme preview, the pager and the start cards. The search
  loads it when WebAssembly has started and lists a section under its page
  ("Data grid › Virtualization") only when a search finds it, so an empty
  search still shows the pages: `StilCommand.SearchOnly`, new in Stil for
  Blazor. In the dev server, where there is no export, it searches the
  pages only.
- [x] The export fails when a heading has no id or two headings on a page
  share one, so the index cannot point nowhere. The examples' titles got
  ids (`example-row-editing`), and so did the From Bootstrap guide's
  sections and the theme builder's "Use the theme". "virtual" and "tokens"
  find their sections. "aria-sort" finds nothing: it is in the data grid's
  text, not in a heading, and the index has headings only.
- [x] Found on the way: the top bar had stopped sticking (D1 gave its
  wrapper `position: relative`, which overrode `stil-sticky-top`), and a
  section a link goes to was hidden under it. Both fixed, and between 992
  and 1200 px the navbar's search is an icon, as the wide field broke the
  bar into two rows. Tried in the docs dev server with the index copied in
  for the test (Enter goes to the section, below the bar) and without it,
  at 375, 1024, 1100 and 1280 px, and the export run here (53 pages). The
  exported site itself was not served here, as that needs a server on a
  new port; the dev server serves the file the same way.

### Detour D3: The builders on the docs site ✅ Done

- [x] A first "Filter and sort builder" page in the Data section (Blazor
  only), after the data grid: a list of orders with the filter builder, the
  summary in words, the sort builder, the rows they give, and the filter and
  sorts as JSON; then sections on the fields, running it in the database,
  saving it as JSON with `Validate`, and the two API tables. Tried in the
  docs dev server, so the filters run in WebAssembly (expression trees
  compiled in the browser): "is one of" shows the statuses as checkboxes,
  and the rows, the words and the JSON follow each change; no sideways
  scroll at 375 px. The export has the page, its Markdown copy and its seven
  sections in the search (54 pages). 23.5 completes the page with the data
  grid.
- [x] CHANGELOG under Unreleased (the docs site), and "Where we are" (the
  filters, the docs search and the test count).

---

## Detour: weather ✅ Done

A detour between 23.3 and 23.4, released with `1.5.0`. An app shows the
weather where people need to know what to wear or plan for, such as a week
schedule that shows each day's weather at the school (Skooli asks for this).
Stil has a sun and a moon but no clouds, rain or snow, and nothing that shows
a condition with a temperature.

The rules:
- Stil fetches nothing and needs no weather service. The app gets the
  forecast on its server and caches it, for example from SMHI (Sweden), MET
  Norway or Open-Meteo (the world), which are free; Stil shows it. Stil
  translates their codes, so each app does not have to.
- The icons are drawn like the others (24 × 24, 2 px round lines). They stay
  out of `stil.min.css` (24.2 of 25 KiB): Stil for Blazor draws icons inline
  anyway, and Stil CSS gets them in an opt-in `stil-weather.css`, as the
  page blocks are in `stil-blocks.css`.
- Every icon has a text for screen readers ("Rain, 4 °C") in the five
  languages, a temperature uses a real minus sign (−3 °C), and it works in
  static server rendering, without JavaScript.

**Done when (all parts):** the weather icons are in `StilIcons` and Stil CSS,
`StilWeather` shows a condition and a temperature in a line of text or a
table cell, `StilWeatherForecast` shows days or hours, codes from SMHI and
from the WMO table (Open-Meteo) become conditions, and bUnit, the docs and
the demo app show it. Released in `1.5.0` with Phase 23.

### Detour W1: Weather icons ✅ Done

- [x] In `StilIcons` and Stil CSS: `Cloud`, `CloudSun` (partly cloudy),
  `CloudMoon` (partly cloudy at night), `Fog`, `Drizzle`, `Rain`,
  `Sleet`, `Snow`, `Thunder`, `Wind` and `Thermometer`, next to `Sun` and
  `Moon`. They come from `src/Stil.Css/src/icons-weather.json`, which
  StilIcon reads with `icons.json`; the build writes their classes
  (`stil-icon-rain`) to `stil-weather.css`, with its own size budget.
- [x] Each one checked at 16, 24 and 48 px in light and dark mode next to the
  other icons; a test that every name in `StilIcons` has a drawing; the
  docs' Icons page lists them.

Done: the 11 icons are on the same 24 × 24 grid with 2 px round lines;
the ones with rain, snow, fog or thunder share one cloud, raised to leave
room below it. `stil-weather.css` is 0.7 KiB gzipped (budget 3 KiB, which
leaves room for W2's classes), and `stil.min.css` is unchanged.
`<StilHead Weather />` adds it, `stil-css/weather` on npm; the release and
the NuGet package carry it, CI checks it, and the MCP server lists its
classes. The docs' Icons page has a Weather icons section, and the
Built-in icons list leaves them out.

### Detour W2: StilWeather ✅ Done

- [x] `StilWeather`: an icon and a temperature in a line, for a calendar
  day, a table cell or a card. `Condition` (`StilWeatherCondition`: Clear,
  PartlyCloudy, Cloudy, Fog, Drizzle, Rain, Sleet, Snow, Thunder),
  `Temperature`, and `Low` for a day's range ("−2 / 4 °C"). `Night` shows the
  moon for clear and partly cloudy. `Time` puts a label first, such as
  "08" and "15" for drop-off and pick-up. `Unit` is Celsius or Fahrenheit,
  rounded to whole degrees; `Compact` shows "4°". `Label` replaces the
  condition's name.
- [x] Screen readers hear one text ("Rain, 4 °C"; with a time, "08: rain,
  4 °C"); the condition names are built in for the five languages.
- [x] `StilWeatherCodes.FromSmhi(symbol)` (SMHI's 27 symbols) and
  `FromWmo(code)` (the WMO table that Open-Meteo uses) give a condition, or
  null for a code they do not know. Tests for every code.
- [x] Classes in Stil CSS (`stil-weather`), so the markup works without
  Blazor; bUnit tests.

Done: screen readers hear the degrees in words ("08: Rain, −2 to 4
degrees", "1 degree"), not "°C", and the visible parts are aria-hidden.
`StilWeatherCodes.FromMetNorway` came along for MET Norway's symbol codes,
and `StilIcons.ForWeather(condition, night)` gives a condition's icon. The
`stil-weather` classes are in `stil-weather.css` (0.8 KiB gzipped), so
`StilWeather` needs `<StilHead Weather />`, as the blocks need `Blocks`.
The docs got the Weather page now (in a line, a week schedule with
drop-off and pick-up from SMHI symbols, a table, the codes and the HTML);
W4 completes it. 75 new bUnit tests.

### Detour W3: StilWeatherForecast ✅ Done

- [x] `StilWeatherForecast`: days or hours in a row that scrolls sideways on
  a narrow screen, or as a list (`Layout`). Each item
  (`StilForecastItem`) has a time, a condition, a temperature and, if
  given, a low, rain in mm and wind in m/s. Days are named ("Mon",
  "Today"), hours shown as "08:00", in the current culture. A list
  (`<ul>`) for screen readers, each item one text. `Source` names where the
  data comes from (SMHI and MET Norway ask for it).
- [x] bUnit tests; checked at 375 px and in dark mode.

Done: `Hourly` makes the items hours; a new day starts with its name
("Tue 00:00", on two lines in a narrow list), and today or the current
hour has `aria-current` (`Now` and `Culture` as on the calendars). The
row is a labelled region that the keyboard can scroll. Screen readers hear
"precipitation", not "rain" (it may be snow), nothing for 0 mm, and "1
meter" in the singular. A value that no item has is left out, and an
item without one keeps the columns. `SourceUrl` links the source,
`SourceFormat` changes its text. `stil-weather.css` is now 1.3 KiB
gzipped. The Weather page shows a week as a row (SMHI) and hours as a
list (MET Norway). 19 new bUnit tests.

### Detour W4: Docs and demo ✅ Done

- [x] A docs page "Weather" (Content): `StilWeather` in a week schedule
  (Monday to Friday, with drop-off and pick-up), `StilWeatherForecast` as a
  row and a list, the codes, and how to fetch and cache a forecast on the
  server (SMHI and Open-Meteo, with their terms); the icons on the Icons
  page. The demo's dashboard gets the week's weather. README, CHANGELOG
  and "Where we are".

Done: the page is under Data, next to the stat cards. "Fetching a
forecast" shows a service that gets SMHI's hours with `HttpClient` and
`IMemoryCache`, days and drop-off from those hours, and days from
Open-Meteo, and sums up the terms of SMHI, MET Norway and Open-Meteo as of
December 2026, with links. SMHI closed its `pmp3g` API on 31 March 2026;
the new `snow1g` gives the same symbols 1–27 as `symbol_code`, so
`FromSmhi` is unchanged, and its summary says so. The demo's orders page
shows a made-up week of delivery weather for a fixed date, so its
screenshot stays the same from day to day; the visual baseline of the
orders page needs updating (`npm run test:update`, run locally).

---

## Phase 23: Filter and sort builder ✅ Done

Goal: users build their own filters, such as "status is Open and the amount
is over 1000, or the customer starts with A", and sort on several columns,
in a data grid or anywhere else, and keep them for later. Today a data grid
filters each column on one text (contains) and sorts on one column.

The rules:
- No new package. A filter is data: it can be saved as JSON and shared in a
  link.
- A filter becomes an expression tree on `IQueryable`, so a database does
  the work (Entity Framework translates it) and the grid's `ItemsProvider`
  keeps working.
- Nothing changes for an app that does not use it: the column filters, the
  one-column sort and `StilDataGridRequest`'s `SortBy` stay as they are.
- The builder needs state, so it is Blazor only; its classes are in Stil CSS
  like every component's.

**Done when (all parts):** a user can build a filter with AND and OR groups
and a sort on several columns, apply them to a data grid (in memory and
through `ItemsProvider`), save them and open them from a link, with the
keyboard and a screen reader as well as the mouse; and bUnit, the docs and
the demo app show it. Released as `1.5.0` (new components and parameters,
nothing renamed).

### Phase 23.1: The model ✅ Done

- [x] `StilFilter`: a group (AND or OR) of rules and groups. A rule is a
  field, an operator and a value. `StilFilterField<TItem>` describes a field:
  its key, label, type (text, number, date, yes/no, choice) and how to read
  it from an item, taken from a grid's columns or listed by the app.
  `StilFilterField<TItem>.For(key, label, x => x.Amount)` gives the type
  from the property; an enum is a choice of its names, a string with
  options is a choice, and a type a filter cannot compare (a `Guid`) is
  refused. A rule's values are invariant text (`1200.5`, `2026-12-10`,
  `true`, an enum's name), so a rule fits in JSON and a link. A rule that
  is not filled in yet (`IsComplete`) is left out, so a half-written rule
  in the builder does not empty the list. The rules and groups are in the
  `Stil.Blazor.Components` namespace, with the grid. Taking the fields from
  a grid's columns is part of 23.3.
- [x] The operators for each type: equals, does not equal, contains, starts
  with, greater and less than, between, is empty, is one of. Also does not
  contain, ends with, at least, at most, is not empty and is none of: 15 in
  `StilFilterOperator`. Each field lists its own (`Operators`); is empty and
  is not empty only where a value can be missing. Text ignores case, as the
  grid's column filter does. Dates are whole days, so "is 10 December"
  matches a `DateTime` at 14:30; a `DateTimeOffset`'s days are in UTC. A
  negation (is not, does not contain, is none of) also lets items without a
  value through, written out so that memory and SQL give the same rows.
- [x] `ToExpression<TItem>()` gives an `Expression<Func<TItem, bool>>`, and
  `StilSort` (a list of keys and directions) gives an ordered query. A
  filter that names a missing field or a wrong value is reported, not
  thrown halfway through a query. `Validate` lists every problem
  (`StilFilterIssue`: an unknown field, an operator the field does not
  offer, or a value of the wrong type), and `ToExpression`, `ApplyTo` and
  `StilSort.ApplyTo` check the whole filter first and throw one
  `StilFilterException` with all of them, before any query is built. The
  expressions use only what EF Core translates (comparisons, null checks,
  `ToLower`, `Contains`, `StartsWith`, `EndsWith`, AND and OR); a test
  checks every operator of every type for that.
- [x] JSON in and out with `System.Text.Json`. bUnit tests for each
  operator on a list and through `IQueryable`. `StilFilterJson` writes
  operators and directions by name and leaves out empty values, so a
  filter is short; it reads comments and trailing commas, turns `null`
  lists into empty ones, and refuses JSON nested deeper than 32 levels. It
  uses source-generated serialization, so it works trimmed in WebAssembly.
  81 tests: 1133 in `Stil.Blazor.Tests`.

### Phase 23.2: The builder ✅ Done

- [x] `StilFilterBuilder`: one row per rule (field, operator, value), with
  the input that fits the type (text box, number, date picker, select,
  multi-select); add a rule or a group, nest groups (`MaxDepth`), remove.
  A summary in words ("Status is Open and …") above it. Yes/no and choices
  are selects, "is one of" is checkboxes in the options' order, and
  "between" has two inputs. A new field starts the rule again; dates say
  "is after" and "is before". The builder works on a copy and raises a new
  `StilFilter` on every change. Rules that are not finished or name an
  unknown field stay in the builder but not in the summary.
- [x] `StilSortBuilder`: the sort keys in order, each with its direction,
  moved up and down with buttons and the keyboard (not only by dragging).
  Each field is used once, the direction is in words by type ("A to Z",
  "Smallest first", "Newest first"), and a moved row keeps the focus (on
  the other button when it reaches an end).
- [x] Each group is a fieldset with a legend, changes are announced, and
  the texts are built in for the five languages. 67 texts per language, a
  small `filters.css` (`stil.min.css` 24.2 of 25 KiB), and the demo's
  orders page has a "Find orders" filter (the sort builder joins it with
  the data grid in 23.3). 33 tests: 1166 in `Stil.Blazor.Tests`.

### Phase 23.3: In the data grid ✅ Done

- [x] `Filter` and `Sorts` on `StilDataGrid` (two-way), and a toolbar
  button that opens the builders in a popover or drawer. Shift and a click
  on a header adds a column to the sort; the headers show the order.
  `ShowFilterBuilder` opens both builders in a drawer (a popover is too
  narrow for a rule's row), with a count of the rules in use; the changes
  apply as they are made, and "Clear filter and sort" and "Done" close it.
  Shift and Enter or Space work as Shift and a click. Only the first
  column's header has `aria-sort` (the pattern allows one); every sorted
  header shows its place, and its button says it ("sort 2, descending").
  The fields are the columns bound to a comparable property (the filter
  leaves out `Filterable="false"`, the sort the unsortable ones), or
  `FilterFields`, which may name properties that are not columns. A bound
  `Sorts` wins over `InitialSort`, and an `InitialSort` is reported to it.
- [x] `StilDataGridRequest` carries the filter and the sorts, and
  `ApplyFiltersAndSorting` applies them with the column filters (AND).
  `StilDataGridLayout` saves them. `Sorts` and `Filter` are init
  properties of the layout, so its constructor and a layout saved before
  keep working; `SortBy` and `SortDirection` are the first step. A grid
  whose filter needs the columns' fields waits for them before its first
  load, so an `ItemsProvider` never gets a request without the filter, and
  an error in such a load (a filter naming an unknown field) reaches the
  renderer instead of vanishing. The tree grid filters and sorts each level
  with them. The demo's orders page has the button instead of its own
  "Find orders" filter, and keeps both in its saved layout. 10 tests: 1177
  in `Stil.Blazor.Tests`; `stil.min.css` 24.2 of 25 KiB.

### Phase 23.4: Saved filters and links ✅ Done

- [x] A filter and a sort in the address (short and encoded) and back, so
  a view can be shared as a link. A docs example of saved views ("My open
  orders") that the app keeps where it wants.

Done: `StilFilterLink`. `Encode` writes a filter's JSON as base64url,
without unfinished rules, empty groups, values its operator does not use,
AND or the operator Is (reading puts them back), and gives null for a
filter without a complete rule, so `GetUriWithQueryParameters` leaves the
parameter out. "Status is Pending or Shipped" is 110 characters.
`EncodeSorts` stays readable, `-amount,customer`, and escapes a comma, a
percent sign or a leading minus in a key. `Decode` throws a
`FormatException` or a `JsonException`; `TryDecode` and `DecodeSorts`
never throw, and refuse text over 8,000 characters (and JSON nested over
32 levels, as before). The app reads them with `[SupplyParameterFromQuery]`
and checks them with `Validate`. No new component: an app's saved views
are its own data, so the docs show them as an example ("Saved views and
links" on the Filter and sort builder page), with a link that opens the
same view and a saved view in place of a link that cannot be read. 23
tests: 1308 in `Stil.Blazor.Tests`.

### Phase 23.5: Docs and release ✅ Done

- [x] The docs page "Filter and sort builder" (from Detour D3) with the
  data grid, saved views and links; a page in the demo app, README,
  CHANGELOG and "Where we are".
- [x] Released as `1.5.0`; the owner pushes the tag.

Done: the docs page has "In the data grid" (a grid with `ShowFilterBuilder`
and both bound, and an `ItemsProvider` on EF Core), and the Data grid page
links to it and names Shift and a click. The demo's "Order views" page
(`/views`) has built-in views and the user's own, kept in `localStorage`
and checked with `Validate` when read; the address follows the view
(`NavigateTo` with `replace`), "Copy link" copies it, and a link that cannot
be read shows a warning and the open orders. Its columns have the fields'
keys, so a header click and a link name the same sort. axe checks it in CI.
`GetUriWithQueryParameters` writes the comma between sorts as `%2C`; the
docs say so. The version is `1.5.0` everywhere, the 288 lines of public API
added since `1.4.1` moved to `PublicAPI.Shipped.txt`, and the changelog has
its `1.5.0` section, with the weather detour. The tag is among the owner
tasks. The packages need `Microsoft.AspNetCore.Components.Web` 10.0.16, and
the docs 10.0.16 too, for CVE-2026-136568 in `Microsoft.Extensions.Validation`
(under Security in the changelog).
A new test loads a grid's `Items` with a filter and a sort on its columns
(1309 in `Stil.Blazor.Tests`). Known: a grid whose bound filter uses the
columns' fields shows "Loading…" when prerendered or in static SSR, until
it is interactive; `FilterFields` avoids the wait.

---

## Phase 24: Maps without a map service ✅ Done

Goal: data on a map, with regions colored by a value (a choropleth), and
points and bubbles by latitude and longitude, without a map service, a key
or a cost. The map works offline, follows the theme and its light and dark
mode, and renders on the server.

The rules:
- A new package, `Stil.Maps`, since the map data is large and apps without
  maps should not carry it. The trusted publishing pattern `Stil*` covers
  it.
- Map data only from public domain or CC0 sources (Natural Earth is public
  domain), with the source and license in the repository.
- Downloading the data is new on the owner's work computer: before 24.1 the
  owner approves the download (the files, their source and size) or
  downloads them.
- No new npm or NuGet package: simplifying and projecting the shapes is our
  own code, in a Node script and in C#.
- Places, not streets: the map has borders, regions and places by latitude
  and longitude, and no roads or addresses. A place's card can link to a
  street map, so nothing reaches another service before a visitor clicks.
  Looking up an address is the app's job.
- The map is SVG rendered on the server, so it works in static SSR and its
  HTML works with CSS alone; tooltips, the keyboard and zoom need the
  package's script, which Blazor loads.

**Done when (all parts):** an app shows the Nordic countries' regions, Europe
or the world colored by its data, with a legend, points and bubbles, zoom,
and the same data as a table, with the keyboard and a screen reader as well
as the mouse; its own GeoJSON works too; and bUnit, the docs and the
Playwright test (in CI) cover it. Released as `1.6.0`.

### Phase 24.1: The data

- [x] A Node script in `tools/` reads the downloaded data, simplifies the
  shapes at a few levels of detail (our own Visvalingam code) and writes
  compact files: the world's countries, and the regions of Sweden (län),
  Norway (fylker), Denmark (regioner), Finland (maakunnat) and Iceland. The
  files hold longitude and latitude, not projected points: C# must project
  the pins and an app's own shapes anyway, so it projects these too (24.2).
- [x] The files are embedded in `Stil.Maps`, with a size budget that CI
  checks. Regions are keyed by their ISO 3166-2 code (`SE-AB`), with names
  in the five languages. The data has them in English and Swedish; the
  Norwegian, Danish and Finnish names are written by hand.

Result: 239 countries and 68 Nordic regions, 227 KiB gzipped in all. The
data is Natural Earth 5.1.2, with corrections that
`src/Stil.Maps/Data/README.md` lists: Norway's 15 counties of 2024, Denmark's
4 regions of 2027, Åland whole, and Crimea and Western Sahara by the
recognized borders. Known: ISO has no code for Region Østdanmark yet, so its
key is our own, `DK-OST`; check before `1.6.0`. The package is in CI but not
in `release.yml`, so a patch release does not publish it unfinished.

### Phase 24.2: Regions with values

- [x] `StilMap`: a map (world, Europe, the Nordics or one country), values
  by region key, a color scale from the theme's tokens (sequential,
  diverging or categories), a legend, labels, tooltips, `OnRegionClick` and
  selection.
- [x] One tab stop, with the arrow keys between regions (as phase 21's
  grid), each region named with its value, and a "Show as table" choice. A
  map alone is not accessible, so the table always exists.

Result: the world is drawn in the Natural Earth projection, and Europe and
the countries in an equal-area projection around their middle. Colors go in
steps with round limits (five by default) and not in a smooth scale, since a
step can be matched with the legend. A click selects the region and does not
move the map, so zoom gets its own buttons in 24.3. The docs page "Maps" is
there already, and grows until 24.5.

### Phase 24.3: Points, bubbles and zoom

- [x] Markers by latitude and longitude (label, value, variant), bubbles
  sized by value, in the map's projection.
- [x] Pins for "here we are" (offices, shops, warehouses): each kind has its
  own color and shape, never color alone, and an app can show one kind. A
  chosen pin opens a card with the app's own content (address, opening
  hours, a link to a street map).
- [x] A list of the places tied to the map: choosing in one chooses in the
  other, and the list has every place for the keyboard and a screen reader.
- [x] Pins close together become one with their number ("5"), and split as
  the map zooms in.
- [x] Zoom with buttons for in, out and the chosen region, and with keys (a
  click chooses a region, 24.2). The mouse wheel zooms only with Ctrl, so
  the page still scrolls.

Result: `Places` with `StilMapPlace` (which an app can derive from) and
`StilMapKind`. The zoom and the clusters run in the browser, in the
package's own script (`Stil.Maps.lib.module.js`, 6.9 KiB gzipped, for a
`<stil-map>` element), so `stil.js` is as before the maps. The zoom ends at
12 times, since the shapes have no more detail. Places at the same spot open
in a ring. On a static page the map zooms and shows its tooltips, but
choosing a place needs an interactive render mode.

### Phase 24.4: Your own map

- [x] An app's own GeoJSON (sales districts, municipalities, a floor plan)
  with the same features, and docs on making one with the script.

Result: `StilMapArea.FromGeoJson`, for longitude and latitude or a flat plan.
The simplifying moved from `make-maps.mjs` to `tools/simplify-map.mjs`, one
file that an app can take by itself; the maps in the package came out the
same, byte for byte. The docs' example is Sweden's counties joined to four
districts with it: 41 MB to 32 kB.

### Phase 24.5: Docs and release ✅ Done

- [x] A docs page "Maps" with examples (sales by Nordic region, "Find us"
  with offices and shops, the world), a page in the demo app, README and
  the `Stil.Maps` README, CHANGELOG and "Where we are".
- [x] `Stil.Maps` in `release.yml` and in the lists of packages (README, the
  docs, `llms.txt`), and the ISO code for Region Østdanmark checked.
- [x] Released as `1.6.0`; the owner pushes the tag.

Result: the demo's "Stores" page (`/stores`) has sales by region, every
store as a pin, a choice of country and measure, and a table that follows
the chosen region. axe checks it in CI, also with a region and a store
chosen, and the docs page as every other. `Stil.Mcp` knows the maps too.
ISO 3166-2 still has the five regions from 2007 and no code for Region
Østdanmark (checked 2026-12-22), so `DK-OST` stays; if ISO gives it a code,
the map can take both keys. Checking the page with axe found two older
faults, both fixed: `code` in an alert had too little contrast, and the
docs' API tables could not be scrolled with the keyboard. The 203 lines of
public API moved to `PublicAPI.Shipped.txt`. The tag is among the owner
tasks.

---

## Phase 25: Drawing and image annotation ✅ Done

Goal: users draw by hand, or mark up a photo or screenshot with arrows,
boxes, text and freehand (for bug reports, inspections or damage reports),
and the app gets both an image and the shapes as data.

The rules:
- Built on the signature pad and the image cropper.
- The drawing code is a module of its own, loaded only where it is used,
  since `stil.js` is at 22.8 of its 24 KiB.
- A drawing is also vector data (JSON), so it can be edited later.
- No new package.

**Done when (all parts):** a drawing pad and an image annotator draw with a
mouse, a pen and touch, undo and redo, and export an image and JSON; the
shapes can be chosen and changed with the keyboard; and bUnit and the docs
cover them. Released as a minor version.

### Phase 25.1: The drawing pad ✅ Done

- [x] `StilDrawingPad`: pen, highlighter and eraser, colors from the theme
  or a palette, sizes, undo, redo and clear, pen pressure where the browser
  gives it; export as PNG, SVG and JSON.

Result: the value is a `StilDrawing`, a size and a list of shapes, so 25.2 can
add its shapes to the same model and JSON. Blazor draws the finished shapes as
SVG, and `stil-drawing.js` (3.8 KiB of a budget of 6) draws the stroke under
the pen. A drawing has a size of its own, so it looks the same on every screen.
The eraser removes whole lines. A docs page "Drawing" has two examples. Tried
with a mouse, and with made-up pen and touch events; not yet with a real pen or
on a phone.

### Phase 25.2: The image annotator ✅ Done

- [x] `StilImageAnnotator`: an image beneath, with arrows, rectangles,
  ellipses, text and numbered markers; choose, move and delete shapes; crop
  with the image cropper; export the finished image and the shapes.

Result: the shapes are records in the same `StilDrawing`. The pad and the
annotator share a base, `StilDrawingInput`, with the tools, undo and the
script. A drawing has the size of its image, and the lines grow with it, so a
large photo and a small screenshot look alike. Marks have a light edge, to show
on any picture. A crop moves the marks, removes those outside, and is a step to
undo. The marks are not shown while cropping, and the image cannot be turned
there. `stil-drawing.js` is at 5.7 of its 6 KiB.

### Phase 25.3: Keyboard and text alternatives ✅ Done

- [x] The shapes are also a list beside the canvas: choose one, move it
  with the arrow keys, delete it, edit its text. A `Description` parameter
  holds the drawing's text alternative.

Result: more than planned, since a list of marks helps nobody who cannot make
one. "Add in the middle" places the chosen tool's shape without a pointer,
Shift with the arrow keys resizes it, and buttons do the same with single
clicks, for those who cannot drag. A screen reader hears the new place. The
description is a parameter that the app saves, not a part of `StilDrawing`. The
pad has the description but no list, since lines by hand need a pointer. Not
tried with a real screen reader.

### Phase 25.4: Docs and release ✅ Done

- [x] A docs page, a demo page, README, CHANGELOG, "Where we are" and a
  release.
- [x] `Stil.Mcp` and the docs' API tables also list a component's public
  methods, such as `ToImageAsync`; before, they listed only its parameters.
- [x] A test that fails when a public component has no docs page, since both
  `Stil.Mcp` and `llms.txt` are made from the docs.

Result: the demo's "Inspections" page (`/inspections`) marks damage on a
drawing of a van or on a photo, and is the first page to run the drawing
components on Blazor Server. The API tables and `Stil.Mcp` share the list of
methods (`ApiDocs`), which leaves out those only Stil's scripts call. The new
project `Stil.Docs.Tests` found six components without an API table and 19
parameters without a description; all are fixed. CI was red on `1.6.0` for a
test of the grid's groups that clicked before the grid was done, about once in
5,000 runs; the test now waits. Released as `1.7.0`: the 235 lines of public
API moved to `PublicAPI.Shipped.txt`, and the tag is among the owner tasks.

---

## Phase 26: Forms from JSON ✅ Done

Goal: a form described as data (fields, types, rules, sections and when a
field shows) renders with Stil's inputs and EditForm validation. Surveys,
settings and admin forms then change without a deploy.

The rules:
- The same style as the pages as data (`StilPageJson`). No new package.
- The same model validates a submitted answer in C# on the server, so a
  client cannot skip the rules.

**Done when (all parts):** a form from JSON renders, validates on both sides,
shows and hides fields by conditions, and can run as steps; a generated
editor builds forms; and bUnit and the docs cover it. Released as a minor
version.

### Phase 26.1: The model ✅ Done

- [x] `StilFormJson`: text, long text, number, date, time, choice, several
  choices, checkbox, rating, file and signature fields; required, minimum
  and maximum, pattern and help text; sections, steps and "show when"
  conditions. The answer is JSON; a server-side validator checks it.
  An e-mail field was added. A condition is a `StilFilter` and only looks at
  fields before it, so there are no circles. A section with a `step` starts a
  step. Patterns run without backtracking, so an answer cannot make the
  server slow. A file's answer is about the file (name, size, type and an id
  the app sets); the app checks the file itself.

### Phase 26.2: The form ✅ Done

- [x] `StilJsonForm` renders and validates the model, as steps when it has
  steps, with the built-in texts in the five languages.
  It uses `StilStepper` and the wizard's look, but not `StilWizard`, which
  puts a step that shows later last. A step that has been shown stays on the
  page, hidden, so its files and signature are kept. Next and Submit check
  the fields and move the focus to the first error, and `ShowErrorsAsync`
  shows errors from the server. A first docs page is there; a form is sent
  only when the page is interactive.

### Phase 26.3: The editor ✅ Done

- [x] An editor, generated like `StilBlockEditor`: add, move and edit
  fields, with a live preview.
  `StilFormEditor` works on a copy and raises a new form after each change,
  like `StilFilterBuilder`, which it uses for the conditions. Each section and
  field is a row that opens its settings. A field moves between sections with
  the same buttons, and what is removed can be put back. A new field gets its
  key from its label. While something is wrong, the preview keeps the last
  form that worked. The form's language is kept but not edited.

### Phase 26.4: Docs and release ✅ Done

- [x] A docs page, a demo page, README, CHANGELOG, "Where we are" and a
  release.

Result: the demo's "Survey" page (`/survey`) is a delivery survey to answer,
change and publish, and the first to run the form and its editor on Blazor
Server. Its store takes the answers as JSON, as an API would, checks them with
`StilFormValidator` and then with a rule only the server knows (the order must
exist), whose error shows at its field. Each answer keeps the survey it was
given to, so it can be read after the questions change. The docs page came with
26.2 and 26.3. A test of the autocomplete failed once while other tests ran: the
answer always came, but later than the second bUnit waits, so `Stil.Blazor.Tests`
now waits up to 30 seconds. Released as `1.8.0`: the new public API moved to
`PublicAPI.Shipped.txt`, and the tag is among the owner tasks.

---

## Phase 27: Compare versions

Goal: show what changed between two versions of a text, a JSON document or
a record, side by side or in one column, for activity logs, approvals and
audits.

The rules:
- Our own diff (the Myers algorithm) in C#. No new package.
- It renders on the server, so it works in static SSR, and its HTML works
  with Stil CSS alone.

**Done when (all parts):** text and objects can be compared side by side and
inline, a screen reader hears what was added and removed, and the keyboard
moves between changes; and bUnit and the docs cover it. Released as a minor
version.

### Phase 27.1: Text ✅ Done

- [x] `StilDiff`: lines and words, side by side or inline, line numbers,
  and unchanged lines folded. The fold says "12 unchanged lines", which is
  right both when it is closed and when it is open. It is a `<details>` and CSS
  (`:has()`), so it needs no script.
- [x] The comparison is Myers' algorithm with linear memory. A test holds it
  against the longest common subsequence for 4,000 random pairs. After 1,000
  steps a search settles for the best point so far, so two long texts with the
  same lines in another order do not hang the server; 10,000 lines are tested.
- [x] Changed lines are paired by how much they have in common, so a new line
  above a changed one is not taken for the change. Under half in common, the
  words are not marked.
- [x] In a narrow place (a container query, 40rem) the side by side view puts the
  two versions of a changed line above each other. The + and − signs of 27.3 are
  already there; the words for screen readers and the keys are not.
- [x] The size budget of `stil.min.css` was raised from 25 to 26 KiB; it is at
  25.3. A docs page was started, since every component needs its API table there.

### Phase 27.2: Objects

- [ ] Two objects or JSON documents as a table of changed, added and
  removed fields ("Amount: 1 200 → 1 500"), with nested paths, also from an
  activity log entry.

### Phase 27.3: Not color alone

- [ ] Signs (done in 27.1) and words besides color (+ and −, "added" and "removed" for
  screen readers), and keys for the next and previous change.

### Phase 27.4: Docs and release

- [ ] A docs page, a demo page, README, CHANGELOG, "Where we are" and a
  release.

---

## Phase 28: Guided tour

Goal: show a new user around an app: steps that point at parts of the page,
each with a title and text, and next and back.

The rules:
- Built on the popover. A step is a dialog that does not lock the page;
  Escape ends the tour at any step.
- The app decides where a finished tour is remembered (its own store, or
  local storage). No new package.

**Done when (all parts):** a tour runs over any elements, works with the
keyboard, a screen reader and on a phone, and can be ended at any step; and
bUnit and the docs cover it. Released as a minor version.

### Phase 28.1: The tour

- [ ] `StilTour` and `IStilTourService`: steps with a target (an element id
  or reference), a title, a text and a placement; the target highlighted
  with an overlay, scrolled into view; next, back and skip; "2 of 5".

### Phase 28.2: Keyboard, screen readers and phones

- [ ] The focus goes to each step, and the step describes its target. On a
  narrow screen a step is a sheet at the bottom, and it respects reduced
  motion.

### Phase 28.3: Docs and release

- [ ] A docs page, and a tour in the demo app. README, CHANGELOG, "Where we
  are" and a release.

---

## Phase 29: More charts

Goal: funnel, radar, treemap and sankey charts in `Stil.Charts`, with the
same theme, tooltips, keyboard and table alternative as the charts it has.

The rules:
- The layouts are our own code (a squarified treemap, a layered sankey).
- No new package.

**Done when (all parts):** the four charts render on the server, follow the
theme, have a table alternative and the keyboard; and bUnit and the docs
cover them. Released as a minor version.

### Phase 29.1: Funnel and radar

- [ ] `StilFunnelChart` and `StilRadarChart`.

### Phase 29.2: Treemap

- [ ] `StilTreemap`, with nested groups and a click to go into a group.

### Phase 29.3: Sankey

- [ ] `StilSankeyChart`: flows between steps, with their values.

### Phase 29.4: Docs and release

- [ ] The charts docs page, the demo, the `Stil.Charts` README, CHANGELOG,
  "Where we are" and a release.

---

## Phase 30: Org charts and flows

Goal: show hierarchies as an org chart, and let users draw flows (boxes and
arrows) for workflows and processes.

The rules:
- The org chart comes first (it shows; the flow editor edits). This phase
  may be split when it starts.
- The layouts are our own code (a tidy tree, layered flows), in SVG.
- Everything can be done with the keyboard, not only by dragging.
- No new package.

**Done when (all parts):** an org chart shows a hierarchy with zoom and
search, a flow editor builds and saves a flow as JSON, both work with the
keyboard and a screen reader; and bUnit and the docs cover them. Released
as a minor version.

### Phase 30.1: Org chart

- [ ] `StilOrgChart`: from the same kind of items as `StilTreeView`, cards
  with an avatar, a name and a role, open and close branches, zoom and pan,
  search that moves to a person, across or down, and print.

### Phase 30.2: Flow editor

- [ ] `StilFlowEditor`: node types with connection points, arrows, drag
  with snapping, choose, delete, undo; the flow as JSON; a read-only mode
  and automatic layout.

### Phase 30.3: Keyboard and screen readers

- [ ] The flow is also a list of nodes and their connections, and it can be
  built from that list without a pointer.

### Phase 30.4: Docs and release

- [ ] A docs page, a demo page, README, CHANGELOG, "Where we are" and a
  release.

---

## Phase 31: Accessibility statement

Goal: buyers, not least the Nordic public sector, can see how Stil meets
EN 301 549 (which includes WCAG 2.1 AA), component by component, and what
is known not to work.

The rules:
- Honest: it says what is checked automatically (axe, contrast), what is
  tested by hand and what is not tested. It claims no certificate.
- Tests with screen readers (NVDA, VoiceOver, TalkBack) are done by the
  owner or a helper. A screen reader is a new program on the work computer,
  so it needs IT's approval there.
- Only docs, no release: a docs page and `ACCESSIBILITY.md`.

**Done when (all parts):** the docs site has an accessibility statement with
the status of every criterion that applies, the results of manual tests, the
known limitations, and what an app must do itself; it is linked from "Why
Stil?" and the READMEs.

### Phase 31.1: The criteria

- [ ] A table of each WCAG 2.1 AA criterion and the EN 301 549 clauses that
  apply to a UI library, each with its status (supports, partly supports,
  does not apply) and notes, per component where it differs.

### Phase 31.2: Tested by hand

- [ ] A checklist per component (keyboard, screen reader, 400 % zoom,
  reflow at 320 pixels, forced colors, reduced motion) and its results.
  What fails becomes a fix or a known limitation.

### Phase 31.3: What the app must do

- [ ] What Stil cannot promise (the app's content, its own components, its
  alternative texts), and a template for the app's own accessibility
  statement, in English and Swedish.

### Phase 31.4: Publish

- [ ] The docs page "Accessibility" and `ACCESSIBILITY.md`, linked from
  "Why Stil?" and the READMEs. CHANGELOG and "Where we are".

---

## Phase 32: A live demo

Goal: anyone can try a whole app built with Stil, without installing
anything: the demo app on GitHub Pages, for free.

The rules:
- Pages serves only files, so the demo runs as WebAssembly with its data
  in memory, and a button resets it.
- `docs.yml` deploys it with the docs site, under `/Stil/demo/`.
- No new package. Its size and first load are measured and kept down.

**Done when (all parts):** the demo runs from the docs site, is linked from
the home page, "Why Stil?" and the README, and passes axe in CI.

### Phase 32.1: A WebAssembly demo

- [ ] The demo's pages in a library that a server host and a WebAssembly
  host share, with data in memory.

### Phase 32.2: One app, not a gallery

- [ ] The demo tells one story, such as a small company's orders,
  customers, planning, files and chat, so it shows how the parts work
  together.

### Phase 32.3: Deploy and link

- [ ] `docs.yml` publishes it; the home page, "Why Stil?" and the README
  link to it; the Playwright test runs axe on it in CI. CHANGELOG and
  "Where we are".

---

## Phase 33: More languages

Goal: the built-in texts in more languages: Icelandic (so all the Nordic
languages are there), German, French, Spanish, Dutch, Polish and Estonian.

The rules:
- One JSON file per language; the key-parity test covers them.
- A language is marked "machine-assisted, review welcome" until a native
  speaker has read it, and `CONTRIBUTING.md` asks for reviews.
- Dates and numbers come from .NET's cultures. No new package.

**Done when (all parts):** the seven languages are built in, the docs list
every language with its review status, and the language selector offers
them. Released as a minor version.

### Phase 33.1: The texts

- [ ] The seven JSON files, with the review status in each.

### Phase 33.2: Docs and release

- [ ] The localization page lists the languages and their status; README,
  CHANGELOG, "Where we are" and a release.

---

## Phase 34: E-mail templates

Goal: the e-mails an app sends (a sign-in code, an invitation, a receipt) are
written as Razor components in the app's own colors, and look right in Outlook,
Gmail and Apple Mail. The app gets the subject, the HTML and a text version,
and sends them itself.

Two e-mails from a real app, a sign-in code and an invitation, show what is
shared: the page around it, a heading, one thing that stands out (a code or a
button), a help text and a line for whoever did not expect the e-mail.

The rules:
- Stil makes the e-mail; it does not send it. No SMTP, no service, no key.
- No new package: `HtmlRenderer` is in `Microsoft.AspNetCore.Components.Web`,
  which `Stil` already uses. It works without a web server, in a background
  service too.
- Tables and inline styles only. Classic Outlook for Windows draws e-mails
  with Word, and is supported until at least 2035. Stil's CSS, tokens and
  `light-dark()` do not work in an e-mail, so the theme's colors are written
  out as hex, and the text color on them is computed for WCAG AA.
- Dark mode is a bonus where it works (Apple Mail). Gmail changes the colors
  its own way, so the e-mail must be readable after that too.
- Everything is encoded, and a link can only be http, https, mailto or tel.
- A test keeps each example well under 102 kB, where Gmail cuts it off.

**Done when (all parts):** the two e-mails above can be written with the
components, with their text versions; they are read in Outlook (classic and
new), Gmail and Apple Mail by the owner; and bUnit and the docs cover it.
Released as a minor version.

### Phase 34.1: The frame and the renderer ✅ Done

- [x] `StilEmail` (language, preview text, logo or name, footer, width),
  `StilEmailHeading`, `StilEmailText` and `StilEmailDivider`; the theme's
  colors as hex; `StilEmailRenderer`, from a component to HTML and text.
  `StilEmailLink` was added, since a link needs its color inline too. The
  components have a namespace of their own, `Stil.Blazor.Emails`, so they do not
  mix with those for a page. The renderer is a singleton that gives each e-mail
  a new scope, so a background service can use it, and takes the reader's
  culture. The colors use the same math as `derived.css`; a test tries 4,096
  primary colors for AA in light and dark. A theme that sets one neutral
  without `light-dark()` keeps Stil's own in dark mode, since a mix could not be
  read. The text version is made from the finished HTML, so it cannot say
  something else, and every address is checked there too.

### Phase 34.2: What stands out ✅ Done

- [x] `StilEmailCode` (large, easy to copy, read out digit by digit),
  `StilEmailButton` (the whole area can be clicked in Outlook too, and the
  address is in the text version), `StilEmailBox`, `StilEmailImage` and
  `StilEmailTable` for the rows of a receipt.
  A row is a `StilEmailRow`; the rows line up in columns in the text version.
  The digits are the name of a group around the code, which can still be
  selected and copied. The button's space in classic Outlook is wide characters
  inside the link. That is not tried in Outlook yet (see 34.3).

### Phase 34.3: Docs, tested by hand, and release

- [x] A docs page with a live preview of the HTML and the text, and ready
  examples: sign-in code, invitation, receipt; how to send it with what the
  app already has; the parameters in `Stil.Mcp` (it reads the docs); README and
  CHANGELOG. The three examples are 6 to 10 kB, and axe finds nothing in them in
  light or dark mode.
- [ ] Owner: send the examples to yourself and look at them in Outlook
  (classic and new), Gmail and Apple Mail, also in dark mode.
- [ ] What that finds, "Where we are" and a release.

---

## Phase 35: Copy and share

Goal: a button that copies a text, and one that shares a link: with the
device's own menu on a phone, and with a small menu of Stil's on a computer.

The docs and the demo copy text in four places today, all through .NET. In the
demo the click goes by the server first, and Safari, among others, can then
refuse to copy.

The rules:
- Copying and sharing happen in the browser, in the click itself, never through
  .NET. The code is in `stil.js`, turned on by `data-stil-*` attributes, so it
  works on static pages and with Stil CSS alone.
- Without `stil.js`, the share menu still opens (it is a popover), and e-mail and
  the QR code work. Copying and the device's own menu need the script and https.
- Built on `StilPopover` and `StilQrCode`. No new package, and no script from
  another site.
- The built-in texts are in the five languages. Both buttons can be only an
  icon, with a name for screen readers.
- Both parts stay small and reuse the button's and the popover's styles. With
  them, `stil.js` is at its 24 KiB and `stil.min.css` at its 25 (raised to 26 in phase 27.1), so the
  next phase that adds to either has to raise the budget or make room.

**Done when (all parts):** both work in Blazor Server, WebAssembly, static SSR
and plain HTML, with the keyboard and a screen reader; the four places above
use the copy button; the owner has tried them on an iPhone and an Android
phone; and bUnit and the docs cover it. Released as a minor version.

### Phase 35.1: The copy button ✅ Done

- [x] `StilCopyButton`: `Value` is what it copies (`Text` is the button's own
  text, as elsewhere in Stil). It shows "Copied" for a few seconds, and says so
  to screen readers. Both texts take up room, so the button keeps its width.
- [x] When the browser refuses, a small box shows the text in a field, already
  selected, to copy by hand. The text is often not on the page, so there is
  nothing else to select. Before that it tries the older copy command, which
  also works on a page without https, such as an internal site.
- [x] A copy icon. The docs (code blocks, New app, Theme builder) and the demo's
  "Order views" use the button instead of their own code. "New app" copied from
  the wizard's finish button, so `StilWizard` got `FinishContent`. The docs page
  of 35.3 was started, since every component needs its API table there.

### Phase 35.2: The share button ✅ Done

- [x] `StilShare` with `Url`, `Title` and `Text`, and a share icon. On a phone or
  a tablet it opens the device's own menu (`navigator.share`). To close that
  menu is a choice, not an error, so nothing more happens. If it cannot open at
  all, Stil's menu opens instead. The button's own text is `ButtonText`, since
  `Text` is the message. Without `Url` it shares the page it is on.
- [x] On a computer it opens Stil's menu: copy link, e-mail and a QR code, and
  "More ways to share…" where the browser has a menu of its own. Edge and Chrome
  on Windows and Safari on a Mac have one too, so without this rule few would
  see the QR code there.
- [x] The QR code can be turned off, since it is drawn in advance: in a list
  with many share buttons it adds up.
- [x] A place in the menu for the app's own links. WhatsApp, LinkedIn and
  Facebook are an example in the docs, as plain links, and not built in: their
  addresses can change, their logos are trademarks, and LinkedIn and Facebook
  in practice use only the address. The menu is made of the dropdown's items, so
  it needed no CSS of its own.

### Phase 35.3: Docs and release

- [x] A docs page, also with the plain HTML, README and CHANGELOG.
- [ ] Owner: try both buttons on an iPhone and an Android phone, and with a
  screen reader.
- [ ] "Where we are" and a release. It can be the same release as phase 34, if
  that one still waits for the e-mail apps.

---

## Ideas for later (no phase yet)

- Street maps with tiles from a map service. Phase 24 draws maps without a
  service; tiles would need one, and a key or a usage policy.
- A chat app as a PWA, built with Blazor and Stil alone. Not planned now; a
  possible phase for the future. Stil would give the interface:
  - `StilChat` and `StilComments` as they are;
  - a channel list, @mentions in the composer, reactions, read receipts
    and who is online;
  - an install button and an offline banner for the PWA.

  The app would bring the rest: SignalR for real time, a database,
  sign-in, Web Push and the service worker. The strongest use is chat inside
  a company's own app (per order, case or customer), rather than replacing
  a company's chat tool. It would be shown in the live demo (phase 32), or as
  a template that only CI tests, since the template tests do not run on the
  owner's work computer.

---

## Detour: release flow ✅ Done

A small change outside the phase plan: `.github/workflows/release.yml`
publishes `Stil`, `Stil.Charts` and `Stil.Templates` to nuget.org when the
owner pushes a version tag (`v0.1.0`, or `v0.1.0-preview.1` for a
prerelease). It uses nuget.org trusted publishing, so no API key is stored,
takes its release notes from CHANGELOG.md and creates a GitHub release.
Pushes to `main` and pull requests still only build and test; nothing goes
to npm, and the docs site is not deployed.

---

## Owner tasks (not part of a phase)

These need the repository or package owner.

- [x] Rename the GitHub repository from `StilCSS` to `Stil`, then update the
  links (package metadata, READMEs, samples and docs now point at
  `dradwul/Stil`).
- [x] Push and confirm that CI passes on GitHub.
- [x] Set up publishing: a trusted publishing policy on nuget.org for
  `release.yml`, the `nuget` environment and the `NUGET_USER` variable on
  GitHub (see Releases in CONTRIBUTING.md).
- [x] First release: `0.1.0-preview.1`, published to nuget.org from the tag
  `v0.1.0-preview.1` on 2026-10-30.
- [x] `Stil.Markdown` and `Stil.RichText` on nuget.org: the trusted publishing
  policy covered the new package IDs, and `1.0.0` of both is published.
- [x] Before the `v1.0.0` tag: go through the forms, a dialog, the data grid
  and the calendar with a screen reader (NVDA or Narrator on Windows,
  VoiceOver on a Mac or iPhone), and open the samples and the demo in Firefox
  and in Safari.
- [x] Push the `v1.0.0` tag (2026-11-12); `release.yml` published the five
  NuGet packages.
- [x] Publish `stil-css` to npm: `npm.yml` published `1.0.0` (2026-11-12);
  later tags publish by themselves.
- [x] Host the docs site: `docs.yml` deploys it to
  <https://dradwul.github.io/Stil/> from `main`.
- [x] Push the `v1.1.0` tag (2026-11-19): `release.yml` published the five
  NuGet packages and `npm.yml` published `stil-css` `1.1.0`.
- [x] Push the `v1.2.0` tag (2026-11-20): `release.yml` published the five
  NuGet packages and `npm.yml` published `stil-css` `1.2.0`.
- [x] Before the `v1.3.0` tag: check on nuget.org that the trusted publishing
  policy covers the new package ID `Stil.Mcp`, as it did for `Stil.Markdown`
  and `Stil.RichText`. The policy's pattern `Stil*` covers it.
- [x] Push the `v1.3.0` tag (2026-11-27): `release.yml` published the six
  NuGet packages, `Stil.Mcp` among them, and `npm.yml` published `stil-css`
  `1.3.0`.
- [x] Push the `v1.4.0` tag (2026-12-01): `release.yml` published the six
  NuGet packages and `npm.yml` published `stil-css` `1.4.0`, after CI passed
  on `main` with the link test of `StilFolderFileSource`, which runs only
  there.
- [x] Push the `v1.4.1` tag (2026-12-04): `release.yml` published the six
  NuGet packages and `npm.yml` published `stil-css` `1.4.1`, after CI passed
  on `main` with the Playwright docs tests from 21.2, which run only there.
- [x] Push the `v1.5.0` tag (2026-12-21): `release.yml` published the six
  NuGet packages. npm refused `stil-css` `1.5.0` (`NPM_TOKEN` is not
  accepted), so npm is still at `1.4.1`.
- [ ] Publish `stil-css` to npm again: sign in to npmjs.com, add a trusted
  publisher for `dradwul/Stil` and `npm.yml`, delete the secret
  `NPM_TOKEN`, and run the npm workflow with the latest tag.
- [ ] Update the visual baseline of the demo's orders page (`npm run
  test:update` in `tests/Stil.Visual`): it shows the delivery weather, and
  the menu has "Order views", "Stores", "Inspections" and "Survey".
- [x] Push the `v1.6.0` tag (2026-12-22): `release.yml` published the seven
  NuGet packages, `Stil.Maps` among them for the first time.
- [x] Push the `v1.7.0` tag (2026-12-22): CI passed on `main`, and
  `release.yml` published the NuGet packages.
- [x] Push the `v1.8.0` tag (2026-12-28).
- [ ] Send the three e-mails of phase 34 to yourself, and look at them in
  Outlook (classic and new), Gmail and Apple Mail, also in dark mode.
- [ ] Try the copy and share buttons of phase 35 on an iPhone and an Android
  phone, and with a screen reader.
- [x] Try the drawing pad and the image annotator on a phone (2026-12-28).
- [ ] Try them with a real pen and with a screen reader.

## CSS backlog (no phase yet)

Small CSS improvements found while building the samples. They are picked up
when a phase needs them.

- [ ] Tooltips on elements that already use `::after` (dropdown summary, busy
  button). Move to a popover-based tooltip once anchor positioning is in
  every target browser.
- [ ] A 50–900 scale per brand color, if the utilities need one.
