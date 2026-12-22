// Makes a GeoJSON file small enough for a page, for StilMapArea.FromGeoJson in Stil.Maps.
// Usage: node simplify-map.mjs <input.geojson> <output.json> [options]
//
//   --key <property>     the property with a region's key (default: the feature's id, then "id")
//   --name <property>    the property with its name (default: "name")
//   --size <pixels>      the longest side of the map where it is shown; smaller details go (default: 1000)
//   --groups <file>      joins regions to new ones: { "north": ["SE-BD", "SE-AC"], "south": [ … ] }, or
//                        with names: { "north": { "name": "North", "keys": [ … ] } }. Others are left out.
//   --plan               the coordinates are a flat plan, not longitude and latitude
//
// The script is one file and needs only Node 22, no package. Regions with the same key are joined.
// Borders that two regions share are found first and simplified once, so no gaps open between them.
// tools/make-maps.mjs uses the same code for the maps in Stil.Maps.
import { readFileSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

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

// How wide a degree is at a latitude, so a shape far north does not count as larger than it is.
const onEarth = latitude => Math.cos(latitude * Math.PI / 180);
const onPlan = () => 1;

const triangle = (a, b, c, squeeze) =>
    Math.abs((b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])) / 2 * squeeze(b[1]);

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

const polygonsOf = (_, geometry) => geometry.type === 'Polygon' ? [geometry.coordinates] : geometry.coordinates;

/** The rings of each region, by its key. Shapes without a key are left out. */
export function read(shapes, keyOf, parts = polygonsOf) {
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
export function topology(regions) {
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
function weights(points, squeeze) {
    const n = points.length;
    const weight = new Array(n).fill(Infinity);
    const previous = points.map((_, i) => i - 1);
    const next = points.map((_, i) => i + 1);
    const heap = [];
    const size = points.map((_, i) => (i > 0 && i < n - 1 ? triangle(points[i - 1], points[i], points[i + 1], squeeze) : Infinity));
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
            size[j] = triangle(points[previous[j]], points[j], points[next[j]], squeeze);
            push([size[j], j]);
        }
    }
    return weight;
}

