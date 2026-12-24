// Synthesises every sound effect and the four looping music tracks.
let ac, out, noiseBuf;
  const hz = n => 146.83 * 2 ** (n / 12), SCALE = [0, 2, 4, 7, 9, 12, 14, 16, 19, 21];
  const TUNE = [4, -1, 5, 4, 3, -1, 2, 3, 4, -1, 3, 2, 1, -1, 0, -1, 2, -1, 3, 4, 5, -1, 7, 5, 4, 3, 2, 3, 1, -1, 0, -1];
  function tone(f, t, d, v, type = 'sine', to) { const o = ac.createOscillator(), g = ac.createGain(); o.type = type; o.frequency.setValueAtTime(f, t); if (to) o.frequency.exponentialRampToValueAtTime(to, t + d); g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(v, t + .012); g.gain.exponentialRampToValueAtTime(.0001, t + d); o.connect(g).connect(out); o.start(t); o.stop(t + d + .05); }
  function hiss(t, d, v, f, to = f, q = 1) { const s = ac.createBufferSource(), b = ac.createBiquadFilter(), g = ac.createGain(); s.buffer = noiseBuf; s.loop = true; b.type = 'bandpass'; b.Q.value = q; b.frequency.setValueAtTime(f, t); b.frequency.exponentialRampToValueAtTime(to, t + d); g.gain.setValueAtTime(v, t); g.gain.exponentialRampToValueAtTime(.0001, t + d); s.connect(b).connect(g).connect(out); s.start(t); s.stop(t + d); }
  const flute = (n, t, d) => { tone(hz(n + 12), t, d, .075, 'triangle'); tone(hz(n + 24), t, d * .7, .018); hiss(t, .06, .02, 2400); };
  const FX = { step: t => hiss(t, .05, .12, 260, 120), chip: t => hiss(t, .07, .16, 2600, 900), dart: t => { hiss(t, .3, .16, 1400, 300); tone(240, t, .25, .08, 'sawtooth', 90); }, snort: t => { tone(120, t, .3, .16, 'sawtooth', 70); hiss(t, .25, .15, 400, 200); }, jump: t => tone(300, t, .16, .12, 'triangle', 620), air: t => tone(420, t, .18, .12, 'triangle', 880), hit: t => { hiss(t, .12, .2, 900, 300); }, thud: t => { tone(170, t, .22, .4, 'sine', 48); hiss(t, .12, .25, 500, 160); }, fruit: t => [0, 4, 7].forEach((n, i) => tone(hz(n + 24), t + i * .06, .2, .09, 'triangle')), hurt: t => tone(420, t, .3, .16, 'square', 130), gate: t => { hiss(t, .9, .3, 180, 90, 2); tone(70, t, .9, .3, 'sawtooth', 48); }, wind: t => hiss(t, .5, .1, 500, 1500), leap: t => { hiss(t, 1.4, .3, 200, 2600); tone(90, t, 1, .3, 'sawtooth', 520); }, roar: t => { tone(95, t, 1.1, .3, 'sawtooth', 48); hiss(t, 1, .22, 300, 110); }, thunder: t => { hiss(t, .15, .7, 3000, 500, .5); hiss(t + .08, 2.6, .8, 240, 50, .6); tone(60, t, 1.8, .4, 'sine', 28); } };

const MUSIC = { shrine: 0, flight: 1, battle: 2, wonder: 3 }, RATE = 44100;
async function renderSound(seconds, fill, tailFrom = 0) {
  ac = new OfflineAudioContext(1, Math.ceil(seconds * RATE), RATE); out = ac.createDynamicsCompressor(); const m = ac.createGain(); m.gain.value = .55; out.connect(m).connect(ac.destination);
  noiseBuf = ac.createBuffer(1, RATE, RATE); const d = noiseBuf.getChannelData(0), r = rng(99); for (let i = 0; i < d.length; i++) d[i] = r() * 2 - 1; fill(); const s = (await ac.startRendering()).getChannelData(0).slice(Math.round(tailFrom * RATE)), peak = s.reduce((m, v) => Math.max(m, Math.abs(v)), 1e-6), k = Math.pow(.6 / peak, .7); // evens out loudness but keeps quiet sounds quieter
  return s.map(v => v * k);
}
const LENGTH = { gate: 1.1, wind: .6, leap: 1.6, roar: 1.3, thunder: 2.8, dart: .4, snort: .4 };
const renderFx = n => renderSound(LENGTH[n] || .5, () => FX[n](0.002));
// Two passes are rendered and the second is kept, so note tails wrap around and the loop has no seam.
const renderMusic = mood => { const beat = mood === 2 ? .15 : mood === 1 ? .17 : .2, len = 64 * beat; return renderSound(len * 2, () => { for (let step = 0; step < 128; step++) { const next = step * beat + .001;
      const i = step % 16, n = TUNE[step % 32];
      if (mood < 3) { if (n >= 0 && (mood === 1 || (step >> 5) % 2)) flute(SCALE[n], next, beat * 1.9); if (mood < 2) { const b = [0, 0, 12, 0, -2, 0, 10, 12, -5, -5, 7, -5, -2, -2, 10, 7][i]; tone(hz(b - 24), next, beat * .9, .1, 'sawtooth'); tone(hz(b - 24), next, beat * .8, .12, 'square'); if (i % 8 === 4) hiss(next, .13, .2, 1800, 900); } if (mood === 2 && step % 2 === 0) tone(hz([0, 1, 0, -2][(step >> 3) % 4] - 12), next, .22, .09, 'sawtooth');
        if ([0, 6, 10].includes(i)) tone(110, next, .26, .3, 'sine', 62); if ([3, 4, 8, 11, 14].includes(i)) tone(330, next, .08, .1, 'triangle', 240); if (i % 2) hiss(next, .03, .025, 6000); }
      if (step % 16 === 0) { for (const d of [-12, -5, 0]) tone(hz(d), next, beat * 17, mood === 3 ? .05 : .035, 'sawtooth'); }
    } }, len); };
