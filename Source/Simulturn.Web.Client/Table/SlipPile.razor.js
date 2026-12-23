// Wiping a slip off the table: a copy of it as it was drawn. How it moves is in style.css (slip-wiped).

import { paperSound } from '../paper-sound.js';

const play = paperSound('lift.wav', 0.07);
const still = matchMedia('(prefers-reduced-motion: reduce)');

export function wipe(pile) {
    play(1.15);
    const slip = pile.firstElementChild;
    if (still.matches || slip === null) {
        return;
    }

    const place = slip.getBoundingClientRect();
    const copy = slip.cloneNode(true);
    copy.inert = true;
    copy.classList.add('slip-wiped');
    for (const side of ['left', 'top', 'width', 'height']) {
        copy.style[side] = `${place[side]}px`;
    }
    // Outside of its place, which would cut it off where it scrolls. The table hands down the
    // colours and which way a slip is wiped.
    pile.closest('.wood').append(copy);

    const done = () => copy.remove();
    copy.addEventListener('animationend', done, { once: true });
    setTimeout(done, 1000);
}
