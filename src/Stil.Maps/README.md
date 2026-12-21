# Stil.Maps

Maps for [Stil for Blazor](https://github.com/dradwul/Stil/tree/main/src/Stil.Blazor)
without a map service: the world, its countries and the regions of the Nordic
countries. The shapes ship in the package, so a map needs no key, no account
and no request to another service.

> **Status:** in development, planned for `1.6`. The package holds the shapes
> and the regions' names; the map component comes next. See Phase 24 in the
> [roadmap](https://github.com/dradwul/Stil/blob/main/ROADMAP.md).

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
