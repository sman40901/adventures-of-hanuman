// Pixel-art generators. Every sprite is sculpted from 3D volumes, then reduced to a few dithered shades.
// Each sprite carries a second image with its surface direction, so torches and the sun light it in real time.
const TAU = Math.PI * 2, clamp = (v, a = 0, b = 1) => v < a ? a : v > b ? b : v, lerp = (a, b, k) => a + (b - a) * k, ease = k => k * k * (3 - 2 * k);
const rng = s => () => (s = (s * 16807) % 2147483647) / 2147483647;
const BAYER = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5].map(v => (v + .5) / 16 - .5), dith = (x, y) => BAYER[(y & 3) * 4 + (x & 3)];
const hex = s => [1, 3, 5].map(i => parseInt(s.slice(i, i + 2), 16)), ramp = s => s.split(' ').map(c => hex('#' + c));
const M = {
  skin: [ramp('2a0f16 6b2f22 a9583a d98c58 ffcf94'), .12], skinD: [ramp('1d0a14 4a1f20 7d3c2e a9643f d99a66'), .08], face: [ramp('4a1d1c 98503a d08a5e f0b88a ffe6c2'), .1], hair: [ramp('12060c 2e1216 552418 8c4522 d08a45'), .25],
  cloth: [ramp('2c0a18 6e1722 b5341f e8692a ffb75a'), .1], sash: [ramp('3a1408 8a3f10 d4801c ffc04a fff0b0'), .2], gold: [ramp('2f1508 7a3f0e c98318 ffcf4a fffbd0'), 1], ruby: [ramp('30040c 7c0a1c c81f30 ff5a50 ffd0c0'), 1], gem: [ramp('06203a 0b5a80 1ea6c0 74e6e0 ffffff'), 1], white: [ramp('5a4a5a 9a8a90 d8ccc4 f8f0e0 ffffff'), .5], black: [ramp('08040a 0c060e 140a14 1e1020 382a40'), .6], maw: [ramp('16030a 3a0814 6a1220 9a2430 c84a48'), .3],
  stone: [ramp('10111f 2c2e44 565b70 8b909e cdd0cc'), .12], sand: [ramp('190e1a 46293a 80543f b98a58 efd09a'), .1], slate: [ramp('0b0c1a 1c1f38 343a58 545d78 7f8a9c'), .08], moss: [ramp('0c1a16 1c3a24 3a6030 6d8c3c b4c060'), .05], wood: [ramp('180a10 3e1e1a 6e3c24 a26838 d8a45c'), .1],
  boar: [ramp('120a12 2f1c24 56363a 865a50 c0947a'), .15], tusk: [ramp('5a3a34 a08060 d8c090 f8ecc8 ffffff'), .6], bird: [ramp('0c0a16 26223c 4a4668 7c7aa0 c0c0dc'), .3], beak: [ramp('4a1a08 9a4a10 e08a20 ffc850 fff0b0'), .5], rahu: [ramp('0a0618 221444 443080 7058b4 b8a0ec'), .55], smoke: [ramp('06030f 140a2a 281650 442a78 7050a8'), .1], ele: [ramp('3a3c5c 7078a0 a8b0cc dce0ee ffffff'), .25], blue: [ramp('08102c 102c68 2458a8 5090d8 b0d8ff'), .2], iron: [ramp('0a0c16 24283a 4c5468 848e9e dce4e8'), .9], vaj: [ramp('8a6a20 e0b040 fff080 ffffff ffffff'), 1], leaf: [ramp('0c1a16 1c4a24 3f7a2c 86ac38 dcdc70'), .15], mango: [ramp('4a1408 a83c10 f08020 ffc038 fff4a0'), .7],
};
const cvs = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
const shade = (R, v, x, y) => { const q = clamp(v + dith(x, y) * .13) * 4, i = Math.min(3, q | 0), f = q - i, k = f < .3 ? 0 : f > .7 ? 1 : .5; return [0, 1, 2].map(n => R[i][n] + (R[i + 1][n] - R[i][n]) * k); };
function pack(w, h, A, N, ox = 0, oy = 0) {
  const mk = (D, flip, nrm) => { const c = cvs(w, h), g = c.getContext('2d'), im = g.createImageData(w, h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const s = (y * w + (flip ? w - 1 - x : x)) * 4, d = (y * w + x) * 4; for (let i = 0; i < 4; i++) im.data[d + i] = D[s + i]; if (nrm && flip) im.data[d] = 255 - D[s]; } g.putImageData(im, 0, 0); return c; };
  return { w, h, ox, oy, a: mk(A, 0), n: mk(N, 0, 1), af: mk(A, 1), nf: mk(N, 1, 1) };
}
// prims: capsule [x,y,z,r, x,y,z,r, mat] or ellipsoid {x,y,z,a,b,c,t,m}; ox,oy = where 0,0 sits
function sculpt(w, h, ox, oy, prims, o = {}) {
  const n = w * h, Z = new Float32Array(n).fill(-1e9), X = new Float32Array(n), Y = new Float32Array(n), T = new Array(n).fill(null), S = o.s || 1;
  const put = (i, z, nx, ny, m) => { if (z > Z[i]) { Z[i] = z; X[i] = nx; Y[i] = ny; T[i] = m; } };
  const ell = (cx, cy, cz, a, b, c, t, m) => { const R = Math.max(a, b) + 1, ct = Math.cos(t), st = Math.sin(t); for (let y = Math.max(0, Math.floor(cy - R)); y <= Math.min(h - 1, cy + R); y++) for (let x = Math.max(0, Math.floor(cx - R)); x <= Math.min(w - 1, cx + R); x++) { const dx = x + .5 - cx, dy = y + .5 - cy, u = (dx * ct + dy * st) / a, v = (-dx * st + dy * ct) / b, q = 1 - u * u - v * v; if (q <= 0) continue; const s = Math.sqrt(q), nu = u / a, nv = v / b, nz = s / c, l = Math.hypot(nu, nv, nz); put(y * w + x, cz + c * s, (nu * ct - nv * st) / l, (nu * st + nv * ct) / l, m); } };
  for (const p of prims) {
    if (!Array.isArray(p)) { ell(p.x * S + ox, p.y * S + oy, (p.z || 0) * S, p.a * S, p.b * S, (p.c || Math.min(p.a, p.b)) * S, p.t || 0, p.m); continue; }
    const [x0, y0, z0, r0, x1, y1, z1, r1, m] = p, len = Math.hypot(x1 - x0, y1 - y0, z1 - z0) * S, k = Math.max(1, Math.ceil(len / Math.max(.5, Math.min(r0, r1) * S * .16)));
    for (let i = 0; i <= k; i++) { const q = i / k, r = lerp(r0, r1, q) * S; if (r > .2) ell(lerp(x0, x1, q) * S + ox, lerp(y0, y1, q) * S + oy, lerp(z0, z1, q) * S, r, r, r, 0, m); }
  }
  const A = new Uint8ClampedArray(n * 4), N = new Uint8ClampedArray(n * 4), reach = o.ao || 2;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = y * w + x, d = i * 4;
    if (!T[i]) { if (o.line !== 0) for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const p = x + a, q = y + b; if (p >= 0 && q >= 0 && p < w && q < h && T[q * w + p]) { A.set([12, 5, 14, 255], d); N.set([128, 128, 0, 255], d); break; } } continue; }
    let occ = 0; for (const [a, b] of [[reach, 0], [-reach, 0], [0, reach], [0, -reach], [1, 1], [-1, -1], [1, -1], [-1, 1]]) { const p = x + a, q = y + b; if (p >= 0 && q >= 0 && p < w && q < h && T[q * w + p]) occ += clamp((Z[q * w + p] - Z[i]) / (3 * S) - .12, 0, .5); }
    const [R, gl] = M[T[i]], nz = Math.sqrt(Math.max(0, 1 - X[i] ** 2 - Y[i] ** 2)), l = X[i] * -.42 + Y[i] * -.62 + nz * .66;
    let v = .3 + l * .5 - occ * .3; if (gl > .4) v += Math.max(0, l - .72) * 1.6 - (l < .25 ? .12 : 0); const c = shade(R, v, x, y); A.set([c[0], c[1], c[2], 255], d); N.set([128 + X[i] * 126, 128 + Y[i] * 126, gl * 225, 255], d);
  }
  for (const [x, y, c, bw = 1, bh = 1] of o.dots || []) for (let q = 0; q < bh; q++) for (let p = 0; p < bw; p++) { const i = (Math.round(y * S + oy) + q) * w + Math.round(x * S + ox) + p; if (i >= 0 && i < n && (T[i] || o.freeDots)) { A.set([...hex(c), 255], i * 4); N.set([128, 128, 40, 255], i * 4); } }
  return pack(w, h, A, N, ox, oy);
}
// Heightfield image: hf(x,y) height, mat(x,y) -> [ramp, brightness, gloss] or null
function relief(w, h, hf, mat, bump = 1) {
  const A = new Uint8ClampedArray(w * h * 4), N = new Uint8ClampedArray(w * h * 4);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const q = mat(x, y); if (!q) continue; const dx = (hf(x + 1, y) - hf(x - 1, y)) * bump, dy = (hf(x, y + 1) - hf(x, y - 1)) * bump, l = Math.hypot(dx, dy, 1), nx = -dx / l, ny = -dy / l, li = nx * -.45 + ny * -.65 + .62 / l, c = shade(q[0], .12 + li * .55 * q[1] + (q[1] - 1) * .25, x, y), d = (y * w + x) * 4; A.set([c[0], c[1], c[2], 255], d); N.set([128 + nx * 126, 128 + ny * 126, (q[2] || .1) * 225, 255], d); }
  return [A, N];
}
// noise
const hash = (x, y, s = 0) => { let n = Math.imul(x | 0, 374761393) + Math.imul(y | 0, 668265263) + Math.imul(s, 1274126177); n = Math.imul(n ^ n >>> 13, 1274126177); return ((n ^ n >>> 16) >>> 0) / 4294967296; };
const vn = (x, y, s, px = 1e9) => { const X = Math.floor(x), Y = Math.floor(y), u = ease(x - X), v = ease(y - Y), w = q => ((q % px) + px) % px; return lerp(lerp(hash(w(X), Y, s), hash(w(X + 1), Y, s), u), lerp(hash(w(X), Y + 1, s), hash(w(X + 1), Y + 1, s), u), v); };
const fbm = (x, y, s, o = 4, px = 1e9) => { let a = 0, k = .5; for (let i = 0; i < o; i++) { a += vn(x, y, s + i, px) * k; x *= 2; y *= 2; px *= 2; k *= .5; } return a; };

