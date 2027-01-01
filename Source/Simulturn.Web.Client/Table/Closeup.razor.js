// Lifting a thing off the table and laying it back. The large sheet starts where the small one
// lies and as large as it is, and ends there again; how long that takes and how it looks is in
// style.css (closeup-lifts, closeup-lies).

import { paperSound } from '../paper-sound.js';

const playLift = paperSound('lift.wav', 0.16);
const playLay = paperSound('lay.wav', 0.14);

// The large sheet laid over the small one, as a transform from its upper left corner.
function lying(small, large) {
    const from = small.getBoundingClientRect();
    const to = large.getBoundingClientRect();
    return `translate(${from.left - to.left}px, ${from.top - to.top}px) scale(${from.width / to.width}, ${from.height / to.height})`;
}

// The end of the movement. What moves on the sheet itself is not waited for, it may never end. An
// animation that never runs, in a tab in the background, holds nothing up.
function finished(table) {
    const movements = [table, table.firstElementChild].flatMap(moving => moving.getAnimations()).map(movement => movement.finished.catch(() => { }));
    return Promise.race([Promise.all(movements), new Promise(done => setTimeout(done, 600))]);
}

// Laid back by the page and not by its reader: the same way as with Esc.
export function layBack(table) {
    table.dispatchEvent(new Event('cancel', { cancelable: true }));
}

export function lift(small, table, thing) {
    let laying = false;

    async function layBack() {
        if (laying) {
            return;
        }
        laying = true;
        const large = table.firstElementChild;
        // Measured without the movement that may still lift it.
        table.classList.remove('closeup-lifts');
        table.style.setProperty('--closeup-from', lying(small, large));
        table.classList.add('closeup-lies');
        await finished(table);
        playLay();
        // Closing gives the focus back, and what is hidden takes none.
        small.style.visibility = '';
        table.close();
    }

    const beside = click => {
        if (click.target === table) {
            layBack();
        }
    };
    // Esc: the browser would take the sheet away at once.
    const escape = cancel => {
        cancel.preventDefault();
        layBack();
    };

    table.addEventListener('click', beside);
    table.addEventListener('cancel', escape);
    table.addEventListener('close', () => {
        table.removeEventListener('click', beside);
        table.removeEventListener('cancel', escape);
        table.classList.remove('closeup-lifts', 'closeup-lies');
        small.style.visibility = '';
        thing.invokeMethodAsync('LaidBack');
    }, { once: true });

    table.showModal();
    // The sheet as a whole is looked at first; the keyboard goes on from there to what is clicked on it.
    table.focus();
    playLift();
    table.style.setProperty('--closeup-from', lying(small, table.firstElementChild));
    table.classList.add('closeup-lifts');
    // Its place on the table is empty while it is lifted.
    small.style.visibility = 'hidden';
}
