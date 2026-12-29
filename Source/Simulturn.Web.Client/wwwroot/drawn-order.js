// An order is drawn by hand and rubbed out again: on the slip, on the map and on the note. The page
// shows the new state at once and nothing waits for the movement. What was there before stays in
// sight as a copy until the pen or the rubber is done with it. How everything moves, and how long it
// takes, is in style.css (data-moves).
//
// Which orders have changed it is told (OrderChanges) and never works out from the page. Where they
// are it finds by what the page says of itself and by nothing that is there for the look: data-pen is
// what a thing is to the pen, one of the names below, and data-order which order it belongs to.
// DrawnOrderTest checks that the page has every name that stands here.

import { paperMoves } from './paper-movement.js';
import { penStrokes, rubberStroke } from './pen-sound.js';

const line = '[data-pen="line"]'; // An order on a slip.
const count = '[data-pen="count"]'; // How many, in its line.
const heading = '[data-pen="heading"]'; // Heads a part of a slip that is there only with something in it.
const value = '[data-pen="value"]'; // A number that orders change.
const ordered = '[data-pen="ordered"]'; // What they change of it, if that stands apart.
const chosen = '[data-pen="chosen"]'; // The chosen field of the map, on which orders are drawn.
const ring = '[data-pen="ring"]'; // Its ring.
const sign = '[data-pen="sign"]'; // The sign of a part of the ring that is on its way.
const border = '[data-pen="border"]'; // Its border.
const arrow = '[data-pen="arrow"]'; // An arrow between two fields.
const arrowShape = '[data-pen="arrow-shape"]'; // It without the number.

const rubbedOut = 'var(--rub-time)';

// The width of the pen that uncovers a line: of a sign, whose strokes are drawn in a box of 100, of a border and of an arrow,
// which is one stroke of a pen as broad as its head.
const signPen = 23;
const borderPen = 12;
const arrowPen = 34;

// How long writing a number is heard, in milliseconds.
const numberTime = 240;

let kept = [];
let masks = 0;

// Before the page draws the new state: keeps in sight whatever orders can change. What was still moving is over.
export function keep(table) {
    forget();
    if (paperMoves()) {
        const changing = [line, heading, value, arrow, `${chosen} ${ring}`, `${chosen} ${border}`];
        kept = [...table.querySelectorAll(changing.join())].map(copied);
    }
}

// After the page drew the new state: draws the orders that are new or more than before, each with its
// name, its strokes, the time one takes in milliseconds and whether the hand is heavy, and rubs out the
// ones of the other names. The values follow last.
export function follow(table, drawn, rubbed) {
    sound(drawn, rubbed);
    if (!paperMoves()) {
        return;
    }

    for (const order of drawn) {
        const way = table.querySelector(`${arrow}${of(order.name)}`);
        if (way === null) {
            drawOnField(table, order);
        } else {
            drawArrow(way, order);
        }
    }
    if (rubbed.length > 0) {
        rub(rubbed);
    }

    write(rubbed.length > 0 ? rubbedOut : afterStrokes(Math.max(0, ...drawn.map(({ strokes, time }) => strokes.length * time))));
    forgetStill();
}

// Another turn comes to lie on top: whatever is still being drawn or rubbed out belongs to the old one.
export function settle(table) {
    forget();
    table.querySelectorAll('[data-moves]').forEach(element => element.removeAttribute('data-moves'));
}

// With nothing to draw and nothing to rub out it is a number that is written.
function sound(drawn, rubbed) {
    if (rubbed.length > 0) {
        rubberStroke();
    }
    drawn.forEach(({ strokes, time, heavy }) => penStrokes(strokes.length, time, heavy));
    if (drawn.length === 0 && rubbed.length === 0) {
        penStrokes(1, numberTime, false);
    }
}

