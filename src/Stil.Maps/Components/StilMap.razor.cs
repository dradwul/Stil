using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Stil.Maps.Internal;

namespace Stil.Maps;

/// <summary>
/// A map with regions colored by a value (a choropleth) or a category, without a map service: the
/// shapes ship in the package. The map is SVG that renders on the server, with a legend, labels, a
/// tooltip, a table with the same data, and arrow keys between the regions.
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
    private List<(DrawnRegion Shape, string Text, string Class)> _labels = [];
    private List<(string? Color, string Text)> _legend = [];
    private List<StilMapRegion> _table = [];
    private string? _tabStop;

    /// <summary>What the map shows, for example <c>StilMapArea.Nordics</c>. The default is the world.</summary>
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

    private bool HasTitle => !string.IsNullOrWhiteSpace(Title);

    private bool HasCategories => Categories is not null;

    private bool HasData => Values is not null || HasCategories;

    private bool Selectable => SelectedRegionChanged.HasDelegate;

    private string? SelectedPath => _regions.Find(r => IsSelected(r.Shape.Id)).Shape?.Path;

    private string TitleId => $"{_id}-title";

    private string DescriptionId => $"{_id}-desc";

    // The size: as wide as there is room for, until the height is reached.
    private string BodyStyle
    {
        get
        {
            var style = $"--_width: {N(Math.Max(80, Height) * _layout.Width / _layout.Height)}px; --_ratio: {N(_layout.Width)} / {N(_layout.Height)}";
            return string.IsNullOrWhiteSpace(Color) ? style : $"{style}; --_map: {Color}";
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        _layout = (Area ?? StilMapArea.World).Layout;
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
            MapNames.Get(shape.Id, TextCulture),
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

    private IEnumerable<(DrawnRegion Shape, string Text, string Class)> LabelsOf(IEnumerable<(DrawnRegion Shape, StilMapRegion Region)> regions)
    {
        if (Labels == StilMapLabels.None) yield break;

        foreach (var (shape, region) in regions)
        {
            var text = Labels == StilMapLabels.Names ? region.Name
                : HasCategories ? region.Category
                : region.Value is { } value ? Text(value) : null;
            if (string.IsNullOrEmpty(text)) continue;

            // Does it fit when the map is 20, 30 and 50rem wide? See the container queries in stil-maps.css.
            bool Fits(double width) =>
                shape.LabelWidth / _layout.Width * width >= text.Length * 6.5 + 4 && shape.LabelHeight / _layout.Width * width >= 16;
            if (!Fits(1200)) continue;
            yield return (shape, text, Fits(320) ? "stil-map-label"
                : Fits(480) ? "stil-map-label stil-map-label-m"
                : Fits(800) ? "stil-map-label stil-map-label-l"
                : "stil-map-label stil-map-label-xl");
        }
    }

    private bool IsSelected(string key) => string.Equals(key, SelectedRegion, StringComparison.OrdinalIgnoreCase);

    // No handler without a listener, so a map that only shows data sends no clicks to the server.
    private Dictionary<string, object>? ClickOf(StilMapRegion region) =>
        Selectable || OnRegionClick.HasDelegate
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

    private static string Share(double part, double whole) => N(part / whole * 100) + "%";
}
