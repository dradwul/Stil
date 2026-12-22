using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Stil.Maps.Internal;

namespace Stil.Maps;

/// <summary>
/// A map with regions colored by a value (a choropleth) or a category, without a map service: the
/// shapes ship in the package. It can also show places by latitude and longitude, as pins with a
/// card and a list, or as bubbles by value. The map is SVG that renders on the server, with a legend,
/// labels, a tooltip, zoom, a table with the same data, and arrow keys between regions and places.
/// </summary>
public partial class StilMap
{
    /// <summary>The number of category color tokens (--stil-map-1 to --stil-map-6).</summary>
    private const int PaletteSize = 6;

    /// <summary>The format of values when the app sets none: thousands separators, up to two decimals.</summary>
    private const string DefaultFormat = "#,0.##";

    private static long _nextId;

    private readonly string _id = $"stil-map-id-{Interlocked.Increment(ref _nextId)}";
    private MapLayout _layout = StilMapArea.World.Layout;
    private List<(DrawnRegion Shape, StilMapRegion Region, string? Color)> _regions = [];
    private List<(DrawnRegion Shape, string Text, string Class, int MinWidth)> _labels = [];
    private List<MapPin> _pins = [];
    private List<StilMapKind> _kinds = [];
    private List<(double Size, string Text)> _bubbles = [];
    private string? _selectedPlace;
    private string? _givenPlace;
    private List<(string? Color, string Text)> _legend = [];
    private List<StilMapRegion> _table = [];
    private string? _tabStop;

    /// <summary>
    /// What the map shows, for example <c>StilMapArea.Nordics</c>, or your own shapes with
    /// <c>StilMapArea.FromGeoJson</c>. The default is the world.
    /// </summary>
    [Parameter]
    public StilMapArea Area { get; set; } = StilMapArea.World;

    /// <summary>
    /// The values by region key, for example <c>SE-AB</c> in Sweden and <c>SE</c> in Europe. See
    /// <see cref="StilMapArea.RegionKeys"/> for an area's keys. Keys outside the area are left out,
    /// and regions without a value are gray.
    /// </summary>
    [Parameter]
    public IReadOnlyDictionary<string, double>? Values { get; set; }

    /// <summary>
    /// A category by region key, for example who sells there. The regions then have a color per
    /// category instead of per value; with <see cref="Values"/> too, the values are in the tooltip and the table.
    /// </summary>
    [Parameter]
    public IReadOnlyDictionary<string, string>? Categories { get; set; }

    /// <summary>
    /// The categories in the order of the legend and the colors, also those that no region has. The
    /// default is the categories in use, by name.
    /// </summary>
    [Parameter]
    public IReadOnlyList<string>? CategoryOrder { get; set; }

    /// <summary>
    /// A CSS color per category. The default is the tokens --stil-map-1 to --stil-map-6 in order,
    /// and one shared gray for more categories than that.
    /// </summary>
    [Parameter]
    public IReadOnlyDictionary<string, string>? CategoryColors { get; set; }

    /// <summary>How values are colored: from light to strong, or two colors around a <see cref="Midpoint"/>.</summary>
    [Parameter]
    public StilMapScale Scale { get; set; }

    /// <summary>Where the two colors of a diverging scale meet. The default is 0.</summary>
    [Parameter]
    public double Midpoint { get; set; }

    /// <summary>The highest number of color steps, 2 to 9. The steps get round limits, so there can be fewer.</summary>
    [Parameter]
    public int Steps { get; set; } = 5;

    /// <summary>
    /// The limits between the color steps, when equal steps do not suit the data: <c>[100, 500]</c>
    /// gives under 100, 100 to 500, and 500 or more. Suits values where a few regions are much higher than the rest.
    /// </summary>
    [Parameter]
    public IReadOnlyList<double>? Limits { get; set; }

    /// <summary>A CSS color for a sequential scale. The default is --stil-map-color, which is the theme's primary color.</summary>
    [Parameter]
    public string? Color { get; set; }

    /// <summary>The map's title. It is also the map's accessible name, so set it.</summary>
    [Parameter]
    public string? Title { get; set; }

    /// <summary>A short line under the title, for example the period or the unit.</summary>
    [Parameter]
    public string? Description { get; set; }

    /// <summary>What screen readers hear about the map as a whole. The default is made from the data.</summary>
    [Parameter]
    public string? Summary { get; set; }