// What is trained or constructed: its line on the slip and its sign in the ring, or the first border of the field.
function drawOnField(table, { name, strokes, time }) {
    for (const drawn of table.querySelectorAll(`${line}${of(name)}`)) {
        drawSign(drawn.querySelector('svg path'), strokes, time);
        if (wasThere(drawn)) {
            move(drawn.querySelector(count), 'written');
        } else {
            move(drawn, 'makes-room', room(drawn));
            [...drawn.children].slice(1).forEach((word, place) => move(word, 'written', { '--after': `calc(var(--pen-starts) + ${place + 1} * var(--word-time))` }));
        }
    }
    for (const drawn of table.querySelectorAll(`${heading}:not(.kept)`)) {
        if (!wasThere(drawn)) {
            move(drawn, 'makes-room', room(drawn));
        }
    }

    const coming = table.querySelector(`${chosen} ${ring}:not(.kept) ${of(name)} ${sign}`);
    if (coming !== null) {
        // The other parts have moved together to make room for it: the old ring fades beneath the new one.
        const drawn = coming.closest(ring);
        kept.filter(({ original }) => original === drawn).forEach(({ copy }) => leave(copy, 'fades'));
        drawSign(coming, strokes, time);
    }
    const built = table.querySelector(`${chosen} ${border}:not(.kept)`);
    if (built !== null && !wasThere(built)) {
        const sides = linesOf(built);
        uncover(built, sides, strokes.length * time / sides.length, borderPen);
    }
}

function drawArrow(way, { strokes, time }) {
    uncover(way.querySelector(arrowShape), strokes, time, arrowPen);
    move(way.querySelector(value), 'appears', { '--after': afterStrokes(strokes.length * time) });
}

function rub(names) {
    for (const { original, copy, name } of kept) {
        if (copy.matches(line) && names.includes(name)) {
            if (original.isConnected) {
                copy.classList.add('kept-over');
                leave(copy, 'rubbed');
                move(original, 'appears', { '--after': rubbedOut });
            } else {
                leave(copy, 'rubbed-away', room(copy));
            }
        } else if (copy.matches(arrow) && names.includes(name)) {
            leave(copy, 'rubbed-line');
        } else if (copy.matches(heading) && !original.isConnected) {
            leave(copy, 'closes', { ...room(copy), '--after': rubbedOut });
        } else if (copy.matches(ring)) {
            const parts = names.map(part => copy.querySelector(of(part))).filter(part => part !== null);
            if (parts.length > 0) {
                leave(copy, 'waits', { '--after': rubbedOut });
                parts.forEach(part => move(part, 'rubbed-line'));
                if (original.isConnected) {
                    move(original, 'follows', { '--after': rubbedOut });
                }
            }
        } else if (copy.matches(border) && !original.isConnected) {
            leave(copy, 'rubbed-line');
        }
    }
}

// The old value stays until the new one follows.
function write(after) {
    for (const { original, copy } of kept.filter(({ copy }) => copy.matches(value))) {
        if (original.textContent !== copy.textContent) {
            copy.classList.add('kept-over');
            leave(copy, 'waits', { '--after': after });
            move(original, 'follows', { '--after': after });
            original.querySelectorAll(ordered).forEach(part => move(part, 'written', { '--after': after }));
        }
    }
}

// A copy stands right before the original, out of sight until it moves. It takes the room it needs
// there, or lies over the place where the original was (kept-over).
function copied(original) {
    const copy = original.cloneNode(true);
    if (original instanceof HTMLElement) {
        for (const [side, value] of [['left', original.offsetLeft], ['top', original.offsetTop], ['width', original.offsetWidth]]) {
            copy.style.setProperty(`--kept-${side}`, `${value}px`);
        }
    }
    copy.classList.add('kept');
    copy.setAttribute('aria-hidden', 'true');
    copy.removeAttribute('data-order');
    if (copy.matches('button')) {
        copy.tabIndex = -1;
        // A second click still means the line that is being rubbed out, and not what lies beneath it.
        copy.addEventListener('click', click => click.stopPropagation());
    }
    // It is still, even if the original was moving.
    copy.querySelectorAll('mask').forEach(mask => mask.remove());
    for (const part of [copy, ...copy.querySelectorAll('[data-moves], [mask]')]) {
        part.removeAttribute('data-moves');
        part.removeAttribute('mask');
    }
    original.before(copy);
    return { original, copy, name: original.dataset.order };
}