/** Takes away details smaller than a pixel, and puts the points on a grid. */
export function simplify({ arcs, shapes }, { pixel, step, squeeze = onEarth }) {
    const limit = arcs.map(() => pixel * pixel / 2);
    const weight = arcs.map(arc => weights(arc, squeeze));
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
            return signedArea(points) * squeeze(points[0][1]);
        });
        const largest = Math.max(...sizes.map(Math.abs));
        // The largest part of a region stays, however small it is. Other islands and holes need a pixel's size.
        const rest = rings.filter((_, i) => Math.abs(sizes[i]) === largest || Math.abs(sizes[i]) >= pixel * pixel);
        for (const ring of rest) {
            // A ring that shrinks to a line, or turns over, gets points back.
            const direction = Math.sign(sizes[rings.indexOf(ring)]);
            while (Math.sign(signedArea(simple(ring))) !== direction) {
                const numbers = ring.map(n => (n < 0 ? ~n : n));
                if (numbers.every(n => limit[n] === 0)) throw new Error(`${key} is too small for the grid. Use a larger --size.`);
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

// The outer rings run clockwise, as Natural Earth's do, and the holes the other way.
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

// How many of the lines cross each other. Simplifying can cause it; a few very small ones do not show.
export function crossings({ arcs }) {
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

// ---- The command ----

function main(args) {
    const options = { size: '1000' };
    const paths = [];
    for (let i = 0; i < args.length; i++) {
        const name = args[i].startsWith('--') ? args[i].slice(2) : null;
        if (!name) paths.push(args[i]);
        else if (name === 'plan') options.plan = true;
        else if (['key', 'name', 'size', 'groups'].includes(name) && args[i + 1]) options[name] = args[++i];
        else throw new Error(`Unknown option, or one without a value: ${args[i]}`);
    }
    const size = Number(options.size);
    if (paths.length !== 2 || !(size > 0)) throw new Error('Usage: node simplify-map.mjs <input.geojson> <output.json> [--key property] [--name property] [--size pixels] [--groups file] [--plan]');
    const [input, output] = paths;
    if (resolve(input) === resolve(output)) throw new Error('Write to another file than the one you read.');

    const text = readFileSync(input, 'utf8').replace(/^\uFEFF/, '');
    const file = JSON.parse(text);
    if (file.type !== 'FeatureCollection') throw new Error(`${input} is not a GeoJSON FeatureCollection.`);

    // The new region of each key, when they are joined.
    const groups = options.groups && Object.entries(JSON.parse(readFileSync(options.groups, 'utf8')));
    const groupOf = groups && new Map(groups.flatMap(([group, value]) => (Array.isArray(value) ? value : value.keys).map(key => [`${key}`, group])));
    const names = new Map((groups ?? []).map(([group, value]) => [group, value.name ?? group]));

    const found = new Set();
    const shapes = [];
    file.features.forEach((feature, i) => {
        const polygons = feature.geometry?.type === 'Polygon' ? [feature.geometry.coordinates]
            : feature.geometry?.type === 'MultiPolygon' ? feature.geometry.coordinates : [];
        if (polygons.length === 0) return;
        const properties = feature.properties ?? {};
        const own = options.key ? properties[options.key] : feature.id ?? properties.id ?? i + 1;
        if (own === undefined || own === null || own === '') {
            if (groupOf) return;
            throw new Error(`Feature ${i + 1} has no property "${options.key}". It has: ${Object.keys(properties).slice(0, 20).join(', ')}`);
        }
        found.add(`${own}`);
        const key = groupOf ? groupOf.get(`${own}`) : `${own}`;
        if (!key) return;
        if (!names.has(key)) names.set(key, `${properties[options.name ?? 'name'] ?? key}`);
        // Files differ in which way their rings run.
        const coordinates = polygons.map(polygon => polygon.map((ring, n) =>
            (signedArea(ring) > 0) === (n === 0) ? ring.toReversed() : ring));
        shapes.push({ properties: { key }, geometry: { type: 'MultiPolygon', coordinates } });
    });
    const missing = [...(groupOf?.keys() ?? [])].filter(key => !found.has(key));
    if (missing.length > 0) throw new Error(`No region has the key ${missing.join(', ')}.`);
    if (shapes.length === 0) throw new Error(`${input} has no polygons.`);

    let [west, south, east, north] = [Infinity, Infinity, -Infinity, -Infinity];
    for (const [x, y] of shapes.flatMap(s => s.geometry.coordinates.flatMap(p => p[0]))) {
        [west, south, east, north] = [Math.min(west, x), Math.min(south, y), Math.max(east, x), Math.max(north, y)];
    }
    if (!options.plan && (west < -180.001 || east > 180.001 || south < -90.001 || north > 90.001)) {
        throw new Error('The coordinates are not longitude and latitude. Convert the file to WGS 84 (EPSG:4326), or use --plan.');
    }
    const squeeze = options.plan ? onPlan : onEarth;
    const pixel = Math.max((east - west) * squeeze((south + north) / 2), north - south) / size;
    const step = 10 ** Math.floor(Math.log10(pixel / 4));
    const result = simplify(topology(read(shapes, properties => properties.key)), { pixel, step, squeeze });

    // Longitude and latitude again, with no more decimals than the grid has.
    const decimals = Math.max(0, -Math.round(Math.log10(step)));
    const points = result.arcs.map(arc => arc.map(p => p.map(v => Number((v * step).toFixed(decimals)))));
    const ringOf = numbers => {
        const ring = numbers.flatMap(n => (n < 0 ? points[~n].toReversed() : points[n]).slice(1));
        // GeoJSON's outer rings run counterclockwise, and end where they start.
        return [...ring, ring[0]].toReversed();
    };
    const features = [...result.shapes].map(([id, polygons]) => ({
        type: 'Feature', id, properties: { name: names.get(id) },
        geometry: { type: 'MultiPolygon', coordinates: polygons.map(polygon => polygon.map(ringOf)) },
    }));
    const json = `{"type":"FeatureCollection","features":[\n${features.map(f => JSON.stringify(f)).join(',\n')}\n]}\n`;
    writeFileSync(output, json);
    console.log(`${features.length} regions, ${(text.length / 1024).toFixed(0)} KiB to ${(json.length / 1024).toFixed(0)} KiB, ${crossings(result)} crossing lines`);
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
    try {
        main(process.argv.slice(2));
    } catch (error) {
        console.error(error.message);
        process.exitCode = 1;
    }
}
