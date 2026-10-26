// Física simples: corpos rígidos com colisores caixa (AABB, ignora rotação) e esfera.
// Integração semi-implícita de Euler + resolução por impulso com correção posicional iterativa.
import { V } from './math.js';

export const GRAVITY = -9.81;

function shapeOf(e) {
  const m = e.worldMatrix(), col = e.get('Collider'), mr = e.get('MeshRenderer');
  const c = [m[12], m[13], m[14]];
  const sx = Math.hypot(m[0], m[1], m[2]), sy = Math.hypot(m[4], m[5], m[6]), sz = Math.hypot(m[8], m[9], m[10]);
  if (col.shape === 'sphere') return { kind: 'sphere', c, r: 0.5 * Math.max(sx, sy, sz) };
  return { kind: 'box', c, h: [0.5 * sx, mr && mr.mesh === 'plane' ? 0 : 0.5 * sy, 0.5 * sz] };
}

/** Retorna {n, depth} com n apontando de b para a, ou null. */
export function collide(a, b) {
  if (a.kind === 'box' && b.kind === 'box') {
    let best = null;
    for (let i = 0; i < 3; i++) {
      const d = a.c[i] - b.c[i], pen = a.h[i] + b.h[i] - Math.abs(d);
      if (pen <= 0) return null;
      if (!best || pen < best.depth) { const n = [0, 0, 0]; n[i] = d < 0 ? -1 : 1; best = { n, depth: pen }; }
    }
    return best;
  }
  if (a.kind === 'sphere' && b.kind === 'sphere') {
    const d = V.sub(a.c, b.c), dist = V.len(d), depth = a.r + b.r - dist;
    if (depth <= 0) return null;
    return { n: dist > 1e-6 ? V.mul(d, 1 / dist) : [0, 1, 0], depth };
  }
  if (a.kind === 'box') { const r = collide(b, a); return r && { n: V.mul(r.n, -1), depth: r.depth }; }
  // a = esfera, b = caixa
  const q = [0, 1, 2].map((i) => Math.max(b.c[i] - b.h[i], Math.min(a.c[i], b.c[i] + b.h[i])));
  const d = V.sub(a.c, q), dist = V.len(d);
  if (dist > 1e-6) {
    if (dist >= a.r) return null;
    return { n: V.mul(d, 1 / dist), depth: a.r - dist };
  }
  let best = null; // centro dentro da caixa: empurra pela face mais próxima
  for (let i = 0; i < 3; i++) {
    const dd = a.c[i] - b.c[i], pen = b.h[i] - Math.abs(dd) + a.r;
    if (!best || pen < best.depth) { const n = [0, 0, 0]; n[i] = dd < 0 ? -1 : 1; best = { n, depth: pen }; }
  }
  return best;
}

export function physicsStep(scene, dt) {
  const items = [];
  for (const e of scene.all()) {
    if (!e.activeInHierarchy()) continue;
    const rb = e.get('RigidBody');
    if (rb) {
      rb._v = rb._v || [0, 0, 0];
      if (rb.useGravity) rb._v[1] += GRAVITY * dt;
      e.setWorldPosition(V.add(e.worldPosition(), V.mul(rb._v, dt)));
    }
    if (e.get('Collider')) items.push({ e, rb: rb || null, inv: rb ? 1 / Math.max(rb.mass, 1e-3) : 0, shape: shapeOf(e) });
  }
  for (let it = 0; it < 4; it++) {
    for (let i = 0; i < items.length; i++) for (let j = i + 1; j < items.length; j++) {
      const A = items[i], B = items[j], s = A.inv + B.inv;
      if (!s) continue;
      const hit = collide(A.shape, B.shape);
      if (!hit) continue;
      A.shape.c = V.add(A.shape.c, V.mul(hit.n, hit.depth * A.inv / s));
      B.shape.c = V.sub(B.shape.c, V.mul(hit.n, hit.depth * B.inv / s));
      const va = A.rb ? A.rb._v : [0, 0, 0], vb = B.rb ? B.rb._v : [0, 0, 0];
      const rel = V.dot(V.sub(va, vb), hit.n);
      if (rel < 0) {
        let e = Math.max(A.rb ? A.rb.bounce : 0, B.rb ? B.rb.bounce : 0);
        if (-rel < 1) e = 0; // sem micro-quiques em repouso
        const j2 = -(1 + e) * rel / s;
        for (const [x, v, k] of [[A, va, 1], [B, vb, -1]]) {
          if (!x.rb) continue;
          const d = j2 * x.inv * k;
          v[0] += hit.n[0] * d; v[1] += hit.n[1] * d; v[2] += hit.n[2] * d;
          const vn = V.dot(v, hit.n); // atrito simples
          for (let a = 0; a < 3; a++) v[a] -= (v[a] - hit.n[a] * vn) * 0.02;
        }
      }
    }
  }
  for (const it of items) if (it.rb) it.e.setWorldPosition(it.shape.c);
}