function of(name) {
    return `[data-order="${name}"]`;
}

// The lines something is drawn with, one after the other.
function linesOf(drawing) {
    return drawing.querySelector('path').getAttribute('d').split(/(?=M)/);
}

function afterStrokes(milliseconds) {
    return `calc(var(--pen-starts) + ${milliseconds}ms)`;
}

function wasThere(element) {
    return kept.some(({ original }) => original === element);
}

function forget(which = () => true) {
    kept.filter(which).forEach(({ copy }) => copy.remove());
    kept = kept.filter(({ copy }) => copy.isConnected);
}

// What has not begun to move by now has not changed.
function forgetStill() {
    forget(({ copy }) => !copy.dataset.moves);
}

// How high it is. A copy is measured while it stands in sight.
function room(element) {
    element.dataset.moves = '';
    const height = element.offsetHeight;
    element.removeAttribute('data-moves');
    return { '--room': `${height}px` };
}

// Moves an element as the stylesheet says, from the start even if it is moving already.
function move(element, movement, values = {}) {
    element.removeAttribute('data-moves');
    element.getBoundingClientRect();
    element.style.removeProperty('--after');
    for (const [name, value] of Object.entries(values)) {
        element.style.setProperty(name, value);
    }
    element.dataset.moves = movement;
    const running = element.getAnimations().map(animation => animation.finished);
    // Cut short by the next movement, it is up to that one to end.
    return Promise.all(running).then(() => element.removeAttribute('data-moves'), () => { });
}

// A copy that is gone after its movement.
function leave(copy, movement, values) {
    move(copy, movement, values).then(() => copy.remove());
}

// The strokes of a sign lie in a box of their own: moved over the sign as it stands on the page.
function drawSign(sign, strokes, time) {
    const whole = shape('path', { d: strokes.join('') });
    sign.after(whole);
    const from = whole.getBBox();
    whole.remove();
    const to = sign.getBBox();
    uncover(sign, strokes, time, signPen, `translate(${to.x} ${to.y}) scale(${to.width / from.width}) translate(${-from.x} ${-from.y})`);
}

// Draws something line by line: a mask lets through what the pen has passed.
function uncover(drawing, lines, time, width, transform = '') {
    maskOf(drawing)?.remove();
    const mask = shape('mask', { id: `pen-${masks++}`, x: -1, y: -1, width: 3, height: 3 });
    const pen = shape('g', { transform, 'stroke-width': width });
    lines.forEach((line, place) => {
        const stroke = shape('path', { d: line, pathLength: 1, class: 'pen-stroke' });
        stroke.style.setProperty('--stroke-time', `${time}ms`);
        stroke.style.setProperty('--after', `calc(var(--pen-starts) + ${place * time}ms)`);
        pen.append(stroke);
    });
    mask.append(pen);
    drawing.ownerSVGElement.append(mask);
    drawing.setAttribute('mask', `url(#${mask.id})`);

    Promise.all(mask.getAnimations({ subtree: true }).map(animation => animation.finished)).then(() => {
        mask.remove();
        drawing.removeAttribute('mask');
    }, () => { });
}

function maskOf(drawing) {
    return document.getElementById(drawing.getAttribute('mask')?.slice('url(#'.length, -1));
}

function shape(name, attributes) {
    const element = document.createElementNS('http://www.w3.org/2000/svg', name);
    for (const [attribute, value] of Object.entries(attributes)) {
        element.setAttribute(attribute, value);
    }
    return element;
}
