// Makes the map files of Stil.Maps (src/Stil.Maps/Data/*.json) from Natural Earth's shapes.
// Usage: node tools/make-maps.mjs [folder with the GeoJSON files] [--preview]
//
// The source files are large, so they are not in the repository: src/Stil.Maps/Data/README.md
// says which they are and how to get them. The script needs no package. What it does:
//   1. reads the shapes and gives each region its key, with the corrections listed below;
//   2. joins the shapes that belong to one region;
//   3. finds the borders that regions share, so both sides stay the same line;
//   4. simplifies each line (Visvalingam's method) as far as each file's scale allows;
//   5. writes TopoJSON: longitude and latitude as whole numbers. C# projects them.
// --preview also writes artifacts/map-preview.html, to look at the result.
import { createHash } from 'node:crypto';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { crossings, read, simplify, topology } from './simplify-map.mjs';

const root = fileURLToPath(new URL('..', import.meta.url));
const args = process.argv.slice(2);
const source = args.find(a => !a.startsWith('--')) ?? `${root}artifacts/map-source/geojson`;
const output = `${root}src/Stil.Maps/Data/`;

// Natural Earth 5.1.2, with git's checksum of each file.
const sources = {
    countries: ['ne_50m_admin_0_countries.geojson', '9d99f26dc470fcdbd08b062c813005acbdf73ccb'],
    regions: ['ne_10m_admin_1_states_provinces.geojson', '4a8438f98ac7dfec7dc1739b1eaf91398ad33f22'],
};

// pixel: the degrees of latitude that one pixel covers where the file is meant to be used.
// Details smaller than that go. step: the grid the points are written on, in degrees.
const files = [
    { name: 'world', from: 'countries', pixel: 0.3, step: 0.01 },
    { name: 'countries', from: 'countries', pixel: 0.08, step: 0.005 },
    { name: 'nordics', from: 'regions', pixel: 0.025, step: 0.001 },
    { name: 'nordics-detailed', from: 'regions', pixel: 0.008, step: 0.001 },
];

// ---- The regions and their keys ----

// Areas without an ISO 3166-1 code belong to a country as in Natural Earth's Swedish point of view.
const countryKeys = { SOL: 'SO', CYN: 'CY', KAS: 'IN', ATC: 'AU' };

// The border between Morocco and Western Sahara follows a parallel (27°40′ N). Morocco's shape has
// points on it at both ends.
const WESTERN_SAHARA = 27.6566;

// The polygons of a shape, with Morocco's cut at that border.
function parts(properties, geometry) {
    const polygons = geometry.type === 'Polygon' ? [geometry.coordinates] : geometry.coordinates;
    if (properties.ADM0_A3 !== 'MAR') return polygons;
    const ring = polygons[0][0];
    const first = ring.findIndex(p => p[1] < WESTERN_SAHARA);
    const last = ring.findLastIndex(p => p[1] < WESTERN_SAHARA);
    const south = ring.slice(first, last + 1);
    if (polygons.length !== 1 || south.some(p => p[1] >= WESTERN_SAHARA)) throw new Error('Morocco has another shape than expected.');
    return [[[...ring.slice(0, first + 1), ...ring.slice(last)]], [[...south, south[0]]]];
}

function countryKey(properties, polygon) {
    const code = properties.ADM0_A3;
    const [x, y] = polygon[0][0];
    // Natural Earth draws Crimea with Russia. By the internationally recognized border it is Ukraine's.
    if (code === 'RUS' && x > 32 && x < 37 && y > 44 && y < 46.5) return 'UA';
    // Morocco's shape there holds most of Western Sahara, which parts() cuts off.
    if (code === 'MAR' && polygon[0].every(p => p[1] < WESTERN_SAHARA)) return 'EH';
    // Christmas Island and the Cocos Islands are one shape there, but have a code each.
    if (code === 'IOA') return x > 100 ? 'CX' : 'CC';
    const key = countryKeys[code] ?? properties.ISO_A2_EH;
    if (!/^[A-Z]{2}$/.test(key)) throw new Error(`No key for ${properties.NAME}`);
    return key;
}

// Natural Earth has Norway's counties from before 2020. The 15 of 2024 are those counties, some of
// them joined. The keys are the counties' official numbers, which ISO 3166-2 follows.
const norway = {
    'NO-01': 'NO-31', 'NO-02': 'NO-32', 'NO-03': 'NO-03', 'NO-04': 'NO-34', 'NO-05': 'NO-34', 'NO-06': 'NO-33',
    'NO-07': 'NO-39', 'NO-08': 'NO-40', 'NO-09': 'NO-42', 'NO-10': 'NO-42', 'NO-11': 'NO-11', 'NO-12': 'NO-46',
    'NO-14': 'NO-46', 'NO-15': 'NO-15', 'NO-16': 'NO-50', 'NO-17': 'NO-50', 'NO-18': 'NO-18', 'NO-19': 'NO-55',
    'NO-20': 'NO-56',
};

