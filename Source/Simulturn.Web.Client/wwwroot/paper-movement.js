// What every sheet of paper in the air has in common, whatever thing of the table it belongs to.
// How it moves is in style.css.

const lessMotion = matchMedia('(prefers-reduced-motion: reduce)');

// Whoever asked the system for less motion sees no sheet in the air.
export function paperMoves() {
    return !lessMotion.matches;
}

// Takes sheets off the page once the moving one has arrived. An animation that never runs, in a
// tab in the background, leaves nothing behind.
export function removeAfterMovement(moving, ...sheets) {
    const done = () => [moving, ...sheets].forEach(sheet => sheet.remove());
    moving.addEventListener('animationend', done, { once: true });
    setTimeout(done, 1000);
}
