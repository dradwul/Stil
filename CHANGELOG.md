# Changelog

All notable changes to the Stil packages are listed here: `stil-css` (npm),
`Stil`, `Stil.Charts`, `Stil.Maps`, `Stil.Markdown`, `Stil.RichText`,
`Stil.Mcp` and `Stil.Templates` (NuGet). They share one version number.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and versions follow [Semantic Versioning](https://semver.org/). From `1.0`
on, breaking changes come only in a major version. Before `1.0`, a minor
version could contain breaking changes; they are marked **Breaking**.

## [Unreleased]

### Added

- **Stil for Blazor**: the e-mails an app sends, written as Razor components,
  in the new namespace `Stil.Blazor.Emails`. `StilEmail` is the frame, with
  `StilEmailHeading`, `StilEmailText`, `StilEmailLink`, `StilEmailCode`,
  `StilEmailButton`, `StilEmailBox`, `StilEmailTable` and `StilEmailRow`,
  `StilEmailImage` and `StilEmailDivider` in it. They use tables and inline
  styles, with the theme's colors written out as hex, and follow dark mode in
  the apps that support it.
- **Stil for Blazor**: `StilEmailRenderer`, which `AddStil()` registers, makes
  a subject, HTML and a text version of such a component, in the reader's
  language, also in a background service. The app sends it. A link that is not
  http, https, mailto or tel is refused.
- **Stil CSS** and **Stil for Blazor**: a copy button, `StilCopyButton`. It
  copies a text in the browser, in the click itself, so it works on static
  pages and in Safari, and shows and announces "Copied". Where the browser
  refuses, it shows the text, selected, to copy by hand. In plain HTML it is
  `data-stil-copy` with `stil.js`, and the `stil-copy` classes. A `copy` icon
  comes with it.
- **Stil CSS** and **Stil for Blazor**: a share button, `StilShare`. On a phone
  or a tablet it opens the device's own menu; on a computer a small menu with
  copy link, e-mail, a QR code and the app's own links. In plain HTML it is
  `data-stil-share` with `stil.js`. A `share` icon comes with it.
- **Stil for Blazor**: `StilWizard` has `FinishContent`, shown on the last
  step instead of the finish button.
- **Stil CSS** and **Stil for Blazor**: `StilDiff`, which shows what changed
  between two versions of a text, line by line and word by word, side by side or
  in one column, with line numbers. Unchanged lines are folded, without
  JavaScript. The comparison is made in C#, without a new package.
- **Docs site**: a "Compare versions" page.
- **Docs site**: a "Copy and share" page. The code blocks, the theme builder
  and "New app" use the new button, so they copy before Blazor has started.
- **Docs site**: an "E-mails" page, with a sign-in code, an invitation and a
  receipt, each with its text version and its HTML.

## [1.8.0] - 2026-12-28

Forms from JSON. A form is data: `StilJsonForm` shows it, `StilFormEditor`
builds it, and `StilFormValidator` checks the answers on the server with the
same rules, so an app's users can change a form without a new version of the
app. Nothing is renamed or removed: `1.7` apps update without changes.

### Added

- **Stil for Blazor**: `StilFormData`, a form as data: sections and steps of
  fields (text, long text, e-mail, number, date, time, choice, several
  choices, checkbox, rating, files and signature) with their rules, and
  "show when" conditions, which are a `StilFilter` on the answers.
  `StilFormJson` reads and writes it, and refuses a name it does not know, so
  a misspelled rule is not skipped in silence.
- **Stil for Blazor**: `StilJsonForm` shows such a form with Stil's inputs,
  as steps when it has steps. It checks the rules as the user goes, shows
  fields and steps by the answers, moves the focus to the first error, and
  gives the answers and the chosen files on submit. `ShowErrorsAsync` puts
  errors from the server at their fields.
- **Stil for Blazor**: `StilFormEditor` builds such a form: sections and
  fields to add, move, change and remove (with undo), the conditions with
  `StilFilterBuilder`, and the form beside it to try. What is wrong is listed
  and leads to its field. `FieldTypes` limits the types on offer.
- **Stil for Blazor**: `StilFormValidator` checks a form, and the answers to
  it (`StilFormAnswers`), without a browser, so an API runs the same rules as
  the page. It returns only the answers that belong to the form: those of
  fields that show. The messages are in the five languages.
- **Stil for Blazor**: `StilFileUpload` has `Messages`, for validation
  messages from the form around it.
- **Docs site**: a "Forms from JSON" page, with a damage report, a survey in
  steps and a form builder. The demo has a "Survey" page, where the questions
  can be changed and published.

### Changed

- **Stil for Blazor**: the form fields and `StilFileUpload` use the language
  of the `StilPage` or `StilJsonForm` around them for their built-in texts,
  as the other components do.

### Fixed

- **Stil for Blazor**: in `StilFilterBuilder`, a rule whose saved value is no
  longer an option showed the first option as if it were chosen. It now shows
  "Choose…".

## [1.7.0] - 2026-12-22

Drawing. `StilDrawingPad` is an area to draw in, and `StilImageAnnotator`
puts arrows, boxes, texts and numbers on a photo or a screenshot. Both give a
finished image, and the shapes as data to change later. AI assistants now
also learn which methods a component has. Nothing is renamed or removed:
`1.6` apps update without changes.

### Added

- **Stil for Blazor**: `StilDrawingPad`, an area to draw in with a finger, a
  pen or a mouse: a pen, a highlighter and an eraser, colors from the theme or
  your own, three widths, undo, redo and clear, also with Ctrl+Z and Ctrl+Y. A
  line follows the pressure of a pen, and a hand resting beside the pen does
  not draw. `ToPngAsync` and `ToSvgAsync` give files. The component is
  *experimental*, like the other components that depend on a device.
- **Stil for Blazor**: `StilImageAnnotator`, marks on a photo or a screenshot,
  for bug reports, inspections and damage reports: arrows, rectangles,
  ellipses, texts, numbers, a pen and a highlighter. A mark can be chosen,
  moved, changed and deleted. The image can be cropped, and the marks follow.
  `ToImageAsync` gives the finished image. Also *experimental*.
  The marks are also a list beside the image, so everything but the pen and
  the highlighter works with the keyboard and with single clicks: add a mark,
  choose it, move it with the arrow keys, resize it with Shift, delete it.
- **Stil for Blazor**: `Description` on both, the text alternative of the
  drawing. With `@bind-Description` the user writes it.
- **Stil for Blazor**: `StilDrawing`, a drawing as data: `ToJson` and
  `FromJson` to save it and change it later, and `ToSvg`, which also works on
  the server. Its shapes (`StilDrawingStroke`, `StilDrawingArrow`,
  `StilDrawingRectangle`, `StilDrawingEllipse`, `StilDrawingText` and
  `StilDrawingMarker`) can also be made in C#.
- **Stil for Blazor**: `stil-drawing.js` (under 6 kB gzipped), a script of its
  own that loads with the first drawing, so `stil.js` hardly grows.
- **Stil.Mcp**: `get_component` also lists the methods to call on a component,
  such as `ToImageAsync`, with what they take and return.
- **Docs site**: a "Drawing" page. The API tables list a component's methods
  too, and `StilComments`, `StilMegaMenuColumn`, `StilPostList`,
  `StilStatsBand`, `StilTeam` and `StilTestimonials` got the tables they
  lacked. The demo has an "Inspections" page, where damage on a van is marked
  on a drawing or a photo.

### Fixed

- **Stil for Blazor**: 19 parameters had no description in the editor and the
  API tables, most of them the `…Changed` half of a `@bind-…`.

## [1.6.0] - 2026-12-22

Maps without a map service. The new package `Stil.Maps` draws the world,
Europe, the Nordic countries, one country or your own regions, colored by
your data, with pins or bubbles for places, zoom, and the same data as a
table. The shapes ship in the package, so a map needs no key, no account and
no request to another service. Nothing is renamed or removed: `1.5` apps
update without changes.

### Added

- **Stil.Maps**: a new package for maps without a map service. It holds the
  shapes of the world's countries and of the regions of Sweden, Norway,
  Denmark, Finland and Iceland, at two levels of detail each, and their names
  in five languages. The shapes come from Natural Earth, which is in the
  public domain. `tools/make-maps.mjs` makes the files.
- **Stil.Maps**: `StilMap`, a map of the world, Europe, the Nordic countries
  or one country (`Area`), with its regions colored by a value (`Values`) or
  a category (`Categories`). Values go in steps with round limits, from
  light to strong or in two colors around a midpoint, or between your own
  `Limits`. It has a legend, labels where they fit, a tooltip, a selected
  region (`@bind-SelectedRegion`), `OnRegionClick`, and the same data as a
  table. The map is SVG drawn on the server, in the theme's colors.
- **Stil.Maps**: places on the map (`Places`), by latitude and longitude: pins
  for offices, shops and the like, with a color and a shape per kind, a card
  with your own content (`PlaceTemplate`), and a list that chooses the same
  places. Pins close together are one with their number until the map is
  zoomed in. `PlaceStyle` draws bubbles by value instead.
- **Stil.Maps**: zoom, with buttons, the keys + - and 0, Ctrl and the mouse
  wheel, or two fingers. It runs in the browser, without calls to the server.
  The package has its own small script, which Blazor loads by itself.
- **Stil.Maps**: your own regions (`StilMapArea.FromGeoJson`), such as sales
  districts, municipalities or a floor plan, from the polygons in a GeoJSON
  file, with the same features as the other maps. `tools/simplify-map.mjs`
  makes a large file small enough for a page, and can join regions to
  districts.
- **Stil.Mcp**: the maps, so assistants know `StilMap` and its parameters.
- **Docs site**: a "Maps" page. The demo has a "Stores" page, with sales by
  region, every store as a pin, and a table that follows the chosen region.

### Fixed

- **Stil CSS**: `code` in an alert (`stil-alert`) could not be read when the
  alert's text and the code's background were both dark, or both light.
- **Docs site**: the API tables can be scrolled with the keyboard on a narrow
  screen.

## [1.5.0] - 2026-12-21

Filters and sorts that users build themselves, and the weather. A
`StilFilter` holds rules and groups joined by AND or OR and runs as an
expression tree, so EF Core runs it in the database; the filter builder and
the sort builder make them, the data grid has both behind one button, and a
view can be saved as JSON or shared in a link. `StilWeather` and
`StilWeatherForecast` show a forecast your app fetches, with weather icons
in a new opt-in stylesheet. The docs site has search. Nothing is renamed or
removed: `1.4` apps update without changes.

### Added

- **Stil for Blazor**: filters and sorts as data. A `StilFilter` is a group
  of rules and groups combined with AND or OR, such as "status is Open and
  (the amount is over 1000 or the customer starts with A)", over fields
  that `StilFilterField<TItem>.For` describes (text, numbers, dates, yes
  and no, and choices), with 15 operators. `ApplyTo` and `ToExpression`
  turn it into an expression tree on `IQueryable`, so EF Core runs it in
  the database; `StilSort.ApplyTo` sorts on several fields. `Validate`
  lists what is wrong (an unknown field, an operator a field does not
  offer, a value of the wrong type) before anything runs, and
  `StilFilterJson` saves filters and sorts as short JSON. The data grid's
  use of them follows.
- **Stil for Blazor**: the data grid sorts on several columns and takes a
  filter of rules and groups. Shift and a click on a header (or Shift and
  Enter) adds the column to the sort, and the headers show each column's
  place. `@bind-Sorts` holds every step and `@bind-Filter` a `StilFilter`,
  applied with the column filters; their fields are the columns, or
  `FilterFields`. `ShowFilterBuilder` adds a "Filter and sort" button that
  opens the filter builder and the sort builder in a drawer, with a count of
  the rules in use. `StilDataGridRequest` carries `Sorts` and `Filter`, and
  `ApplyFiltersAndSorting` applies them, so an `ItemsProvider` on EF Core
  filters and sorts in the database. `StilDataGridLayout` saves both
  (`Sorts`, `Filter`); a layout saved before keeps working. The tree grid
  takes them too. The demo's orders page uses it. Nothing changes for a grid
  that does not: a click sorts by one column, `SortBy` and `SortDirection`
  are the first step.
- **Stil for Blazor**: `StilFilterLink` puts a filter and a sort in a link,
  so a view can be shared or bookmarked. A filter becomes short, URL-safe
  text (its JSON in base64url, without unfinished rules, empty groups,
  unused values or defaults), and sorts stay readable (`-amount,customer`).
  `TryDecode` and `DecodeSorts` read a link without throwing, and refuse
  text over 8,000 characters or nested too deep. The docs' Filter and sort
  builder page has saved views ("My open orders") and a link to the view.
- **Stil for Blazor**: `StilCommand.SearchOnly`, for a command the command
  palette lists only when a search finds it, such as the many sections of
  a site's pages that would bury the pages in the full list. A recent
  choice is still listed first.
- **Stil for Blazor**: `StilFilterBuilder` and `StilSortBuilder`, to make
  those filters and sorts. The filter builder has a row per rule (a field,
  a comparison that fits its type, and the input for its value: text,
  number, date, yes or no, a choice or checkboxes), groups in fieldsets
  that nest up to `MaxDepth`, and the filter in words above it ("Status is
  Pending and (Amount is at least 1000 or …)"). The sort builder lists the
  sorts in order, with the direction in words ("A to Z", "Newest first")
  and buttons to move a sort up or down. Changes are announced, the focus
  follows the work, and the texts are built in for the five languages.
  The demo's orders page has a "Find orders" filter.
- **Docs**: a "Filter and sort builder" page in the Data section: a list of
  orders with both builders, the filter in words, the rows they give and
  the filter and sorts as JSON, which runs in the browser; the builders in
  the data grid; the fields; running a filter in the database; saving it as
  JSON with `Validate`; saved views and links; and the API. The demo has an
  "Order views" page: saved views kept in the browser, and an address that
  follows the view.
- **Stil CSS** and **Stil for Blazor**: weather icons, drawn like the
  others: `cloud`, `cloud-sun` and `cloud-moon` (partly cloudy by day and by
  night), `fog`, `drizzle`, `rain`, `sleet`, `snow`, `thunder`, `wind` and
  `thermometer`, next to `sun` and `moon`. `StilIcon` draws them with a
  constant each (`StilIcons.Rain`). Their CSS classes (`stil-icon-rain`) are
  in a new opt-in stylesheet, `stil-weather.css` (`stil-css/weather` on
  npm, `<StilHead Weather />` in Blazor), so `stil.css` does not grow.
- **Stil for Blazor**: `StilWeather`, the weather in a line for a calendar
  day, a table cell or a card: an icon for the condition (clear, partly
  cloudy, cloudy, fog, drizzle, rain, sleet, snow, thunder; the moon at
  night) and the temperature in whole degrees with a real minus sign, with
  an optional low ("−2 / 4 °C"), a time first ("08" for drop-off), °C or
  °F, and a compact "4°". Screen readers hear one text, such as "08: Rain,
  −2 to 4 degrees", in the five languages. Stil fetches no weather;
  `StilWeatherCodes` turns SMHI's symbols, WMO codes (Open-Meteo) and MET
  Norway's symbol codes into a condition, and `StilIcons.ForWeather` gives
  its icon. Its `stil-weather` classes are in `stil-weather.css`. A new
  docs page, Weather, shows it in a week schedule and a table.
- **Stil for Blazor**: `StilWeatherForecast`, days or hours of weather side
  by side, scrolling sideways on a narrow screen, or as a list
  (`Layout`). Each `StilForecastItem` has a time, a condition and a
  temperature, and can have a low, precipitation in mm and wind in m/s.
  Days are named in the culture ("Today", "Tue"), hours shown in its time,
  and today or the current hour is marked. Screen readers hear a list with
  one text per item ("Tuesday: Snow, −2 to −1 degrees, 4.2 millimeters of
  precipitation, wind 6 meters per second"). `Source` names the forecast
  service under it, as SMHI and MET Norway ask. Its `stil-forecast` classes
  are in `stil-weather.css`.
- **Docs**: the Weather page shows how to fetch a forecast on the server and
  cache it (SMHI's `snow1g` API and Open-Meteo), and sums up the terms of
  SMHI, MET Norway and Open-Meteo. The demo's orders page shows the week's
  delivery weather.
- **Docs**: search. A search field in the navbar (an icon beside the menu
  button on small screens) and a large one on the home page open Stil's
  command palette with every docs page, grouped by section, with the
  recent ones first; Ctrl+K (Cmd+K) and "/" open it from anywhere. Each
  page has keywords, so "modal" finds dialogs and "grid" the data grid. A
  click before WebAssembly has started opens it once it has, with what was
  typed meanwhile. Without JavaScript the search links go to a new "All
  pages" list, and the docs export fails if two pages share a title.
  The search also finds the sections of each page ("virtual" finds Data
  grid › Virtualization and goes there): the docs export writes their h2
  and h3 headings to `search-index.json` and fails if one has no id. The
  top bar stays at the top as you scroll again, a section a link goes to
  stops below it, and between 992 and 1200 px the navbar's search is an
  icon so the bar keeps one row.
- **Docs**: a "Why Stil?" page, linked from the home page and the READMEs:
  what Stil does differently, each point with a link to where it can be
  checked, and when Stil may not be the right choice.

### Security

- `Stil`, `Stil.Charts`, `Stil.Markdown` and `Stil.RichText` need
  `Microsoft.AspNetCore.Components.Web` 10.0.16 (was 10.0.12), which brings
  `Microsoft.Extensions.Validation` 10.0.16, fixed for CVE-2026-136568 (a
  denial of service in ASP.NET Core validation). Apps on an older 10.0
  runtime should update it too.

## [1.4.1] - 2026-12-04

Keyboard and load polish: a data grid with clickable rows is one tab stop,
with the arrow keys between its rows, as the tree grid already was, and the
docs' code panels stay open when WebAssembly starts. No public
API is added, renamed or removed: `1.4` apps update without changes.

### Changed

- **Stil for Blazor**: the clickable rows of a `StilDataGrid` (with
  `OnRowClick`, single selection or row editing) are one tab stop instead of
  one each: Tab goes to the selected or last focused row and then past the
  grid, the up and down arrows move between rows, and Home and End go to the
  first and last row. With several selected rows, Space selects or deselects
  the focused row. `stil.js` moves the focus at once, so fast presses are not
  lost on Blazor Server, and keeps these keys from scrolling the page. The
  file manager's list gets it too.

### Fixed

- **Docs**: a code panel opened before WebAssembly started closed again when
  it started, and the page jumped. The open panels are noted until then and
  opened again.

## [1.4.0] - 2026-12-01

A file manager, and two ways in: `StilFileManager` browses, previews and
changes files from a source you choose, in memory, in a folder on the server
or in your own store. The docs site now asks whether you build with plain HTML
or with Blazor, shows every example as Razor or HTML, and has a section for
Stil CSS on its own. Nothing is renamed or removed: `1.3` apps update without
changes.

### Added

- **Stil for Blazor**: `IStilFileSource`, where a file manager's files come
  from: list, read, create, rename, move, delete and upload, with refusals
  reported as a `StilFileResult` (`StilFileProblem`) rather than an
  exception. `StilFileEntry` describes a file or folder, `StilFilePath` holds
  the rules for paths and names that every source shares, and
  `StilMemoryFileSource` keeps files in memory for demos and tests.
- **Stil for Blazor**: `StilTreeView` can load an item's children the first
  time it is expanded (`LoadChildren`, `HasChildren`, `LoadingText`), with a
  spinner meanwhile, as `StilTreeGrid` does. A load that returns null leaves
  the item collapsed, so expanding it again tries again.
- **Stil for Blazor and Stil CSS**: `StilFileManager`, folders and files from
  an `IStilFileSource`: a folder tree beside the files as a sortable list with
  selection or as tiles with thumbnails, breadcrumbs, a search, and a preview
  of images, PDFs and text with a download link. `@bind-Folder`,
  `@bind-View`, `OnOpen`; Backspace or Alt+ArrowUp goes up a folder. On a
  phone the tree is in a drawer. A folder that cannot be opened says why and
  can be tried again. Its texts are in the five built-in languages, and its
  CSS (`stil-file-manager`, `stil-file-tiles`) is in `stil.css`. The demo app
  has a "Files" page.
- **Stil for Blazor**: `StilFileManager` changes files too: new folder,
  rename, move (drag onto a folder, or "Move to"), delete after a
  confirmation, upload (a dialog, or files dropped on the list, with
  `MaxUploadSize`, `UploadAccept` and `MaxUploadFiles`) and download. What a
  user may do is `Actions` (`StilFileActions`), and `ReadOnly` turns off every
  change. A refused change is listed in the files with the reason. It uses
  its own dialog, so it needs no dialog or toast host.
- **Stil for Blazor**: `StilFolderFileSource`, the files of one folder on the
  server's disk for the file manager. No path leaves the folder: `..`,
  absolute paths, device names such as `CON`, and links are refused, and links
  are not listed. Uploads have `MaxFileSize` and `AllowedExtensions` and never
  replace a file; `ReadOnly` refuses every change.
- **Stil CSS**: `data-stil-drag` in `stil.js` gives a draggable element's drag
  data, so it also starts in Firefox. `downloadFile` takes bytes as well as
  text.
- **Docs**: every example's code can be shown as Razor or as HTML, for Stil
  CSS without Blazor. The choice applies to every example and is remembered.
  The HTML is rendered from the example itself, indented and with short ids,
  and says when it needs `stil.js`. Examples that need Stil for Blazor, such
  as the data grid and dialogs, keep their Razor and say so.
- **Docs**: a "Stil CSS" section with three pages: "Utilities" (the
  breakpoints, layout classes and utilities), "stil.js" (its attributes,
  events and functions) and "From Bootstrap" (the migration guide). The
  `stil-css` README links to them instead of repeating them.
- **Docs**: every component page says under its title whether it works with
  Stil CSS alone or needs Blazor. The dialogs page shows a dialog in HTML,
  opened with `stil.js`.

### Changed

- **Docs**: the home page offers two ways in, side by side: Stil CSS, for
  HTML and any framework, and Stil for Blazor, which includes the CSS. Each
  has its install command and a link to its own installation page. The stat
  cards and the feature list made way for one short line.
- **Docs**: Installation is two pages: "Install CSS" (`get-started/css`, new)
  and "Install for Blazor" (`get-started`, as before). The navbar's "Docs"
  link goes to the home page.

### Fixed

- **Stil for Blazor**: clicking a row of a `StilDataGrid` with `OnRowClick`
  (or with single selection) logged an error in the browser, because rows and
  cells got focus, double-click and click handlers without a delegate when
  they did not need them. They are now added only when they are used.
- **Stil CSS**: the Bootstrap migration guide said `stil.js` is 3 kB (it is
  22 kB gzipped) and that Stil has no carousel or popovers (it has both).

## [1.3.0] - 2026-11-27

AI assistants: Stil is new, so assistants guess its parameters and classes, or
fall back to Bootstrap. The docs site is now also Markdown with `llms.txt`,
and the new package `Stil.Mcp` is an MCP server that gives an assistant Stil's
real components, parameters, classes, tokens and examples. Nothing is renamed
or removed: `1.2` apps update without changes.

### Added

- **Docs**: the docs site for AI assistants, in the format of
  [llmstxt.org](https://llmstxt.org/): every page as Markdown beside its HTML
  (`components/buttons.md`, `index.html.md` for the home page), with its code
  examples and API tables; `llms.txt`, which links to them in the order of the
  sidebar with their descriptions; and `llms-full.txt`, every page in one file.
  `tools/export-docs.mjs` writes them from the rendered pages and stops if a
  link points at a page that was not exported.
- **Stil.Mcp**: a new package, an MCP server for AI assistants (Claude Code,
  GitHub Copilot, Cursor and others): `dnx Stil.Mcp --yes`. Its tools list the
  components and give a component's parameters, enum values, docs page and
  examples (`list_components`, `get_component`), another type's values or
  members (`get_type`), search everything (`search`), list the CSS classes and
  tokens (`list_css_classes`, `list_tokens`), give a docs example
  (`get_example`), the `dotnet new` command for a new app (`new_project`) and
  the setup of an existing one (`add_to_existing_app`). It reads the same
  sources as the docs site, runs locally over stdio and changes nothing.
- **Docs**: an "AI assistants" page under Get started: how to add `Stil.Mcp`
  to Claude Code, VS Code, Visual Studio and Cursor, what its tools answer,
  where `llms.txt` and the Markdown pages are, and tips for working with an
  assistant.

### Changed

- **Docs**: the API tables show the parameter and keyword names that
  `<paramref>` and `<see langword>` stand for in a description, which were
  left out.

### Fixed

- **Docs**: the home page said about 16 kB and 60 components; it is about
  24 kB gzipped and about 95 components.

## [1.2.0] - 2026-11-20

Reach and polish: the docs site is now static pages that search engines read
and that show at once, built with Stil's own SEO tools, and the CSS backlog
brings an on-color button, a max-width scale and striped progress bars. A data
grid rendered without interactivity no longer has focusable resize handles
without a value. Nothing is renamed or removed: `1.1` apps update without
changes.

### Added

- **Stil CSS and Stil for Blazor**: an on-color button
  (`stil-btn-on-color`, `StilButtonAppearance.OnColor`) for a button on a
  colored surface: it takes the surface's text color for its text and border,
  swapped on hover, so it has the surface's own contrast in every palette.
  `stil-bg-{variant}`, like brand sections, now hands its colors down as
  `--_on` and `--_on-bg`.
- **Stil CSS**: a max-width scale (`stil-mw-text`, `-form`, `-card`, `-page`,
  `-none`, with the tokens `--stil-width-text`, `-form` and `-card`), and
  `--stil-sticky-offset`, where `stil-sticky-top` and an article's table of
  contents stop, so they stay below a sticky navbar.
- **Stil CSS and Stil for Blazor**: striped and moving progress bars
  (`stil-progress-striped`, `stil-progress-animated`; `StilProgress`'s
  `Striped` and `Animated`). The stripes stand still when the user prefers
  reduced motion and are left out under the shown value.
- **Stil for Blazor**: `StilSeo` takes child content: other elements for the
  page's head, such as a stylesheet, since a page shows only one
  `HeadContent`.

### Fixed

- **Stil for Blazor and Stil CSS**: a data grid's column resize handles take
  focus only once `stil.js` has given them their column's width
  (`aria-valuenow`), and `stil.js` measures the grids already on the page
  when it loads. A grid rendered without interactivity no longer had
  focusable separators without a value (axe `aria-required-attr`).

### Changed

- **Docs**: the docs site renders each page on the server first
  (`docs/Stil.Docs.Host`, a Blazor Web App) and then runs it with
  WebAssembly, so its HTML has the page's content and a language picked in
  the navbar is already in the first render. `docs.yml` exports every page
  as a static file for GitHub Pages with `tools/export-docs.mjs`, so each
  address answers with status 200, with a real not-found page, and a
  `sitemap.xml` and `robots.txt` built with `StilSitemap` and `StilRobots`.
  Every page has a `StilSeo` with its title, description and canonical
  address. WebAssembly starts on the visitor's first scroll, pointer move,
  key, touch or focus, so a page shows at once: Lighthouse scores 100 for
  SEO and 94–100 for performance. The docs site references the patched
  ASP.NET Core WebAssembly packages (`10.0.15`).

## [1.1.0] - 2026-11-18

Websites: page blocks for a product site and a blog (`stil-blocks.css` and
`Stil.Blazor.Blocks`), pages as data with a generated editor, SEO and
sharing, a site's theme and languages, and `dotnet new stil-site`, a website
whose pages come from a database. The default font is now Geologica. Nothing
is renamed or removed: `1.0` apps update without changes.

### Added

- **Stil CSS**: page blocks for websites, in a separate, opt-in stylesheet:
  `stil-blocks.css` (`stil-css/blocks` on npm, and in the GitHub release).
  This first part has sections (`stil-section`, with muted and brand
  backgrounds and a header with an eyebrow, title and lead), a hero
  (centered, or split with a picture), a feature grid, a call to action, a
  stats band and a logo cloud. They size themselves to their section
  (container queries), and on the brand color the text, links, focus rings
  and buttons stay readable in every theme. A sample product site,
  `samples/Stil.Html/site.html`, is built only from them.
- **Stil for Blazor**: the same blocks as components in `Stil.Blazor.Blocks`:
  `StilSection`, `StilHero`, `StilFeatureGrid` with `StilFeature`,
  `StilCallToAction`, `StilStatsBand` with `StilStatsItem`, and
  `StilLogoCloud` with `StilLogo`, and `StilBlockTone` for their
  background. `<StilHead Blocks />` adds their stylesheet.
- **Stil CSS and Stil for Blazor**: the blocks that sell (Phase V2.1.2): a
  pricing table (`stil-pricing`, `StilPricing` with `StilPlan`) with a
  highlighted plan and a monthly/yearly switch that needs no JavaScript,
  testimonials (`StilTestimonials`, `StilTestimonial`), an FAQ on the
  accordion (`StilFaq`) and a team grid (`StilTeam`, `StilTeamMember`). The
  switch's texts are in all five languages. Cards on the brand color keep the
  page's colors inside.
- **Stil CSS and Stil for Blazor**: the frame of a site (Phase V2.1.3): a
  mega menu for the navbar (`stil-mega`, `StilMegaMenu` with
  `StilMegaMenuColumn` and `StilMegaMenuLink`), a footer with columns of
  links (`stil-footer`, `StilFooter` with `StilFooterColumn`), and a contact
  block (`stil-contact`, `StilContact`) with e-mail, phone, address, a map
  link and opening hours beside your form. Their labels are in all five
  languages.
- **Stil CSS and Stil for Blazor**: the blog (Phase V2.1.4): a post list
  (`stil-posts`, `StilPostList` with `StilPostCard`) whose cards are links
  as a whole, with tags, a featured post and paging, and an article layout
  (`stil-article`, `StilArticle`) with a picture, larger reading type and a
  table of contents beside the text. `StilPostMeta` shows who wrote a post
  and when, in the current culture. The texts are in all five languages.
- **Stil.Templates**: `dotnet new stil-site` (Phase V2.1.5), a product
  website built from the page blocks and rendered without interactivity: a
  home page, pricing with a monthly/yearly switch and questions, a blog with
  paging and articles (an unknown post is a 404), and a contact form that is
  checked on the server. It takes the theme options of `stil-app` and has no
  CSS of its own.
- **Docs**: the project wizard has a Website starter, which gives the
  `dotnet new stil-site` command with the chosen theme.
- **Stil for Blazor**: pages as data (Phase V2.2.1). A page is a versioned
  list of blocks with their settings and items (`StilPageData`,
  `StilBlockData`), read and written as JSON with `StilPageJson`
  (source-generated, so it works trimmed in WebAssembly; a newer version is
  refused). `StilPage` renders a page and `StilBlockView` one block, with
  the page blocks. `StilBlockCatalog` describes every built-in block type,
  its settings and items, for editors, and takes your own types with the
  component that renders them. The `contact` block can render a contact form
  that posts to your endpoint; its labels are in all five languages.
- **Docs**: Pages as data, with a page rendered from JSON and the block types.
- **Stil for Blazor**: `StilBlockEditor` (Phase V2.2.2), a form for one block
  generated from its type's definition: a field per setting, with its label,
  help and validation, and the block's items to add, move and remove. It
  edits the block in place and raises `BlockChanged`, so a `StilBlockView`
  beside it follows as you type. The focus follows a moved, added or removed
  item, a status region announces it, and its texts are in all five
  languages. `StilBlockDefinition.IsComplete` and `StilBlockSetting.HasValue`
  check the required settings. Its styles are in `stil-blocks.css`.
- **Docs**: Block editor, with the form beside a live preview and the JSON.
- **Stil for Blazor**: SEO and sharing (Phase V2.2.3). `StilSeo` writes the
  title, description, canonical address, Open Graph (with articles' dates and
  author), the Twitter card, robots and structured data of a page, in every
  render mode. `StilStructuredData` builds schema.org JSON-LD for an
  organization, a website, an article and an FAQ (also from an `faq` block).
  `StilSitemap` and `StilRobots` build `sitemap.xml` and `robots.txt` for a
  site to map to its endpoints.
- **Stil.Templates**: `stil-site` uses `StilSeo` on every page, with
  structured data for the organization, the site and each post, a canonical
  address per blog page, and a not-found page kept out of search.
- **Docs**: SEO and sharing.
- **Stil for Blazor**: themes and languages for a site as data (Phase V2.2.4).
  `StilSiteData` holds a site's theme, font, language and pages, read and
  written with `StilPageJson.SerializeSite` and `DeserializeSite`, which
  refuses a theme or font that could break out of the page's CSS. A page's
  `Key` links its translations; `AlternatesOf` gives the hreflang links for
  `StilSeo`'s new `Alternates`. `<StilHead />` takes a `Theme` and a `Font`
  for the document. `StilPage` marks its blocks with the page's language,
  and Stil's built-in texts in them follow it, and takes a `Theme` for its
  blocks. `StilTheme` and `StilFont` serialize to JSON.
- **Docs**: Themes and languages, with a site in two languages.
- **Stil for Blazor**: the section, FAQ, call-to-action and contact blocks
  have a `pageTitle` setting that makes their title the page's `h1`, for a
  page without a hero.
- **Stil.Templates**: `stil-site` renders its home page and pricing from
  page JSON in a SQLite database (Phase V2.2.5), filled from
  `Data/site.json` on the first run (`ISiteStore`, `SqliteSiteStore`), and
  any page added to the database gets its address. It serves
  `/sitemap.xml` and `/robots.txt`, lists an FAQ block as structured data,
  and takes the site's theme from the database. Lighthouse scores its pages
  100 for SEO.
- **Stil CSS**: a heading that a script focuses (Blazor's `FocusOnNavigate`
  gives the page's `h1` `tabindex="-1"`) no longer shows a focus ring.
- **Stil CSS**: in a collapsed navbar (on a phone), `stil.js` opens a
  dropdown in place inside the menu instead of floating over the page.
- **Stil CSS and Stil for Blazor**: the icons `mail`, `phone` and `map-pin`
  (`StilIcons.Mail`, `Phone`, `MapPin`).
- **Docs**: a Website section, with the pages Sections and heroes; Pricing,
  testimonials and FAQ; Header, footer and contact; and Blog.
- **Stil for Blazor**: `StilFont.VariationSettings`, for a variable font's
  own axes; `<StilHead />` sets it as `--stil-font-variation-settings`.

### Changed

- **Stil CSS, Stil for Blazor and Stil.Templates**: the default font is now
  Geologica at its sharpest (its `SHRP` axis at 100), a crisper font than
  Lexend. Both are free (SIL Open Font License) and come from Google Fonts.
  The CSS token is `'Geologica', 'Lexend', sans-serif`, so a page that loads
  only Lexend keeps it, and the new `--stil-font-variation-settings` token
  (`"SHRP" 100`) gives the sharpness; set it to `normal` for Geologica's
  rounder form. `StilFonts.Geologica` comes from Google Fonts instead of
  cdnfonts.com and is first in `StilFonts.All`. `dotnet new stil-app` and
  `stil-site` default to `--Font geologica`; `--Font lexend` keeps Lexend. An
  app that sets `options.Font` keeps its font.

### Fixed

- **Docs**: the Installation page still said the packages were not on NuGet
  and npm, and the home page said "0.x preview".

## [1.0.0] - 2026-11-12

The first stable version: from here on, names and APIs change only in a major
version. Apps on a `0.1` preview have a few renames to make; the
[migration notes](https://github.com/dradwul/Stil/blob/main/MIGRATING-TO-1.0.md)
list them all, with the new name next to the old.

### Changed

- **Breaking, all packages**: the API review before `1.0` (Phase 16.1). Names
  that broke the library's own rules are changed, once:

  | Was | Is now |
  | --- | --- |
  | `StilDropdown.AriaLabel`, `StilPopover.AriaLabel` | `Label` |
  | `StilPopover.Top` | `DropUp`, as on `StilDropdown` |
  | `StilKanban.CardTemplate` | `ItemTemplate` |
  | `StilTreeView.ChildrenSelector`, `StilTreeGrid.ChildrenSelector` | `Children` |
  | `StilColumn` (the column of `StilTable`) and its `Field` | `StilTableColumn` and `Value` |
  | `StilStepper.Current` | `Step`, as on `StilWizard` |
  | `StilNotification.Read` | `IsRead` |
  | `Gridlines` on the line, bar and scatter charts | `ShowGridlines` |
  | `--stil-backdrop` | `--stil-color-backdrop` |
  | `--stil-start`, `--stil-length`, `--stil-col`, `--stil-cols` (placing an event in the week and resource grids) | `--stil-event-start`, `--stil-event-length`, `--stil-event-col`, `--stil-event-cols` |
  | `--stil-load` (how booked a day is) | `--stil-day-load` |

  Members that are public only so stil.js can call them (the `[JSInvokable]`
  methods, the `Stil…EventArgs` of the `onstil…` events and
  `StilConfirmDialogContent`) are hidden from IntelliSense. The Stil for
  Blazor README lists the naming rules, and the Stil CSS README which stil.js
  exports are its public API.
- **Stil for Blazor**: `StilCameraCapture`, `StilScanner`, `StilScanInput`
  and `StilSignaturePad` are marked experimental in the docs, until they are
  checked on real devices.

- **Stil CSS and Stil for Blazor**: open dropdown menus and the lists of
  `StilAutocomplete`, `StilMultiSelect` and `StilTimePicker` sit in the
  top layer (stil.js), placed under their toggle or field and following it on
  scroll. A parent with `overflow`, such as a scrolling card, a table or a
  dialog, no longer cuts them off. Without stil.js they open in place, as
  before.

- **Stil CSS**: the samples, the demo and the docs site load the default font,
  Lexend, from Google Fonts in weights 400 and 600, instead of from
  cdnfonts.com, which serves only weight 400 (so semibold text was
  synthesized).
- **Stil CSS**: dark text on colored backgrounds (buttons, badges, alerts and
  other variants) is a soft gray, `#3d3d3d`, instead of black. On colors
  where that gray would fall below 4.5:1 it darkens just enough, so the text
  still meets WCAG AA.
- **Stil CSS**: a progress bar's value (`stil-progress-label` inside the bar)
  is centered on the whole track, and its text changes color where the bar
  ends, so it reads on both parts. The bar takes its width from
  `--stil-progress-value`; `style="width: …"` still works.
- **Stil for Blazor**: `StilProgress` with `ShowValue` uses that label, also
  at the medium size.

### Added

- **All packages**: a public API baseline (Phase 16.2). Each package lists
  its public API in `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`,
  and the build fails when the API changes without them, so a rename can no
  longer slip into a release. `tools/update-public-api.mjs` updates the
  lists after a deliberate change.
- **Stil CSS**: a size budget for `stil.min.css`, `stil.js` and the chart
  stylesheet (`tools/check-size.mjs`, part of `npm run check` and CI).
- **Docs**: [migration notes from `0.1` to `1.0`](https://github.com/dradwul/Stil/blob/main/MIGRATING-TO-1.0.md),
  with every rename and the new name next to the old, linked from the
  README.
- **Docs**: the axe checks in CI cover every page of the documentation site,
  in light and dark mode, next to the samples and the demo.
- **Stil for Blazor**: `StilQrCode` and `StilBarcode` (Code 128, EAN-13,
  EAN-8) draw codes as SVG in C#, with no dependency, so they render in
  static SSR and print sharply. `StilCodes` has the encoders (`QrSvg`,
  `QrModules`, `BarcodeSvg`, `BarcodeModules`, `EanCheckDigit`) for PDFs and
  label printers.
- **Demo**: the orders page has notes in Markdown and a product description in
  rich text (in the edit dialog, and shown in a new Details dialog), and above
  the grid revenue per week with a margin line, a gauge of the share delivered
  and a heat map of orders by weekday and time. The gallery has a bubble chart.
- **Stil.Charts**: `StilHeatMap` shows a value across two categories, such as
  orders by weekday and hour: items fall into cells by `Row` and `Column`,
  and a cell sums their `Value` or counts them. `Rows` and `Columns` set the
  order, a legend shows the range, and the data table lists every cell.
- **Stil.Charts**: bars and a line in one chart: a `StilChartSeries` with
  `Line="true"` is drawn as a line over the bars of a `StilBarChart`, and
  `SecondaryAxis="true"` measures a series on a second value axis at the right
  of a vertical line or bar chart (`SecondaryAxisTitle`, `SecondaryMin`,
  `SecondaryMax`, `SecondaryTickFormat`).
- **Stil.Charts**: `StilScatterChart` places one point per item by `X` and
  `Y`, colored by `Group`, with its own axis titles, limits and formats; with
  `Size` it is a bubble chart. Its summary tells screen readers the ranges and
  whether the values rise or fall together, and the data table lists every
  point.
- **Stil.Charts**: `StilGauge` shows a value on a scale as a half circle or a
  bar (`Shape`), with a `Target` and tinted `Ranges` (`StilGaugeRange`). It is
  a `role="meter"` with the value, range, scale and target in its text.
- **Stil.RichText** (new package, on AngleSharp and Stil.Markdown):
  `StilRichTextEditor` writes formatted text with a toolbar (bold, italic,
  heading, lists, quote, code, link, clear formatting), Ctrl+B, Ctrl+I and
  Ctrl+K, and clean pastes from Word, Google Docs and web pages; it stores
  sanitized HTML or Markdown and works with EditForm validation.
  `StilRichTextView` shows it, also in static SSR. `StilRichText.Sanitize`,
  `ToMarkdown`, `FromMarkdown` and `HasText` work on the server.
- **Stil CSS**: the rich text editor (`stil-richtext`, with a placeholder and
  `--stil-richtext-height`). In stil.js, `[data-stil-richtext]` with toolbar
  commands, shortcuts and paste cleaning, `initRichText` and
  `cleanRichText`.
- **Stil.Markdown**: `StilMarkdownRenderer.IsSafeUrl` tells whether a link or
  image address is safe to show.
- **Stil.Markdown** (new package, on Markdig): `StilMarkdown` shows Markdown
  safely (raw HTML as text, only safe links and images) with tables, task
  lists, autolinks and strikethrough, also in static SSR; `StilMarkdownEditor`
  writes it with a toolbar, Ctrl+B, Ctrl+I and Ctrl+K, a preview in a tab or
  beside the text, EditForm validation and image uploads.
  `StilMarkdownRenderer.ToHtml` gives the same HTML on the server.
- **Stil CSS**: `stil-prose`, the typography and spacing of formatted text,
  and the Markdown editor (`stil-markdown-editor`). In stil.js,
  `textarea[data-stil-markdown]` with toolbar commands and shortcuts, and
  `insertMarkdown`.
- **Stil for Blazor**: `StilGantt<TItem>`, a Gantt chart: one row per task, a
  bar over its days with its progress, milestones, and finish-to-start arrows
  from `DependsOn` (dashed in the danger color when a task starts too early).
  Months, dates, weekends and today above and behind; it works in static SSR.
- **Stil CSS**: `stil-gantt` and the bar variants `stil-gantt-bar-{variant}`.
- **Demo**: an office move plan as a Gantt chart (`/project`).
- **Stil for Blazor**: `StilResourcePlanner<TItem>`, one day with resources
  (rooms, people, vehicles) as rows and time across, with the calendar's
  selectors and dragging: a booking moves to another time or row, resizes,
  and a drag on an empty row books it (`OnItemChange` with `Resource`,
  `OnSlotSelect` with a `StilResourceSlot`).
- **Stil CSS**: `stil-resource`; stil.js's week dragging also runs across, in
  a resource schedule.
- **Demo**: meeting room bookings (`/rooms`).
- **Stil for Blazor**: recurring events in `StilCalendar`, `StilWeekPlanner`
  and `StilAgenda`: a `Recurrence` selector gives an item a `StilRecurrence`
  (daily, weekly on given days, monthly or yearly, with an interval, an end
  date or a count, and exceptions), read from and written as an iCalendar
  RRULE. Dragging one occurrence raises `OnItemChange` with its original start
  in `Occurrence`.
- **Stil for Blazor**: `StilNotificationCenter`, a bell with the unread count
  and a panel of notifications from the new `IStilNotificationService`.
  `IStilToastService.Show(…, keep: true)` keeps a toast there after it
  closes, and `StilOptions.KeepToasts` keeps every toast. A `bell` icon
  (`StilIcons.Bell`).
- **Stil CSS**: `stil-notification-*` and the `stil-icon-bell` icon.
- **Demo**: the navbar has a notification bell, and a check-in is kept there.
- **Stil for Blazor**: `StilCommandPalette`: Ctrl+K (Cmd+K) opens a search
  over pages and actions (`StilCommand`) in a modal dialog, with groups,
  keywords, shortcuts, the combobox keys and the recent choices first.
- **Stil CSS**: `stil-command-palette`, and in stil.js `bindCommandKey`,
  `readStorage` and `writeStorage`.
- **Demo**: the navbar has the command palette.
- **Stil for Blazor**: `StilKanban<TItem>`, a board of columns whose cards
  move by dragging (also by touch) and with the keyboard (Space picks a card
  up, the arrow keys move it, Space drops it, Escape puts it back), announced
  to screen readers. Columns have WIP limits (`Limit`) and collapse.
  `OnCardMove` gets a `StilKanbanMove` whose `ApplyTo` updates your list.
- **Stil CSS**: `stil-kanban`, and in stil.js the `stilcardmove` event,
  arrow-key focus between cards and `focusCard`.
- **Demo**: a task board (`/tasks`).
- **Demo**: a check-in desk (`/check-in`) that scans a visitor's code, takes
  a signature, writes the visit to the log and chats with the host, live
  between two windows.
- **Stil for Blazor**: `StilChat<TItem>` and `StilComments<TItem>`, a
  conversation or a comment thread on the activity log's selectors: own
  messages on the other side, runs, day separators, a composer (Enter or
  Ctrl+Enter sends), attachments, "is typing", and polite announcements of
  new messages. Stil renders and raises `OnSend`; the transport is the app's.
- **Stil CSS**: `stil-chat` and `stil-comments`, and `data-stil-send` on a
  textarea in stil.js.
- **Stil for Blazor**: `StilActivityLog<TItem>`, a log of what happens from
  your items and selectors (`Time`, `Title`, `Actor`, `Type`, `Variant`,
  `Icon`, `Details`): newest first, grouped by day, with localized relative
  times that keep up to date, search, filters by type and person, and
  virtualization. New entries are highlighted and announced politely.
  `StilTimeline<TItem>` is the compact form, for an order's history.
- **Stil CSS**: `stil-log` and `stil-timeline`, with the marker variants
  `stil-log-marker-{variant}`.
- **Stil for Blazor**: `StilSignaturePad` takes a signature drawn with a
  finger, pen or mouse (pressure, undo, clear) or a typed name, as a
  `StilSignature` that is null until signed, so `[Required]` works. It saves
  as SVG (`ToSvg`, in C#) and PNG (`ToPngAsync`).
- **Stil CSS**: `stil-signature` (pad, canvas, line, placeholder and typed
  name), and in stil.js `initSignaturePad`, `drawSignature` and
  `signaturePng`.
- **Stil for Blazor**: `StilScanner` reads barcodes and QR codes with the
  camera (the browser's `BarcodeDetector`, or a decoder the app registers
  with stil.js's `registerScanDecoder`), with camera switching, a flashlight
  button, a scan sound and a field for typed codes. `StilScanInput` takes
  codes from handheld USB and Bluetooth scanners and tells them from typing.
  Both raise `OnScan` with a `StilScanResult`.
- **Stil CSS**: `stil-scanner` (view, preview, aiming frame and status), and
  in stil.js `startScanner`, `stopScanner`, `setTorch`, `hasTorch`,
  `registerScanDecoder` and `initScanInput`.
- **Stil CSS**: `stil-qr-code`, `stil-barcode` and `stil-code-invalid`, with
  the tokens `--stil-barcode-color` and `--stil-barcode-bg`.

- **Stil for Blazor**: `options.Font` in `AddStil()` gives the whole app a web
  font; `<StilHead />` links its stylesheet and sets `--stil-font-family`.
  `StilFonts` has ready-made fonts: Lexend, the default, from Google Fonts in
  both weights Stil uses (400 and 600) and free for any use under the SIL Open
  Font License, and from cdnfonts.com BR Shape, BR Cobane, BR Segma,
  BR Sonoma, Averral, Sukplena, TASA Explorer, Halcom, Utara, Geologica,
  BLOWREPH, Taster and WARM STORIES. The docs say to check a cdnfonts.com
  font's license before using it in a product; the BR fonts are commercial.
  `StilFont.CdnFonts("…")` takes any other font there and
  `StilFont.Google("…")` any Google font.
- **Stil.Templates**: `--Font` picks one of those fonts (`lexend` by default,
  or `system` for none) and `--GoogleFont` any Google font.
- **Stil CSS**: `samples/Stil.Html/fonts.html` compares the fonts.
- **Docs**: the theme builder previews the cdnfonts.com fonts and writes
  `options.Font` in its C#.
- **Stil.Templates**: `dotnet new stil-app --Features …` adds features to the
  app: `charts`, `markdown`, `richtext`, `datagrid`, `calendar`,
  `schedule`, `kanban`, `gantt`, `chat`, `activity`, `scanner`,
  `signature`, `commands`, `notifications`, or `all`. Each adds what it
  needs (the package, the stylesheet and the `@using` for `Stil.Charts`,
  `Stil.Markdown` and `Stil.RichText`), a page with sample data in
  `Components/Pages/Features/`, and an item in the navbar's Features menu;
  `commands` puts a command palette in the navbar and `notifications` a bell.
  With `--Interactivity None` the feature pages are interactive on their own.
  `templates/test-templates.mjs` builds every feature alone and all of them
  together.
- **Stil.Templates**: `dotnet new stil-app --Starter …` starts from a complete
  app: `admin` (orders in a grid with editing in dialogs, export and a change
  history), `dashboard` (KPI cards with sparklines, line, bar and donut charts,
  and a product list), `monitoring` (gauges, sparklines and a heat map
  refreshed every five seconds, alerts under the bell, an event log),
  `finance` (revenue against the budget with a margin line, budget used per
  department, Markdown notes and transactions with totals and export) or
  `planner` (the week planner, resource schedule, kanban board and Gantt
  plan). `blank`, the default, is the app as before. Each starter's sample
  data sits behind a small interface in `Data/` (`IOrderService`,
  `ISalesService`, `IMonitoringService`, `IFinanceService`), so an app shows
  real data by registering its own implementation. The blank app's
  `OrderStore` is now `IOrderService` with `InMemoryOrderService`; apps made
  from the template earlier are not affected.

- **Stil.Templates**: `--Radius` (`sharp`, `small`, `default`, `large`,
  `round`) sets how round the corners are, in `AddStil()`.
- **Docs**: a New app page, a wizard in four steps (starter, features, theme,
  project) that shows the `dotnet new install` and `dotnet new stil-app`
  commands for the choices, with a live preview of the theme and a link that
  opens the wizard with the same choices.

### Fixed

- **Stil CSS**: while a data grid loads (`aria-busy="true"`), its rows were
  faded to 60%, which took the text below 4.5:1 in light mode. They now take
  the muted text color, which stays readable.
- **Stil CSS**: a closed dropdown menu, and a hidden tooltip, still took up
  room in the page's layout, so one near the right edge made the page scroll
  sideways on a phone. Both are now `display: none` while hidden; the tooltip
  still fades in.
- **Stil CSS**: a wide table (`stil-table-responsive`) or a splitter pane
  that scrolls, with nothing focusable inside, could not be scrolled with the
  keyboard. `stil.js` now makes such a box focusable while it scrolls, with a
  focus ring.
- **Stil CSS**: the time in your own chat messages
  (`stil-chat-message-mine`) was faded, which took it below 4.5:1 on the
  primary color. It now keeps the full text color.
- **Stil CSS**: the PIN field (`stil-pin`) showed focus only by a change of
  color, and the PDF viewer's frame not at all. Both now get the focus ring.
- **Docs**: the Cards and alerts page never finished loading: its first
  example had the page's own name, so the page showed itself, without end.
- **Stil CSS**: `npm run check` reported `dist/` as out of date on Windows
  right after `npm run build`, when Git had checked a source file out with
  CRLF line endings. The build now reads the sources with LF line endings.
- **Stil.Markdown**: the checkboxes of a task list (`- [x] Done`) had no
  accessible name, which axe reports. Each now has the task's text as its
  `aria-label`.
- **Stil CSS**: the keyboard shortcut in the command palette's button and list
  (`stil-command-kbd`) kept the dark fill of a plain `<kbd>` under its muted
  text, which failed the contrast check. It is now an outlined key.

## [0.1.0-preview.4] - 2026-11-03

The first release on nuget.org since `0.1.0-preview.2`; it also contains
the changes listed under `0.1.0-preview.3`.

### Added

- **Stil for Blazor**: totals and export in `StilDataGrid`. `Aggregate` on a
  column (sum, average, count, min, max) or `AggregateValue` adds a totals
  row over every filtered row; `ShowExport` and `ExportCsvAsync()` give the
  filtered and sorted rows of every page as CSV that Excel opens as it is.
  With an `ItemsProvider`, `StilDataGridRequest.ComputeAggregates` computes
  the totals in the database and the export pages through the provider.
- **Stil for Blazor**: column layout in `StilDataGrid`: `ResizableColumns`,
  `ReorderableColumns` (dragging headers), `ShowColumnChooser`, frozen start
  and end columns (`Frozen`), and `@bind-Layout` (`StilDataGridLayout`) to
  save and restore the order, widths, hidden columns and sort.
- **Stil for Blazor**: grouping in `StilDataGrid`: `@bind-GroupBy` (one or
  more columns) and `ShowGroupChooser`, with group headers that show the
  value, the row count and the column totals, and collapse and expand with
  the mouse and keyboard (all at once from the toolbar). Paging counts rows
  and virtualization shows the headers in place. With an `ItemsProvider`,
  `StilDataGridRequest.GroupBy` and `ComputeGroups` give the groups.
- **Stil for Blazor**: editing in place in `StilDataGrid`: `EditMode` Row
  (with `StilDataGridEditColumn`, a double click, Enter or F2) or Cell, Stil
  fields for text, number, date, enum and bool columns or an `EditTemplate`,
  validation with data annotations next to the fields, `OnRowSave` (return
  false to keep editing), `OnRowCancel` and `AddRowAsync()` for a new row.
- **Stil for Blazor**: `StilTreeGrid<TItem>`, a data grid for items with
  children (`ChildrenSelector`, or `LoadChildren` on demand with a spinner).
  Columns, sorting (per parent), filters (matches keep the rows above and
  below them), editing and export work as in `StilDataGrid`; rows with
  children show the totals of the rows below them. The WAI-ARIA treegrid
  pattern with the arrow keys, Home and End.
- **Stil CSS**: the `stil-data-grid-totals` row, column resize handles, drag
  markers, frozen columns, group header rows (`stil-data-grid-group`) and rows being edited (`stil-data-grid-editing`), tree grids (`stil-tree-grid`), a `pencil` icon, and `stil.js`'s `downloadFile`, column resizing
  and moving (`stilcolumnresize`, `stilcolumnmove`), `freezeColumns`, `focusEditor` and `focusRow`.
- **Stil CSS**: every GitHub release has `stil.css`, `stil.min.css` and
  `stil.js` attached.

## [0.1.0-preview.3] - 2026-11-03

Tagged but not published: the release failed. These changes ship in
`0.1.0-preview.4`.

### Added

- **Stil CSS**: skeleton, splitter, carousel, image cropper, camera and PDF
  frame styles (`stil-skeleton`, `stil-splitter`, `stil-carousel`,
  `stil-cropper`, `stil-camera`, `stil-pdf`), and the `camera` and `download`
  icons. `stil.js` resizes splitters (`stilsplit`), runs carousels
  (`stilslide`, autoplay) and exports functions for cropping, the camera and
  printing.
- **Stil for Blazor**: `StilSkeleton` (also as the data grid's loading
  state), `StilSplitter`, `StilCarousel`, `StilImageCropper` and
  `StilCameraCapture` (both give a `StilImageData`), and `StilPdfViewer`.

## [0.1.0-preview.2] - 2026-11-03

### Fixed

- **Stil CSS**: `body.stil-scope` has no margin, so an app with a dark theme
  no longer shows a light edge around the page (the browser's default 8px
  body margin). This also fixes apps made with `dotnet new stil-app`, the
  demo and the docs site.
- **Stil CSS**: in a mini month (`stil-calendar-mini`), days of the other
  months are no longer tinted by their load, so their muted date keeps its
  contrast in dark mode.

## [0.1.0-preview.1] - 2026-10-30

### Added

- **Stil CSS** (`stil-css`):
  - Tokens (`--stil-*`) for colors, typography, spacing, shape, depth and
    motion, with light, dark and auto modes through `data-stil-theme`.
    The default font is Lexend, used when the page loads it.
  - Derived colors: text on colored backgrounds, links and focus rings stay
    WCAG AA readable for any brand color. CI runs 163 contrast checks.
  - Cascade layers (`stil.tokens`, `stil.reset`, `stil.base`,
    `stil.components`, `stil.utilities`) and a reset and base styles scoped to
    `.stil-scope`.
  - Layout: container, 12-column grid, stack, cluster and sidebar layout.
  - Components: buttons, forms and input groups, cards, alerts, badges,
    avatars, lists, tables, data grid, combobox and multi-select, chips, date
    range, file drop zone, stat cards, tree, accordion, nav and nav groups,
    navbar, breadcrumbs, pagination, tabs, dropdowns, dialogs, drawers,
    tooltips, progress, spinners and toasts.
  - Popover, slider and range, rating, color picker, one-time code, stepper
    and wizard styles (`stil-popover`, `stil-slider`, `stil-range`,
    `stil-rating`, `stil-color`, `stil-pin`, `stil-stepper`, `stil-wizard`).
  - Calendar components: events with variants or an own color, a month grid
    tinted by how busy each day is, a week time grid with free blocks and a now
    line, and an agenda. `stil.js` adds keyboard navigation in the month grid
    and dragging events in a week grid (`data-stil-editable`).
  - About 900 utility classes and about 30 built-in icons (`stil-icon-*`).
  - Right-to-left support: logical properties throughout, mirrored switches,
    drawers and tree chevrons, and arrow and chevron icons that flip under
    `dir="rtl"` (`stil-icon-directional` for icons of your own).
  - `stil.js`, an optional 20 kB module for dropdowns, dismissing, dialogs,
    toggles, calendar dragging, popover placement, input masks, language
    links (`data-stil-culture`) and keyboard handling.
- **Stil for Blazor** (`Stil`):
  - About 60 components, with one for every Stil CSS component, including
    `StilDataGrid` (sorting, filtering, paging, selection, virtualization and
    server-side data), `StilAutocomplete`, `StilMultiSelect`,
    `StilDateRangePicker`, `StilFileUpload`, `StilTreeView`, `StilNavGroup`
    and `StilStatCard`.
  - More inputs: `StilTimePicker` and `StilDateTimePicker` (typed times and
    steps in the culture's format), `StilSlider` and `StilRangeSlider`,
    `StilRating`, `StilColorPicker` (with a contrast hint), `StilMaskedInput`,
    `StilPinInput` and `StilPopover` (the Popover API).
  - `StilWizard`, `StilWizardStep` and `StilStepper`: a form in steps where
    Next validates only the current step's fields.
  - `StilCalendar`, `StilWeekPlanner` and `StilAgenda`: a month, a week
    planner and an agenda from one list of items, showing how booked each day
    is and where the free time is. The planner can move, resize and create
    events by dragging, and turns into an agenda on small screens.
  - Form fields with EditForm validation, labels, hints, add-ons and
    `aria-describedby`/`aria-invalid`.
  - `IStilDialogService`, `IStilToastService`, `AddStil()`, `StilTheme`,
    `StilHead` and `StilThemeProvider`.
  - `StilIcon` with built-in icons, and `IStilIconProvider` for other icon
    sets.
  - Localization: every built-in text (screen reader labels, empty states,
    chart summaries) in English, Swedish, Norwegian (Bokmål), Danish and
    Finnish, following the UI culture. Text parameters override one
    component, `AddStil(o => o.Texts.Add(…))` rewords a text everywhere or
    adds a language, and `IStilLocalizer` reads texts from elsewhere.
  - `AddStilLocalization()`: the app's own texts from `Locales/*.json`
    through the standard `IStringLocalizer<T>`, embedded by the package so
    the files work in Server, static SSR and WebAssembly.
  - `StilLanguageSelector` and `StilCulture`: a language menu that stores
    the choice in the ASP.NET Core culture cookie and local storage, and
    helpers for WebAssembly startup and `<html dir>`. Tabs and tree views
    follow the reading direction of right-to-left cultures.
  - XML documentation for IntelliSense, Source Link and symbol packages.
- **Stil.Charts**: SVG line, area, bar (grouped, stacked or horizontal), donut
  and sparkline charts that follow the theme and dark mode and render in static
  SSR. Each chart has a generated summary and a data table for screen readers.
- **Stil.Templates**: `dotnet new stil-app`, with a language selector,
  `Locales/*.json` and a `Culture` option for the default language.
- A documentation site with live examples, API tables and a theme builder.
- A guide for migrating from Bootstrap.

[Unreleased]: https://github.com/dradwul/Stil/compare/v1.8.0...HEAD
[1.8.0]: https://github.com/dradwul/Stil/compare/v1.7.0...v1.8.0
[1.7.0]: https://github.com/dradwul/Stil/compare/v1.6.0...v1.7.0
[1.6.0]: https://github.com/dradwul/Stil/compare/v1.5.0...v1.6.0
[1.5.0]: https://github.com/dradwul/Stil/compare/v1.4.1...v1.5.0
[1.4.1]: https://github.com/dradwul/Stil/compare/v1.4.0...v1.4.1
[1.4.0]: https://github.com/dradwul/Stil/compare/v1.3.0...v1.4.0
[1.3.0]: https://github.com/dradwul/Stil/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/dradwul/Stil/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/dradwul/Stil/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/dradwul/Stil/compare/v0.1.0-preview.4...v1.0.0
[0.1.0-preview.4]: https://github.com/dradwul/Stil/compare/v0.1.0-preview.3...v0.1.0-preview.4
[0.1.0-preview.3]: https://github.com/dradwul/Stil/compare/v0.1.0-preview.2...v0.1.0-preview.3
[0.1.0-preview.2]: https://github.com/dradwul/Stil/compare/v0.1.0-preview.1...v0.1.0-preview.2
[0.1.0-preview.1]: https://github.com/dradwul/Stil/releases/tag/v0.1.0-preview.1
