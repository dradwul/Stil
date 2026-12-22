// The script of Stil.Maps, for the <stil-map> element that StilMap renders around its drawing.
// Blazor loads this file by itself (it is a JavaScript initializer), also for static pages.
//
//   - The region, pin or cluster under the pointer, or with the focus, shows its name in a tooltip.
//   - The arrow keys go to the nearest region or pin in that direction, Home and End to the first
//     and the last. The regions are one tab stop, and the pins another.
//   - Zoom: the buttons, the keys + - and 0, Ctrl and the wheel, two fingers, and dragging with the mouse.
//   - Pins close together are drawn as one with their number, until the map is zoomed in.
//   - The card of the chosen pin is placed beside it.
//
// The view is three numbers on the element: --_mz is the zoom, and --_mx and --_my what is at the
// upper left corner, from 0 to 1. The CSS places everything by them, so no zoom reaches the server.

const maxZoom = 12;
const step = 1.6;
// Pins closer than this, in pixels, become one.
const near = 30;
// From this width the card lies on the map (30rem in stil-maps.css).
const cardWidth = 480;

const clamp = (value, low, high) => Math.min(high, Math.max(low, value));
const at = element => (element.dataset.stilMapAt ?? '0 0').split(' ').map(Number);
const items = '.stil-map-region[data-stil-map-at], .stil-map-pin, .stil-map-cluster';

class StilMapView extends HTMLElement {
    #view = { x: 0, y: 0, z: 1 };
    #clusters = [];
    #open = new Set();
    #selected = null;
    #tipFor = null;
    #frame = 0;
    #stop = null;