// ---------- Hanuman as a child: strong, stocky, monkey-faced ----------
const P2 = (x, y, a, l) => [x + Math.sin(a) * l, y + Math.cos(a) * l];
function heroPrims(o) {
  const { l1, l2, a1, a2, lean = 0, bob = 0, hr = 0, tail = 0, mouth = 0, rot = 0, tw = 0, curl = 1, stone } = o, P = [], cs = Math.cos(lean), sn = Math.sin(lean);
  const hip = [0, -27 + bob], T = (x, y) => [hip[0] + x * cs - y * sn, hip[1] + x * sn + y * cs]; // torso frame, y up is negative
  const cap = (a, za, ra, b, zb, rb, m) => P.push([a[0], a[1], za, ra, b[0], b[1], zb, rb, m]), el = (c, z, a, b, d, t, m) => P.push({ x: c[0], y: c[1], z, a, b, c: d, t, m });
  // tail
  let q = T(-5, -1), an = -1.5 + tail * .3; for (let i = 0; i < 15; i++) { an += (i < 5 ? -.02 : -.2) * curl + Math.sin(tail + i * .55) * .07; const e = P2(q[0], q[1], an, 3.1); cap(q, -5, lerp(2.5, 1.7, i / 14), e, -5, lerp(2.5, 1.7, (i + 1) / 14), 'skin'); q = e; } el(q, -4, 3.4, 3.4, 3, 0, 'cloth'); el(P2(q[0], q[1], an, 3), -4, 2.4, 2.4, 2, 0, 'sash');
  const leg = (z, [t, s], d) => { const h = [hip[0] + (z > 0 ? 1.4 : -1.4), hip[1]], k = P2(h[0], h[1], t, 12), f = P2(k[0], k[1], s, 11.5), sk = d ? 'skinD' : 'skin', mid = P2(k[0], k[1], s, 3.6); cap(h, z, 5.4, k, z, 3.7, sk); el(k, z + .8, 3.5, 3.5, 3.5, 0, sk); el([mid[0] - Math.cos(s) * .9, mid[1] + Math.sin(s) * .9], z, 3.7, 5, 3.7, -s, sk); cap(k, z, 3.2, f, z, 2.2, sk); cap(P2(k[0], k[1], s, 9.4), z, 3, P2(k[0], k[1], s, 10.2), z, 3, 'gold'); const g = s * .75; cap([f[0] - .6, f[1] + 1], z, 2.5, [f[0] + Math.cos(g) * 5.4, f[1] + 1.7 - Math.sin(g) * 5.4], z + .6, 2, sk); const th = P2(h[0], h[1], t, 7); cap(h, z + .3, 6.6, th, z + .3, 5.7, 'cloth'); };
  leg(-4, l2, 1); 
  const arm = (z, [u, f], d) => { const s = T(z > 0 ? 1.2 + tw : -1.6 - tw, -20.5), e = P2(s[0], s[1], u, 10), h = P2(e[0], e[1], f, 9.5), sk = d ? 'skinD' : 'skin', bi = P2(s[0], s[1], u, 5); el(s, z, 4.7, 4.5, 4.4, 0, sk); cap(s, z, 3.8, e, z + .6, 2.8, sk); el([bi[0] + Math.cos(u) * .8, bi[1] - Math.sin(u) * .8], z + .6, 3.4, 4.3, 3.2, -u, sk); cap(P2(s[0], s[1], u, 5.8), z + .5, 3.9, P2(s[0], s[1], u, 6.7), z + .5, 3.8, 'gold'); cap(e, z + .6, 3.1, h, z + 1, 2.2, sk); el(P2(e[0], e[1], f, 2.8), z + .8, 3.2, 3.8, 3, -f, sk); cap(P2(e[0], e[1], f, 7), z + 1, 3, P2(e[0], e[1], f, 8.4), z + 1, 3, 'gold'); el(P2(e[0], e[1], f, 11.4), z + 1.4, 3.1, 3, 2.8, 0, sk); if (stone && z > 0) el(P2(e[0], e[1], f, 14), z + 2, 4, 3.6, 4, 0, 'stone'); };
  arm(-7, a2, 1);
  // trunk
  el(T(0, 0), 0, 6.8, 5.8, 6.4, lean, 'cloth'); el(T(.4, -7), 0, 5.8, 6.6, 5.4, lean, 'skin'); el(T(0, -15.5), 0, 8, 7.4, 6.6, lean, 'skin'); el(T(4.2, -16.5), 3.4, 4.2, 3.6, 3.6, lean + .1, 'skin'); el(T(-1.6, -16), 4, 3.4, 3.4, 3, lean, 'skin');
  for (const [x, y] of [[3.6, -10.4], [3.8, -7.2], [3.5, -4.2]]) { el(T(x, y), 3.8, 1.9, 1.5, 1.8, lean, 'skin'); el(T(x - 3.3, y), 4.1, 1.7, 1.5, 1.7, lean, 'skin'); }
  cap(T(-6.2, -2.6), 1.6, 2, T(1, -1.8), 5.8, 1.9, 'gold'); cap(T(1, -1.8), 5.8, 1.9, T(6.6, -2.8), 1.6, 2, 'gold'); el(T(3, -1.6), 6.4, 2.4, 2.4, 1.8, 0, 'ruby'); cap(T(3, 0), 5.4, 2.2, [T(3, 0)[0] - tw * 2 - sn * 3, T(3, 0)[1] + 10], 5, 2.7, 'sash');
  leg(4, l1, 0);
  for (let i = 0; i < 7; i++) { const k = i / 6 * Math.PI; el(T(-4.6 + i * 1.65, -20.5 + Math.sin(k) * 4.4), 4.6 + Math.sin(k) * 2, 1.5, 1.5, 1.4, 0, 'gold'); } el(T(.8, -14.4), 7, 1.9, 2.1, 1.4, 0, 'ruby');
  // head
  const N = T(.8, -24), H = lean + hr, hc = [N[0] + Math.sin(H) * 8 + 1, N[1] - Math.cos(H) * 8], hT = (x, y) => [hc[0] + x * Math.cos(H) - y * Math.sin(H), hc[1] + x * Math.sin(H) + y * Math.cos(H)];
  cap(T(.4, -21), 0, 4, N, 0, 3.8, 'skin'); el(hc, 0, 9, 9, 8.6, 0, 'skin'); el(hT(5, 3 + mouth), 2, 6.4, 5 + mouth, 6, H + .05, 'face'); el(hT(9.2, 1.4), 2.2, 2.8, 2.1, 3.2, H, 'face'); el(hT(4.8, -1.6), 4.4, 4.2, 3.4, 4, H, 'face'); cap(hT(2.2, -4.4), 6.2, 1.7, hT(9, -4), 3.6, 1.6, 'skin');
  if (mouth > .4) el(hT(8, 5.4 + mouth * .4), 6.4, 2.7, .7 + mouth * .75, 2.4, H, 'maw'); else cap(hT(6, 5.6), 6.2, .8, hT(10.6, 5), 3.4, .6, 'skinD');
  el(hT(-3.4, 1.6), 7, 2.8, 3.6, 2, H, 'skin'); el(hT(-3.2, 2), 8.2, 1.5, 2.1, 1.2, H, 'face'); el(hT(-3.4, 6.4), 8, 1.9, 1.9, 1.4, 0, 'gold');
  for (const [x, y, z, r] of [[-3, -6.4, 0, 7.4], [2.6, -7.6, 0, 6.2], [-7, -1.4, 0, 6], [-8, 4, -1, 4.6], [6.6, -6.4, 1, 3.2], [-1, -6.6, 5, 4.4], [-5, -2.6, 5, 4], [-8.4, 8.6, -2, 3.4], [3.4, -7, 4.6, 3.2], [-10.8, -4, -1, 3.4], [-5, -11.4, -1, 3.2]]) el(hT(x, y), z, r, r * .92, r * .9, 0, 'hair');
  cap(hT(-6, -4), 7, 1.1, hT(1.6, -6), 8, 1.1, 'gold'); cap(hT(1.6, -6), 8, 1.1, hT(8.6, -6), 3.6, 1.1, 'gold'); el(hT(5, -7), 6.6, 1.9, 2.2, 1.6, 0, 'ruby');
  arm(7, a1, 0);
  const dots = [], ey = hT(5, -1.6), e2 = hT(9.2, -1.6); dots.push([ey[0] - 1.4, ey[1] - .5, '#fff4dc', 3, 2], [ey[0] + .4, ey[1] - .5, '#1a0610', 1, 2], [ey[0] - 1.4, ey[1] - 1.4, '#2a0c12', 4, 1], [e2[0] - .6, e2[1] - .5, '#fff4dc', 1, 2], [e2[0] + .2, e2[1] - .5, '#1a0610', 1, 2]);
  return [P, dots];
}
function hero(o, w = 84, h = 84) { const [P, dots] = heroPrims(o), ox = w >> 1, oy = o.oy ?? 80; if (o.rot) { const c = Math.cos(o.rot), s = Math.sin(o.rot), py = -34, R = (x, y) => [x * c - (y - py) * s, x * s + (y - py) * c + py]; for (const p of P) if (Array.isArray(p)) { [p[0], p[1]] = R(p[0], p[1]); [p[4], p[5]] = R(p[4], p[5]); } else { [p.x, p.y] = R(p.x, p.y); p.t = (p.t || 0) + o.rot; } for (const d of dots) [d[0], d[1]] = R(d[0], d[1]); } return sculpt(w, h, ox, oy, P, { dots }); }
function heroSet() {
  const F = {}, run = i => { const p = i / 10 * TAU, w = Math.sin(p), c = Math.cos(p); return { l1: [w * .85 + .08, w * .85 - Math.max(0, c) * 1.25 - .1], l2: [-w * .85 + .08, -w * .85 - Math.max(0, -c) * 1.25 - .1], a1: [-w * .8, -w * .8 + 1.2], a2: [w * .8, w * .8 + 1.2], bob: -Math.abs(c) * 2.4 + 1, lean: .2, hr: -.14, tail: p, tw: -w }; };
  F.idle = [0, 1, 2, 3].map(i => { const s = Math.sin(i / 4 * TAU); return hero({ l1: [.2, -.06], l2: [-.24, -.34], a1: [.22, .75 + s * .05], a2: [-.4, .2], bob: s * .5, tail: i / 4 * TAU, lean: .04 }); });
  F.run = Array.from({ length: 10 }, (_, i) => hero(run(i))); F.jump = [hero({ l1: [1.15, -.35], l2: [-.15, -1], a1: [2.3, 2.7], a2: [-1.1, -.4], lean: .16, hr: -.2, tail: 1, mouth: .8 })]; F.fall = [hero({ l1: [.7, .05], l2: [-.35, -.9], a1: [1.9, 2.5], a2: [-1.8, -2.4], tail: 3, hr: .1, mouth: .8 })];
  F.throw = [{ a1: [-2.2, -2.9], a2: [1.1, 1.5], lean: -.12, tw: -2, stone: 1 }, { a1: [2.9, 2.4], a2: [.4, .8], lean: .08, stone: 1 }, { a1: [1.5, 1.5], a2: [-.7, -.2], lean: .28, tw: 2 }, { a1: [.9, 1.1], a2: [-.6, 0], lean: .2, tw: 1 }].map((q, i) => hero({ l1: [.5, .02], l2: [-.45, -.65], mouth: 1.2, hr: -.05, tail: i, ...q }));
  F.climb = [0, 1, 2, 3].map(i => { const s = Math.sin(i / 4 * TAU); return hero({ l1: [.75 + s * .45, -.5 - s * .3], l2: [.75 - s * .45, -.5 + s * .3], a1: [2.4 + s * .4, 2.9], a2: [2.4 - s * .4, 2.9], hr: -.15, tail: i }); });
  F.hurt = [hero({ l1: [.8, .1], l2: [.2, -.3], a1: [1.4, 1.9], a2: [-1.7, -2.2], lean: -.35, hr: -.2, mouth: 1.6, tail: 2 })];
  F.fly = [0, 1, 2, 3].map(i => { const s = Math.sin(i / 4 * TAU); return hero({ l1: [-.1 + s * .12, -.35], l2: [.12 - s * .12, -.3], a1: [2.75, 3], a2: [-.35, -.7], hr: -1, rot: 1.2, tail: i / 4 * TAU, curl: .15, mouth: .6, oy: 76 }, 110, 90); });
  F.spin = Array.from({ length: 8 }, (_, i) => hero({ l1: [1.6, -.7], l2: [1.3, -1], a1: [1.2, 2], a2: [.9, 1.8], lean: .5, hr: .2, rot: i / 8 * TAU, tail: 0, curl: 1.4, mouth: 1, oy: 78 }, 110, 90));
  return F;
}

