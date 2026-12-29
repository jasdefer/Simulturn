// The keys of the table. They reach it while the focus is on it or inside it. And the pen that draws
// what is ordered on it, and the rubber that takes it back.

export { keep, draw, rub, settle } from '../drawn-order.js';

export function listen(table) {
    // What is clicked with the mouse does not keep the focus: the next key is meant for the table
    // and not for the button clicked last. With the Tab key every button is still reached.
    table.addEventListener('mousedown', press => {
        if (press.target.closest('button') && !press.target.closest('dialog')) {
            press.preventDefault();
            table.focus({ preventScroll: true });
        }
    });

    // A window that is left hears no key go up, and Shift would still count as held on coming back.
    const left = () => {
        if (table.isConnected) {
            table.dispatchEvent(new KeyboardEvent('keyup', { key: 'Shift', bubbles: true }));
        } else {
            window.removeEventListener('blur', left);
        }
    };
    window.addEventListener('blur', left);

    // On a button or a link the space bar belongs to it, elsewhere to the table and not to the scrolling of the page.
    // A held Shift is told once, not again and again.
    table.addEventListener('keydown', key => {
        if (key.key === 'Shift' && key.repeat) {
            key.stopPropagation();
        }
        if (key.code !== 'Space') {
            return;
        }
        if (key.target.closest('button, a, dialog')) {
            key.stopPropagation();
        } else {
            key.preventDefault();
        }
    });
}
