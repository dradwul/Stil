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

// Points are compared as text on a fine grid (about a meter), so shared borders match.
const GRID = 1e5;
const pointKey = (x, y) => `${Math.round(x * GRID)},${Math.round(y * GRID)}`;
const coordinates = new Map();
const pointOf = key => {
    let point = coordinates.get(key);
    if (!point) coordinates.set(key, point = key.split(',').map(n => n / GRID));
    return point;
};

// In square degrees at the equator's scale, so a shape far north does not count as larger than it is.
const triangle = (a, b, c) =>
    Math.abs((b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])) / 2 * Math.cos(b[1] * Math.PI / 180);

// Negative for a ring that runs clockwise.
function signedArea(points) {
    let sum = 0;
    for (let i = 0; i < points.length; i++) {
        const a = points[i], b = points[(i + 1) % points.length];
        sum += a[0] * b[1] - b[0] * a[1];
    }
    return sum / 2;
}

function contains(ring, [x, y]) {
    let inside = false;
    for (let i = 0, j = ring.length - 1; i < ring.length; j = i++) {
        const [xi, yi] = ring[i], [xj, yj] = ring[j];
        if ((yi > y) !== (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
    }
    return inside;
}

function features([file, checksum]) {
    // Git can write the file with Windows line endings, which the checksum does not count.
    const text = readFileSync(`${source}/${file}`, 'utf8').replaceAll('\r\n', '\n');
    const bytes = Buffer.from(text);
    const actual = createHash('sha1').update(`blob ${bytes.length}\0`).update(bytes).digest('hex');
    if (actual !== checksum) throw new Error(`${file} is not the expected file (checksum ${actual}).`);
    return JSON.parse(text).features;
}

function read(shapes, keyOf) {
    // key -> rings, each a list of point keys without the repeated last point.
    const regions = new Map();
    for (const { properties, geometry } of shapes) {
        for (const polygon of parts(properties, geometry)) {
            const key = keyOf(properties, polygon);
            if (!key) continue;
            if (!regions.has(key)) regions.set(key, []);
            for (const ring of polygon) {
                const points = [];
                for (const [x, y] of ring) {
                    const point = pointKey(x, y);
                    if (point !== points.at(-1)) points.push(point);
                }
                if (points[0] === points.at(-1)) points.pop();
                if (points.length > 2) regions.get(key).push(points);
            }
        }
    }
    for (const [key, rings] of regions) regions.set(key, join(rings));
    return new Map([...regions].sort(([a], [b]) => (a < b ? -1 : 1)));
}

// Joins shapes that touch: a line that two of them share, once in each direction, is inside the
// region and goes. What is left are the region's own borders.
function join(rings) {
    const lines = new Map();
    for (const ring of rings) {
        ring.forEach((from, i) => {
            const to = ring[(i + 1) % ring.length];
            if (lines.get(to)?.delete(from)) return;
            if (!lines.has(from)) lines.set(from, new Set());
            lines.get(from).add(to);
        });
    }
    const joined = [];
    for (const start of lines.keys()) {
        while (lines.get(start).size > 0) {
            const ring = [];
            const at = new Map();
            let point = start;
            do {
                // A point the ring has been at before closes a ring of its own.
                if (at.has(point)) {
                    const loop = ring.splice(at.get(point));
                    loop.forEach(p => at.delete(p));
                    if (loop.length > 2) joined.push(loop);
                }
                at.set(point, ring.length);
                ring.push(point);
                const next = lines.get(point).values().next().value;
                lines.get(point).delete(next);
                point = next;
            } while (point !== start);
            if (ring.length > 2) joined.push(ring);
        }
    }
    return joined;
}

// ---- Shared borders ----

// Cuts the rings where borders meet, into arcs that each exist once. A ring becomes a list of arc
// numbers; as in TopoJSON, ~n is arc n in the other direction.
function topology(regions) {
    const neighbors = new Map();
    const junctions = new Set();
    for (const rings of regions.values()) {
        for (const ring of rings) {
            ring.forEach((point, i) => {
                const a = ring.at(i - 1), b = ring[(i + 1) % ring.length];
                const pair = a < b ? `${a};${b}` : `${b};${a}`;
                if (!neighbors.has(point)) neighbors.set(point, pair);
                else if (neighbors.get(point) !== pair) junctions.add(point);
            });
        }
    }

    const arcs = [];
    const numbers = new Map();
    const numberOf = arc => {
        const forward = arc.join(' ');
        if (numbers.has(forward)) return numbers.get(forward);
        const backward = arc.toReversed().join(' ');
        if (numbers.has(backward)) return ~numbers.get(backward);
        numbers.set(forward, arcs.length);
        return arcs.push(arc) - 1;
    };

    const shapes = new Map();
    for (const [key, rings] of regions) {
        shapes.set(key, rings.map(ring => {
            let start = ring.findIndex(p => junctions.has(p));
            // A ring without junctions (an island, or a country inside another) starts at the same point on both sides.
            if (start < 0) start = ring.indexOf(ring.reduce((a, b) => (a < b ? a : b)));
            const turned = [...ring.slice(start), ...ring.slice(0, start), ring[start]];
            const list = [];
            let arc = [turned[0]];
            for (const point of turned.slice(1)) {
                arc.push(point);
                if (junctions.has(point) || arc.length === turned.length) {
                    list.push(numberOf(arc));
                    arc = [point];
                }
            }
            return list;
        }));
    }
    return { arcs: arcs.map(arc => arc.map(pointOf)), shapes };
}

// ---- Simplifying ----

// Visvalingam's method: again and again, the point that makes the smallest triangle with its
// neighbors goes. Gives each point the size at which it goes; the ends never do.
function weights(points) {
    const n = points.length;
    const weight = new Array(n).fill(Infinity);
    const previous = points.map((_, i) => i - 1);
    const next = points.map((_, i) => i + 1);
    const heap = [];
    const size = points.map((_, i) => (i > 0 && i < n - 1 ? triangle(points[i - 1], points[i], points[i + 1]) : Infinity));
    const push = entry => {
        let i = heap.push(entry) - 1;
        while (i > 0) {
            const parent = (i - 1) >> 1;
            if (heap[parent][0] <= heap[i][0]) break;
            [heap[parent], heap[i]] = [heap[i], heap[parent]];
            i = parent;
        }
    };
    const pop = () => {
        const top = heap[0], last = heap.pop();
        if (heap.length > 0) {
            heap[0] = last;
            for (let i = 0; ;) {
                let child = 2 * i + 1;
                if (child >= heap.length) break;
                if (child + 1 < heap.length && heap[child + 1][0] < heap[child][0]) child++;
                if (heap[i][0] <= heap[child][0]) break;
                [heap[child], heap[i]] = [heap[i], heap[child]];
                i = child;
            }
        }
        return top;
    };
    for (let i = 1; i < n - 1; i++) push([size[i], i]);
    let largest = 0;
    while (heap.length > 0) {
        const [value, i] = pop();
        if (weight[i] !== Infinity || value !== size[i]) continue;
        weight[i] = largest = Math.max(largest, value);
        const a = previous[i], b = next[i];
        next[a] = b;
        previous[b] = a;
        for (const j of [a, b]) {
            if (j === 0 || j === n - 1) continue;
            size[j] = triangle(points[previous[j]], points[j], points[next[j]]);
            push([size[j], j]);
        }
    }
    return weight;
}

function simplify({ arcs, shapes }, { pixel, step }) {
    const limit = arcs.map(() => pixel * pixel / 2);
    const weight = arcs.map(weights);
    const cache = [];
    // An arc on the file's grid: whole numbers, without repeated points.
    const drawn = number => cache[number] ??= arcs[number]
        .filter((_, i) => weight[number][i] >= limit[number])
        .map(p => p.map(v => Math.round(v / step)))
        .filter((p, i, all) => i === 0 || i === all.length - 1 || p[0] !== all[i - 1][0] || p[1] !== all[i - 1][1]);
    const full = ring => ring.flatMap(n => (n < 0 ? arcs[~n].toReversed() : arcs[n]).slice(1));
    const simple = ring => ring.flatMap(n => (n < 0 ? drawn(~n).toReversed() : drawn(n)).slice(1));

    const kept = new Map();
    for (const [key, rings] of shapes) {
        const sizes = rings.map(ring => {
            const points = full(ring);
            return signedArea(points) * Math.cos(points[0][1] * Math.PI / 180);
        });
        const largest = Math.max(...sizes.map(Math.abs));
        // The largest part of a region stays, however small it is. Other islands and holes need a pixel's size.
        const rest = rings.filter((_, i) => Math.abs(sizes[i]) === largest || Math.abs(sizes[i]) >= pixel * pixel);
        for (const ring of rest) {
            // A ring that shrinks to a line, or turns over, gets points back.
            const direction = Math.sign(sizes[rings.indexOf(ring)]);
            while (Math.sign(signedArea(simple(ring))) !== direction) {
                const numbers = ring.map(n => (n < 0 ? ~n : n));
                if (numbers.every(n => limit[n] === 0)) throw new Error(`${key} is too small for the grid.`);
                for (const n of numbers) {
                    limit[n] = limit[n] < 1e-12 ? 0 : limit[n] / 2;
                    cache[n] = undefined;
                }
            }
        }
        kept.set(key, rest);
    }

    // Only the arcs that are still used, renumbered.
    const numbers = new Map();
    const used = [];
    const renumber = n => {
        const arc = n < 0 ? ~n : n;
        if (!numbers.has(arc)) numbers.set(arc, used.push(drawn(arc)) - 1);
        return n < 0 ? ~numbers.get(arc) : numbers.get(arc);
    };
    const result = new Map();
    for (const [key, rings] of kept) result.set(key, polygons(rings, simple).map(p => p.map(ring => ring.map(renumber))));
    return { arcs: used, shapes: result };
}

// Natural Earth's outer rings run clockwise and its holes the other way.
function polygons(rings, simple) {
    const all = rings.map(ring => ({ ring, points: simple(ring) })).map(r => ({ ...r, area: signedArea(r.points) }));
    const outer = all.filter(r => r.area < 0).sort((a, b) => b.area - a.area).map(r => ({ ...r, holes: [] }));
    for (const hole of all.filter(r => r.area > 0)) {
        // Compares all the hole's points, since some can lie on the outer ring.
        const inside = o => hole.points.filter(p => contains(o.points, p)).length;
        const home = outer.find(o => inside(o) > hole.points.length / 2) ?? outer.toSorted((a, b) => inside(b) - inside(a))[0];
        home.holes.push(hole.ring);
    }
    return outer.reverse().map(o => [o.ring, ...o.holes]);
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

// How many of the lines cross each other. Simplifying can cause it; a few very small ones do not show.
function crossings({ arcs }) {
    const lines = arcs.flatMap((arc, n) => arc.slice(1).map((b, i) => ({ a: arc[i], b, n, i })))
        .map(l => ({ ...l, left: Math.min(l.a[0], l.b[0]), right: Math.max(l.a[0], l.b[0]) }))
        .sort((p, q) => p.left - q.left);
    const side = (p, q, r) => Math.sign((q[0] - p[0]) * (r[1] - p[1]) - (r[0] - p[0]) * (q[1] - p[1]));
    let count = 0;
    for (let i = 0; i < lines.length; i++) {
        const p = lines[i];
        for (let j = i + 1; j < lines.length && lines[j].left <= p.right; j++) {
            const q = lines[j];
            if (side(p.a, p.b, q.a) * side(p.a, p.b, q.b) < 0 && side(q.a, q.b, p.a) * side(q.a, q.b, p.b) < 0) count++;
        }
    }
    return count;
}

const countries = features(sources.countries);
const topologies = {
    countries: topology(read(countries, countryKey)),
    regions: topology(read([...features(sources.regions), ...countries.filter(f => f.properties.ADM0_A3 === 'ALD')], regionKey)),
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
