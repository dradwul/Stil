// The script of StilDrawingPad and StilImageAnnotator: a module of its own, loaded only by them.
//
// Blazor draws the finished shapes as SVG. This script draws the shape under the pointer, in a
// group that Blazor leaves alone, and sends it to .NET when the pointer lifts. The eraser hides the
// shapes it touches and sends their ids. Select sends the shape under the pointer, and how far it
// was dragged. Coordinates are the drawing's own (the viewBox).

const svgNamespace = 'http://www.w3.org/2000/svg';
const pads = new WeakSet();
const round = n => Math.round(n * 10) / 10;

// The tools that make a shape from where the pointer went down and up, and those from a click.
const outlined = ['arrow', 'rectangle', 'ellipse'];
const placed = ['text', 'marker'];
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
        const { stilColor: color, stilStroke: stroke, stilEdge: edge, stilSize: size } = svg.dataset;
        // The other end of some pens is an eraser.
        const tool = event.buttons & 32 ? 'eraser' : svg.dataset.stilTool;
        current = { id: event.pointerId, tool, color, stroke, edge, size: Number(size), points: [], erased: new Set(), at: [event.clientX, event.clientY] };
        if (tool === 'eraser') {
            erase(svg, current, event);
            return;
        }
        current.points.push(...pointOf(event));
        if (tool === 'select') {
            // A finger is less exact than a mouse.
            const shape = shapesAt(svg, event.clientX, event.clientY, event.pointerType === 'mouse' ? 5 : 12)[0];
            const id = shape?.dataset.stilShape ?? null;
            current.shape = shape;
            send(() => dotnet.invokeMethodAsync('OnSelect', id));
            return;
        }
        if (placed.includes(tool)) return;
        current.group = document.createElementNS(svgNamespace, 'g');
        live.append(current.group);
        draw(current);
    });

    svg.addEventListener('pointermove', event => {
        if (event.pointerType === 'pen') penAt = event.timeStamp;
        if (current?.id !== event.pointerId) return;
        if (current.shape) {
            const [x, y] = pointOf(event);
            current.end = [round(x - current.points[0]), round(y - current.points[1])];
            for (const element of [current.shape, svg.querySelector('.stil-drawing-selection')]) element.setAttribute('transform', `translate(${current.end})`);
            return;
        }
        // Points closer than this to the one before say nothing new, and make the drawing large.
        const spacing = 1.5 * Math.max(svg.viewBox.baseVal.width, svg.viewBox.baseVal.height) / 800;
        const coalesced = event.getCoalescedEvents?.() ?? [];
        for (const e of coalesced.length ? coalesced : [event]) {
            if (current.tool === 'eraser') {
                erase(svg, current, e);
                continue;
            }
            const next = pointOf(e);
            current.end = next;
            const [x, y] = current.points.slice(-3);
            if (Math.hypot(next[0] - x, next[1] - y) >= spacing && !outlined.includes(current.tool)) current.points.push(...next);
        }
        if (current.group) draw(current);
    });

    const finish = event => {
        if (current?.id !== event.pointerId) return;
        const { tool, color, size, points, group, end, erased, shape } = current;
        current = null;
        if (tool === 'eraser') {
            if (erased.size) send(() => dotnet.invokeMethodAsync('OnErase', [...erased]));
            return;
        }
        if (tool === 'select') {
            if (!shape || !end) return;
            const id = shape.dataset.stilShape;
            const moved = event.type === 'pointerup' && (Math.abs(end[0]) >= 1 || Math.abs(end[1]) >= 1);
            send(async () => {
                try {
                    if (moved) await dotnet.invokeMethodAsync('OnMove', id, ...end);
                } finally {
                    for (const element of [shape, svg.querySelector('.stil-drawing-selection')]) element.removeAttribute('transform');
                }
            });
            return;
        }
        // The browser took the pointer, to scroll or zoom: a shape that is half made is not wanted.
        const cancelled = event.type === 'pointercancel' && !points.slice(3).length;
        if (cancelled || (outlined.includes(tool) && !(end && Math.hypot(end[0] - points[0], end[1] - points[1]) >= size))) {
            group?.remove();
            return;
        }
        if (placed.includes(tool)) points.splice(0, 3, ...pointOf(event));
        if (end && isNew(end, points)) points.push(...end);
        send(async () => {
            try {
                for (let i = 0; i < points.length; i += partLength) {
                    await dotnet.invokeMethodAsync('OnDraw', tool, color, size, points.slice(i, i + partLength), i + partLength >= points.length);
                }
            } finally {
                // Blazor has drawn the stroke by now.
                group?.remove();
            }
        });
    };
    svg.addEventListener('pointerup', finish);
    svg.addEventListener('pointercancel', finish);

    host.addEventListener('keydown', event => {
        // The fields have their own undo and arrow keys.
        if (event.target.closest('input, textarea')) return;
        if (svg.querySelector('.stil-drawing-selection').firstChild && !event.ctrlKey && !event.metaKey && !event.altKey) {
            const call = {
                Delete: ['OnDelete'], Backspace: ['OnDelete'], Escape: ['OnSelect', null],
                ArrowLeft: ['OnNudge', -1, 0, event.shiftKey], ArrowRight: ['OnNudge', 1, 0, event.shiftKey],
                ArrowUp: ['OnNudge', 0, -1, event.shiftKey], ArrowDown: ['OnNudge', 0, 1, event.shiftKey],
            }[event.key];
            if (call) {
                event.preventDefault();
                send(() => dotnet.invokeMethodAsync(...call));
                return;
            }
        }
        if (!(event.ctrlKey || event.metaKey) || event.altKey) return;
        const key = event.key.toLowerCase();
        const method = key === 'z' ? (event.shiftKey ? 'OnRedo' : 'OnUndo') : key === 'y' ? 'OnRedo' : null;
        if (!method) return;
        event.preventDefault();
        send(() => dotnet.invokeMethodAsync(method));
    });
}

