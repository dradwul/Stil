// The script of StilDrawingPad: a module of its own, loaded only by the components that draw.
//
// Blazor draws the finished shapes as SVG. This script draws the stroke under the pen, in a group
// that Blazor leaves alone, and sends it to .NET when the pen lifts. The eraser hides the shapes
// it touches and sends their ids. Coordinates are the drawing's own (the viewBox).

const svgNamespace = 'http://www.w3.org/2000/svg';
const pads = new WeakSet();
const round = n => Math.round(n * 10) / 10;

// Points closer than this to the one before say nothing new, and make the drawing large.
const spacing = 1.5;
// Blazor Server takes messages of at most 32 kB, so a long stroke goes in parts.
const partLength = 1500;

export function initDrawing(host, dotnet) {
    const svg = host?.querySelector('.stil-drawing-svg');
    if (!svg || pads.has(svg)) return;
    pads.add(svg);
    const live = svg.querySelector('.stil-drawing-live');
    let current = null;
    let penAt = -Infinity;
    // One stroke after the other, also when the connection is slow.
    let sending = Promise.resolve();
    const send = action => { sending = sending.then(action).catch(() => { /* the page or the circuit is gone */ }); };

    const pointOf = event => {
        const box = svg.getBoundingClientRect();
        const { width, height } = svg.viewBox.baseVal;
        // Only a pen reports how hard it presses; fingers and mice give a constant.
        const pressure = event.pointerType === 'pen' ? event.pressure : 0.5;
        return [round((event.clientX - box.left) * width / box.width), round((event.clientY - box.top) * height / box.height), Math.round(pressure * 100) / 100];
    };

    svg.addEventListener('pointerdown', event => {
        if (event.pointerType === 'pen') penAt = event.timeStamp;
        if (current || svg.dataset.stilDisabled !== undefined || (event.pointerType === 'mouse' && event.button !== 0)) return;
        // A hand that rests on the screen next to the pen is not drawing.
        if (event.pointerType === 'touch' && event.timeStamp - penAt < 1000) return;
        event.preventDefault();
        svg.setPointerCapture(event.pointerId);
        // For Ctrl+Z, without a ring around everything.
        host.focus({ preventScroll: true });
        const { stilColor: color, stilStroke: stroke, stilSize: size } = svg.dataset;
        // The other end of some pens is an eraser.
        const tool = event.buttons & 32 ? 'eraser' : svg.dataset.stilTool;
        current = { id: event.pointerId, tool, color, stroke, size: Number(size), points: [], erased: new Set(), at: [event.clientX, event.clientY] };
        if (tool === 'eraser') {
            erase(svg, current, event);
            return;
        }
        current.points.push(...pointOf(event));
        current.group = document.createElementNS(svgNamespace, 'g');
        live.append(current.group);
        draw(current);
    });

    svg.addEventListener('pointermove', event => {
        if (event.pointerType === 'pen') penAt = event.timeStamp;
        if (current?.id !== event.pointerId) return;
        const coalesced = event.getCoalescedEvents?.() ?? [];
        for (const e of coalesced.length ? coalesced : [event]) {
            if (current.tool === 'eraser') {
                erase(svg, current, e);
                continue;
            }
            const next = pointOf(e);
            current.end = next;
            const [x, y] = current.points.slice(-3);
            if (Math.hypot(next[0] - x, next[1] - y) >= spacing) current.points.push(...next);
        }
        if (current.group) draw(current);
    });

    const finish = event => {
        if (current?.id !== event.pointerId) return;
        const { tool, color, size, points, group, end, erased } = current;
        current = null;
        if (tool === 'eraser') {
            if (erased.size) send(() => dotnet.invokeMethodAsync('OnErase', [...erased]));
            return;
        }
        if (end && isNew(end, points)) points.push(...end);
        send(async () => {
            try {
                for (let i = 0; i < points.length; i += partLength) {
                    await dotnet.invokeMethodAsync('OnStroke', tool, color, size, points.slice(i, i + partLength), i + partLength >= points.length);
                }
            } finally {
                // Blazor has drawn the stroke by now.
                group.remove();
            }
        });
    };
    svg.addEventListener('pointerup', finish);
    svg.addEventListener('pointercancel', finish);

    host.addEventListener('keydown', event => {
        if (!(event.ctrlKey || event.metaKey) || event.altKey) return;
        const key = event.key.toLowerCase();
        const method = key === 'z' ? (event.shiftKey ? 'OnRedo' : 'OnUndo') : key === 'y' ? 'OnRedo' : null;
        if (!method) return;
        event.preventDefault();
        send(() => dotnet.invokeMethodAsync(method));
    });
}

const isNew = ([x, y], points) => x !== points.at(-3) || y !== points.at(-2);

function draw({ group, points, tool, stroke, size, end }) {
    const all = end && isNew(end, points) ? [...points, ...end] : points;
    group.replaceChildren(...lines(all, size, tool === 'highlighter').map(([d, width]) => {
        const path = document.createElementNS(svgNamespace, 'path');
        const attributes = { d, fill: 'none', stroke, 'stroke-width': width, 'stroke-linecap': 'round', 'stroke-linejoin': 'round' };
        if (tool === 'highlighter') attributes['stroke-opacity'] = 0.4;
        for (const [name, value] of Object.entries(attributes)) path.setAttribute(name, value);
        return path;
    }));
}

