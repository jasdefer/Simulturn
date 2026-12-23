// Leafing the pad: the sheet in the air and its sound. A ghost is a copy of the top sheet as it
// was drawn; how it looks and moves is in style.css (pad-ghost, pad-lifts, pad-falls).

import { paperSound } from '../paper-sound.js';

// A sheet leafed sooner than this after the last one is cut hard and silent: a held corner or key.
const hurry = 150;
const mostSheets = 6;

const play = paperSound('leaf.mp3', 0.4);
const still = matchMedia('(prefers-reduced-motion: reduce)');

let lastLeaf = 0;

function hurried() {
    return performance.now() - lastLeaf < hurry;
}

function ghost(sheet) {
    const copy = document.createElement('div');
    copy.className = 'pad-ghost grid-paper';
    copy.setAttribute('aria-hidden', 'true');
    copy.append(sheet.querySelector('.content').cloneNode(true));
    return copy;
}

function clear(sheet) {
    sheet.querySelectorAll('.pad-ghost').forEach(copy => copy.remove());
}

// Before the pad draws its new top sheet: keeps the old one in sight.
export function capture(pad) {
    const sheet = pad.querySelector('.top-sheet');
    clear(sheet);
    if (!still.matches && !hurried()) {
        sheet.append(ghost(sheet));
    }
}

// After the pad drew its new top sheet. Back, the old sheet lifts off it; forward, the new one
// falls onto the old one.
export function leaf(pad, forward, sheets) {
    const calm = !hurried();
    lastLeaf = performance.now();
    if (calm) {
        // A stack sounds deeper than a sheet.
        play(sheets > 1 ? 0.85 : 1);
    }

    const sheet = pad.querySelector('.top-sheet');
    const old = sheet.querySelector('.pad-ghost');
    if (old === null) {
        return;
    }

    const moving = forward ? ghost(sheet) : old;
    sheet.append(moving);
    moving.style.setProperty('--leaf-sheets', Math.min(sheets, mostSheets));
    moving.classList.add(forward ? 'pad-falls' : 'pad-lifts');

    const done = () => {
        old.remove();
        moving.remove();
    };
    moving.addEventListener('animationend', done, { once: true });
    setTimeout(done, 1000);
}