    /// <summary>
    /// A format string for values, for example "N0", "C0" or "0.0 'kg'". Values are formatted with the
    /// current culture. The default shows thousands separators and up to two decimals.
    /// </summary>
    [Parameter]
    public string? Format { get; set; }

    /// <summary>What is written on the regions. Labels that do not fit are left out.</summary>
    [Parameter]
    public StilMapLabels Labels { get; set; }

    /// <summary>The highest height of the drawing in pixels. It is lower when the map is as wide as it can be.</summary>
    [Parameter]
    public int Height { get; set; } = 480;

    /// <summary>Shows what the colors mean. The default is true.</summary>
    [Parameter]
    public bool ShowLegend { get; set; } = true;

    /// <summary>A line over the legend, for example the unit.</summary>
    [Parameter]
    public string? LegendTitle { get; set; }

    /// <summary>
    /// Shows a "Show as table" toggle under the map. Without it the table is still there for screen
    /// readers, since a map alone is not accessible.
    /// </summary>
    [Parameter]
    public bool ShowTable { get; set; } = true;

    /// <summary>The key of the selected region. Use <c>@bind-SelectedRegion</c> to let users select one; choosing it again clears it.</summary>
    [Parameter]
    public string? SelectedRegion { get; set; }

    /// <summary>Raised when the user selects a region, or clears the selection (<c>null</c>).</summary>
    [Parameter]
    public EventCallback<string?> SelectedRegionChanged { get; set; }

    /// <summary>Raised when a region is clicked, or chosen with Enter or Space.</summary>
    [Parameter]
    public EventCallback<StilMapRegion> OnRegionClick { get; set; }

    /// <summary>The text of the table toggle.</summary>
    [Parameter]
    public string? ShowTableText { get; set; }

    /// <summary>The header of the table's regions.</summary>
    [Parameter]
    public string? RegionText { get; set; }

    /// <summary>The header of the table's values, for example "Sales".</summary>
    [Parameter]
    public string? ValueText { get; set; }

    /// <summary>The header of the table's categories.</summary>
    [Parameter]
    public string? CategoryText { get; set; }

    /// <summary>Said about a region without a value, in the tooltip and the legend.</summary>
    [Parameter]
    public string? NoDataText { get; set; }

    /// <summary>
    /// Places to show on the map, such as offices and shops, by latitude and longitude. A map with
    /// places and no values is a background, so its regions have no names or tab stop.
    /// </summary>
    [Parameter]
    public IReadOnlyList<StilMapPlace>? Places { get; set; }

    /// <summary>
    /// How the kinds of places look, in the order of the legend. Kinds that are not here come after
    /// them, by name. The default is a color and a shape for each kind, in order.
    /// </summary>
    [Parameter]
    public IReadOnlyList<StilMapKind>? Kinds { get; set; }

    /// <summary>Shows only the places of one kind. The kinds keep their colors and shapes. The default is all.</summary>
    [Parameter]
    public string? ShownKind { get; set; }

    /// <summary>Draws the places as pins, which is the default, or as bubbles by their value.</summary>
    [Parameter]
    public StilMapPlaceStyle PlaceStyle { get; set; }

    /// <summary>The diameter in pixels of the bubble with the highest value.</summary>
    [Parameter]
    public int BubbleSize { get; set; } = 56;

    /// <summary>Writes the places' names under their pins, where there is room.</summary>
    [Parameter]
    public bool ShowPlaceNames { get; set; }

    /// <summary>
    /// Shows a list of the places next to the map, or under it where it is narrow. Choosing in the list
    /// chooses on the map. Without it the places are still listed for screen readers. The default is true.
    /// </summary>
    [Parameter]
    public bool ShowPlaceList { get; set; } = true;

    /// <summary>The key of the chosen place, which has its card open. Without a binding the map keeps track itself.</summary>
    [Parameter]
    public string? SelectedPlace { get; set; }

    /// <summary>Raised when the user chooses a place, or closes its card (<c>null</c>).</summary>
    [Parameter]
    public EventCallback<string?> SelectedPlaceChanged { get; set; }

    /// <summary>Raised when the user chooses a place on the map or in the list.</summary>
    [Parameter]
    public EventCallback<StilMapPlace> OnPlaceClick { get; set; }

    /// <summary>
    /// What the card of a chosen place says under its name, for example the opening hours and a link
    /// to a street map. The default is the kind, the value and the description.
    /// </summary>
    [Parameter]
    public RenderFragment<StilMapPlace>? PlaceTemplate { get; set; }