function regionKey(properties, polygon) {
    // Åland is a region of Finland. It comes from the countries, since the regions' file lacks its north.
    if (properties.ADM0_A3 === 'ALD') return 'FI-01';
    const code = properties.iso_3166_2;
    switch (properties.adm0_a3) {
        case 'SWE': case 'FIN': return code;
        // Without Svalbard and Bouvet Island, and without Jan Mayen, which is in Nordland's shape.
        case 'NOR': return polygon[0][0][0] < 0 ? null : norway[code] ?? null;
        // Hovedstaden and Sjælland are one region from 2027. ISO has no code for it yet, so this is our own.
        case 'DNK': return code === 'DK-84' || code === 'DK-85' ? 'DK-OST' : code;
        // Reykjavík is part of the capital region.
        case 'ISL': return code === 'IS-0' ? 'IS-1' : code;
        case 'FRO': return 'FO';
        default: return null;
    }
}

// ---- Shapes ----

function features([file, checksum]) {
    // Git can write the file with Windows line endings, which the checksum does not count.
    const text = readFileSync(`${source}/${file}`, 'utf8').replaceAll('\r\n', '\n');
    const bytes = Buffer.from(text);
    const actual = createHash('sha1').update(`blob ${bytes.length}\0`).update(bytes).digest('hex');
    if (actual !== checksum) throw new Error(`${file} is not the expected file (checksum ${actual}).`);
    return JSON.parse(text).features;
}

// ---- Writing ----

function toTopoJson({ arcs, shapes }, { name, step }) {
    const deltas = arc => arc.map((p, i) => (i === 0 ? p : [p[0] - arc[i - 1][0], p[1] - arc[i - 1][1]]));
    return JSON.stringify({
        type: 'Topology',
        transform: { scale: [step, step], translate: [0, 0] },
        objects: {
            [name]: {
                type: 'GeometryCollection',
                geometries: [...shapes].map(([id, arcs]) => ({ type: 'MultiPolygon', id, arcs })),
            },
        },
        arcs: arcs.map(deltas),
    }) + '\n';
}

const countries = features(sources.countries);
const topologies = {
    countries: topology(read(countries, countryKey, parts)),
    regions: topology(read([...features(sources.regions), ...countries.filter(f => f.properties.ADM0_A3 === 'ALD')], regionKey, parts)),
};
mkdirSync(output, { recursive: true });
const previews = [];
for (const file of files) {
    const result = simplify(topologies[file.from], file);
    const json = toTopoJson(result, file);
    writeFileSync(`${output}${file.name}.json`, json);
    const points = result.arcs.reduce((sum, arc) => sum + arc.length, 0);
    console.log(`${file.name}: ${result.shapes.size} regions, ${result.arcs.length} arcs, ${points} points, ${(json.length / 1024).toFixed(0)} KiB, ${crossings(result)} crossing lines`);
    previews.push({ ...file, ...result });
}

if (args.includes('--preview')) {
    const draw = ({ name, step, arcs, shapes }, [west, south, east, north], width) => {
        const squeeze = Math.cos((south + north) / 2 * Math.PI / 180);
        const scale = width / ((east - west) * squeeze);
        const place = p => `${((p[0] * step - west) * squeeze * scale).toFixed(1)},${((north - p[1] * step) * scale).toFixed(1)}`;
        const paths = [...shapes].map(([key, list], i) => {
            const d = list.flat().map(ring => 'M' + ring.flatMap(n => (n < 0 ? arcs[~n].toReversed() : arcs[n]).slice(1)).map(place).join('L') + 'Z').join('');
            return `<path d="${d}" fill="hsl(${(i * 67) % 360} 45% 72%)"><title>${key}</title></path>`;
        });
        return `<h2>${name}</h2><svg width="${width}" height="${((north - south) * scale).toFixed(0)}" stroke="#fff" stroke-width=".7" fill-rule="evenodd">${paths.join('')}</svg>`;
    };
    const [world, countries, nordics, detailed] = previews;
    writeFileSync(`${root}artifacts/map-preview.html`, `<!doctype html><meta charset="utf-8"><title>Map preview</title><body style="background:#eef;font-family:sans-serif">${[
        draw(world, [-180, -60, 180, 84], 1100), draw(countries, [-25, 34, 45, 72], 900),
        draw(nordics, [-25, 54, 32, 71.5], 1000), draw(detailed, [7.5, 54.5, 15.5, 58], 900)].join('')}`);
    console.log('artifacts/map-preview.html');
}