const isNew = ([x, y], points) => x !== points.at(-3) || y !== points.at(-2);

function draw({ group, points, tool, stroke, edge, size, end }) {
    const all = end && isNew(end, points) ? [...points, ...end] : points;
    const shape = outlined.includes(tool) ? outline(tool, all, size) : null;
    const paths = shape !== null ? [[shape, size * 2, edge], [shape, size]] : lines(all, size, tool === 'highlighter');
    group.replaceChildren(...paths.map(([d, width, color = stroke]) => {
        const path = element('path', { d, fill: 'none', stroke: color, 'stroke-width': width, 'stroke-linecap': 'round', 'stroke-linejoin': 'round' });
        if (tool === 'highlighter') path.setAttribute('stroke-opacity', 0.4);
        return path;
    }));
}

function element(name, attributes) {
    const result = document.createElementNS(svgNamespace, name);
    for (const [key, value] of Object.entries(attributes)) result.setAttribute(key, value);
    return result;
}

const at = (x, y) => `${Math.round(x * 100) / 100} ${Math.round(y * 100) / 100}`;

// The same as Draw of StilDrawingArrow, StilDrawingRectangle and StilDrawingEllipse in C#.
export function outline(tool, points, size) {
    const [x1, y1] = points;
    const [x2, y2] = points.slice(-3);
    const [x, y, width, height] = [Math.min(x1, x2), Math.min(y1, y2), Math.abs(x2 - x1), Math.abs(y2 - y1)];
    const n = value => Math.round(value * 100) / 100;
    if (tool === 'rectangle') return `M${at(x, y)}h${n(width)}v${n(height)}h${n(-width)}z`;
    if (tool === 'ellipse') {
        const radii = `a${at(width / 2, height / 2)} 0 1 0 `;
        return `M${at(x, y + height / 2)}${radii}${n(width)} 0${radii}${n(-width)} 0z`;
    }
    const length = Math.min(size * 5, Math.hypot(width, height));
    const angle = Math.atan2(y2 - y1, x2 - x1);
    const head = turn => at(x2 - length * Math.cos(angle + turn), y2 - length * Math.sin(angle + turn));
    return `M${at(x1, y1)}L${at(x2, y2)}M${head(0.5)}L${at(x2, y2)}L${head(-0.5)}`;
}

// The same as StilDrawingStroke.Lines in C#: paths of one width each, that curve through the
// middle between the points.
export function lines(numbers, size, highlighter) {
    const points = [];
    for (let i = 0; i < numbers.length; i += 3) points.push(numbers.slice(i, i + 3));
    const step = Math.max(size / 8, 0.25);
    const widthAt = ([, , pressure]) => highlighter ? size * 4 : Math.max(step, Math.floor(size * (0.4 + 1.2 * pressure) / step + 0.5) * step);
    const middle = (a, b) => [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2];
    let path = 'M' + at(...points[0]);
    let width = widthAt(points[0]);
    if (points.length === 1) return [[path + 'h0.01', width]];
    const result = [];
    for (let i = 1; i < points.length - 1; i++) {
        const next = widthAt(points[i]);
        if (next !== width) {
            const start = middle(points[i - 1], points[i]);
            if (i === 1) path += 'L' + at(...start);
            result.push([path, width]);
            path = 'M' + at(...start);
            width = next;
        }
        path += `Q${at(...points[i])} ${at(...middle(points[i], points[i + 1]))}`;
    }
    result.push([path + 'L' + at(...points.at(-1)), width]);
    return result;
}