    /// <summary>What the places are called, as the accessible name of the pins and the list. The default is "Places".</summary>
    [Parameter]
    public string? PlacesText { get; set; }

    /// <summary>
    /// Lets the user zoom, with buttons, the keys + - and 0, Ctrl and the mouse wheel, or two fingers.
    /// The default is true for a map with <see cref="Places"/> and false for other maps.
    /// </summary>
    [Parameter]
    public bool? AllowZoom { get; set; }

    private bool HasTitle => !string.IsNullOrWhiteSpace(Title);

    private bool HasCategories => Categories is not null;

    private bool HasData => Values is not null || HasCategories;

    private bool Selectable => SelectedRegionChanged.HasDelegate;

    private bool RegionsClickable => Selectable || OnRegionClick.HasDelegate;

    // Under places, regions that say nothing are only a background.
    private bool RegionsReadable => HasData || RegionsClickable || Places is null;

    private bool CanZoom => AllowZoom ?? Places is not null;

    private string? SelectedPath => _regions.Find(r => IsSelected(r.Shape.Id)).Shape?.Path;

    private string TitleId => $"{_id}-title";

    private string DescriptionId => $"{_id}-desc";

    // The size: as wide as there is room for, until the height is reached.
    private string BodyStyle
    {
        get
        {
            var style = $"--_mwidth: {N(Math.Max(80, Height) * _layout.Width / _layout.Height)}px; --_mw: {N(_layout.Width)}; --_mh: {N(_layout.Height)}";
            return string.IsNullOrWhiteSpace(Color) ? style : $"{style}; --_map: {Color}";
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        var area = Area ?? StilMapArea.World;
        _layout = area.Layout;
        var values = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in Values ?? new Dictionary<string, double>())
        {
            if (double.IsFinite(value)) values[key] = value;
        }
        var categories = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, category) in Categories ?? new Dictionary<string, string>())
        {
            if (!string.IsNullOrWhiteSpace(category)) categories[key] = category;
        }

        var regions = _layout.Regions.Select(shape => (Shape: shape, Region: new StilMapRegion(
            shape.Id,
            area.NameOf(shape.Id, TextCulture),
            values.TryGetValue(shape.Id, out var value) ? value : null,
            categories.GetValueOrDefault(shape.Id)))).ToList();

        Func<StilMapRegion, string?> colorOf;
        if (HasCategories)
        {
            var colors = ColorsOf(regions.Select(r => r.Region.Category).OfType<string>());
            _legend = [.. colors.Select(c => ((string?)c.Value, c.Key))];
            colorOf = region => region.Category is { } category ? colors[category] : null;
        }
        else if (regions.Select(r => r.Region.Value).OfType<double>().ToList() is { Count: > 0 } present)
        {
            var scale = ScaleOf(present);
            _legend = [.. scale.Steps.Select(step => ((string?)step.Color, TextOf(step)))];
            colorOf = region => region.Value is { } value ? scale.Steps[scale.IndexOf(value)].Color : null;
        }
        else
        {
            _legend = [];
            colorOf = _ => null;
        }

        _regions = [.. regions.Select(r => (r.Shape, r.Region, colorOf(r.Region)))];
        if (_legend.Count > 0 && _regions.Any(r => r.Color is null))
        {
            _legend.Add((null, Localize(NoDataText, "Map.NoData")));
        }

        _table = [.. regions.Select(r => r.Region)
            .Where(r => r.Value is not null || r.Category is not null)
            .OrderByDescending(r => HasCategories ? 0 : r.Value)
            .ThenBy(r => r.Name, StringComparer.Create(TextCulture, ignoreCase: true))];
        _labels = [.. LabelsOf(regions)];

        var selected = regions.Find(r => IsSelected(r.Shape.Id)).Shape;
        if (!regions.Exists(r => r.Shape.Id == _tabStop))
        {
            _tabStop = selected?.Id ?? regions.Select(r => r.Shape.Id).FirstOrDefault();
        }

        SetPlaces();
        // The app's choice, when it changed. Otherwise the user's stays.
        if (SelectedPlace != _givenPlace) _selectedPlace = _givenPlace = SelectedPlace;
    }

    private void SetPlaces()
    {
        var places = Places ?? [];
        var given = Kinds ?? [];
        var names = given.Select(k => k.Name)
            .Concat(places.Select(p => p.Kind).OfType<string>().Where(k => k.Length > 0).Order(StringComparer.Create(TextCulture, ignoreCase: true)))
            .Distinct().ToList();
        var kinds = names.Select((name, i) =>
        {
            var kind = given.FirstOrDefault(k => k.Name == name) ?? new StilMapKind(name);
            return kind with
            {
                Color = kind.Color ?? (i < PaletteSize ? $"var(--stil-map-{i + 1})" : "var(--stil-color-border-strong)"),
                Shape = kind.Shape ?? (StilMapShape)(i % Shapes.Length)
            };
        }).ToDictionary(k => k.Name);

        var highest = places.Select(p => p.Value ?? 0).Where(double.IsFinite).DefaultIfEmpty().Max();
        var smallest = kinds.Count > 0 ? 18 : 8;
        // The area shows the value, so twice the value is not twice the width.
        double SizeOf(double value) => Math.Max(smallest, highest > 0 && value > 0 ? Math.Sqrt(value / highest) * BubbleSize : 0);

        var seen = new Dictionary<string, int>();
        _pins = [];
        foreach (var place in places)
        {
            var count = seen[place.Key] = seen.GetValueOrDefault(place.Key) + 1;
            if (!string.IsNullOrEmpty(ShownKind) && place.Kind != ShownKind) continue;
            _pins.Add(new MapPin(
                count == 1 ? place.Key : $"{place.Key}#{count}",
                place,
                string.IsNullOrEmpty(place.Kind) ? null : kinds[place.Kind],
                _layout.Place(place.Latitude, place.Longitude),
                PlaceStyle == StilMapPlaceStyle.Bubbles ? SizeOf(place.Value is { } value && double.IsFinite(value) ? value : 0) : null));
        }

        _kinds = [.. names.Select(name => kinds[name]).Where(k => string.IsNullOrEmpty(ShownKind) || k.Name == ShownKind)];
        _bubbles = PlaceStyle == StilMapPlaceStyle.Bubbles && highest > 0
            ? [.. new[] { 0.1, 0.5, 1 }.Select(share => MapScale.RoundDown(highest * share)).Distinct().Select(value => (SizeOf(value), Text(value)))]
            : [];
    }

    private MapScale ScaleOf(List<double> values)
    {
        var steps = Math.Clamp(Steps, 2, 9);
        return (Limits is { Count: > 0 }, Scale) switch
        {
            (true, StilMapScale.Diverging) => MapScale.FromLimits(Limits!, Midpoint),
            (true, _) => MapScale.FromLimits(Limits!, null),
            (_, StilMapScale.Diverging) => MapScale.Diverging(values, Midpoint, steps),
            _ => MapScale.Sequential(values, steps)
        };
    }

    /// <summary>Each category's color, in the order of the legend.</summary>
    private Dictionary<string, string> ColorsOf(IEnumerable<string> used)
    {
        var order = (CategoryOrder ?? []).Concat(used.Distinct().Order(StringComparer.Create(TextCulture, ignoreCase: true))).Distinct();
        var colors = new Dictionary<string, string>();
        foreach (var category in order)
        {
            colors[category] = CategoryColors?.GetValueOrDefault(category)
                ?? (colors.Count < PaletteSize ? $"var(--stil-map-{colors.Count + 1})" : "var(--stil-color-border-strong)");
        }
        return colors;
    }

    private IEnumerable<(DrawnRegion Shape, string Text, string Class, int MinWidth)> LabelsOf(IEnumerable<(DrawnRegion Shape, StilMapRegion Region)> regions)
    {
        if (Labels == StilMapLabels.None) yield break;

        foreach (var (shape, region) in regions)
        {
            var text = Labels == StilMapLabels.Names ? region.Name
                : HasCategories ? region.Category
                : region.Value is { } value ? Text(value) : null;
            if (string.IsNullOrEmpty(text)) continue;

            // How wide the map must be for the label to fit its region. The script follows it, also
            // when the map is zoomed; without the script, the container queries in stil-maps.css do.
            var width = Math.Ceiling(_layout.Width * Math.Max((text.Length * 6.5 + 4) / shape.LabelWidth, 16 / shape.LabelHeight));
            if (!(width <= (CanZoom ? 9600 : 1200))) continue;
            yield return (shape, text, width switch
            {
                <= 320 => "stil-map-label",
                <= 480 => "stil-map-label stil-map-label-m",
                <= 800 => "stil-map-label stil-map-label-l",
                <= 1200 => "stil-map-label stil-map-label-xl",
                _ => "stil-map-label stil-map-label-zoomed"
            }, (int)width);
        }
    }

    private bool IsSelected(string key) => string.Equals(key, SelectedRegion, StringComparison.OrdinalIgnoreCase);

    // No handler without a listener, so a map that only shows data sends no clicks to the server.
    private Dictionary<string, object>? ClickOf(StilMapRegion region) =>
        RegionsClickable
            ? new() { ["onclick"] = EventCallback.Factory.Create<MouseEventArgs>(this, () => ChooseAsync(region)) }
            : null;

    private async Task ChooseAsync(StilMapRegion region)
    {
        if (Selectable)
        {
            SelectedRegion = IsSelected(region.Key) ? null : region.Key;
            await SelectedRegionChanged.InvokeAsync(SelectedRegion);
        }
        await OnRegionClick.InvokeAsync(region);
    }

    private async Task ChoosePlaceAsync(string? key)
    {
        if (key != _selectedPlace)
        {
            _selectedPlace = _givenPlace = SelectedPlace = key;
            await SelectedPlaceChanged.InvokeAsync(key);
        }
        if (key is not null && _pins.Find(p => p.Key == key) is { } pin)
        {
            await OnPlaceClick.InvokeAsync(pin.Place);
        }
    }

    /// <summary>What the tooltip and screen readers say about a place.</summary>
    private string LabelOf(MapPin pin) => DataOf(pin) is { Length: > 0 } data ? $"{pin.Place.Name}: {data}" : pin.Place.Name;

    /// <summary>A place's kind and value.</summary>
    private string DataOf(MapPin pin)
    {
        string?[] parts = [pin.Kind?.Name, pin.Place.Value is { } value && double.IsFinite(value) ? Text(value) : null];
        return string.Join(", ", parts.OfType<string>());
    }

    private string StyleOf(MapPin pin)
    {
        var style = Position(pin.At!.Value);
        if (pin.Kind?.Color is { } color) style += $"; --_bg: {color}";
        return pin.Size is { } size ? $"{style}; --_size: {N(size)}px" : style;
    }

    private string Position(FlatPoint at) => $"--_px: {S(at.X, _layout.Width)}; --_py: {S(at.Y, _layout.Height)}";

    /// <summary>What the tooltip and screen readers say about a region.</summary>
    private string LabelOf(StilMapRegion region)
    {
        if (!HasData) return region.Name;
        string?[] parts = [region.Category, region.Value is { } value ? Text(value) : null];
        var data = string.Join(", ", parts.OfType<string>());
        return $"{region.Name}: {(data.Length > 0 ? data : Localize(NoDataText, "Map.NoData"))}";
    }

    private string BuildSummary()
    {
        var places = Places is null ? null : Phrase("Map.PlacesSummaryFormat", _pins.Count);
        return string.Join(" ", new[] { RegionsReadable ? SummaryOfRegions() : null, places }.OfType<string>());
    }

    private string SummaryOfRegions()
    {
        if (_table.Count == 0) return Phrase("Map.RegionsFormat", _regions.Count);

        var summary = Phrase("Map.DataFormat", _regions.Count, _table.Count);
        var values = _table.Where(r => r.Value is not null).ToList();
        if (HasCategories || values.Count < 2) return summary;
        var (high, low) = (values.MaxBy(r => r.Value)!, values.MinBy(r => r.Value)!);
        return $"{summary} {Phrase("Map.RangeFormat", Text(high.Value!.Value), high.Name, Text(low.Value!.Value), low.Name)}";
    }

    private string Phrase(string key, params object[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, Localize(null, key), arguments);

    private string Text(double value) =>
        value.ToString(string.IsNullOrWhiteSpace(Format) ? DefaultFormat : Format, CultureInfo.CurrentCulture);

    private string TextOf(MapStep step) => step switch
    {
        { From: { } from, To: { } to } => from == to ? Text(from) : $"{Text(from)} – {Text(to)}",
        { To: { } to } => $"< {Text(to)}",
        { From: { } from } => $"≥ {Text(from)}",
        _ => ""
    };

    private static string N(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    // A share of the map's width or height, from 0 to 1.
    private static string S(double part, double whole) => (part / whole).ToString("0.#####", CultureInfo.InvariantCulture);

    /// <summary>A place as it is drawn. At is null outside the map, and Size is set for bubbles.</summary>
    private sealed record MapPin(string Key, StilMapPlace Place, StilMapKind? Kind, FlatPoint? At, double? Size);
}
