# Stil for Blazor

Stil for Blazor is a set of themeable Blazor components built on
[Stil CSS](https://github.com/dradwul/Stil/tree/main/src/Stil.Css). It
includes buttons, icons, form fields with validation, lists, tables, cards,
alerts, navigation, tabs, dropdowns, accordions, dialogs, drawers and toasts. Every component renders plain HTML with
`stil-*` classes. You can mix the components with hand-written Stil markup,
and theme both with the same `--stil-*` tokens.
[Why Stil?](https://dradwul.github.io/Stil/why-stil) says what it does
differently, and when it may not be the right choice.

> **Status:** stable (`1.8`). Requires .NET 10. The API changes only in a
> major version ([Semantic Versioning](https://semver.org/)), except the
> components marked *experimental* below. Coming from a `0.1` preview? See the
> [migration notes](https://github.com/dradwul/Stil/blob/main/MIGRATING-TO-1.0.md).

## Get started

For a new app, `dotnet new stil-app` from
[Stil.Templates](https://github.com/dradwul/Stil/tree/main/templates/Stil.Templates)
does all of these steps. To add Stil to an existing Blazor Web App:

1. Install the package:

   ```shell
   dotnet add package Stil
   ```

2. Register the services in `Program.cs`:

   ```csharp
   builder.Services.AddStil();
   // Optional global theme:
   // builder.Services.AddStil(o => o.Theme.Primary = "#6741d9");
   ```

3. Add the stylesheet (and the global theme) to the `<head>` in `Components/App.razor`:

   ```razor
   <StilHead />
   ```

   `StilHead` links `_content/Stil/stil.min.css`. To link the file yourself,
   use `<link rel="stylesheet" href="@Assets["_content/Stil/stil.css"]" />`.
   Add `class="stil-scope"` to `<body>` so Stil also styles the font,
   headings and links on your pages.

4. Add the namespaces to `_Imports.razor`:

   ```razor
   @using Stil.Blazor
   @using Stil.Blazor.Components
   ```

5. If you use dialogs or toasts from code, add the hosts once to an
   interactive layout:

   ```razor
   <StilDialogHost />
   <StilToastHost />
   ```

The library also ships a small script, `stil.js`, which Blazor loads
automatically. It closes dropdowns on an outside click or Escape, handles
dismissing alerts on statically rendered pages, moves between the days of a
calendar month, drags events in an editable week planner, and stops the keys
that trees, tabs and pickers handle from also scrolling the page or submitting
a form. You do not need to add a
`<script>` tag.

## Render modes

| Works in static SSR | Needs an interactive render mode (Server, WebAssembly or Auto) |
| --- | --- |
| Button (links and submit), Badge, Card, StatCard, Container, Heading, Icon, List, ListItem (as a link), Avatar, Table, DataGrid (first page, initial sort), TreeView (initial state), NavGroup, Breadcrumbs, Pagination with `HrefTemplate`, Calendar, WeekPlanner and Agenda (navigation with `HrefTemplate`), Nav, NavLink, Navbar (the menu button works through stil.js), Accordion, the layout components, Progress, Spinner, Tooltip, ThemeProvider, Head, form fields inside an enhanced `EditForm`, Dropdown, dismissible Alert | Button `OnClick`, ListItem `OnClick`, Table `OnRowClick`, Pagination with buttons, Tabs switching, `@bind-Open` on Dropdown and AccordionItem, Dialog, Drawer, DialogService, ToastService, DataGrid sorting, filters, paging and selection, Autocomplete, MultiSelect, TreeView keyboard and selection, FileUpload (the drag highlight and remove buttons), Calendar day selection, event clicks and dragging in WeekPlanner, FileManager |

## Components

The color components share the `StilVariant` enum: `Primary`, `Secondary`,
`Success`, `Danger`, `Warning` and `Info`. Sizes use `StilSize`: `Medium`,
`Small` and `Large`. Every component passes extra HTML attributes to its root
element. A `class` you supply is added to the component's own classes and
never replaces them.

The parameters follow a few rules, so a name means the same everywhere:

- `Value` and `ValueChanged` (`@bind-Value`) for what an input holds;
  other two-way state is named for what it is (`@bind-Open`, `@bind-Step`,
  `@bind-Date`, `@bind-SelectedItem`).
- `Label` is the accessible name, or the visible label of a field. A visible
  text is `…Text` (`EmptyText`, `NextText`), an accessible name of a part is
  `…Label` (`CloseLabel`), and a text with placeholders is `…Format`.
- `Items` are the data, `ItemKey` keeps rows apart, `ItemText` or
  `ItemTemplate` shows one item, and a function per field picks a value from
  an item (`Title`, `Start`, `Children`).
- `Disabled`, `Size` (`StilSize`), `Variant` (`StilVariant`) and
  `Appearance` (`StilButtonAppearance`) mean the same on every component.
  On a picture or a chart, `Size` and `Height` are lengths instead.
- `Show…` turns on a part (`ShowNavigation`, `ShowGridlines`), and `On…` is
  an event (`OnClick`, `OnItemChange`).

Components marked *experimental* below use device features that are not yet
checked on real phones and scanners. Their API may still change after `1.0`.

### Icons

```razor
<StilIcon Name="@StilIcons.Search" />                   @* decorative, aria-hidden *@
<StilIcon Name="@StilIcons.Warning" Label="Warning" Size="24px" />
<StilButton><StilIcon Name="@StilIcons.Plus" /> New order</StilButton>
```

`StilIcon` draws Stil's built-in icons as inline SVG in the current text
color. They are 1em in size, so they follow the text unless `Size` is set.
`StilIcons` lists the names. To use another icon set, register a provider;
names it does not know fall back to the built-in icons:

```csharp
// Material Symbols (Apache 2.0): load its stylesheet in App.razor, then
builder.Services.AddStil(o => o.IconProvider = new StilLigatureIconProvider("material-symbols-outlined"));
// <StilIcon Name="shopping_cart" />
```

Implement `IStilIconProvider` for SVG sprites or other sets, or put any
markup inside `<StilIcon>…</StilIcon>`.

Weather icons are built in too: `Sun`, `Moon`, `CloudSun`, `CloudMoon`,
`Cloud`, `Fog`, `Drizzle`, `Rain`, `Sleet`, `Snow`, `Thunder`, `Wind` and
`Thermometer`. Give one a `Label` when no text beside it names the weather:
`<StilIcon Name="@StilIcons.Rain" Label="Rain" /> 4 °C`. Their CSS classes,
for plain HTML, come with `<StilHead Weather />`.

### Buttons and badges

```razor
<StilButton OnClick="Save">Save</StilButton>
<StilButton Variant="StilVariant.Danger" Appearance="StilButtonAppearance.Outline">Delete</StilButton>
<StilButton Loading="_saving" Type="submit">Save</StilButton>
<StilButton Href="/orders" Appearance="StilButtonAppearance.Ghost">All orders</StilButton>
<StilBadge Variant="StilVariant.Success">Delivered</StilBadge>
```

| Component | Parameters |
| --- | --- |
| `StilButton` | `Variant`, `Appearance` (Solid, Outline, Ghost, OnColor for a colored surface), `Size`, `Type` (default "button"), `Disabled`, `Loading` (spinner, ignores clicks), `Pressed` (toggle, aria-pressed), `IconOnly`, `Href`/`Target` (renders a link), `OnClick` |
| `StilBadge` | `Variant`, `Subtle` |
| `StilButtonGroup` | `Label`. Joins its buttons into one control (`role="group"`). |
| `StilCloseButton` | `Label` (default "Close"), `OnClick` |
| `StilCopyButton` | `Value` (the text it copies), `Text` (default "Copy"), `Label`, `IconOnly`, `Variant`, `Appearance`, `Size`, `Disabled`. Shows and announces "Copied"; where the browser refuses, it shows the text, selected. Copies in the browser, so it works in static SSR too. |
| `StilShare` | `Url` (default: the page it is on), `Title`, `Text` (a message with the link), `ShowQrCode` (default true), `Links` (your own `StilDropdownItem`s; the context is the whole address), `ButtonText` (default "Share"), `Label`, `IconOnly`, `Variant`, `Appearance`, `Size`, `Disabled`. Opens the device's own menu on a phone or a tablet, and elsewhere a menu with copy link, e-mail and a QR code. |

### Lists

A row with a title, an optional description and content at the start or end.
On its own, a row is a bordered box; inside a `StilList` the rows are joined.
A row with `Href` becomes a link, and one with `OnClick` becomes a button.

```razor
<StilListItem Title="Order #1042" Badge="Delivered" BadgeVariant="StilVariant.Success" />

<StilList>
    @foreach (var order in orders)
    {
        <StilListItem Title="@($"Order #{order.Id}")" Description="@order.Customer"
                      Badge="@order.Status" BadgeVariant="@VariantOf(order.Status)"
                      Href="@($"orders/{order.Id}")" />
    }
</StilList>
```

| Component | Parameters |
| --- | --- |
| `StilList` | `Flush` (no outer border, for use inside a card) |
| `StilListItem` | `Title`, `Description`, `Start`, `End`, `Badge`/`BadgeVariant`/`BadgeSubtle`, `Href`, `OnClick`, `Selected` (aria-current), `Disabled`, `ChildContent` |

### Cards, alerts and layout

```razor
<StilCard Title="Team" Subtitle="4 members" HeadingLevel="3">
    <HeaderActions><StilButton Size="StilSize.Small">Invite</StilButton></HeaderActions>
    <ChildContent>…</ChildContent>
    <Footer><StilButton>Save</StilButton></Footer>
</StilCard>

<StilAlert Variant="StilVariant.Warning" Title="Heads up" Subtle Dismissible>Maintenance on Sunday.</StilAlert>
```

| Component | Parameters |
| --- | --- |
| `StilCard` | `Title`, `Subtitle`, `HeadingLevel` (default 2), `HeaderActions` (moves the title into a header bar), `Footer` |
| `StilAlert` | `Variant` (default Info), `Subtle`, `Title`, `Dismissible`, `OnDismiss`, `Role`. Danger and Warning use `role="alert"`; the others use `"status"`. |
| `StilContainer` | `Fluid` |
| `StilHeading` | `Level` (1–6) |
| `StilAvatar` | `Name` (accessible name and initials), `ImageSrc`, `Size` |
| `StilAccordion` | `Multiple` (allow several open; by default one at a time, without JavaScript), `Flush` |
| `StilAccordionItem` | `Title` or `Header`, `@bind-Open` |
| `StilGrid` / `StilCol` | `Gap` (0–7) / `Span`, `SpanSm`, `SpanMd`, `SpanLg`, `SpanXl` (1–12) |
| `StilStack`, `StilCluster` | `Gap` (0–7), `Align`; `StilCluster` also `Justify` |
| `StilSidebarLayout` | `Sidebar`, `SidebarWidth`, `SidebarLabel`. The sidebar sits beside the content from the lg breakpoint. |

```razor
<StilGrid>
    <StilCol SpanMd="8">Main</StilCol>
    <StilCol SpanMd="4">Aside</StilCol>
</StilGrid>

<StilAccordion>
    <StilAccordionItem Title="How long does shipping take?" Open>Two to four days.</StilAccordionItem>
    <StilAccordionItem Title="Can I return an order?">Within 30 days.</StilAccordionItem>
</StilAccordion>
```

### Tables

```razor
<StilTable Items="orders" Hover Caption="Recent orders" OnRowClick="Open">
    <Columns>
        <StilTableColumn Title="Order" Value="@(o => $"#{o.Id}")" />
        <StilTableColumn Title="Customer" Value="@(o => o.Customer)" />
        <StilTableColumn Title="Amount" Value="@(o => o.Amount)" Format="N2" Align="StilTextAlign.End" />
        <StilTableColumn Title="Status">
            <Template><StilBadge Variant="StilVariant.Success">@context.Status</StilBadge></Template>
        </StilTableColumn>
    </Columns>
</StilTable>
```

| Component | Parameters |
| --- | --- |
| `StilTable<TItem>` | `Items`, `Columns`, `Caption`, `EmptyContent`, `Striped`, `Hover`, `Compact`, `Bordered`, `Responsive` (default true), `OnRowClick`, `RowClass` |
| `StilTableColumn<TItem>` | `Title`, `Field` (with `Format`) or `Template`, `Align`, `Class` |

The table is a lightweight display component. For sorting, filtering,
paging and selection, use `StilDataGrid`.

### Data grid

`StilDataGrid` is a `stil-table` with sortable headers, a filter row, paging,
row selection and virtualization. Columns bind to a property, so the same
expression shows, sorts and filters the column, also against an `IQueryable`
such as an EF Core `DbSet`.

```razor
<StilDataGrid TItem="Order" Items="orders" Filterable PageSize="10" PageSizeOptions="[10, 25, 50]"
              SelectionMode="StilSelectionMode.Multiple" @bind-SelectedItems="selected" ItemKey="o => o.Id">
    <Toolbar><StilButton OnClick="Export">Export</StilButton></Toolbar>
    <Columns>
        <StilDataGridColumn Property="o => o.Id" Title="Order" InitialSort="StilSortDirection.Descending" />
        <StilDataGridColumn Property="o => o.Customer" />
        <StilDataGridColumn Property="o => o.Status">
            <Template><StilBadge Variant="@VariantOf(context.Status)">@context.Status</StilBadge></Template>
        </StilDataGridColumn>
        <StilDataGridColumn Property="o => o.Amount" Format="N2" Align="StilTextAlign.End" />
        <StilDataGridTemplateColumn Title="Actions">
            <StilButton Size="StilSize.Small" OnClick="() => Edit(context)">Edit</StilButton>
        </StilDataGridTemplateColumn>
    </Columns>
</StilDataGrid>
```

| Component | Parameters |
| --- | --- |
| `StilDataGrid<TItem>` | `Items` or `ItemsProvider`, `Columns`, `Toolbar`, `ResizableColumns`, `ReorderableColumns`, `ShowColumnChooser`, `@bind-Layout` (`StilDataGridLayout`: order, widths, hidden columns, sort and filter; save it to keep the user's layout), `@bind-Filter` (a `StilFilter`, with the column filters), `@bind-Sorts` (every step of the sort), `FilterFields` (default: the columns), `ShowFilterBuilder` (a "Filter and sort" button that opens both builders in a drawer), `EditMode` (Row or Cell, with `StilDataGridEditColumn`, `OnRowSave` returning false to keep editing, `OnRowCancel`, `AddRowAsync()`; columns have `Editable` and `EditTemplate`), `@bind-GroupBy` and `ShowGroupChooser` (group headers with counts and totals that collapse and expand; `ExpandAllGroupsAsync()`, `CollapseAllGroupsAsync()`), `ShowExport`/`ExportFileName` (a CSV download of the filtered rows; `ExportCsvAsync()` returns the text), `TotalText`, `PageSize` (default 10; 0 shows every row), `PageSizeOptions`, `Filterable`, `SelectionMode` (None, Single, Multiple) with `@bind-SelectedItem` or `@bind-SelectedItems`, `ItemKey`, `OnRowClick`, `RowClass`, `Virtualize` with `Height` and `ItemSize`, `Caption`, `Striped`, `Compact`, `Bordered`, `EmptyContent`, and texts for translation (`EmptyText`, `LoadingText`, `SummaryFormat`, `FilterPlaceholder`, …). `RefreshAsync()` reloads the rows. |
| `StilDataGridColumn<TItem, TValue>` | `Property`, `Title` (default: the property name), `Format`, `Aggregate` (Sum, Average, Count, Min, Max in a totals row), `Frozen` (Start, End), `Resizable`, `Reorderable`, `Hideable`, `MinWidth`, `MaxWidth`, `AggregateValue`, `AggregateFormat`, `ExportValue`, `Exportable`, `Template`, `Sortable` (default true), `Filterable` (default: the grid's), `InitialSort`, `Align`, `Width`, `Class`, `Key`, `TrueText`/`FalseText` |
| `StilDataGridTemplateColumn<TItem>` | Custom content (`context` is the row), `Title`, `Align`, `Width`, `AggregateValue`, `ExportValue` (exported only when set). Not sortable or filterable. |

- **Sorting:** clicking a header sorts by that column alone: ascending, then
  descending, then not at all. Shift and a click (or Shift and Enter) adds the
  column to the sort, turns it around, or takes it out, and each sorted header
  shows its place. The first column's header has `aria-sort`; the others say
  their place in their buttons ("sort 2, descending").
- **Filter and sort builders:** `@bind-Filter` takes a `StilFilter` of rules
  and groups (see [Filters and sorting](#filters-and-sorting)) on the columns'
  Keys, applied with the column filters, and `@bind-Sorts` every step of the
  sort. `ShowFilterBuilder` adds a "Filter and sort" button that opens both
  builders in a drawer, with the columns as their fields; `FilterFields`
  gives other ones. A filter naming a field the grid does not have throws a
  `StilFilterException`: check a saved one with `Validate` first.
- **Filters:** text columns get a case-insensitive "contains" filter that waits
  for typing to pause. Enum and bool columns get a choice. Other types cannot be
  filtered.
- **Selection:** in Single mode a click (or Enter on a focused row) selects the
  row. In Multiple mode a checkbox column appears, and the header checkbox
  selects every row on the page. Set `ItemKey` when rows are new objects on
  every load, so the selection is kept.
- **Server-side data:** `ItemsProvider` receives a `StilDataGridRequest` with
  `StartIndex`, `Count`, `SortBy`, `SortDirection`, `Sorts`, `Filters`,
  `Filter` and a `CancellationToken`. For an `IQueryable`, let the grid build
  the query; `ApplyFiltersAndSorting` applies all of them:

```csharp
private async Task<StilDataGridResult<Order>> LoadOrders(StilDataGridRequest<Order> request)
{
    var query = request.ApplyFiltersAndSorting(db.Orders.AsNoTracking());
    var total = await query.CountAsync(request.CancellationToken);
    var items = await request.ApplyPaging(query).ToListAsync(request.CancellationToken);
    return new(items, total);
}
```

- **Virtualization:** `Virtualize` with a `Height` (for example `"28rem"`)
  renders only the visible rows of a long list instead of pages. The header
  stays visible while scrolling. Rows should all have the same height
  (`ItemSize`, default 41 px).

### Forms from JSON

A form can be data: a `StilFormData`, from JSON or built in C#, with sections
of fields, their rules, steps and `showWhen` conditions. `StilJsonForm` shows
it, and `StilFormValidator` checks the answers on the server with the same
rules. It needs an interactive render mode.

```razor
<StilJsonForm Form="form" OnSubmit="SendAsync" />

@code {
    private readonly StilFormData form = StilFormJson.Deserialize("""
        { "title": "Report damage", "sections": [ { "fields": [
          { "key": "title", "type": "text", "label": "What is damaged?", "required": true },
          { "key": "kind", "type": "choice", "label": "Kind", "options": ["Dent", "Other"] },
          { "key": "other", "type": "text", "label": "What kind?",
            "showWhen": { "rules": [{ "field": "kind", "operator": "is", "value": "Other" }] } } ] } ] }
        """);

    private Task SendAsync(StilFormSubmission submission) =>
        SaveAsync(StilFormJson.SerializeAnswers(submission.Answers));
}
```

| Component | Parameters |
| --- | --- |
| `StilJsonForm` | `Form`, `@bind-Answers` (saved answers to start from, and each change), `OnSubmit` (a `StilFormSubmission`: the checked `Answers`, and `Files` by field key), `SubmitText`, `HeadingLevel` (2), `Disabled`. `ShowErrorsAsync` shows errors from the server at their fields. |
| `StilFormEditor` | `@bind-Form` (a new form after each change; check it with `StilFormValidator.ValidateForm` before it is used), `ShowPreview` (true), `FieldTypes` (the types to offer), `HeadingLevel` (2). Do not put it inside a form. `--stil-form-editor-top` is the room its preview leaves for a bar at the top of the page. |

The field types are `text`, `longText`, `email`, `number`, `date`, `time`,
`choice`, `choices`, `checkbox`, `rating`, `file` and `signature`. In an API,
`StilFormValidator.Validate(form, answers)` gives the errors, and the answers
that belong to the form: save those, not the ones that came in.

### Filters and sorting

A filter is data: a `StilFilter` holds rules and groups joined by AND or OR,
over fields that `StilFilterField<TItem>.For` describes. `ApplyTo` turns it
into an expression tree on `IQueryable`, so EF Core runs it in the database.
The builders let people make one.

```razor
<StilFilterBuilder TItem="Order" Fields="fields" @bind-Filter="filter" />
<StilSortBuilder TItem="Order" Fields="fields" @bind-Sorts="sorts" />

@code {
    private StilFilter? filter;
    private IReadOnlyList<StilSort> sorts = [];

    private static readonly StilFilterField<Order>[] fields =
    [
        StilFilterField<Order>.For("customer", "Customer", o => o.Customer),
        StilFilterField<Order>.For("amount", "Amount", o => o.Amount),
        StilFilterField<Order>.For("status", "Status", o => o.Status),
    ];

    private IQueryable<Order> Query(IQueryable<Order> orders) =>
        StilSort.ApplyTo((filter ?? new StilFilter()).ApplyTo(orders, fields), sorts, fields);
}
```

| Component | Parameters |
| --- | --- |
| `StilFilterBuilder<TItem>` | `Fields`, `@bind-Filter`, `MaxDepth` (3: how deep groups nest), `ShowSummary` (true), `Label`; `Summary` is the filter in words. One row per rule: a field, a comparison that fits its type, and a text box, number, date, yes/no, choice or checkboxes. Each group is a fieldset with a legend and an AND/OR choice. |
| `StilSortBuilder<TItem>` | `Fields`, `@bind-Sorts`, `Label`. One row per sort, a field used once, the direction in words ("A to Z", "Newest first"), and buttons to move a row up or down or remove it. |

Both raise a new object on every change and leave the one they were given
alone. Adding, removing and moving are announced to screen readers, and the
focus stays where the work is. `Validate` lists what is wrong with a saved
filter, and `StilFilterJson` reads and writes filters and sorts as JSON.

`StilFilterLink` puts a view in a link: `Encode` makes a filter short,
URL-safe text (unfinished rules and defaults left out), and `EncodeSorts`
keeps the sorts readable (`-amount,customer`). Write them with
`NavigationManager.GetUriWithQueryParameters` (null leaves a parameter out)
and read them with `[SupplyParameterFromQuery]`, `TryDecode` and
`DecodeSorts`, which never throw on a broken link; check the result with
`Validate`, since a link can come from anyone.

```razor
@code {
    [SupplyParameterFromQuery(Name = "filter")] public string? FilterText { get; set; }

    private string Link => Navigation.GetUriWithQueryParameters(new Dictionary<string, object?>
    {
        ["filter"] = StilFilterLink.Encode(filter),
        ["sort"] = StilFilterLink.EncodeSorts(sorts),
    });
}
```

### Forms

Each field renders a label, the control, an optional hint and its validation
messages. It wires up `id`, `for`, `aria-describedby` and `aria-invalid`.
Bind with `@bind-Value`. Inside an `EditForm`, validation messages appear
automatically; fields also work without one.

```razor
<EditForm Model="order" OnValidSubmit="Save" class="stil-form">
    <DataAnnotationsValidator />
    <StilTextBox @bind-Value="order.Customer" Label="Customer" />
    <StilTextBox @bind-Value="order.Email" Label="Email" Type="email" Hint="We send the receipt here." />
    <div class="stil-grid">
        <StilNumeric @bind-Value="order.Amount" Label="Amount" Step="0.01" class="stil-col-md-6" />
        <StilDatePicker @bind-Value="order.Date" Label="Date" class="stil-col-md-6" />
    </div>
    <StilSelect @bind-Value="order.Status" Label="Status" />              @* enum: options generated *@
    <StilRadioGroup @bind-Value="order.Shipping" Label="Shipping" Inline />
    <StilSwitch @bind-Value="order.Express" Label="Express delivery" />
    <StilCheckbox @bind-Value="order.Gift" Label="This is a gift" />
    <StilButton Type="submit">Save</StilButton>
</EditForm>
```

| Component | Value type | Extra parameters |
| --- | --- | --- |
| `StilTextBox` | `string?` | `Type` (text, email, password, …), `Placeholder`, `Size` |
| `StilTextArea` | `string?` | `Rows`, `Placeholder` |
| `StilNumeric<TValue>` | numbers | `Min`, `Max`, `Step`, `Placeholder`, `Size` |
| `StilDatePicker<TValue>` | `DateTime`, `DateOnly`, `TimeOnly`, … | `Type` (Date, DateTimeLocal, Month, Time), `Min`, `Max`, `Size` |
| `StilSelect<TValue>` | any | `Items`, `ItemText`, `Placeholder`, `Size`, or `<option>` elements as child content. Enums need no items. |
| `StilRadioGroup<TValue>` | any | `Items`, `ItemText`, `Inline`. Enums need no items. |
| `StilCheckbox`, `StilSwitch` | `bool` | Rich label as child content |

`StilTextBox`, `StilNumeric`, `StilSelect` and `StilDatePicker` can have add-ons
joined to the control: `PrependText`/`AppendText` for text such as
`https://` or `€`, or `Prepend`/`Append` for content such as a button:

```razor
<StilNumeric @bind-Value="price" Label="Price" AppendText="€" />
<StilTextBox @bind-Value="query" Label="Search">
    <Append><StilButton OnClick="Search">Search</StilButton></Append>
</StilTextBox>
```

Fields also work without `@bind-Value`, with `Value` plus `ValueChanged`.

All fields share `Label`, `Hint`, `Id` (generated if not set), `Disabled` and
`InputClass` (classes on the control).

**Attributes on fields:** `class` and `style` go on the field wrapper, so
`class="stil-col-md-6"` places the whole field in a grid. Other attributes,
such as `placeholder`, `autocomplete` and `aria-label`, go on the control.

`StilField` is the wrapper the fields use. Use it to give a custom control
the same label, hint and error layout.

### Pickers, date ranges and file upload

```razor
<StilAutocomplete TItem="Customer" @bind-Value="order.Customer" Search="FindCustomersAsync"
                  ItemText="c => c.Name" ItemKey="c => c.Id" Label="Customer" />
<StilMultiSelect TItem="string" @bind-Value="order.Tags" Items="allTags" Label="Tags" Placeholder="Add tags" />
<StilDateRangePicker TValue="DateOnly?" @bind-Start="from" @bind-End="to" Label="Delivery window" />
<StilFileUpload Label="Attachments" Multiple Accept=".pdf,image/*" MaxFileSize="5_000_000" OnChange="FilesChanged" />
```

| Component | Value | Parameters |
| --- | --- | --- |
| `StilAutocomplete<TItem>` | `TItem` | `Items` (searched in memory) or `Search` (`(text, cancellationToken) => Task<IEnumerable<TItem>>`), `ItemText`, `ItemTemplate`, `ItemKey`, `MinLength` (default 1 with Search, 0 with Items), `Debounce` (ms, default 250), `MaxResults` (default 50), `Placeholder`, `Size`, `NoResultsText`, `SearchingText` |
| `StilMultiSelect<TItem>` | `IReadOnlyCollection<TItem>` | The same as `StilAutocomplete`, plus `RemoveLabelFormat`. The chosen options are chips; Backspace in the empty input removes the last one. |
| `StilDateRangePicker<TValue>` | `@bind-Start`, `@bind-End` (`DateOnly`, `DateTime` or their nullables) | `Label` (a legend), `StartLabel`/`EndLabel`, `Min`/`Max`, `Hint`, `Size`, `RangeErrorText`. An end before the start is a validation error that blocks `OnValidSubmit`. |
| `StilFileUpload` | `OnChange` (`IReadOnlyList<IBrowserFile>`) | `Multiple`, `Accept`, `MaxFileSize`, `MaxFiles`, `Messages` (validation messages from the form), `Icon`, `Text`, `ButtonText`, texts for errors. A drop zone around `InputFile`; rejected files are listed as errors. `Files` and `Clear()` are public. |

The pickers follow the WAI-ARIA combobox pattern: the input keeps focus, the
arrow keys move the active option, Enter chooses it and Escape closes the
list. They are form fields, so labels, hints, validation and `class` on the
wrapper work as for the other fields.

### More inputs

```razor
<StilDateTimePicker @bind-Value="booking.Start" Label="Start" Step="15" />
<StilSlider @bind-Value="booking.Minutes" Label="Duration" Min="15" Max="180" Step="15" Format="0 'min'" />
<StilRating @bind-Value="review.Score" Label="How was it?" />
<StilMaskedInput @bind-Value="person.Number" Label="Personal identity number" Mask="00000000-0000" />
<StilPinInput @bind-Value="code" Label="Code" OnComplete="VerifyAsync" />
<StilPopover Text="What is this?" Title="Order number">The number on your receipt.</StilPopover>
```

| Component | Value | Parameters |
| --- | --- | --- |
| `StilTimePicker<TValue>` | `TimeOnly` or `TimeOnly?` | `Step` (minutes, default 30), `Min`, `Max`, `Culture`, `Placeholder`, `Size`. Suggests times in steps and takes typed times ("1430", "930"). |
| `StilDateTimePicker<TValue>` | `DateTime` or `DateTime?` | `Step`, `Min`/`Max` (dates), `DefaultTime` (09:00), `Culture`, `DateLabel`/`TimeLabel`, `Size`. |
| `StilSlider<TValue>` | a number | `Min` (0), `Max` (100), `Step` (1), `Format`, `ShowValue`, `ShowMinMax`. A native range input. |
| `StilRangeSlider<TValue>` | `@bind-Start`, `@bind-End` | `Label`, `Hint`, `Min`, `Max`, `Step`, `Format`, `ShowMinMax`, `StartLabel`/`EndLabel`. |
| `StilRating<TValue>` | `int` or `int?` | `Max` (5), `ReadOnly`, `Icon`, `Size`, `OptionFormat`. A radio group; ReadOnly is one image. |
| `StilColorPicker` | `string` (`#rrggbb`) | `Swatches` (Stil's palette by default), `ShowContrast`, `Size`. |
| `StilMaskedInput` | `string` | `Mask` (`0` digit, `A` letter, `*` any), `Placeholder`, `Size`. `StilMaskedInput.IsComplete(mask, text)` for validation. |
| `StilPinInput` | `string` | `Length` (6), `Numeric`, `Secret`, `OnComplete`. One input drawn as cells (`autocomplete="one-time-code"`). |
| `StilPopover` | | `Text` or `Toggle`, `Title`, `ChildContent`, `DropUp`, `Manual`, `Variant`, `Appearance`, `Size`, `IconOnly`, `Label`, `OnToggle`. The Popover API, so it works in static SSR. |
| `StilWizard` / `StilWizardStep` | `@bind-Step` | `OnFinish`, `AllowStepClick`, `BackText`/`NextText`/`FinishText`, `FinishContent` (instead of the finish button); a step has `Title`, `Description`, `HeadingLevel` and `Validate`. Inside an `EditForm`, Next validates only the current step's fields. |
| `StilStepper` | | `Steps` (`StilStepItem`: Title, Description, State), `Step`, `OnStepClick`, `Label`. |

### Layout and media

```razor
<StilSplitter @bind-Size="listWidth" Min="20" Max="80">
    <First><MessageList /></First>
    <Second>
        @if (loading) { <StilSkeleton Shape="StilSkeletonShape.Text" Lines="4" Label="" /> } else { <Message /> }
    </Second>
</StilSplitter>
<StilCarousel Items="photos" Label="Store photos" Autoplay="TimeSpan.FromSeconds(6)">
    <ItemTemplate Context="photo"><img src="@photo.Url" alt="@photo.Alt" /></ItemTemplate>
</StilCarousel>
<StilImageCropper @ref="cropper" Source="@photoUrl" Round OutputWidth="256" />
<StilCameraCapture OnCapture="image => photoUrl = image.DataUrl" />
<StilPdfViewer Source="files/invoice.pdf" Title="Invoice 1042" FileName="invoice-1042.pdf" />
```

| Component | Parameters |
| --- | --- |
| `StilSkeleton` | `Shape` (Rect, Text, Circle), `Lines`, `Width`, `Height`, `Size`, `Label` (announces loading; `""` for the localized text). The data grid shows skeleton lines while its first rows load. |
| `StilSplitter` | `First`, `Second`, `Vertical`, `@bind-Size` (percent of the first pane), `Min`, `Max`, `Label`. Resized by stil.js with the pointer and keyboard, also in static SSR. |
| `StilCarousel<TItem>` | `Items`, `ItemTemplate`, `Label`, `@bind-Index`, `Autoplay` (with a pause button, off under reduced motion), `ShowDots`, `Height`, texts. |
| `StilImageCropper` | `Source`, `AspectRatio`, `Round`, `AllowRotate`, `OutputWidth`, `OutputType`, `Quality`, `Label`. `CropAsync()` returns `StilImageData` (`DataUrl`, `Bytes`, `ContentType`, `FileName(...)`, `OpenReadStream()`). |
| `StilCameraCapture` | *Experimental.* `OnCapture` (`StilImageData`), `BackCamera`, `MaxFileSize`, `TakeText`. Falls back to choosing a photo without a camera. |
| `StilPdfViewer` | `Source`, `Title`, `FileName`, `Height`, `ShowPrint`, `ChildContent` (your own renderer). The browser's viewer with download, open and print; a message where the browser cannot show PDFs. |

The cropper and the camera need an interactive render mode.

### KPI cards

```razor
<StilStatCard Label="Revenue" Value="48,200 €" Trend="+12.4%" TrendDirection="StilTrendDirection.Up"
              Description="vs last month" Icon="@StilIcons.Success" />
```

`StilStatCard`: `Label`, `Value`, `Icon`, `Trend`, `TrendDirection` (Neutral,
Up, Down), `TrendVariant` (default Success for Up, Danger for Down), `TrendLabel`
(what screen readers hear, by default for example "up 12.4%"), `Description`,
`Href` (the whole card is a link), `ChildContent`.

### Weather

```razor
<StilWeather Condition="StilWeatherCondition.Rain" Temperature="4.4" />          @* the rain icon and 4 °C *@
<StilWeather Time="08" Condition="StilWeatherCodes.FromSmhi(symbol)" Low="-2" Temperature="4" />
```

`StilWeather` shows a forecast the app already has: an icon and a temperature
in a line, rounded to whole degrees with a real minus sign. `Condition`
(Clear, PartlyCloudy, Cloudy, Fog, Drizzle, Rain, Sleet, Snow, Thunder),
`Temperature`, `Low` (a range, "−2 / 4 °C"), `Night` (the moon for clear and
partly cloudy), `Time` (a label first, such as "08"), `Unit` (Celsius or
Fahrenheit, not converted), `Compact` ("4°") and `Label` (the weather's
name). Screen readers hear one text, such as "08: Rain, −2 to 4 degrees", in
the five languages. Stil fetches no weather: get the forecast on the server
and cache it. `StilWeatherCodes` turns SMHI's symbols (`FromSmhi`), WMO codes
as Open-Meteo gives them (`FromWmo`) and MET Norway's symbol codes
(`FromMetNorway`) into a condition, and `StilIcons.ForWeather` gives its icon.
It needs the weather stylesheet: `<StilHead Weather />`.

```razor
<StilWeatherForecast Items="days" Source="SMHI" SourceUrl="https://www.smhi.se/" />
<StilWeatherForecast Items="hours" Hourly Layout="StilForecastLayout.List" />
```

`StilWeatherForecast` shows days or hours side by side, scrolling sideways on
a narrow screen, or as a list (`Layout`). Each `StilForecastItem` has a
time, a condition and a temperature, and can have a `Low`, `Rain` (mm),
`Wind` (m/s), `Night` and a `Label`; a value no item has is left out.
Days are named in the culture ("Today", "Tue"), hours shown in its time
("08:00"), and today or the current hour is marked (`Now` sets the time).
Screen readers hear a list with one text per item. `Source` and
`SourceUrl` name the service under it, as SMHI and MET Norway ask. The
docs' [Weather page](https://dradwul.github.io/Stil/components/weather#fetch)
shows how to fetch and cache a forecast from SMHI or Open-Meteo, and their
terms.

### Compare versions

```razor
<StilDiff Before="@version3.Text" After="@version4.Text"
          BeforeLabel="Version 3" AfterLabel="Version 4" />
```

| Component | Parameters |
| --- | --- |
| `StilDiff` | `Before`, `After` (required), `View` (`SideBySide`, the default, or `Inline`), `BeforeLabel`, `AfterLabel`, `ShowLineNumbers` (default true), `ContextLines` (3 unchanged lines around a change; the rest fold; null shows all), `Label`, `EmptyText` |

It compares line by line, and the lines that changed word by word, in C#, so it
works in static SSR. In a narrow place the two columns become one. Add the class
`stil-font-mono` for code.

### Calendar and planner

```razor
<StilWeekPlanner TItem="Meeting" Items="meetings" Start="m => m.Start" End="m => m.End" Title="m => m.Title"
                 Variant="m => m.Calendar.Variant" Details="m => m.Room" View="StilWeekView.WorkWeek"
                 Editable OnItemChange="Save" OnSlotSelect="Create" OnItemClick="Edit" />

<StilCalendar TItem="Meeting" Items="meetings" Start="m => m.Start" End="m => m.End" Title="m => m.Title"
              @bind-SelectedDate="day" OnDateOpen="OpenWeek" />

<StilAgenda TItem="Meeting" Items="meetings" Start="m => m.Start" End="m => m.End" Title="m => m.Title" Days="3" />
```

The three views share one data model: any item type with `Start`, `End` and
`Title` selectors, plus `Variant` or `Color`, `Details` and `Draft`. From the
items they work out how booked each working day is (a tint in the month, a bar
in the week), the free blocks in it and the layout of overlapping events. The
working day is 08:00–17:00, Monday to Friday, and names, times, week numbers and
the first day of the week follow the culture.

| Component | Parameters |
| --- | --- |
| Shared | `Items`, `Start`, `End`, `Title`, `Variant`, `Color`, `Details`, `Draft`, `Recurrence` (a `StilRecurrence`: daily, weekly on days, monthly or yearly, `Interval`, `Until`, `Count`, `Exceptions`; `Parse` and `ToString` for iCalendar RRULEs), `OnItemClick` (events are buttons only when it is set), `Now`, `WorkdayStart`, `WorkdayEnd`, `WorkingDays`, `ShowLoad`, `ShowFreeTime`, `MinFreeMinutes`, `Culture`, `FirstDayOfWeek`, `HeadingLevel`, and the texts |
| `StilCalendar<TItem>` | `@bind-Month`, `@bind-SelectedDate`, `OnDateOpen` (the selected day clicked again, or "+N more"), `Mini`, `ShowWeekNumbers`, `MaxEventsPerDay`, `RangeStart`/`RangeEnd`, `ShowNavigation`, `HrefTemplate`. A WAI-ARIA grid; stil.js moves between the days and past the edges of the month. |
| `StilWeekPlanner<TItem>` | `@bind-Date`, `View` (`Week`, `WorkWeek`, `Day`), `FirstHour`/`LastHour`, `Editable`, `OnItemChange` (moved or resized; `Occurrence` for one occurrence of a recurring item), `OnSlotSelect` (a free block clicked or a range dragged), `NewEventMinutes`, `AgendaWhenNarrow` (an agenda below 36rem, the default), `ShowNavigation`, `HrefTemplate` |
| `StilAgenda<TItem>` | `Date` (the first day, today by default), `Days`, `ShowEmptyDays`, `EmptyText` |

Dragging never changes your data by itself: save the new times in
`OnItemChange` or create the event in `OnSlotSelect`, and the planner redraws.
Recurring events and time zones are up to the app.

### Planning, chat and activity

| Component | Parameters |
| --- | --- |
| `StilGantt<TItem>` | `Items`, `ItemKey`, `Title`, `Start` and `End` (`DateOnly`, the end included), `Progress`, `DependsOn` (keys), `Milestone`, `Variant`, `OnItemClick`, `From`/`To`, `Now`, `Culture`, `Label`. Finish-to-start arrows; unmet ones are dashed. Works in static SSR. |
| `StilResourcePlanner<TItem>` | `Resources` (`StilResource`: `Key`, `Name`, `Details`), `Resource`, `@bind-Date`, `FirstHour`/`LastHour`, `Editable`, `OnItemChange` (with the new `Resource`), `OnSlotSelect` (`StilResourceSlot`), `ShowNavigation`. One day, resources as rows and time across. |
| `StilNotificationCenter` | A bell with the unread count and a popover with the notifications of `IStilNotificationService` (`Add`, `MarkRead`, `MarkAllRead`, `Remove`, `Clear`, `UnreadCount`). Toasts shown with `keep: true` (or `StilOptions.KeepToasts`) are kept there; `MaxNotifications` (50). `Label`, `EmptyText`. |
| `StilCommandPalette` | `Commands` (`StilCommand`: `Title`, `Group`, `Href` or `Action`, `Keywords`, `Icon`, `Shortcut`, `SearchOnly` for things listed only when a search finds them), `ShowButton`, `RecentCount` (5), `RecentKey`, `OpenAsync()`. Ctrl+K (Cmd+K) opens it anywhere on the page; the combobox pattern; recent choices in local storage. |
| `StilKanban<TItem>` | `Items`, `Columns` (`StilKanbanColumn`: `Key`, `Title`, `Limit`), `Column`, `ItemKey`, `Title`, `ItemTemplate`, `OnCardMove` (`StilKanbanMove`: `Item`, `From`, `To`, `Index`, `Before`, `After`, `ApplyTo()`), `CollapsedColumns`, `Label`. Cards move by dragging and with the keyboard (Space, arrows, Escape), announced to screen readers. |
| `StilChat<TItem>` | The activity log's selectors (`Title` is the text) plus `Mine`, `Avatar`, `ItemKey`, `OnSend` (`StilChatMessage`: `Text`, `Files`), `Typing`, `OnTyping`, `AllowAttachments`, `SendOnEnter`, `Height` (28rem), `Disabled`. Oldest first with day separators; stays at the newest message. The transport is the app's. |
| `StilComments<TItem>` | The thread form of `StilChat`: no sides, a taller composer, Ctrl+Enter posts. |
| `StilActivityLog<TItem>` | `Items` with `Time`, `Title`, `Actor`, `Type`, `Variant`, `Icon`, `Details` / `DetailsTemplate`; `ItemKey`, `Searchable`, `Filterable`, `Height`, `Virtualize` (`ItemSize`), `Now`. Newest first, grouped by day, relative times; new entries are highlighted and announced. |
| `StilTimeline<TItem>` | The same selectors, compact and oldest first (`NewestFirst`), `Label`. Works in static SSR. |

### Navigation

```razor
<StilNavbar Sticky CollapseBelow="StilBreakpoint.Medium" BrandText="Nordvik">
    <ChildContent>
        <StilNav Label="Main">
            <StilNavLink Href="" Match="NavLinkMatch.All" Icon="@StilIcons.Home">Dashboard</StilNavLink>
            <StilNavLink Href="orders" Badge="12">Orders</StilNavLink>
        </StilNav>
    </ChildContent>
    <End><StilButton Size="StilSize.Small">Sign in</StilButton></End>
</StilNavbar>

<StilBreadcrumbs Items="@([new("Home", "/"), new("Orders", "orders"), new("#1043")])" />
<StilPagination @bind-Page="page" TotalItems="480" PageSize="20" />

<StilNav Vertical Label="Sections">
    <StilNavGroup Title="Sales" Icon="@StilIcons.Folder">
        <StilNavLink Href="orders">Orders</StilNavLink>
        <StilNavLink Href="invoices">Invoices</StilNavLink>
    </StilNavGroup>
</StilNav>

<StilTreeView TItem="Folder" Items="roots" Children="f => f.Children" ItemText="f => f.Name"
              @bind-SelectedItem="folder" Label="Folders" />
```

| Component | Parameters |
| --- | --- |
| `StilNavbar` | `Brand` or `BrandText`/`BrandHref`, `ChildContent`, `End`, `CollapseBelow` (a menu button below that breakpoint; it closes after navigating), `Sticky`, `Variant`, `ToggleLabel` |
| `StilNav` | `Items` or `StilNavLink` children, `Vertical`, `Pills`, `Label` |
| `StilNavLink` | `Href`, `Match`, `Icon`, `Badge`/`BadgeVariant`. Wraps Blazor's `NavLink`, so `aria-current` follows the route. |
| `StilBreadcrumbs` | `Items` (`StilLinkItem`: Text, Href) or `StilBreadcrumbItem` children (`Text`, `Href`, `Current`), `Label`. The last item is the current page. |
| `StilLanguageSelector` | `Cultures` (for example `["en", "sv", "fi"]`), `Current`, `IconOnly`, `Label`, `Variant`, `Appearance`, `Size`, `AlignEnd`, `DropUp`. A language menu; see [Localization](#localization). |
| `StilPagination` | `@bind-Page` (1-based), `PageCount` or `TotalItems` + `PageSize`, `MaxVisiblePages` (default 7, with ellipses), `ShowFirstLast`, `HrefTemplate` (links, for example `"orders?page={0}"`), `Size`, `Label`, `PreviousText`/`NextText`/`FirstText`/`LastText` |
| `StilNavGroup` | `Title`, `Icon`, `@bind-Expanded`, `StilNavLink` children. A collapsible group in a vertical `StilNav`; it opens by itself when one of its links is the current page. |
| `StilTreeGrid<TItem>` | The data grid's columns and parameters (no grouping or `ItemsProvider`) plus `Children`, `LoadChildren` (on demand, with a spinner), `HasChildren`, `ExpandedLevels`, `ExpandAsync()`, `CollapseAsync()`, `ExpandAllAsync()`, `CollapseAllAsync()`. Rows with children show the totals of the rows below them. The WAI-ARIA treegrid pattern. |
| `StilTreeView<TItem>` | `Items`, `Children`, `LoadChildren` (on demand, with a spinner; null tries again later), `HasChildren`, `ItemText` or `ItemTemplate`, `ItemIcon`, `@bind-SelectedItem`, `@bind-ExpandedItems`, `ExpandAll`, `ItemKey`, `Label`. The WAI-ARIA tree pattern: arrow keys, Home and End move, Right and Left expand and collapse. |
| `StilFileManager` | `Source` (an `IStilFileSource`: `StilMemoryFileSource`, `StilFolderFileSource` for a folder on the server, or your own), `@bind-Folder`, `@bind-View` (List, Tiles), `OnOpen`, `Preview`, `Actions` (`StilFileActions`), `ReadOnly`, `MaxUploadSize`, `UploadAccept`, `MaxUploadFiles`, `Height`. A folder tree, the files as a list or tiles, breadcrumbs, search and a preview; new folder, rename, move (drag or "Move to"), delete, upload (a dialog or a drop) and download. |
| `StilDrawer` | Like `StilDialog` (`@bind-Open`, `Title`, `Footer`, …) plus `Position` (Start, End) and `Width`. A side panel for navigation, filters or details. |

### Tabs, dropdowns and tooltips

```razor
<StilTabs @bind-ActiveIndex="tab" Label="Settings">
    <StilTab Title="Profile">…</StilTab>
    <StilTab Title="Security">…</StilTab>
</StilTabs>

<StilDropdown Text="Actions" Appearance="StilButtonAppearance.Outline" AlignEnd>
    <StilDropdownHeader>Order #1043</StilDropdownHeader>
    <StilDropdownItem OnClick="Edit">Edit</StilDropdownItem>
    <StilDropdownDivider />
    <StilDropdownItem OnClick="Delete">Delete</StilDropdownItem>
</StilDropdown>

<StilTooltip Text="Copies the link"><StilButton>Share</StilButton></StilTooltip>
```

| Component | Parameters |
| --- | --- |
| `StilTabs` | `@bind-ActiveIndex`, or `@bind-ActiveId` with `Id` on each tab; `Appearance` (Underline, Pills); `KeepAlive` (keep inactive panels rendered); `Label`. Arrow keys, Home and End move between tabs; disabled tabs are skipped. |
| `StilTab` | `Title`, `Id`, `Disabled`. Only the selected tab's content is rendered, unless `KeepAlive` is set. For navigation between pages, use `StilNav` instead of tabs. |
| `StilDropdown` | `Text` or `Toggle`, `Label`, `Variant`, `Appearance`, `Size`, `IconOnly`, `AlignEnd`, `DropUp`, `Disabled`, `@bind-Open`, `Items` (`StilMenuItem.Action`, `.Link`, `.Header`, `.Divider`). The arrow keys move between items. |
| `StilDropdownItem` | `Href` or `OnClick`, `Disabled` |
| `StilTooltip` | `Text`, `Position` (Top, Bottom). Screen readers do not read it, so the wrapped element needs its own accessible name. |

### Progress and spinners

```razor
<StilProgress Value="uploaded" Max="total" Label="Upload" />
<StilSpinner Size="StilSize.Small" Label="Loading orders…" />
```

| Component | Parameters |
| --- | --- |
| `StilProgress` | `Value`, `Max` (default 100), `Label`, `ShowValue`, `Variant`, `Size` (Medium, Large), `Striped`, `Animated` (moving stripes, still with reduced motion) |
| `StilQrCode` | `Value`, `ErrorCorrection` (Low, Medium, Quartile, High), `Size` (default 10rem), `Label`. An SVG drawn in C#, also in static SSR. |
| `StilBarcode` | `Value`, `Format` (Code128, Ean13, Ean8), `ShowText`, `Width` (default 16rem), `Label`. `StilCodes` has the encoders for PDFs and label printers. |
| `StilScanner` | *Experimental.* `OnScan` (`StilScanResult`: `Value`, `Format`, `Source`), `Formats`, `Sound`, `Cooldown`, `FrontCamera`, `ManualEntry`. Reads codes with the camera through the browser's `BarcodeDetector`, or a decoder the app registers with stil.js's `registerScanDecoder`; switches cameras and has a flashlight button. |
| `StilScanInput` | *Experimental.* A text field for handheld USB and Bluetooth scanners: `OnScan` on Enter, with `Source` Scanner or Keyboard (`MaxKeyInterval`, 50 ms), `ClearOnScan`, `AutoFocus`, and the usual field parameters. Enter never submits the form. |
| `StilSignaturePad` | *Experimental.* `@bind-Value` (`StilSignature`: `Strokes`, `TypedName`, `Width`, `Height`, `ToSvg()`; null when empty, so `[Required]` works), `Placeholder`, `NamePlaceholder`, `ToPngAsync()`. Drawn with pointer events and pressure, with undo and clear; typing a name is the keyboard alternative. Not a qualified electronic signature. |
| `StilDrawingPad` | *Experimental.* `@bind-Value` (`StilDrawing`: `Width`, `Height`, `Shapes`, `ToJson()`, `FromJson()`, `ToSvg()`; null when empty, so `[Required]` works), `Width` and `Height` of a new drawing (800 × 450), `Colors` (`StilDrawingColor`: a color of the theme or any CSS color, and its name), `Sizes`, `Description` (`@bind-Description` shows a field for it), `Placeholder`, `UndoAsync()`, `RedoAsync()`, `ClearAsync()`, `ToPngAsync()`, `ToSvgAsync()`. A pen that follows the pressure, a highlighter and an eraser. Drawing needs a pointer, so put a text field next to it. |
| `StilImageAnnotator` | *Experimental.* Marks on a photo or a screenshot: `Source` (`@bind-Source`, since a crop gives a new image), `@bind-Value` (a `StilDrawing` with `StilDrawingArrow`, `StilDrawingRectangle`, `StilDrawingEllipse`, `StilDrawingText`, `StilDrawingMarker` and `StilDrawingStroke`), `AllowCrop`, `Description` (`@bind-Description` shows a field for it), `Colors`, `Sizes`, `Placeholder`, `UndoAsync()`, `RedoAsync()`, `ClearAsync()`, `ToImageAsync(maxWidth, type, quality)`. Choose, move, change and delete the marks, on the image or in a list beside it, also with the keyboard. |
| `StilSpinner` | `Size` (Medium, Small), `Variant`, `Label` (for screen readers) |

### Dialogs

A dialog in markup, bound to a field:

```razor
<StilButton OnClick="() => open = true">Invite</StilButton>

<StilDialog @bind-Open="open" Title="Invite a member">
    <ChildContent>…</ChildContent>
    <Footer>
        <StilButton Appearance="StilButtonAppearance.Ghost" OnClick="() => open = false">Cancel</StilButton>
        <StilButton OnClick="Invite">Send</StilButton>
    </Footer>
</StilDialog>
```

It is a native modal `<dialog>`: focus stays inside it, Escape closes it, and
the page behind it is inert. Parameters: `Open`, `Title`, `Size`,
`ShowClose`, `CloseLabel`, `OnClose`, `Footer`.

Dialogs from code, through `IStilDialogService`:

```razor
@inject IStilDialogService Dialogs

var confirmed = await Dialogs.ConfirmAsync("Delete order?", "This cannot be undone.",
    new StilConfirmOptions { ConfirmText = "Delete", ConfirmVariant = StilVariant.Danger });

var result = await Dialogs.OpenAsync<EditCustomer>("Edit customer",
    new Dictionary<string, object?> { ["CustomerId"] = 42 });
```

A component opened with `OpenAsync` receives a cascading
`StilDialogReference`. Call `Close(result)` on it to return a value. For a
destructive confirmation (Danger), focus starts on Cancel.

### Toasts

```razor
@inject IStilToastService Toasts

Toasts.Success("Order #1043 shipped.");
Toasts.Error("The payment provider did not respond.", title: "Payment failed");
Toasts.Show("Saved", duration: TimeSpan.Zero);   // stays until closed
```

Toasts close after `StilOptions.DefaultToastDuration` (5 seconds). Danger and
Warning toasts use `role="alert"`; the others use `"status"`.

### Page blocks

Sections for websites, in the namespace `Stil.Blazor.Blocks`. Their
stylesheet is opt-in: `<StilHead Blocks />` adds it.

```razor
@using Stil.Blazor.Blocks

<StilHero Eyebrow="New" Title="Plan the week your team actually has" Lead="Tasks, bookings and time off in one calendar.">
    <Actions><StilButton Href="start" Size="StilSize.Large">Start free</StilButton></Actions>
</StilHero>

<StilSection Eyebrow="Features" Title="Everything the week needs" Centered>
    <StilFeatureGrid>
        <StilFeature Icon="@StilIcons.Moon" Title="Light and dark" Text="Readable in both." />
    </StilFeatureGrid>
</StilSection>

<StilSection Title="Teams plan better" Tone="StilBlockTone.Brand" Centered>
    <StilStatsBand><StilStatsItem Label="Teams" Value="4,800" /></StilStatsBand>
</StilSection>
```

| Component | Notes |
| --- | --- |
| `StilSection` | `Eyebrow`, `Title` (names the section), `Lead`, `HeadingLevel` (2), `Centered`, `Tone` (`StilBlockTone` Default, Muted or Brand). The content goes in a container. |
| `StilHero` | `Eyebrow`, `Title` (an `h1` by default), `Lead`, `Actions`, `Media` (a picture beside the text), `Tone`. |
| `StilFeatureGrid`, `StilFeature` | `Cards`; per feature `Icon` (decorative), `Title`, `Text`, `HeadingLevel` (3) and child content. |
| `StilCallToAction` | `Title`, `Text`, `Actions`, `Centered`, `Tone` (Brand for the primary color). |
| `StilStatsBand`, `StilStatsItem` | A description list; per item `Label` and `Value`. |
| `StilLogoCloud`, `StilLogo` | `Title`, `Muted`, `Height`; per logo `Src` and `Alt`, or child content, and `Href`. |
| `StilPricing`, `StilPlan` | `PeriodSwitch` (a monthly/yearly switch without JavaScript), `Yearly`, `YearlyNote`; per plan `Name`, `Price`, `Period`, `YearlyPrice`, `YearlyPeriod`, `Text`, `Features`, `Featured`, `Badge`, `ActionText`, `ActionHref` or `Actions`. |
| `StilTestimonials`, `StilTestimonial` | Per quote `Quote` (or child content), `Name`, `Role`, `Photo` (or initials), `Featured`. |
| `StilFaq` | `Eyebrow`, `Title`, `Lead`, `Footer`, `Multiple`; the questions are `StilAccordionItem` items. |
| `StilTeam`, `StilTeamMember` | Per person `Name`, `Role`, `Text`, `Photo` (or initials), `Links` (`StilLinkItem`). |
| `StilMegaMenu`, `StilMegaMenuColumn`, `StilMegaMenuLink` | In a `StilNav`: `Text`, `AlignEnd`, `Footer`; per column `Title`; per link `Href`, `Title`, `Text`, `Icon`. Opens in place inside a collapsed navbar. |
| `StilFooter`, `StilFooterColumn` | `BrandText` (or `Brand`), `Text`, `Copyright`, `Legal`, `Label`; per column `Title` and `Links`. |
| `StilPostList`, `StilPostCard`, `StilPostMeta` | Per post `Href`, `Title`, `Excerpt`, `Image` (decorative by default), `Tags`, `Author`, `Date` (`DateFormat`), `ReadingTime`, `Featured`. Page with `StilPagination` and `HrefTemplate`. |
| `StilArticle` | `Eyebrow` (`EyebrowHref`), `Title`, `Lead`, `Author`, `AuthorPhoto`, `Date`, `ReadingTime`, `Image`, `ImageAlt`, `Caption`, `Contents` (the table of contents), `Tags`, `Footer`; the body goes in the child content, in `stil-prose`. |
| `StilContact` | `Title`, `Lead`, `Email`, `Phone`, `Address` (one line each), `MapHref`, `Hours`, with translated labels; the form goes in the child content. |

### Pages as data

A page can also be data: a list of blocks with their settings, kept as JSON in
a database or a file, so it changes without a new build. `StilPageJson` reads
and writes it (versioned, source-generated, so it works trimmed in
WebAssembly), and `StilPage` renders it with the blocks above.

```razor
<StilPage Page="@StilPageJson.Deserialize(json)" />
```

```json
{
  "version": 1,
  "path": "/",
  "blocks": [
    { "type": "hero", "settings": { "title": "Plan the week" },
      "items": [{ "type": "action", "settings": { "text": "Start free", "href": "signup" } }] },
    { "type": "stats", "settings": { "tone": "muted" },
      "items": [{ "type": "stat", "settings": { "value": "4,800", "label": "Teams" } }] }
  ]
}
```

| Type | Notes |
| --- | --- |
| `StilPageData`, `StilBlockData` | A page: `Path`, `Title`, `Description`, `Language`, `Blocks`. A block: `Type`, `Settings`, `Items`; `Set` to build one in code, `GetText`, `GetBool`, `GetNumber`, `GetDate`, `GetList`, `GetImage`, `GetChoice` to read one. |
| `StilPageJson` | `Serialize` and `Deserialize`; a newer `version` is refused with a `JsonException`. |
| `StilBlockCatalog`, `StilBlockDefinition` | The block types and their settings (`StilBlockSetting`: name, label, `StilBlockSettingKind`, `Required`, `Help`, `Choices`) and items. `Default` has the built-in types: `hero`, `features`, `logos`, `stats`, `testimonials`, `pricing`, `faq`, `team`, `cta`, `text`, `contact` (with a form when it has a `formAction`) and `posts`; a block other than the hero becomes the page's `h1` with `pageTitle`. Add your own type with a `Component` that takes `[Parameter] StilBlockData Data`, and register the catalog as a service. |
| `StilPage`, `StilBlockView` | Render a page, or one block; `Catalog` overrides the service. An unknown type renders nothing. `StilPage` wraps the blocks in `<div class="stil-page" lang>`: Stil's built-in texts in them follow the page's `Language`, and `Theme` scopes a theme to them (such as a preview in an admin). |
| `StilSiteData` | A site: `Name`, `Url`, `Language`, `Theme`, `Font` and `Pages`, read and written with `StilPageJson.SerializeSite` and `DeserializeSite` (which refuses a theme or font that could break out of the CSS). `Find(path)`, `TranslationsOf(page)` (pages with the same `Key`) and `AlternatesOf(page)` (hreflang for `StilSeo.Alternates`, with `x-default`). Give the site's `Theme` and `Font` to `<StilHead />` for the whole document. |
| `StilBlockEditor` | A form for one block, generated from its definition: a field per setting (text, long text, switch, choice, icon, picture with alt text, list, number, date), and its items to add, move up or down and remove, up to the type's `Max`. `@bind-Block` (it edits the block in place and raises `BlockChanged` after each change), `ShowValidation` (mark every empty required field), `Definition` or `Catalog`. The focus follows a moved, added or removed item, a status region announces it, and its texts are translated. Needs an interactive render mode. `StilBlockDefinition.IsComplete(block)` checks the required settings. |

### SEO and sharing

`StilSeo` writes a page's head for search engines and link previews; it
replaces `PageTitle` and `HeadContent` (a page shows only one
`HeadContent`). It works in every render mode.

```razor
<StilSeo Title="Pricing" SiteName="My Site" Description="Plans for every team."
         Image="images/share.png" ImageAlt="The plans side by side" />
```

| Type | Notes |
| --- | --- |
| `StilSeo` | `Title` and `SiteName` ("Pricing · My Site", `TitleSeparator`), `Description`, `Canonical` (by default the current address without query and fragment), `Image` and `ImageAlt` (Open Graph, made absolute, and the large Twitter card), `Type` (`StilSeoType.Website` or `Article` with `Published`, `Modified`, `Author`), `Locale` (og:locale, from the UI culture when it has a region), `NoIndex` and `NoFollow` (no canonical address then), `StructuredData`, and child content for other head elements. |
| `StilStructuredData` | schema.org objects for JSON-LD: `Organization`, `WebSite`, `Article` and `FaqPage` (from questions and answers, or an `faq` block). The JSON is escaped so it cannot end its script. |
| `StilSitemap` | `sitemap.xml`: `new StilSitemap("https://example.com/")`, `Add(path, lastModified, changeFrequency, priority)`, `AddPage(page)`, `ToXml()`; up to 50,000 addresses. |
| `StilRobots` | `robots.txt`: `Allow`, `Disallow` (per user agent, `*` by default), `Sitemap(url)`, `ToString()`. Without rules it allows everything. |

Map the builders to endpoints in `Program.cs`, such as
`app.MapGet("/sitemap.xml", () => Results.Text(sitemap.ToXml(), "application/xml"))`.

### E-mails

The e-mails an app sends are components too, in `Stil.Blazor.Emails`. They
use tables and inline styles, since e-mail apps know neither Stil's stylesheet
nor its tokens; the theme's colors are written out as hex.

```razor
@using Stil.Blazor.Emails

<StilEmail Subject="Your sign-in code" Preview="It works for 10 minutes." Name="Harbor">
    <StilEmailHeading>Sign in to Harbor</StilEmailHeading>
    <StilEmailText>Write this code on the page where you started.</StilEmailText>
    <StilEmailCode Value="@Code" Label="Your code" />
    <StilEmailText Muted>Did you not try to sign in? Then you can ignore this e-mail.</StilEmailText>
</StilEmail>

@code {
    [Parameter, EditorRequired] public string? Code { get; set; }
}
```

`StilEmailRenderer`, which `AddStil()` registers, makes the message, on the
server or in a background service. The app sends it:

```csharp
var message = await emails.RenderAsync<SignInCode>(
    new() { [nameof(SignInCode.Code)] = code }, culture: CultureInfo.GetCultureInfo("sv"));
// message.Subject, message.Html, message.Text
```

| Component | Parameters |
| --- | --- |
| `StilEmail` | `Subject` (required), `Preview` (the line the inbox shows after it), `Name`, `Logo` (a PNG or JPEG at a public address) and `LogoWidth` (140), `Footer`, `Width` (600), `Language` (that of the culture), `Theme` (before the one in `AddStil()`), `FontFamily`. |
| `StilEmailHeading` | `Level`, 1 to 3. |
| `StilEmailText` | `Muted`. |
| `StilEmailLink` | `Href`; without content it shows its address. |
| `StilEmailCode` | `Value`, `Label`. A double click takes the whole code, and a screen reader reads it digit by digit. |
| `StilEmailButton` | `Href`, `Variant`. The text version has the address on a line of its own. |
| `StilEmailBox` | `Variant`, for a colored edge. |
| `StilEmailTable`, `StilEmailRow` | `Label`; `Value`, `Detail` and `Strong` for each row, such as those of a receipt. |
| `StilEmailImage` | `Src` (http, https or `cid:`), `Alt`, `Width`. |
| `StilEmailDivider` | |

Links and images need whole addresses. A link that is not http, https, mailto
or tel is refused, also in an `<a>` of your own; all other text is encoded. A
theme color can be hex, `rgb()`, `hsl()`, `oklch()` or a name; with `var()` or
`color-mix()`, give the e-mail a `Theme` of its own.

## Stil CSS and the matching components

| Stil CSS | Blazor component |
| --- | --- |
| `stil-container`, `stil-grid`/`stil-col-*`, `stil-stack`, `stil-cluster`, `stil-with-sidebar` | `StilContainer`, `StilGrid`/`StilCol`, `StilStack`, `StilCluster`, `StilSidebarLayout` |
| `stil-btn`, `stil-btn-group`, `stil-close`, `stil-copy` | `StilButton`, `StilButtonGroup`, `StilCloseButton`, `StilCopyButton` |
| `stil-icon` | `StilIcon` |
| `stil-form`, `stil-field`, `stil-input`, `stil-select`, `stil-check`, `stil-switch`, `stil-input-group` | An `EditForm` with `StilTextBox`, `StilTextArea`, `StilNumeric`, `StilDatePicker`, `StilSelect`, `StilCheckbox`, `StilSwitch`, `StilRadioGroup`, `StilField`, and `Prepend`/`Append` |
| `stil-card` | `StilCard` |
| `stil-alert` | `StilAlert` |
| `stil-badge`, `stil-avatar` | `StilBadge`, `StilAvatar` |
| `stil-list`, `stil-list-item` | `StilList`, `StilListItem` |
| `stil-table` | `StilTable` with `StilTableColumn` |
| `stil-data-grid` | `StilDataGrid` with `StilDataGridColumn` and `StilDataGridTemplateColumn`; with `stil-tree-grid`, `StilTreeGrid` |
| `stil-combobox`, `stil-multi-select`, `stil-chip` | `StilAutocomplete`, `StilMultiSelect` |
| `stil-date-range` | `StilDateRangePicker` |
| `stil-slider`, `stil-range` | `StilSlider`, `StilRangeSlider` |
| `stil-rating`, `stil-color`, `stil-pin`, `stil-datetime` | `StilRating`, `StilColorPicker`, `StilPinInput`, `StilDateTimePicker` |
| `stil-popover` | `StilPopover` |
| `stil-stepper`, `stil-step`, `stil-wizard` | `StilStepper`, `StilWizard` |
| `stil-skeleton`, `stil-splitter`, `stil-carousel` | `StilSkeleton`, `StilSplitter`, `StilCarousel` |
| `stil-cropper`, `stil-camera`, `stil-pdf` | `StilImageCropper`, `StilCameraCapture`, `StilPdfViewer` |
| `stil-dropzone`, `stil-file-list` | `StilFileUpload` |
| `stil-stat` | `StilStatCard` |
| `stil-diff` | `StilDiff` |
| `stil-weather` (in `stil-weather.css`) | `StilWeather` |
| `stil-forecast` (in `stil-weather.css`) | `StilWeatherForecast` |
| `stil-tree` | `StilTreeView` |
| `stil-event`, `stil-calendar`, `stil-week`, `stil-agenda` | `StilCalendar`, `StilWeekPlanner`, `StilAgenda` |
| `stil-accordion` | `StilAccordion` with `StilAccordionItem` |
| `stil-nav`, `stil-navbar`, `stil-nav-group` | `StilNav`/`StilNavLink`, `StilNavbar`, `StilNavGroup` |
| `stil-breadcrumb`, `stil-pagination` | `StilBreadcrumbs`, `StilPagination` |
| `stil-tabs` | `StilTabs` with `StilTab` |
| `stil-dropdown` | `StilDropdown` with `StilDropdownItem`, `StilDropdownHeader` and `StilDropdownDivider`, or `Items` |
| `data-stil-tooltip` | `StilTooltip` |
| `stil-dialog`, `stil-drawer` | `StilDialog` and `IStilDialogService`, `StilDrawer` |
| `stil-toast` | `IStilToastService` with `StilToastHost` |
| `stil-progress`, `stil-spinner` | `StilProgress`, `StilSpinner` |
| `data-stil-theme`, `--stil-*` tokens | `StilThemeProvider`, `StilTheme`, `StilHead` |

Utility classes (`stil-mt-4`, `stil-d-flex`, …) have no components. Use them
as `class` on any component.

## Theming

Use `AddStil(o => o.Theme = …)` with `<StilHead />` for the whole app, or
`StilThemeProvider` for part of a page:

```razor
<StilThemeProvider Mode="StilThemeMode.Auto"
                   Theme="@(new StilTheme { Primary = "#6741d9", Radius = "0.5rem" })">
    …
</StilThemeProvider>
```

`StilTheme` has `Primary`, `Secondary`, `Success`, `Danger`, `Warning`,
`Info`, `Accent`, `FontFamily`, `Radius` and `Tokens` (any `--stil-*` token).
Text on colored components, link colors and focus rings are derived from the
tokens and stay WCAG AA readable. Put `StilDialogHost` and `StilToastHost`
inside the provider so dialogs and toasts follow its theme.

### Fonts

`options.Font` gives the whole app a web font. `<StilHead />` links its
stylesheet and sets `--stil-font-family` (`using Stil.Blazor;`):

```csharp
builder.Services.AddStil(options => options.Font = StilFonts.Geologica);
// Any font from cdnfonts.com by its name, or any Google font:
// options.Font = StilFont.CdnFonts("Gilroy");
// options.Font = StilFont.Google("Open Sans");
```

`StilFonts` has Geologica (the default, at its sharpest) and Lexend, both from
Google Fonts and free for any use under the SIL Open Font License, and from
cdnfonts.com BR Shape, BR Cobane, BR Segma, BR Sonoma, Averral, Sukplena, TASA
Explorer, Halcom and Utara, and the display fonts BLOWREPH, Taster and WARM
STORIES. A font's `VariationSettings` sets `font-variation-settings`, such as
Geologica's sharpness (`"SHRP" 100`). Check a
cdnfonts.com font's license there before you use it in a product: some are free
for personal use only, and the BR fonts are commercial. For a font you host yourself, use
`new StilFont("My Font", "fonts/my-font.css")`.

You can also override tokens in CSS. Stil's rules are in cascade layers, so
your CSS always wins. See the
[theming guide and full token list](https://github.com/dradwul/Stil/tree/main/src/Stil.Css#theming).

## Localization

Every text a component writes by itself ("Next page" for screen readers, "No
items", chart summaries) is built in for English, Swedish, Norwegian
(Bokmål), Danish and Finnish, and follows `CultureInfo.CurrentUICulture`. An
app that sets its culture gets translated components with no Stil setting;
`sv-FI` gets Swedish, and other languages get English. A text parameter on a
component (`NextText`, `EmptyText`, …) always wins.

```csharp
// Reword a text everywhere, or add a language (the keys are on the docs site).
builder.Services.AddStil(options => options.Texts
    .Add("sv", "Dialog.Confirm", "Ja")
    .Add("de", "Common.Close", "Schließen"));

// The app's own texts from Locales/sv.json, Locales/Pages/Home.sv.json, …
builder.Services.AddStilLocalization();

// Server and static SSR: the language the selector stores in the culture cookie.
app.UseRequestLocalization(o => o.SetDefaultCulture("en")
    .AddSupportedCultures(cultures).AddSupportedUICultures(cultures));
```

```razor
@inject IStringLocalizer<Home> L

<h1>@L["Orders.Title"]</h1>
<StilLanguageSelector Cultures="@(["en", "sv", "fi"])" AlignEnd />
```

- `AddStilLocalization()` reads JSON files through the standard
  `IStringLocalizer<T>`. The package embeds `Locales/**/*.json` in the app, so
  the same files work in Server, static SSR and WebAssembly. A type's own file
  wins over the shared one; lookups fall back from `sv-FI` to `sv` to the
  default language (`en`), and a missing key shows the key. Keys under
  `"Stil"` override Stil's own texts.
- `StilLanguageSelector` lists languages by their own names and stores the
  choice in the ASP.NET Core culture cookie and in local storage (through
  stil.js), then reloads. In WebAssembly, call
  `await StilCulture.ApplyStoredAsync(host.Services)` before `RunAsync()` and
  set `BlazorWebAssemblyLoadAllGlobalizationData`.
- Right to left: put `dir="@StilCulture.Direction()"` on `<html>`. The CSS
  mirrors, arrow and chevron icons flip, and tabs and tree views swap the
  left and right arrow keys in right-to-left cultures.
- Register your own `IStilLocalizer` to read Stil's texts from elsewhere, for
  example resx files; return `null` for the texts it does not have.

## Development

The component source is in this folder. The tests are in
`tests/Stil.Blazor.Tests`, and a runnable demo, with a component gallery and
a CRUD page, is in `samples/Stil.Demo`. The stylesheet and `stil.js` are
served from `src/Stil.Css/dist/`, which is built from `src/Stil.Css/src/`.
Naming rules are in
[CONTRIBUTING.md](https://github.com/dradwul/Stil/blob/main/CONTRIBUTING.md).