// ---------- creatures ----------
function boar(i, st) {
  const p = i / 6 * TAU, P = [], leg = (x, z, q) => { const s = Math.sin(p + q) * (st ? .9 : .45), k = P2(x, -13, s, 7), f = P2(k[0], k[1], s - Math.max(0, Math.cos(p + q)) * .9, 6.4); P.push([x, -14, z, 4.6, k[0], k[1], z, 2.8, 'boar'], [k[0], k[1], z, 2.6, f[0], f[1], z, 1.7, 'boar'], [f[0], f[1], z, 1.9, f[0] + 1.6, f[1] + .8, z, 1.7, 'black']); };
  leg(-12, -4, 0); leg(12, -4, 2.2); P.push({ x: -9, y: -20, z: 0, a: 11, b: 10, c: 8.5, m: 'boar' }, { x: 2, y: -22, z: 0, a: 12, b: 10.6, c: 9, m: 'boar' }, { x: 12, y: -22, z: 0, a: 10.6, b: 11.4, c: 9, m: 'boar' }, { x: 11, y: -19, z: 6, a: 5.6, b: 7.4, c: 4, t: .3, m: 'boar' }, { x: -11, y: -17, z: 6, a: 5.4, b: 6.6, c: 4, m: 'boar' }); leg(-13, 5, 1.5); leg(11, 5, 3.6);
  for (let j = 0; j < 14; j++) P.push([-14 + j * 2.5, -29 - Math.sin(j / 13 * 3.1) * 3, 0, 1.7, -17 + j * 2.5, -35 - Math.sin(j / 13 * 3.1) * 4, 0, .5, 'black']);
  P.push([19, -21, 0, 8, 27, -17, 0, 5.4, 'boar'], [27, -17, 0, 5, 33, -14, 0, 3.8, 'boar'], { x: 35, y: -14, z: .6, a: 2, b: 3.7, c: 3, m: 'skinD' }, [24, -22, 5, 2, 29, -20, 4, 1.4, 'boar'], [17, -28, 4, 3, 13, -34, 4, .8, 'skinD'], [28, -12, 4, 1.7, 33, -13, 5.4, 1.4, 'tusk'], [33, -13, 5.4, 1.4, 34, -20, 5.4, .6, 'tusk'], [-20, -23, 0, 1, -25, -19 + Math.sin(p) * 2, 0, .9, 'black']);
  return sculpt(80, 48, 36, 46, P, { dots: [[24.6, -21, '#ffd23c', 2, 1], [25.6, -21, '#d02010'], [24, -22, '#0c040a', 4, 1], [36, -15, '#1a0610'], [36, -13, '#1a0610']] });
}
function vulture(i) {
  const f = Math.sin(i / 6 * TAU), P = [], wing = (z, s) => { for (let j = 0; j < 8; j++) { const k = j / 7, a = f * (.95 - k * .25) * s; P.push([2 - j, -2, z, 2.6, -2 - k * 14, -4 - Math.sin(a) * (15 + k * 3), z * 2, 1.9, 'bird'], [-2 - k * 14, -4 - Math.sin(a) * (15 + k * 3), z * 2, 1.9, -8 - k * 20, -3 - Math.sin(a * 1.25) * (26 - k * 6) + k * 4, z * 3, .8, 'bird']); } };
  wing(-4, .8); P.push({ x: 0, y: 0, z: 0, a: 11, b: 6, c: 6, t: .15, m: 'bird' }, [-9, 1, 0, 3.6, -20, 5, 0, 2, 'bird'], [8, -1, 0, 3, 14, -6, 0, 2.6, 'skinD'], { x: 7, y: -2, z: 0, a: 4.2, b: 4.2, c: 5, m: 'white' }, { x: 16, y: -7, z: 0, a: 4, b: 3.7, c: 3.6, m: 'skinD' }, [19, -6, 0, 2.2, 24, -5, 0, 1.4, 'beak'], [24, -5, 0, 1.4, 25, -1.6, 0, .6, 'beak'], [2, 5, 2, 1.4, 5, 10, 2, 1, 'beak']); wing(4, 1);
  return sculpt(80, 76, 40, 40, P, { dots: [[16.6, -8, '#ffe040', 2, 1], [17.4, -8, '#200a10']] });
}
function anjanaS(i) {
  const s = Math.sin(i / 4 * TAU) * 3, P = [], e = (x, y, z, a, b, c, t, m) => P.push({ x, y, z, a, b, c, t, m });
  P.push([-3, -66, -4, 5, -11, -34, -5, 5, 'cloth'], [-11, -34, -5, 5, -13 - s * .5, -8, -5, 5.6, 'cloth'], [-3 - s, -3, -2, 2.4, 3 - s, -2, -2, 2, 'face'], [3 + s, -3, 3, 2.4, 9 + s, -2, 3, 2, 'face'], [0, -40, 0, 7, -2 - s * .6, -6, 0, 7.6, 'sash'], [1, -38, 1, 7, 3 + s * .6, -6, 2, 7, 'sash'], [-9 - s * .6, -4, 6, 1.6, 9 + s * .6, -4, 8, 1.6, 'gold']);
  e(0, -44, 0, 6, 7, 5.4, 0, 'skin'); e(1, -53, 0, 6.4, 6.6, 5.4, 0, 'cloth'); P.push([-5, -57, 4, 2.6, 6, -42, 6, 2.8, 'sash'], [2, -56, 5, 2.7, 7, -48, 6, 2.2, 'skin'], [7, -48, 6, 2.2, 14, -46, 6, 1.7, 'skin'], [11, -47, 6, 2.2, 12.4, -46.6, 6, 2.2, 'gold']);
  e(16, -44, 5, 8, 5, 6, 0, 'wood'); for (const [x, y] of [[12, -49], [17, -50], [21, -48]]) e(x, y, 7, 3.3, 3.3, 3, 0, 'mango');
  P.push([0, -60, 0, 2.6, 1, -64, 0, 2.6, 'face']); e(2, -69, 0, 5.6, 6.6, 5.6, 0, 'face'); e(-1.6, -71.6, 0, 6.6, 6.6, 6.4, 0, 'black'); e(-7, -69, 0, 4, 4.4, 4, 0, 'black'); e(-3, -72, -2, 7.6, 7.6, 6, 0, 'cloth'); P.push([-8, -72, 1, 3, -8, -58, 0, 4, 'cloth']); e(-.4, -66, 5.4, 1.2, 1.8, 1, 0, 'gold');
  return sculpt(64, 84, 28, 82, P, { dots: [[4, -70, '#1a0610', 2, 1], [5.6, -72.6, '#d02030']] });
}
const mangoS = () => sculpt(20, 22, 9, 13, [{ x: 0, y: 0, z: 0, a: 6.6, b: 7.4, c: 6, t: .4, m: 'mango' }, [0, -7, 0, .9, 1, -10, 0, .7, 'wood'], { x: 4.6, y: -9, z: 1, a: 4.6, b: 1.9, c: 1.6, t: -.35, m: 'leaf' }]);
const gemS = m => { const h = (x, y) => { const a = Math.abs(x - 8), b = Math.abs(y - 8); return a + b > 7 ? 0 : a + b < 3.4 ? 5 : (7 - a - b) * 1.5 + (a > b ? 1 : 0); }; return pack(17, 17, ...relief(17, 17, h, (x, y) => Math.abs(x - 8) + Math.abs(y - 8) <= 7.5 ? [M[m][0], 1.3, 1] : null, .7)); };
const stoneS = i => sculpt(14, 14, 7, 7, [{ x: 0, y: 0, z: 0, a: 4.8, b: 4, c: 4, t: i * .8, m: 'stone' }, { x: Math.cos(i * .8) * 2, y: Math.sin(i * .8) * 2, z: 1, a: 3, b: 3, c: 3, m: 'stone' }]);
const makara = o => { const P = [{ x: 0, y: 0, z: -4, a: 15, b: 15, c: 6, m: 'stone' }]; for (let i = 0; i < 14; i++) { const a = i / 14 * TAU; P.push({ x: Math.cos(a) * 14, y: Math.sin(a) * 14, z: 0, a: 3.4, b: 3.4, c: 3.4, m: 'gold' }); } P.push({ x: 0, y: -2, z: 4, a: 10, b: 9, c: 7, m: 'stone' }, { x: -4, y: -5, z: 9, a: 3.4, b: 2.8, c: 3, m: 'stone' }, { x: 4, y: -5, z: 9, a: 3.4, b: 2.8, c: 3, m: 'stone' }, [0, -2, 10, 3, 0, 3, 13, 2.6, 'stone'], { x: 0, y: 7.4, z: 9, a: 6, b: o ? 4.6 : 2, c: 3, m: 'maw' }, [-5, 5, 11, 1.2, -5, 9, 11, .5, 'tusk'], [5, 5, 11, 1.2, 5, 9, 11, .5, 'tusk'], [-8, -10, 3, 2.4, -12, -16, 3, .8, 'gold'], [8, -10, 3, 2.4, 12, -16, 3, .8, 'gold']); return sculpt(40, 40, 20, 20, P, { dots: [[-5, -5.4, o ? '#ff8020' : '#e0a030', 2, 2], [3.4, -5.4, o ? '#ff8020' : '#e0a030', 2, 2]] }); };
function rahuS(j, hurt) {
  const P = [], q = j * 20, e = (x, y, z, a, b, c, t, m) => P.push({ x, y, z, a, b, c, t, m }), s = hurt ? 'white' : 'rahu';
  for (const [x, y, r] of [[40, -40, 22], [54, -20, 24], [58, 6, 22], [22, -56, 20], [0, -60, 18], [48, 28, 18]]) e(x, y, -20, r, r, r * .8, 0, 'smoke'); for (let i = 0; i < 16; i++) e(52 + Math.sin(i * 2.4) * 16, -50 + i * 6.4, -2, 9, 9, 7, 0, 'black');
  e(6, -16, 0, 48, 42, 40, 0, s); e(-8, 24 + q, -4, 36, 16, 30, -.08, s); e(-26, 32 + q, 8, 16, 9, 14, 0, s); e(-4, 12 + q * .5, 14, 36, 8 + q * .62, 20, 0, 'maw'); e(-10, 24 + q * .9, 26, 18, 5, 8, 0, 'ruby');
  e(-34, -6, 22, 12, 10, 14, 0, s); e(-40, -2, 28, 7, 6, 8, 0, s); e(-31, -1, 33, 4.6, 4, 5, 0, s); e(-12, 0, 30, 15, 10, 9, .1, s); e(12, 2, 28, 18, 13, 10, .2, s); e(-30, -36, 24, 17, 10, 12, .2, s); e(2, -38, 28, 20, 10, 12, -.15, s);
  e(-29, -23, 33, 8, 6, 5, .2, 'beak'); e(-1, -23, 37, 10, 7, 5, -.15, 'beak'); e(-31, -23, 37, 3, 3.8, 2.4, 0, 'ruby'); e(-4, -23, 41, 3.6, 4.6, 2.4, 0, 'ruby'); e(-32, -23, 39.4, 1.2, 3, 1, 0, 'black'); e(-5, -23, 43.4, 1.4, 3.6, 1, 0, 'black'); P.push([-44, -30, 28, 3.4, -20, -29, 40, 4, 'black'], [-14, -28, 42, 4.4, 14, -39, 36, 3, 'black']);
  for (const [x, l, r] of [[-38, 17, 3.6], [-28, 9, 3], [-19, 9, 3], [-10, 9, 3], [0, 9, 3], [10, 17, 3.8], [20, 8, 3]]) P.push([x, 7, 30, r, x - 1, 7 + l, 32, .7, 'tusk']); for (const [x, l] of [[-32, 13], [-22, 7], [-13, 7], [-4, 7], [6, 12]]) P.push([x, 27 + q, 26, 3, x, 27 + q - l, 30, .7, 'tusk']);
  P.push([-46, -46, 18, 4.4, 36, -54, 18, 4.4, 'gold']); for (const [x, h] of [[-40, 18], [-22, 26], [-4, 36], [14, 27], [31, 18]]) { P.push([x, -50, 18, 6, x + 1, -50 - h, 14, 1, 'gold']); e(x, -54, 24, 3.4, 4, 3, 0, 'ruby'); } e(42, 2, 20, 8, 13, 6, 0, s); e(42, 20, 22, 7, 7, 4, 0, 'gold'); e(42, 20, 26, 3, 3, 2.4, 0, 'ruby');
  for (const x of [-20, -13, -6]) P.push([x, -46, 34, .9, x + 4, -46, 36, .9, 'white']);
  return sculpt(172, 190, 72, 104, P, { ao: 3 });
}
function indraS() {
  const P = [], e = (x, y, z, a, b, c, t, m) => P.push({ x, y, z, a, b, c, t, m }), leg = (x, z) => P.push([x, 14, z, 12, x - 1, 40, z, 9, 'ele'], [x - 1, 40, z, 9, x - 2, 58, z, 10, 'ele'], [x - 5, 63, z + 6, 3, x + 3, 63, z + 6, 3, 'tusk'], [x - 10, 50, z, 3, x + 7, 50, z, 3, 'gold']);
  leg(-26, -14); leg(34, -14); e(8, 0, 0, 46, 30, 26, 0, 'ele'); e(-22, -6, 4, 26, 28, 24, 0, 'ele'); e(36, 4, 4, 24, 26, 24, 0, 'ele'); leg(-32, 14); leg(28, 14); P.push([56, -10, 0, 3, 64, 24, 0, 1.6, 'ele'], { x: 64, y: 28, z: 0, a: 3, b: 5, c: 3, m: 'black' });
  e(6, -10, 12, 27, 24, 18, 0, 'cloth'); for (let i = 0; i < 10; i++) e(-18 + i * 5.4, 12 + Math.sin(i / 9 * 3.14) * 4, 28, 2.6, 3.4, 2.4, 0, 'gold'); P.push([-20, -26, 14, 2.4, 34, -26, 14, 2.4, 'gold']); e(6, -8, 29, 6, 6, 3, 0, 'gold');
  e(-54, -20, 8, 23, 24, 20, 0, 'ele'); e(-58, -34, 10, 14, 11, 14, 0, 'ele'); e(-36, -14, 24, 14, 20, 5, .25, 'ele'); e(-37, -13, 27, 9, 14, 3.4, .25, 'skin'); let q = [-70, -10]; for (let i = 0; i < 12; i++) { const n = P2(q[0], q[1], -.35 + i * .07 - (i > 8 ? (i - 8) * .4 : 0), 5.6); P.push([q[0], q[1], 10, 9 - i * .5, n[0], n[1], 10, 8.5 - i * .5, 'ele']); q = n; }
  for (const [y, z] of [[0, 24], [6, 26], [-1, 2], [5, 4]]) P.push([-66, y, z, 3.4, -82, y + 9, z, 2.6, 'tusk'], [-82, y + 9, z, 2.6, -98, y + 2, z, .8, 'tusk']); P.push([-74, -36, 16, 3, -44, -42, 24, 3, 'gold'], [-66, -40, 22, 3, -70, -24, 27, 2.6, 'gold']); e(-70, -24, 28, 4, 5, 3, 0, 'ruby');
  P.push([2, -34, 14, 9, -16, -26, 20, 7, 'blue'], [-16, -26, 20, 6, -18, -8, 24, 4.6, 'blue']); e(-19, -4, 24, 5, 3, 4, 0, 'gold'); e(4, -40, 6, 11, 9, 10, 0, 'blue'); e(3, -54, 6, 10, 12, 8, 0, 'skin'); e(2, -62, 6, 14, 9, 9, 0, 'skin'); e(-4, -62, 13, 7, 5.6, 4, .1, 'skin'); e(8, -62, 13, 7, 5.6, 4, -.1, 'skin'); for (let i = 0; i < 4; i++) { e(-1, -53 + i * 4, 13.4, 2.4, 1.8, 1.6, 0, 'skin'); e(5, -53 + i * 4, 13.4, 2.4, 1.8, 1.6, 0, 'skin'); }
  P.push([15, -64, 8, 6, 23, -50, 10, 4.4, 'skin'], [23, -50, 10, 4.4, 10, -42, 16, 3.4, 'skin'], [-11, -65, 8, 6, -25, -76, 10, 4.8, 'skin'], [-25, -76, 10, 4.8, -29, -96, 12, 3.6, 'skin']); e(-29, -100, 13, 4.6, 4.6, 4, 0, 'skin'); P.push([-20, -72, 13, 5, -22, -74, 13, 5, 'gold'], [-28, -92, 12, 4.4, -28.6, -94, 12, 4.4, 'gold']); for (let i = 0; i < 9; i++) e(-8 + i * 2.6, -69 + Math.sin(i / 8 * 3.14) * 9, 16, 2.2, 2.2, 2, 0, 'gold');
  e(0, -80, 6, 8.6, 10, 8, 0, 'skin'); e(-6, -79, 10, 3, 3, 3, 0, 'skin'); e(5, -78, 4, 8, 11, 7, 0, 'black'); e(-3, -72.6, 11, 4, 2, 2.4, 0, 'black'); P.push([-9, -87, 8, 3.4, 9, -88, 8, 3.4, 'gold'], [0, -88, 8, 7, 0, -98, 6, 5, 'gold'], [0, -98, 6, 5, 0, -110, 5, 1, 'gold']); e(-3, -91, 14, 2.6, 3, 2, 0, 'gem');
  for (const s of [-1, 1]) for (const k of [-1, 0, 1]) { const b = s * 7, a = [-29 + b * .8, -102 + b * .5]; P.push([a[0], a[1], 18, 2.2, a[0] + s * 8 - k * 3, a[1] + s * 5 + k * 5, 18, 2.4, 'vaj'], [a[0] + s * 8 - k * 3, a[1] + s * 5 + k * 5, 18, 2.4, a[0] + s * 17, a[1] + s * 10.6, 18, .8, 'vaj']); }
  return sculpt(196, 196, 112, 122, P, { ao: 3, dots: [[-60, -23, '#1a0610', 4, 3], [-59, -23, '#ffc040', 2, 1], [-6, -82, '#fff4dc', 3, 2], [-6, -82, '#1a0610', 1, 2]] });
}
// Close-up of his face for the last scene
function bigFace(m) {
  const P = [], e = (x, y, z, a, b, c, t, k) => P.push({ x, y, z, a, b, c, t, m: k }), q = m * 34;
  P.push([-24, 74, -20, 36, -70, 170, -20, 60, 'skin'], [-10, 130, -10, 44, -30, 240, -10, 70, 'skin']); e(-6, 0, 0, 74, 76, 62, 0, 'skin'); e(20, 46 + q * .7, 6, 48, 32 + q * .4, 44, -.05, 'skin');
  e(36, 34 + q * .3, 24, 42, 34 + q * .5, 34, 0, 'face'); e(18, -10, 40, 25, 25, 24, 0, 'face'); e(56, -8, 30, 17, 23, 22, 0, 'face'); e(48, 16, 58, 13, 8, 9, 0, 'face'); e(43, 19, 64, 3, 2, 3, 0, 'maw'); e(54, 19, 64, 2.6, 2, 3, 0, 'maw');
  const my = 44 + q * .55; e(44, my, 54 - m * 2, 25 + m * 3, 6 + q * .92, 10, 0, 'skinD'); e(44, my, 58, 22 + m * 3, 3 + q * .85, 8, 0, 'maw'); if (m > .15) { e(44, my + q * .5 + 1, 63, 14 + m * 2, 3 + q * .28, 6, 0, 'ruby'); for (let i = 0; i < 7; i++) e(26 + i * 6, my - q * .68 + Math.abs(i - 3) * 1.6, 65, 3.4, 4.4, 3, 0, 'tusk'); e(24, my - q * .4, 65, 3.2, 8, 3, .1, 'tusk'); e(64, my - q * .4, 65, 3, 8, 3, -.1, 'tusk'); }
  e(17, -10, 60, 15, 15, 8, 0, 'white'); e(55, -9, 50, 9.6, 14, 6, 0, 'white'); e(22, -9, 65, 9.4, 10.4, 5, 0, 'beak'); e(58, -8, 54, 6, 9.4, 4, 0, 'beak'); e(24, -9, 69, 4.4, 5.6, 3, 0, 'black'); e(59.5, -8, 57, 2.8, 5.2, 2.4, 0, 'black'); e(19.6, -13.6, 72, 2.4, 2.8, 1, 0, 'white'); e(57, -12.4, 60, 1.6, 2.4, 1, 0, 'white');
  P.push([0, -24, 60, 4.2, 17, -29, 68, 4.4, 'skin'], [17, -29, 68, 4.4, 33, -24, 62, 3.4, 'skin'], [48, -26, 56, 3.6, 64, -24, 46, 3.2, 'skin'], [-2, -36, 56, 2.6, 14, -44, 62, 4.4, 'hair'], [14, -44, 62, 4.4, 34, -43, 60, 2.6, 'hair'], [47, -43, 54, 2.8, 64, -40, 44, 2.4, 'hair']);
  e(-48, 14, 44, 18, 25, 10, .1, 'skin'); e(-47, 16, 51, 10, 16, 6, .1, 'face'); for (let i = 0; i < 16; i++) { const a = i / 16 * TAU; e(-48 + Math.cos(a) * 12, 52 + Math.sin(a) * 13, 50 + Math.sin(a) * 3, 3.4, 3.4, 3.4, 0, 'gold'); } e(-48, 68, 53, 5, 6, 4, 0, 'ruby');
  const r = rng(5); for (let i = 0; i < 46; i++) { const a = -Math.PI * (1.3 - i / 45 * 1.16), R = 66 + r() * 14, x = -8 + Math.cos(a) * R, y = -6 + Math.sin(a) * R; P.push([-8 + Math.cos(a) * 52, -6 + Math.sin(a) * 52, 18 + r() * 16, 14, x - 6, y - 2, 8 + r() * 10, 8, 'hair'], [x - 6, y - 2, 8, 8, x - 16 - r() * 10, y + 4 + r() * 10, 0, 2, 'hair']); } for (let i = 0; i < 9; i++) P.push([-34 + i * 10, -64, 40, 9, -30 + i * 11, -46 + (i % 3) * 3, 52, 2, 'hair']); for (let i = 0; i < 6; i++) P.push([-62, -20 + i * 14, 24, 12, -84 - i * 2, 4 + i * 18, 6, 4, 'hair']);
  P.push([-56, -36, 46, 4.4, -14, -54, 60, 4.6, 'gold'], [-14, -54, 60, 4.6, 34, -58, 62, 4.6, 'gold'], [34, -58, 62, 4.6, 66, -48, 40, 4, 'gold']); e(34, -62, 66, 9, 11, 6, 0, 'gold'); e(34, -62, 71, 5.4, 7, 4, 0, 'ruby'); for (let i = 0; i < 13; i++) e(-54 + i * 9, 116 + Math.sin(i / 12 * 3.14) * 34, 44, 6.4, 6.4, 6, 0, 'gold');
  return sculpt(230, 310, 124, 104, P, { ao: 4 });
}
function bigHand() { const P = []; P.push([-200, 86, 0, 30, -90, 34, 0, 23, 'skin'], [-90, 34, 0, 23, -30, 8, 0, 16, 'skin'], [-46, 15, 0, 20, -38, 11, 0, 20, 'gold']); P.push({ x: -8, y: 0, z: 2, a: 23, b: 21, c: 13, t: -.3, m: 'skin' }, { x: -10, y: 4, z: 10, a: 15, b: 13, c: 7, m: 'face' }); for (const [y, a, l] of [[-15, -.5, 15], [-5, -.28, 18], [6, -.06, 17], [15, .2, 13]]) { const x1 = 10 + Math.cos(a) * l, y1 = y + Math.sin(a) * l; P.push([8, y, 5, 7, x1, y1, 9, 6, 'skin'], [x1, y1, 9, 6, x1 + Math.cos(a + .5) * l * .8, y1 + Math.sin(a + .5) * l * .8, 14, 4.6, 'skin'], { x: x1, y: y1, z: 10, a: 6.4, b: 6.4, c: 6, m: 'skin' }); } P.push([-14, -14, 8, 8, -4, -32, 14, 6, 'skin'], [-4, -32, 14, 6, 6, -39, 16, 4.6, 'skin']); return sculpt(270, 170, 210, 55, P, { ao: 3 }); }

