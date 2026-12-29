// The keys of the table. They reach it while the focus is on it or inside it.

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

    // On a button or a link the space bar and Enter belong to it, elsewhere to the table and not to the scrolling of the page.
    // A held Shift is told once, not again and again.
    table.addEventListener('keydown', key => {
        if (key.key === 'Shift' && key.repeat) {
            key.stopPropagation();
        }
        if (key.code !== 'Space' && key.key !== 'Enter') {
            return;
        }
        if (!key.target.closest('button, a, dialog')) {
            key.preventDefault();
            return;
        }
        key.stopPropagation();
        // The browser clicks a button again and again while Enter is held on it, and each click of the clock is a turn.
        if (key.repeat && key.target.closest('.clock-button')) {
            key.preventDefault();
        }
    });
}
