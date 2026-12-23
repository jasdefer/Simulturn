// The sounds of paper: whatever moves on the table plays its sound through here.

// A recording of the folder sound. The function it gives plays it once; no two sound the same.
export function paperSound(file, volume) {
    const recording = new Audio(new URL(`./sound/${file}`, import.meta.url));
    return (speed = 1) => {
        const paper = recording.cloneNode();
        paper.volume = volume;
        paper.preservesPitch = false;
        paper.playbackRate = speed + (Math.random() - 0.5) * 0.12;
        paper.play().catch(() => { });
    };
}
