// The sounds of an order: the strokes of the pen that draws it and the rubber that takes it back.
// They are cut out of a recording while they are played, so that a sign sounds as it is drawn.

const pen = recording('pen.wav');
const rubber = recording('rubber.wav');

// Where in the recording a stroke starts, in seconds. They take turns, so no two in a row are the same.
const strokes = [0.14, 1.22, 2.02, 2.99];
const longestStroke = 0.48;
let nextStroke = 0;

let audio = null;

// Decoded without a sound card: a browser gives one only to somebody who has clicked or pressed something.
async function recording(file) {
    try {
        const answer = await fetch(new URL(`./sound/${file}`, import.meta.url));
        return await new OfflineAudioContext(1, 1, 44100).decodeAudioData(await answer.arrayBuffer());
    } catch {
        return null;
    }
}

// Plays pieces of a recording: when, from where in it and how long in seconds, how fast and how loud.
async function play(recorded, pieces) {
    audio ??= new AudioContext();
    const sound = await recorded;
    if (sound === null) {
        return;
    }
    if (audio.state === 'suspended') {
        await audio.resume();
    }

    const now = audio.currentTime + 0.02;
    for (const { at, from, length, speed, volume } of pieces) {
        const source = audio.createBufferSource();
        source.buffer = sound;
        source.playbackRate.value = speed;
        // Faded in and out, or a cut would click.
        const loudness = audio.createGain();
        const start = now + at;
        loudness.gain.setValueAtTime(0, start);
        loudness.gain.linearRampToValueAtTime(volume, start + 0.006);
        loudness.gain.setValueAtTime(volume, start + Math.max(0.006, length - 0.03));
        loudness.gain.linearRampToValueAtTime(0, start + length);
        source.connect(loudness).connect(audio.destination);
        source.start(start, from, length * speed + 0.02);
        source.stop(start + length + 0.02);
    }
}

// One stroke after the other, each as long as it takes in milliseconds. A heavy hand sounds deeper.
export function penStrokes(count, time, heavy) {
    const every = time / 1000;
    play(pen, Array.from({ length: count }, (_, stroke) => ({
        at: stroke * every,
        from: strokes[nextStroke++ % strokes.length],
        length: Math.min(every + 0.03, longestStroke),
        speed: (heavy ? 0.72 : 1.15) + Math.random() * 0.12,
        volume: heavy ? 0.5 : 0.38
    }))).catch(() => { });
}

export function rubberStroke() {
    play(rubber, [{ at: 0, from: 0.1 + Math.random() * 1.3, length: 0.3, speed: 1.1, volume: 0.24 }]).catch(() => { });
}