// The same as StilDrawingStroke.Lines in C#: paths of one width each, that curve through the
// middle between the points.
export function lines(numbers, size, highlighter) {
    const points = [];
    for (let i = 0; i < numbers.length; i += 3) points.push(numbers.slice(i, i + 3));
    const step = Math.max(size / 8, 0.25);
    const widthAt = ([, , pressure]) => highlighter ? size * 4 : Math.max(step, Math.floor(size * (0.4 + 1.2 * pressure) / step + 0.5) * step);
    const middle = (a, b) => [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2];
    const at = ([x, y]) => `${Math.round(x * 100) / 100} ${Math.round(y * 100) / 100}`;
    let path = 'M' + at(points[0]);
    let width = widthAt(points[0]);
    if (points.length === 1) return [[path + 'h0.01', width]];
    const result = [];
    for (let i = 1; i < points.length - 1; i++) {
        const next = widthAt(points[i]);
        if (next !== width) {
            const start = middle(points[i - 1], points[i]);
            if (i === 1) path += 'L' + at(start);
            result.push([path, width]);
            path = 'M' + at(start);
            width = next;
        }
        path += `Q${at(points[i])} ${at(middle(points[i], points[i + 1]))}`;
    }
    result.push([path + 'L' + at(points.at(-1)), width]);
    return result;
}

// Hides the shapes that the eraser touches on its way from the last point to this one. Lines can
// be thinner than a pixel, so it looks every half pixel of the way, and around its edge at the end.
function erase(svg, state, event) {
    const box = svg.getBoundingClientRect();
    const radius = Math.max(4, state.size * 1.5 * box.width / svg.viewBox.baseVal.width);
    const { clientX: toX, clientY: toY } = event;
    const [fromX, fromY] = state.at;
    const touch = (x, y) => {
        for (const element of document.elementsFromPoint(x, y)) {
            const shape = element.closest('[data-stil-shape]');
            if (!shape || !svg.contains(shape)) continue;
            shape.setAttribute('data-stil-erased', '');
            state.erased.add(shape.dataset.stilShape);
        }
    };
    const steps = Math.max(1, Math.ceil(2 * Math.hypot(toX - fromX, toY - fromY)));
    for (let i = 1; i <= steps; i++) touch(fromX + (toX - fromX) * i / steps, fromY + (toY - fromY) * i / steps);
    for (const r of [radius / 2, radius]) {
        for (let angle = 0; angle < 2 * Math.PI; angle += 0.7 / r) touch(toX + r * Math.cos(angle), toY + r * Math.sin(angle));
    }
    state.at = [toX, toY];
}

// The drawing as a file: an SVG with the theme's colors, as they are in light mode, written as
// plain colors, or an image of it (scale times its size). Returns a Blob, which .NET reads as a
// stream, so it can be larger than a message.
export async function exportDrawing(host, markup, type, scale, quality) {
    const root = new DOMParser().parseFromString(markup, 'image/svg+xml').documentElement;
    const { width, height } = root.viewBox.baseVal;
    root.setAttribute('width', width);
    root.setAttribute('height', height);
    const probe = document.createElement('span');
    probe.style.colorScheme = 'light';
    host.append(probe);
    for (const name of ['fill', 'stroke']) {
        for (const element of root.querySelectorAll(`[${name}]:not([${name}="none"])`)) {
            probe.style.color = '';
            probe.style.color = element.getAttribute(name);
            element.setAttribute(name, plainColor(getComputedStyle(probe).color));
        }
    }
    probe.remove();
    const svg = new Blob([new XMLSerializer().serializeToString(root)], { type: 'image/svg+xml' });
    if (type === svg.type) return svg;

    const url = URL.createObjectURL(svg);
    try {
        const image = new Image();
        image.src = url;
        await image.decode();
        const canvas = document.createElement('canvas');
        canvas.width = Math.round(width * scale);
        canvas.height = Math.round(height * scale);
        canvas.getContext('2d').drawImage(image, 0, 0, canvas.width, canvas.height);
        return await new Promise((resolve, reject) => canvas.toBlob(blob => blob ? resolve(blob) : reject(new Error('The drawing is too large for an image.')), type, quality));
    } finally {
        URL.revokeObjectURL(url);
    }
}

// rgb() and color(srgb …) as #rrggbb, which every program knows. Other colors stay as they are.
function plainColor(color) {
    const parts = color.match(/^(rgba?|color\(srgb)[\s(]+([^)]+)\)$/);
    if (!parts) return color;
    const [r, g, b, alpha = 1] = parts[2].split(/[\s,/]+/).map(Number);
    const scale = parts[1].startsWith('rgb') ? 1 : 255;
    const hex = n => Math.round(Math.min(255, Math.max(0, n))).toString(16).padStart(2, '0');
    return '#' + [r, g, b].map(n => hex(n * scale)).join('') + (alpha < 1 ? hex(alpha * 255) : '');
}
