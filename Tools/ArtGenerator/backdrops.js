// Skies, mountain ranges and cloud banks.
const VW = 640, VH = 360;
// ---------- skies ----------
function skyImage(stops, streak = 1, w0 = VW, h0 = VH) { const w = w0 * D, h = h0 * D, c = cvs(w, h), g = c.getContext('2d'), im = g.createImageData(w, h), S = stops.map(([p, q]) => [p, hex(q)]), steps = HD ? 14 : 5; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x / D, Y = y / D, n = (fbm(X / 130, Y / 16, 5, HD ? 6 : 4) - .47) * .5 * streak, k = clamp(Y / h0 + n + dith(x, y) * (HD ? .012 : .035)); let i = 0; while (i < S.length - 2 && k > S[i + 1][0]) i++; const f = Math.floor(clamp((k - S[i][0]) / (S[i + 1][0] - S[i][0])) * steps + dith(x, y)) / steps; for (let q = 0; q < 3; q++) im.data[(y * w + x) * 4 + q] = lerp(S[i][1][q], S[i + 1][1][q], clamp(f)); im.data[(y * w + x) * 4 + 3] = 255; } g.putImageData(im, 0, 0); return c; }
function mountains(seed, base, amp, R, W = 960, snow = 0) {
  const H = 300, ht = Array.from({ length: W * D }, (_, i) => { const x = i / D; let a = 0, k = .55, f = 5 / W; for (let o = 0; o < 6 + D - 1; o++) { a += (1 - Math.abs(vn(x * f, 0, seed + o, 5 * 2 ** o) * 2 - 1)) * k; f *= 2; k *= .48; } return base - a * amp; }), top = x => ht[clamp(Math.round((x + .5) * D - .5), 0, W * D - 1)];
  const hf = (x, y) => { const X = (x + W) % W; return (1 - Math.abs(fbm(X / 34 + y / 60, y / 40, seed + 3, HD ? 6 : 4) * 2 - 1)) * 26 + (1 - Math.abs(vn(X / 60 - y / 90, y / 70, seed + 8) * 2 - 1)) * 30; };
  return block(W, H, hf, (x, y) => { const t = top(x); if (y < t) return null; const haze = clamp((y - t) / 500, 0, .3); return [R, (y - t < 1.5 ? 1.25 : 1) + (snow && y - t < 14 + vn(x / 5, y / 5, 3) * 26 ? .55 : 0) - haze, .05]; }, .3);
}
// Clouds at D > 1: a noise field gives how thick the cloud is, and light from the upper left fades on its way in. bias(x, y) is the thickness added at a point.
function cloudField(w0, h0, seed, R, bias, wrap = 0, size = 80) {
  const w = w0 * D, h = h0 * D, T = new Float32Array(w * h), px = q => wrap ? ((q % w) + w) % w : q, A = new Uint8ClampedArray(w * h * 4), N = new Uint8ClampedArray(w * h * 4), per = wrap ? wrap / size : 1e9;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x / D, Y = y / D; let a = 0, k = .5, f = 1; for (let i = 0; i < 6; i++) { const v = vn(X / size * f, Y / size * 1.7 * f, seed + i, per * f); a += (i > 0 ? 1 - Math.abs(v * 2 - 1) : v) * k; f *= 2; k *= .5; } T[y * w + x] = (a - .56) * 2.1 + bias(X, Y); }
  const at = (x, y) => y < 0 || (!wrap && (x < 0 || x >= w)) ? 0 : Math.max(0, T[Math.min(h - 1, y) * w + px(x)]);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = y * w + x, t = T[i]; if (t <= 0) continue; let deep = 0; for (let k = 1; k <= 12; k++) deep += at(Math.round(x - k * 1.5 * D), Math.round(y - k * 2.2 * D)) * (1.25 - k * .06);
    const q = 3 * D, gx = at(x + q, y) - at(x - q, y), gy = at(x, y + q) - at(x, y - q), gl = Math.hypot(gx, gy, .5), lit = Math.exp(-deep * .42), v = .1 + lit * .74 + (gx * .3 + gy * .5) / gl * .22 + (1 - Math.min(1, t * 5)) * .1, c = shade(R, v, x, y), a = clamp(t * 16 + dith(x, y) * .25);
    A.set([c[0], c[1], c[2], Math.round(a * 8) / 8 * 255], i * 4); N.set([128 - gx / gl * 100, 128 - gy / gl * 100, 14, 255], i * 4);
  }
  return pack(w, h, A, N);
}
function cloudBank(seed, R, W = 960, H = 150, cut = .5) { if (HD) return cloudField(W, H, seed, R, (x, y) => (y / H - .56 + (.5 - cut)) * 1.5 - (y < 14 ? (14 - y) * .06 : 0), W); const hf = (x, y) => fbm((x + W) % W / 46, y / 24, seed, 5, W / 46) * 46, edge = y => clamp(1 - y / H * 1.25) * .42; return block(W, H, hf, (x, y) => { const v = fbm(x / 46, y / 24, seed, 5, W / 46) - edge(y); return v < cut - .3 + dith(x, y) * .03 ? null : [R, 1.05 + (v - .3) * .9, .1]; }, .34); }
function puff(seed, R) { const r = rng(seed), P = []; const K = '__p' + seed; M[K] = [R, .15]; if (HD) return { ...cloudField(150, 70, seed, R, (x, y) => .62 - ((x - 75) / 66) ** 2 * .95 - ((y - 40) / 25) ** 2 * .75, 0, 40), ox: 75, oy: 38 }; for (let i = 0; i < 16; i++) { const k = i / 15, h = Math.sin(k * 3.14); P.push({ x: -52 + k * 104 + r() * 6, y: 6 - h * 14 * r(), z: r() * 8, a: 13 + h * 10, b: 9 + h * 8, c: 10, m: K }); } return sculpt(150, 70, 75, 38, P, { ao: 3, line: 0 }); }