    connectedCallback() {
        this.#stop = new AbortController();
        const on = (type, handler, options) => this.addEventListener(type, handler, { signal: this.#stop.signal, ...options });
        for (const type of ['pointermove', 'pointerdown', 'pointerout', 'focusin', 'focusout']) on(type, event => this.#point(event));
        on('keydown', event => this.#key(event));
        on('click', event => this.#click(event));
        if (this.#zoomable) {
            on('wheel', event => this.#wheel(event), { passive: false });
            on('pointerdown', event => this.#drag(event));
            on('touchstart', event => this.#pinch(event), { passive: false });
        }

        const sizes = new ResizeObserver(() => this.#draw());
        sizes.observe(this);
        // Blazor changed the places, the choice or the card.
        this.changes = new MutationObserver(() => this.#changed());
        this.changes.observe(this, { childList: true, subtree: true, attributeFilter: ['aria-pressed', 'aria-selected', 'data-stil-map-at'] });
        this.#stop.signal.addEventListener('abort', () => { sizes.disconnect(); this.changes.disconnect(); });
        this.#changed();
    }

    disconnectedCallback() {
        this.#stop?.abort();
        cancelAnimationFrame(this.#frame);
        this.#frame = 0;
    }

    get #zoomable() { return this.hasAttribute('data-stil-map-zoomable'); }
    get #stage() { return this.querySelector('.stil-map-stage'); }
    get #pins() { return [...this.querySelectorAll('.stil-map-pin')]; }
    get #tip() { return this.querySelector('.stil-map-tip'); }

    /** Where a region or a pin is in the drawing now, in pixels. */
    #place(element) {
        const [x, y] = at(element), { x: left, y: top, z } = this.#view, stage = this.#stage;
        return [(x - left) * z * stage.clientWidth, (y - top) * z * stage.clientHeight];
    }

    #changed() {
        const selected = this.querySelector('.stil-map-pin[aria-pressed="true"]');
        const isNew = selected && selected !== this.#selected;
        this.#selected = selected;
        this.#draw();
        if (!isNew) return;
        this.#hideTip();
        this.#reveal(selected);
        // The list next to the map shows the chosen place too, without moving the page.
        const row = this.closest('.stil-map')?.querySelector('.stil-map-list [aria-pressed="true"]');
        const list = row?.closest('.stil-map-list');
        if (list) {
            const [a, b] = [row.getBoundingClientRect(), list.getBoundingClientRect()];
            if (a.top < b.top) list.scrollTop -= b.top - a.top;
            else if (a.bottom > b.bottom) list.scrollTop += a.bottom - b.bottom;
        }
    }

    // --- Drawing ---

    #draw() {
        const stage = this.#stage;
        if (!stage) return;
        const { x, y, z } = this.#view;
        const width = stage.clientWidth, height = stage.clientHeight;
        for (const [name, value] of [['--_mx', x], ['--_my', y], ['--_mz', z]]) this.style.setProperty(name, value.toFixed(6));
        this.toggleAttribute('data-stil-map-zoomed', z > 1);

        const canUse = { in: z < maxZoom, out: z > 1, all: z > 1, region: !!this.querySelector('.stil-map-region[aria-selected="true"]') };
        for (const button of this.querySelectorAll('[data-stil-map-zoom]')) button.ariaDisabled = canUse[button.dataset.stilMapZoom] ? null : 'true';
        for (const label of this.querySelectorAll('.stil-map-label')) label.toggleAttribute('data-stil-map-fits', width * z >= Number(label.dataset.stilMapMin));

        this.#drawPins(width, height);
        this.#placeCard(width, height);
        if (this.#tipFor && !this.#tipFor.isConnected) this.#hideTip();
        // What this method changed is not news.
        this.changes?.takeRecords();
    }

    #drawPins(width, height) {
        const slot = this.querySelector('.stil-map-clusters');
        if (!slot) return;
        const pins = this.#pins;
        const focused = this.contains(document.activeElement) ? document.activeElement : null;
        const held = pins.includes(focused) ? focused : this.#clusters.find(c => c.element === focused)?.pins[0];

        const groups = [];
        for (const pin of pins) {
            const [x, y] = this.#place(pin);
            pin.style.removeProperty('--_dx');
            pin.style.removeProperty('--_dy');
            pin.hidden = this.#view.z > 1 && (x < 0 || y < 0 || x > width || y > height);
            if (pin.hidden) continue;
            // The chosen pin is always drawn by itself.
            const alone = !('stilMapCluster' in slot.dataset) || (pin === this.#selected && !this.#open.has(pin));
            const group = alone ? null : groups.find(g => !g.alone && Math.hypot(g.x - x, g.y - y) < near);
            if (group) group.pins.push(pin);
            else groups.push({ x, y, alone, pins: [pin] });
        }

        const several = [];
        for (const group of groups.filter(g => g.pins.length > 1)) {
            if (group.pins.some(pin => this.#open.has(pin))) {
                // Opened: in a ring around their place.
                const radius = Math.max(26, group.pins.length * near / (2 * Math.PI));
                group.pins.forEach((pin, i) => {
                    const angle = 2 * Math.PI * i / group.pins.length - Math.PI / 2;
                    pin.style.setProperty('--_dx', `${(radius * Math.cos(angle)).toFixed(1)}px`);
                    pin.style.setProperty('--_dy', `${(radius * Math.sin(angle)).toFixed(1)}px`);
                });
            } else {
                for (const pin of group.pins) pin.hidden = true;
                several.push(group);
            }
        }

        while (slot.children.length > several.length) slot.lastElementChild.remove();
        this.#clusters = several.map((group, i) => {
            const element = slot.children[i] ?? slot.appendChild(Object.assign(document.createElement('button'), { type: 'button', className: 'stil-map-cluster', tabIndex: -1 }));
            const points = group.pins.map(at);
            const [x, y] = [0, 1].map(n => points.reduce((sum, p) => sum + p[n], 0) / points.length);
            element.dataset.stilMapAt = `${x} ${y}`;
            element.style.setProperty('--_px', x);
            element.style.setProperty('--_py', y);
            // Under the chosen pin, so its number can be read.
            const chosen = groups.find(g => g.alone && g.pins[0] === this.#selected);
            const under = chosen && Math.hypot(chosen.x - group.x, chosen.y - group.y) < near ? chosen.y + 20 - (y - this.#view.y) * this.#view.z * height : 0;
            element.style.setProperty('--_dy', `${Math.max(0, under).toFixed(1)}px`);
            if (element.textContent !== `${points.length}`) element.textContent = points.length;
            const names = group.pins.slice(0, 8).map(pin => pin.dataset.stilMapName).join(', ');
            element.ariaLabel = `${slot.dataset.stilMapCluster.replace('{0}', points.length)}: ${names}${points.length > 8 ? ' …' : ''}`;
            return { element, pins: group.pins };
        });

        this.#hideCrowdedNames(pins.filter(pin => !pin.hidden));

        // One tab stop, that can be seen.
        const shown = [...pins, ...this.#clusters.map(c => c.element)].filter(e => !e.hidden);
        const stops = shown.filter(e => e.tabIndex === 0);
        if (stops.length !== 1) this.#tabStop(stops[0] ?? shown[0]);

        // The focus follows a pin into its cluster, and out of it.
        const holder = held?.hidden ? this.#clusters.find(c => c.pins.includes(held))?.element : held;
        if (holder && holder !== document.activeElement) holder.focus({ preventScroll: true });
    }

    /** A name is left out where it would lie on another name or pin (a bubble shows it). The chosen place's comes first. */
    #hideCrowdedNames(pins) {
        const named = pins.filter(pin => pin.querySelector('.stil-map-pin-name'));
        if (named.length === 0) return;
        const half = pin => pin.matches('.stil-map-bubble') ? pin.offsetHeight / 2 : 0;
        const taken = [...pins.filter(pin => !half(pin)), ...this.#clusters.map(c => c.element)].map(element => {
            const [x, y] = this.#place(element);
            return { element, left: x - 13, right: x + 13, top: y - 34, bottom: y };
        });
        named.sort((a, b) => (b === this.#selected) - (a === this.#selected));
        const boxes = named.map(pin => {
            const name = pin.querySelector('.stil-map-pin-name'), [x, y] = this.#place(pin), top = y + half(pin) + 1;
            return { element: pin, left: x - name.offsetWidth / 2, right: x + name.offsetWidth / 2, top, bottom: top + name.offsetHeight };
        });
        for (const box of boxes) {
            const crowded = taken.some(o => o.element !== box.element && o.left < box.right && o.right > box.left && o.top < box.bottom && o.bottom > box.top);
            box.element.toggleAttribute('data-stil-map-crowded', crowded);
            if (!crowded) taken.push({ ...box, element: null });
        }
    }

    /** The card lies over its pin, or under it or beside it where there is no room. On a narrow map it is under the map. */
    #placeCard(width, height) {
        const card = this.querySelector('.stil-map-card');
        if (!card) return;
        if (width < cardWidth || !this.#selected || this.#selected.hidden) {
            card.style.translate = '';
            return;
        }
        let [x, y] = this.#place(this.#selected);
        x += parseFloat(this.#selected.style.getPropertyValue('--_dx')) || 0;
        y += parseFloat(this.#selected.style.getPropertyValue('--_dy')) || 0;
        const { offsetWidth: w, offsetHeight: h } = card;
        const head = this.#selected.offsetHeight + 8;
        let left = clamp(x - w / 2, 0, width - w), top = y - head - h;
        if (top < 0 && y + 12 + h <= height) top = y + 12;
        else if (top < 0) {
            left = x + 24 + w <= width ? x + 24 : Math.max(0, x - 24 - w);
            top = clamp(y - h / 2, 0, Math.max(0, height - h));
        }
        card.style.translate = `${left.toFixed(1)}px ${top.toFixed(1)}px`;
    }

    // --- The view ---

    #go(x, y, z, now = false) {
        z = clamp(z, 1, maxZoom);
        const to = { x: clamp(x, 0, 1 - 1 / z), y: clamp(y, 0, 1 - 1 / z), z };
        cancelAnimationFrame(this.#frame);
        this.#frame = 0;
        this.#hideTip();
        this.#open.clear();
        if (now || document.hidden || matchMedia('(prefers-reduced-motion: reduce)').matches) {
            this.#view = to;
            this.#draw();
            return;
        }
        const from = this.#view, start = performance.now();
        const next = time => {
            const t = clamp((time - start) / 220, 0, 1), eased = 1 - (1 - t) ** 3;
            const mix = (a, b) => a + (b - a) * eased;
            const zoom = mix(from.z, to.z);
            // This way every point moves in a straight line.
            this.#view = t === 1 ? to : { x: mix(from.x * from.z, to.x * to.z) / zoom, y: mix(from.y * from.z, to.y * to.z) / zoom, z: zoom };
            this.#frame = t === 1 ? 0 : requestAnimationFrame(next);
            this.#draw();
        };
        this.#frame = requestAnimationFrame(next);
    }

    /** Zooms around a point of the drawing, from 0 to 1, which stays where it is. */
    #zoom(factor, x = 0.5, y = 0.5, now = false) {
        const from = this.#view, z = clamp(from.z * factor, 1, maxZoom);
        this.#go(from.x + x / from.z - x / z, from.y + y / from.z - y / z, z, now);
    }

    #center(x, y, z) { this.#go(x - 0.5 / z, y - 0.5 / z, z); }

    #fit(left, top, right, bottom, atLeast = 1) {
        const z = clamp(Math.min(0.7 / Math.max(right - left, 1e-6), 0.7 / Math.max(bottom - top, 1e-6)), atLeast, maxZoom);
        this.#center((left + right) / 2, (top + bottom) / 2, z);
    }

    /** Moves the map when the element is outside it. */
    #reveal(element) {
        if (this.#view.z === 1 || this.#frame) return;
        const [x, y] = this.#place(element), stage = this.#stage;
        if (x < 24 || y < 40 || x > stage.clientWidth - 24 || y > stage.clientHeight - 16) this.#center(...at(element), this.#view.z);
    }

    #click(event) {
        const cluster = this.#clusters.find(c => c.element === event.target.closest('.stil-map-cluster'));
        if (cluster) {
            const points = cluster.pins.map(at), xs = points.map(p => p[0]), ys = points.map(p => p[1]);
            const box = [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)];
            const spread = Math.max((box[2] - box[0]) * this.#stage.clientWidth, (box[3] - box[1]) * this.#stage.clientHeight);
            if (this.#zoomable && this.#view.z < maxZoom && spread * maxZoom >= near) {
                this.#fit(...box, Math.min(maxZoom, this.#view.z * step));
            } else {
                // They are at the same place, or the map does not zoom.
                this.#hideTip();
                this.#open = new Set(cluster.pins);
                this.#draw();
            }
            return;
        }

        const button = event.target.closest('[data-stil-map-zoom]');
        if (button && button.ariaDisabled !== 'true') {
            const action = button.dataset.stilMapZoom;
            if (action === 'in') this.#zoom(step);
            if (action === 'out') this.#zoom(1 / step);
            if (action === 'all') this.#go(0, 0, 1);
            if (action === 'region') {
                const path = this.querySelector('.stil-map-selected'), box = path.getBBox(), whole = path.ownerSVGElement.viewBox.baseVal;
                this.#fit(box.x / whole.width, box.y / whole.height, (box.x + box.width) / whole.width, (box.y + box.height) / whole.height);
            }
            return;
        }

        // The card closes, so the focus goes back to its pin.
        if (event.target.closest('.stil-map-card > .stil-close')) this.#selected?.focus({ preventScroll: true });
        else if (this.#open.size > 0 && !event.target.closest('.stil-map-pin, .stil-map-card')) {
            this.#open.clear();
            this.#draw();
        }
    }

    #wheel(event) {
        // Without Ctrl the page scrolls. A trackpad's pinch comes as a wheel with Ctrl.
        if (!event.ctrlKey || !this.#stage.contains(event.target)) return;
        event.preventDefault();
        const box = this.#stage.getBoundingClientRect();
        this.#zoom(Math.exp(-clamp(event.deltaY, -50, 50) / 100), (event.clientX - box.left) / box.width, (event.clientY - box.top) / box.height, true);
    }

    #drag(event) {
        const stage = this.#stage;
        if (event.button !== 0 || event.pointerType === 'touch' || this.#view.z === 1 || !stage.contains(event.target)) return;
        const from = this.#view, stop = new AbortController();
        let moved = false;
        const options = { signal: stop.signal };
        document.addEventListener('pointermove', move => {
            const [dx, dy] = [move.clientX - event.clientX, move.clientY - event.clientY];
            if (!moved && Math.hypot(dx, dy) < 4) return;
            moved = true;
            this.setAttribute('data-stil-map-dragging', '');
            this.#go(from.x - dx / stage.clientWidth / from.z, from.y - dy / stage.clientHeight / from.z, from.z, true);
        }, options);
        const end = () => {
            stop.abort();
            this.removeAttribute('data-stil-map-dragging');
            // The end of a drag is not a click on what is under it.
            if (moved) {
                const swallow = click => click.stopPropagation();
                this.addEventListener('click', swallow, { capture: true, once: true });
                setTimeout(() => this.removeEventListener('click', swallow, { capture: true }));
            }
        };
        document.addEventListener('pointerup', end, options);
        document.addEventListener('pointercancel', end, options);
        // No text is marked, and no image dragged.
        if (!event.target.closest('button')) document.addEventListener('selectstart', e => e.preventDefault(), options);
    }

    // Two fingers zoom and move the map; one finger scrolls the page.
    #pinch(event) {
        const stage = this.#stage;
        if (event.touches.length !== 2 || !stage.contains(event.target)) return;
        event.preventDefault();
        const read = touches => {
            const [a, b] = touches, box = stage.getBoundingClientRect();
            return {
                x: ((a.clientX + b.clientX) / 2 - box.left) / box.width,
                y: ((a.clientY + b.clientY) / 2 - box.top) / box.height,
                length: Math.max(1, Math.hypot(a.clientX - b.clientX, a.clientY - b.clientY)),
            };
        };
        const from = this.#view, start = read(event.touches), stop = new AbortController();
        this.addEventListener('touchmove', move => {
            if (move.touches.length !== 2) return;
            move.preventDefault();
            const now = read(move.touches), z = clamp(from.z * now.length / start.length, 1, maxZoom);
            this.#go(from.x + start.x / from.z - now.x / z, from.y + start.y / from.z - now.y / z, z, true);
        }, { passive: false, signal: stop.signal });
        for (const type of ['touchend', 'touchcancel', 'touchstart']) this.addEventListener(type, () => stop.abort(), { signal: stop.signal });
    }

    // --- Focus, keys and the tooltip ---

    #tabStop(element) {
        if (!element) return;
        const selector = element.matches('.stil-map-region') ? '.stil-map-region[tabindex="0"]' : ':is(.stil-map-pin, .stil-map-cluster)[tabindex="0"]';
        for (const other of this.querySelectorAll(selector)) other.setAttribute('tabindex', '-1');
        element.setAttribute('tabindex', '0');
    }

    #point(event) {
        const focus = event.type.startsWith('focus');
        // A finger leaves the region as soon as it lifts; the tooltip stays until the next tap.
        if (event.type === 'pointerout' && event.pointerType !== 'mouse') return;
        const target = event.target.closest?.(items);
        const item = event.type === 'pointerout' || event.type === 'focusout' ? null : target;
        const visibly = focus && item?.matches(':focus-visible');
        if (focus && target?.matches('.stil-map-region')) {
            const outline = this.querySelector('.stil-map-focus');
            if (visibly) outline.setAttribute('d', target.getAttribute('d'));
            else outline.removeAttribute('d');
        }
        if (event.type === 'focusin' && item) {
            this.#tabStop(item);
            if (visibly) this.#reveal(item);
        }
        if (!item || (focus && !visibly) || (item === this.#selected && this.querySelector('.stil-map-card')) || this.hasAttribute('data-stil-map-dragging')) {
            this.#hideTip();
            return;
        }

        const stage = this.#stage, tip = this.#tip, box = stage.getBoundingClientRect();
        let [x, y] = [event.clientX - box.left, event.clientY - box.top];
        if (focus) [x, y] = this.#place(item);
        this.#tipFor = item;
        tip.textContent = item.ariaLabel;
        tip.classList.add('stil-map-tip-open');
        // Beside the point, and inside the map.
        const left = x + 12 + tip.offsetWidth > box.width ? x - 12 - tip.offsetWidth : x + 12;
        const top = y + 12 + tip.offsetHeight > box.height ? y - 12 - tip.offsetHeight : y + 12;
        tip.style.translate = `${Math.max(0, left)}px ${Math.max(0, top)}px`;
        this.changes.takeRecords();
    }

    #hideTip() {
        const wasOpen = this.#tipFor !== null;
        this.#tip?.classList.remove('stil-map-tip-open');
        this.#tipFor = null;
        return wasOpen;
    }

    #key(event) {
        if (event.altKey || event.ctrlKey || event.metaKey || event.defaultPrevented) return;
        const done = () => { event.preventDefault(); event.stopPropagation(); };
        if (event.key === 'Escape') {
            // One thing at a time, the innermost first.
            const close = this.querySelector('.stil-map-card > .stil-close');
            if (this.#open.size > 0) { this.#open.clear(); this.#draw(); }
            else if (close) close.click();
            else if (!this.#hideTip()) return;
            this.#hideTip();
            done();
            return;
        }
        // The card is the app's own.
        if (event.target.closest('.stil-map-card')) return;

        const item = event.target.closest(items);
        const factor = { '+': step, '=': step, '-': 1 / step, 0: 0 }[event.key];
        if (this.#zoomable && factor !== undefined) {
            const stage = this.#stage, [x, y] = item ? this.#place(item) : [stage.clientWidth / 2, stage.clientHeight / 2];
            if (factor === 0) this.#go(0, 0, 1);
            else this.#zoom(factor, clamp(x / stage.clientWidth, 0, 1), clamp(y / stage.clientHeight, 0, 1));
            done();
            return;
        }
        if (!item) return;

        const isRegion = item.matches('.stil-map-region');
        if (isRegion && (event.key === 'Enter' || event.key === ' ')) {
            if (!event.repeat) item.dispatchEvent(new MouseEvent('click', { bubbles: true }));
            done();
            return;
        }

        const all = [...this.querySelectorAll(isRegion ? '.stil-map-region[data-stil-map-at]' : '.stil-map-pin, .stil-map-cluster')].filter(e => !e.hidden);
        const direction = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] }[event.key];
        let next = event.key === 'Home' ? all[0] : event.key === 'End' ? all.at(-1) : null;
        if (!direction && !next) return;
        if (direction) {
            const [x, y] = this.#place(item);
            let shortest = Infinity;
            for (const other of all) {
                const [otherX, otherY] = this.#place(other);
                const along = (otherX - x) * direction[0] + (otherY - y) * direction[1];
                // Straight ahead counts as nearer than to the side.
                const length = along + 2 * Math.abs((otherX - x) * direction[1] + (otherY - y) * direction[0]);
                if (other !== item && along > 0 && length < shortest) [next, shortest] = [other, length];
            }
        }
        next?.focus();
        done();
    }
}

if (!customElements.get('stil-map')) customElements.define('stil-map', StilMapView);