// ---------- carved text ----------
function carve(str, font, mat, o = {}) {
  const B = o.bevel || 6, t = cvs(4, 4).getContext('2d'); t.font = font; const w = Math.ceil(t.measureText(str).width) + 20, h = o.h, c = cvs(w, h), g = c.getContext('2d', { willReadFrequently: true }); g.font = font; g.textBaseline = 'middle'; g.fillText(str, 10, h / 2); const D = g.getImageData(0, 0, w, h).data, n = w * h, d = new Float32Array(n);
  for (let i = 0; i < n; i++) d[i] = D[i * 4 + 3] > 128 ? 99 : 0; const mn = (i, j, k) => { if (j >= 0 && j < n) d[i] = Math.min(d[i], d[j] + k); }; for (let i = 0; i < n; i++) { mn(i, i - 1, 1); mn(i, i - w, 1); mn(i, i - w - 1, 1.41); mn(i, i - w + 1, 1.41); } for (let i = n - 1; i >= 0; i--) { mn(i, i + 1, 1); mn(i, i + w, 1); mn(i, i + w + 1, 1.41); mn(i, i + w - 1, 1.41); }
  const H = (x, y) => x < 0 || y < 0 || x >= w || y >= h ? 0 : Math.min(B, d[y * w + x]) + (d[y * w + x] > B ? -.8 : 0), near = (x, y) => { for (let b = -2; b <= 2; b++) for (let a = -2; a <= 2; a++) if (H(x + a, y + b) > 0) return 1; }; const [A, N] = relief(w, h, H, (x, y) => H(x, y) > 0 ? [M[mat][0], 1.12 + (d[y * w + x] > B ? (.5 - y / h) * .5 : .1), .9] : near(x, y) ? [M.black[0], .3, 0] : null, .55); return pack(w, h, A, N);
}
// small text, hard-edged
const TX = new Map(); function word(t, col = '#ffe9b0', px = 16) { const k = t + col + px; if (TX.has(k)) return TX.get(k); const f = `${px}px "VT323",monospace`, q = cvs(4, 4).getContext('2d'); q.font = f; const w = Math.ceil(q.measureText(t).width) + 3, h = px + 2, c = cvs(w, h), g = c.getContext('2d', { willReadFrequently: true }); g.font = f; g.textBaseline = 'middle'; g.fillText(t, 1, h / 2); const I = g.getImageData(0, 0, w, h), S = I.data.slice(), C = hex(col); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4, on = S[i + 3] > 110, sh = x > 0 && y > 0 && S[i - w * 4 - 4 + 3] > 110; I.data.set(on ? [...C, 255] : sh ? [16, 6, 16, 255] : [0, 0, 0, 0], i); } g.putImageData(I, 0, 0); if (TX.size > 300) TX.clear(); TX.set(k, c); return c; }
