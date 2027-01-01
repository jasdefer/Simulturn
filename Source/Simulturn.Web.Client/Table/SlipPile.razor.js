// Wiping a slip off the table: a copy of it as it was drawn. How it moves is in style.css (slip-wiped).

import { paperMoves, removeAfterMovement } from '../paper-movement.js';
import { paperSound } from '../paper-sound.js';

const play = paperSound('lift.wav', 0.07);

export function wipe(pile) {
    play(1.15);
    const slip = pile.firstElementChild;
    const place = slip?.getBoundingClientRect();
    // The slip beneath it lies there from its top on, however far this one was pushed up.
    pile.parentElement.scrollTop = 0;
    if (!paperMoves() || slip === null) {
        return;
    }

    const copy = slip.cloneNode(true);
    copy.inert = true;
    copy.classList.add('slip-wiped');
    for (const side of ['left', 'top', 'width', 'height']) {
        copy.style[side] = `${place[side]}px`;
    }
    // Outside of its place, which would cut it off where it scrolls. The table hands down the
    // colours and which way a slip is wiped.
    pile.closest('.wood').append(copy);

    removeAfterMovement(copy);
}
