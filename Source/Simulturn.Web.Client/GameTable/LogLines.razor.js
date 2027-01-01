// Brings the marked line of the log into sight: into the middle from far away, else as little as it
// takes to see the line before and after it, too. It scrolls the lines alone and never the page.
export function show(lines) {
    // The log can be gone by the time its script is loaded.
    const marked = lines?.querySelector('[aria-current="true"]');
    if (!marked) {
        return;
    }
    const height = marked.offsetHeight;
    const around = lines.clientHeight >= 3 * height ? height : 0;
    const highest = marked.offsetTop + height + around - lines.clientHeight;
    const lowest = marked.offsetTop - around;
    const isFar = Math.max(highest - lines.scrollTop, lines.scrollTop - lowest) > 3 * height;
    lines.scrollTop = isFar ? marked.offsetTop - (lines.clientHeight - height) / 2 : Math.min(Math.max(lines.scrollTop, highest), lowest);
}