// The shapes at a point, the topmost first. Lines can be thinner than a pixel, so with a radius it
// also looks around the point.
function shapesAt(svg, x, y, radius = 0) {
    const found = new Set();
    const touch = (x, y) => {
        for (const element of document.elementsFromPoint(x, y)) {
            const shape = element.closest('[data-stil-shape]');
            if (shape && svg.contains(shape)) found.add(shape);
        }
    };
    touch(x, y);
    for (const r of radius ? [radius / 2, radius] : []) {
        for (let angle = 0; angle < 2 * Math.PI; angle += 0.7 / r) touch(x + r * Math.cos(angle), y + r * Math.sin(angle));
    }
    return [...found];
}

// Hides the shapes that the eraser touches on its way from the last point to this one.
function erase(svg, state, event) {
    const box = svg.getBoundingClientRect();
    const radius = Math.max(4, state.size * 1.5 * box.width / svg.viewBox.baseVal.width);
    const { clientX: toX, clientY: toY } = event;
    const [fromX, fromY] = state.at;
    const hide = shapes => {
        for (const shape of shapes) {
            shape.setAttribute('data-stil-erased', '');
            state.erased.add(shape.dataset.stilShape);
        }
    };
    const steps = Math.ceil(2 * Math.hypot(toX - fromX, toY - fromY));
    for (let i = 1; i < steps; i++) hide(shapesAt(svg, fromX + (toX - fromX) * i / steps, fromY + (toY - fromY) * i / steps));
    hide(shapesAt(svg, toX, toY, radius));
    state.at = [toX, toY];
}

// Draws a frame around the chosen shape, or removes it.
export function markShape(host, id) {
    const svg = host.querySelector('.stil-drawing-svg');
    const frame = svg.querySelector('.stil-drawing-selection');
    frame.replaceChildren();
    const shape = id && svg.querySelector(`[data-stil-shape="${CSS.escape(id)}"]`);
    if (!shape) return;
    const { x, y, width, height } = shape.getBBox();
    const space = Math.max(svg.viewBox.baseVal.width, svg.viewBox.baseVal.height) / 80;
    frame.append(element('rect', { x: x - space, y: y - space, width: width + 2 * space, height: height + 2 * space }));
}

// The field for a text that was just placed, with the text chosen, so that typing replaces it.
export function focusText(host) {
    const field = host.querySelector('.stil-drawing-text');
    field?.focus();
    field?.select();
}

// The mark in the list that took the place of a deleted one. Not for the Delete key on the image.
export function focusItem(host, index) {
    if (document.activeElement === host) return;
    const items = host.querySelectorAll('.stil-drawing-list button');
    (items[Math.min(index, items.length - 1)] ?? host).focus({ preventScroll: true });
}

// Not image.decode(), which can wait for as long as the page is in the background.
const load = (source, readable) => new Promise((resolve, reject) => {
    const image = new Image();
    // Without this, a canvas with an image from another site cannot be read.
    if (readable) image.crossOrigin = 'anonymous';
    image.onload = () => resolve(image);
    image.onerror = () => reject(new Error('The image could not be read. An image from another site needs CORS.'));
    image.src = source;
});

const loadPicture = (host, readable) => load(host.querySelector('.stil-drawing-picture').getAttribute('href'), readable);

// The size of the image beneath, in pixels, or null when it cannot be shown.
export async function pictureSize(host) {
    try {
        const { naturalWidth, naturalHeight } = await loadPicture(host);
        return [naturalWidth, naturalHeight];
    } catch {
        return null;
    }
}

// A part of the image beneath, as a file. A photo stays a JPEG.
export async function cropPicture(host, x, y, width, height) {
    const image = await loadPicture(host, true);
    const canvas = Object.assign(document.createElement('canvas'), { width, height });
    canvas.getContext('2d').drawImage(image, -x, -y);
    return fileOf(canvas, /^data:image\/jpeg|\.jpe?g([?#]|$)/i.test(image.src) ? 'image/jpeg' : 'image/webp', 0.95);
}

const fileOf = (canvas, type, quality) => new Promise((resolve, reject) =>
    canvas.toBlob(blob => blob ? resolve(blob) : reject(new Error('The drawing is too large for an image.')), type, quality));

// The drawing as a file: an SVG with the theme's colors, as they are in light mode, written as
// plain colors, or an image of it (scale times its size), on the picture when there is one. Returns a Blob, which .NET reads as a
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
        const image = await load(url);
        const canvas = document.createElement('canvas');
        canvas.width = Math.round(width * scale);
        canvas.height = Math.round(height * scale);
        const context = canvas.getContext('2d');
        if (type === 'image/jpeg') {
            // A JPEG has no transparency, and would be black there.
            context.fillStyle = '#fff';
            context.fillRect(0, 0, canvas.width, canvas.height);
        }
        if (host.querySelector('.stil-drawing-picture')) context.drawImage(await loadPicture(host, true), 0, 0, canvas.width, canvas.height);
        context.drawImage(image, 0, 0, canvas.width, canvas.height);
        return await fileOf(canvas, type, quality);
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
