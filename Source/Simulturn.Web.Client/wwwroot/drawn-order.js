// An order is drawn by hand and rubbed out again: on the slip, on the chosen field of the map and on
// the note. The page shows the new state at once and nothing waits for the movement. What was there
// before stays in sight as a copy until the pen or the rubber is done with it. How everything moves,
// and how long it takes, is in style.css (data-moves).
//
// It finds its way by what the page says of itself: data-order is the line of an order on a slip,
// data-coming a sign on its way in the ring of a field, data-changes a value that the orders change,
// with what they change of it in .ordered.

import { paperMoves } from './paper-movement.js';
import { penStrokes, rubberStroke } from './pen-sound.js';

const chosenField = '.field-lifted';
const rubbedOut = 'var(--rub-time)';

// The width of the pen that uncovers a line: of a sign, whose strokes are drawn in a box of 100, and of a border.
const signPen = 23;
const borderPen = 12;

let kept = [];
let masks = 0;

// Before the page draws the new state: keeps in sight what the order of this name may change.
export function keep(table, name) {
    forget();
    if (paperMoves()) {
        kept = [...table.querySelectorAll(`[data-order="${name}"], .slip-heading, [data-changes], ${chosenField} .ring, ${chosenField} .border`)].map(copied);
    }
}

// After the page drew the new state, in which one more is ordered. The strokes are those of its sign.
export function draw(table, name, strokes, time, heavy) {
    penStrokes(strokes.length, time, heavy);
    if (!paperMoves()) {
        return;
    }

    const drawn = `calc(var(--pen-starts) + ${strokes.length * time}ms)`;

    for (const line of table.querySelectorAll(`[data-order="${name}"]`)) {
        drawSign(line.querySelector('svg path'), strokes, time);
        if (wasThere(line)) {
            move(line.querySelector('.number'), 'written');
        } else {
            move(line, 'makes-room', room(line));
            [...line.children].slice(1).forEach((word, place) => move(word, 'written', { '--after': `calc(var(--pen-starts) + ${place + 1} * var(--word-time))` }));
        }
    }
    for (const heading of table.querySelectorAll('.slip-heading:not(.kept)')) {
        if (!wasThere(heading)) {
            move(heading, 'makes-room', room(heading));
        }
    }

    const sign = table.querySelector(`${chosenField} .ring:not(.kept) [data-coming="${name}"] .sign-unit-coming`);
    if (sign !== null) {
        // The other parts have moved together to make room for it: the old ring fades beneath the new one.
        const ring = sign.closest('.ring');
        kept.filter(({ original }) => original === ring).forEach(({ copy }) => leave(copy, 'fades'));
        drawSign(sign, strokes, time);
    }
    const border = table.querySelector(`${chosenField} .border:not(.kept)`);
    if (border !== null && !wasThere(border)) {
        const sides = border.querySelector('path').getAttribute('d').split(/(?=M)/);
        uncover(border, sides, strokes.length * time / sides.length, borderPen);
    }

    write(drawn);
    forget(({ copy }) => !copy.dataset.moves);
}

// After the page drew the new state, in which one less is ordered.
export function rub(table, name) {
    rubberStroke();

    for (const { original, copy } of kept) {
        if (copy.matches('.slip-order')) {
            if (original.isConnected) {
                copy.classList.add('kept-over');
                leave(copy, 'rubbed');
                move(original, 'appears', { '--after': rubbedOut });
            } else {
                leave(copy, 'rubbed-away', room(copy));
            }
        } else if (copy.matches('.slip-heading') && !original.isConnected) {
            leave(copy, 'closes', { ...room(copy), '--after': rubbedOut });
        } else if (copy.matches('.ring') && copy.querySelector(`[data-coming="${name}"]`) !== null) {
            leave(copy, 'waits', { '--after': rubbedOut });
            move(copy.querySelector(`[data-coming="${name}"]`), 'rubbed-line');
            if (original.isConnected) {
                move(original, 'follows', { '--after': rubbedOut });
            }
        } else if (copy.matches('.border') && !original.isConnected) {
            leave(copy, 'rubbed-line');
        }
    }

    write(rubbedOut);
    forget(({ copy }) => !copy.dataset.moves);
}

// Another turn comes to lie on top: whatever is still being drawn or rubbed out belongs to the old one.
export function settle(table) {
    forget();
    table.querySelectorAll('[data-moves]').forEach(element => element.removeAttribute('data-moves'));
}

// The values follow last: the old one stays until then.
function write(after) {
    for (const { original, copy } of kept.filter(({ copy }) => copy.matches('[data-changes]'))) {
        if (original.textContent !== copy.textContent) {
            copy.classList.add('kept-over');
            leave(copy, 'waits', { '--after': after });
            move(original, 'follows', { '--after': after });
            original.querySelectorAll('.ordered').forEach(ordered => move(ordered, 'written', { '--after': after }));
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
    return { original, copy };
}

function wasThere(element) {
    return kept.some(({ original }) => original === element);
}

function forget(which = () => true) {
    kept.filter(which).forEach(({ copy }) => copy.remove());
    kept = kept.filter(({ copy }) => copy.isConnected);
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
