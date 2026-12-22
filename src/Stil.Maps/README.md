# Stil.Maps

Maps for [Stil for Blazor](https://github.com/dradwul/Stil/tree/main/src/Stil.Blazor)
without a map service: the world, its countries and the regions of the Nordic
countries. The shapes ship in the package, so a map needs no key, no account
and no request to another service.

> **Status:** new in `1.6`. Requires .NET 10 and the `Stil` package. The API
> changes only in a major version ([Semantic Versioning](https://semver.org/)).

The docs page [Maps](https://dradwul.github.io/Stil/components/maps) has live
examples and the API.

## Use

Install the package next to `Stil`, link its stylesheet after `<StilHead />`,
and add `@using Stil.Maps` to `_Imports.razor`:

```shell
dotnet add package Stil.Maps
```

```razor
<link rel="stylesheet" href="@Assets["_content/Stil.Maps/stil-maps.css"]" />
```

```razor
<StilMap Area="StilMapArea.Sweden" Values="_customers" Title="Customers by county"
         @bind-SelectedRegion="_county" />

@code {
    private string? _county;

    private readonly Dictionary<string, double> _customers = new()
    {
        ["SE-AB"] = 940, ["SE-O"] = 720, ["SE-M"] = 610,
    };
}
```

`Area` is `World` (the default), `Europe`, `Nordics`, `Sweden`, `Norway`,
`Denmark`, `Finland`, `Iceland` or `Country("DE")`. `Categories` colors by
category instead of by value, `Scale` and `Midpoint` give two colors around a
midpoint, and `Limits` sets your own steps. The map has a legend, a tooltip,
arrow keys between the regions, and the same data as a table for those who
cannot see the colors.

### Places

```razor
<StilMap Area="StilMapArea.Nordics" Places="_places" Title="Find us">
    <PlaceTemplate>
        <span>@context.Description</span>
    </PlaceTemplate>
</StilMap>

@code {
    private readonly StilMapPlace[] _places =
    [
        new("Stockholm", 59.33, 18.07) { Kind = "Shop", Description = "Storgatan 1" },
        new("Oslo", 59.91, 10.75) { Kind = "Office", Description = "Storgata 40" },
    ];
}
```

Each kind of place has its own color and shape. A chosen pin opens a card
with your content, a list next to the map chooses the same places, and pins
close together are one with their number until the map is zoomed in.
`PlaceStyle="StilMapPlaceStyle.Bubbles"` draws circles by `Value` instead.

A map with places can be zoomed, with buttons, the keys `+`, `-` and `0`,
Ctrl and the mouse wheel, or two fingers; `AllowZoom` turns that on or off.
The script for it ships in the package, and Blazor loads it by itself.
Choosing a place needs an interactive render mode.

### Your own regions

`StilMapArea.FromGeoJson` makes a map of the polygons in a GeoJSON file, such
as sales districts or municipalities. Keep it in a static field, since
reading takes a moment:

```csharp
private static readonly StilMapArea Districts = StilMapArea.FromGeoJson(
    File.ReadAllText("districts.json"),
    new StilMapGeoJson { KeyProperty = "code", NameProperty = "title" });
```

For a floor plan or another flat drawing, set `Coordinates` to
`StilMapCoordinates.PlanDown` (y downwards) or `Plan` (y upwards).

The shapes are in the page's HTML, so make a large file small first with
[`simplify-map.mjs`](https://github.com/dradwul/Stil/blob/main/tools/simplify-map.mjs),
a script that needs only Node 22:

```shell
node simplify-map.mjs municipalities.geojson municipalities.json --key code --name name --size 1000
```

## The regions

Regions have their ISO 3166 code as key: `SE` for a country, `SE-AB` for a
region. Names come in English, Swedish, Norwegian, Danish and Finnish.

| Country | Regions | Keys |
| --- | --- | --- |
| Sweden | 21 counties (län) | `SE-AB` … `SE-Z` |
| Norway | 15 counties (fylker) of 2024 | `NO-03` … `NO-56` |
| Denmark | 4 regions of 2027 | `DK-81`, `DK-82`, `DK-83`, `DK-OST` |
| Finland | 19 regions (maakunnat), with Åland | `FI-01` … `FI-19` |
| Iceland | 8 regions | `IS-1` … `IS-8` |
| Faroe Islands | as one region | `FO` |

`DK-OST` (Region Østdanmark, Hovedstaden and Sjælland together) is Stil's own
key until ISO has a code for it.

The shapes are made for maps on a screen, not for measuring: coasts and
borders are simplified, and Norway's newer counties are joined from the older
ones, so a border can differ where a municipality changed county. How borders
that countries disagree about are drawn, and where the data comes from, is in
[the data's README](https://github.com/dradwul/Stil/blob/main/src/Stil.Maps/Data/README.md).

Made with Natural Earth.
