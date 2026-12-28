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

    // On a button or a link the space bar belongs to it, elsewhere to the table and not to the scrolling of the page.
    table.addEventListener('keydown', key => {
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
