# The map data

The `.json` files are made by [`tools/make-maps.mjs`](../../../tools/make-maps.mjs).
Do not edit them by hand. `names.txt` is written by hand.

## Source and license

The shapes come from [Natural Earth](https://www.naturalearthdata.com/) 5.1.2,
from its [repository on GitHub](https://github.com/nvkelso/natural-earth-vector/tree/v5.1.2).
Natural Earth is in the **public domain**: it may be used, changed and shared
for any purpose, without permission or credit
([terms of use](https://www.naturalearthdata.com/about/terms-of-use/)).

| Source file | Used for | Size |
| --- | --- | --- |
| `geojson/ne_50m_admin_0_countries.geojson` | `world.json`, `countries.json`, and Åland | 3.1 MB |
| `geojson/ne_10m_admin_1_states_provinces.geojson` | `nordics.json`, `nordics-detailed.json` | 40.7 MB |

The source files are too large for this repository. Put them in
`artifacts/map-source/geojson` (which git ignores) and run
`node tools/make-maps.mjs`. The script checks that they are the right files.
With `--preview` it also writes `artifacts/map-preview.html`.

## The files

The files are [TopoJSON](https://github.com/topojson/topojson-specification):
a border that two regions share is stored once.

| File | Regions | Made for |
| --- | --- | --- |
| `world.json` | the world's countries | a map of the world |
| `countries.json` | the same, with more detail | a continent or a country |
| `nordics.json` | regions of the Nordic countries | the Nordic countries together |
| `nordics-detailed.json` | the same, with more detail | one Nordic country |

## What differs from the source

- **Norway**: the source has the 19 counties from before 2020. They are joined
  to the 15 of 2024. Municipalities that changed county are where they were.
  The keys are the counties' official numbers. Svalbard, Jan Mayen and Bouvet
  Island are not among the regions.
- **Denmark**: Hovedstaden and Sjælland are one region, Region Østdanmark, as
  from 2027. ISO 3166-2 has no code for it yet, so its key is `DK-OST`.
- **Iceland**: Reykjavík is part of the capital region.
- **Finland**: Åland is the region `FI-01`. The regions' file lacks its northern
  municipalities, so its shape comes from the countries, with less detail.
- **Crimea** is part of Ukraine, by the internationally recognized border. The
  source draws it with Russia.
- **Western Sahara** is whole, north to its border with Morocco at 27°40′ N. The
  source draws the part that Morocco controls with Morocco.
- **Areas without an ISO 3166-1 code** follow the source's Swedish point of
  view: Somaliland is drawn with Somalia, Northern Cyprus with Cyprus, and the
  Siachen Glacier with India. Kosovo has the key `XK`, which is in common use.
- **Christmas Island and the Cocos Islands**, one area in the source, have
  their own keys.

Other disputed borders are as Natural Earth draws them, which is by who
controls the area.
