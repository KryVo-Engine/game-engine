// Geração procedural das malhas primitivas (posição + normal, índices 16-bit).

function cube() {
  const faces = [ // [normal, u, v] com cross(u, v) = normal
    [[1, 0, 0], [0, 1, 0], [0, 0, 1]], [[-1, 0, 0], [0, 0, 1], [0, 1, 0]],
    [[0, 1, 0], [0, 0, 1], [1, 0, 0]], [[0, -1, 0], [1, 0, 0], [0, 0, 1]],
    [[0, 0, 1], [1, 0, 0], [0, 1, 0]], [[0, 0, -1], [0, 1, 0], [1, 0, 0]],
  ];
  const pos = [], nrm = [], idx = [];
  for (const [n, u, v] of faces) {
    const base = pos.length / 3;
    for (const [a, b] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) {
      for (let i = 0; i < 3; i++) pos.push(n[i] * 0.5 + u[i] * a * 0.5 + v[i] * b * 0.5);
      nrm.push(...n);
    }
    idx.push(base, base + 1, base + 2, base, base + 2, base + 3);
  }
  return { pos, nrm, idx };
}

function plane() {
  return { pos: [-.5, 0, -.5, .5, 0, -.5, .5, 0, .5, -.5, 0, .5], nrm: [0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0], idx: [0, 2, 1, 0, 3, 2] };
}

function sphere(seg = 32, rings = 16) {
  const pos = [], nrm = [], idx = [];
  for (let y = 0; y <= rings; y++) {
    const v = y / rings, phi = v * Math.PI;
    for (let x = 0; x <= seg; x++) {
      const th = x / seg * Math.PI * 2;
      const n = [Math.sin(phi) * Math.cos(th), Math.cos(phi), Math.sin(phi) * Math.sin(th)];
      pos.push(n[0] * .5, n[1] * .5, n[2] * .5); nrm.push(...n);
    }
  }
  for (let y = 0; y < rings; y++) for (let x = 0; x < seg; x++) {
    const a = y * (seg + 1) + x, b = a + seg + 1;
    idx.push(a, a + 1, b, a + 1, b + 1, b);
  }
  return { pos, nrm, idx };
}

function cylinder(seg = 32) {
  const pos = [], nrm = [], idx = [];
  for (let i = 0; i <= seg; i++) {
    const th = i / seg * Math.PI * 2, c = Math.cos(th), s = Math.sin(th);
    pos.push(c * .5, -.5, s * .5, c * .5, .5, s * .5); nrm.push(c, 0, s, c, 0, s);
  }
  for (let i = 0; i < seg; i++) { const a = i * 2; idx.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); }
  for (const [y, ny] of [[.5, 1], [-.5, -1]]) {
    const center = pos.length / 3;
    pos.push(0, y, 0); nrm.push(0, ny, 0);
    for (let i = 0; i <= seg; i++) {
      const th = i / seg * Math.PI * 2;
      pos.push(Math.cos(th) * .5, y, Math.sin(th) * .5); nrm.push(0, ny, 0);
    }
    for (let i = 0; i < seg; i++) idx.push(...(ny > 0 ? [center, center + 2 + i, center + 1 + i] : [center, center + 1 + i, center + 2 + i]));
  }
  return { pos, nrm, idx };
}

export const MESHES = { cube, plane, sphere, cylinder };

/** Meia-extensão local de cada malha (usada em seleção/picking). */
export function boundsOf(mesh) { return mesh === 'plane' ? [.5, .005, .5] : [.5, .5, .5]; }
