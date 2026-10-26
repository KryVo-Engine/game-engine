// Editor da Forja: hierarquia, inspetor gerado pelo esquema, câmera orbital, picking, gizmos,
// undo/redo por snapshots de cena, modo Play (snapshot -> executa -> restaura).
import { M, V } from './math.js';
import { Scene } from './scene.js';
import { Registry, makeComponent } from './components.js';
import { Lines } from './renderer.js';
import { boundsOf } from './meshes.js';
import { Runtime } from './runtime.js';
import { createEntity, sampleScene } from './factory.js';

const STORE_KEY = 'forja.scene.v1';
const AXIS_COL = [[1, 0.3, 0.3], [0.3, 1, 0.42], [0.3, 0.55, 1]];
const AXIS_DIR = [[1, 0, 0], [0, 1, 0], [0, 0, 1]];

function h(tag, attrs = {}, ...kids) {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs)) {
    if (k === 'class') el.className = v;
    else if (k.startsWith('on')) el.addEventListener(k.slice(2), v);
    else if (v !== false && v != null) el.setAttribute(k, v === true ? '' : v);
  }
  for (const k of kids.flat()) if (k != null) el.append(k);
  return el;
}

function rayBox(o, d, hx) {
  let tmin = -Infinity, tmax = Infinity;
  for (let i = 0; i < 3; i++) {
    if (Math.abs(d[i]) < 1e-9) { if (o[i] < -hx[i] || o[i] > hx[i]) return null; continue; }
    let t1 = (-hx[i] - o[i]) / d[i], t2 = (hx[i] - o[i]) / d[i];
    if (t1 > t2) [t1, t2] = [t2, t1];
    tmin = Math.max(tmin, t1); tmax = Math.min(tmax, t2);
  }
  if (tmax < Math.max(tmin, 0)) return null;
  return tmin > 0 ? tmin : tmax;
}
function raySphere(o, d, c, r) {
  const oc = V.sub(o, c), b = V.dot(oc, d), cc = V.dot(oc, oc) - r * r, disc = b * b - cc;
  if (disc < 0) return null;
  const t = -b - Math.sqrt(disc);
  return t > 0 ? t : null;
}
function distToSeg(p, a, b) {
  const abx = b[0] - a[0], aby = b[1] - a[1], l2 = abx * abx + aby * aby;
  let t = l2 ? ((p[0] - a[0]) * abx + (p[1] - a[1]) * aby) / l2 : 0;
  t = Math.max(0, Math.min(1, t));
  return Math.hypot(p[0] - (a[0] + abx * t), p[1] - (a[1] + aby * t));
}

export class Editor {
  constructor({ canvas, renderer, input }) {
    this.canvas = canvas; this.renderer = renderer; this.input = input;
    this.cam = { target: [0, 1, 0], yaw: 0.6, pitch: 0.4, dist: 14 };
    this.tool = 'move';
    this.selId = null;
    this.playing = false; this.runtime = null; this.snapshot = null;
    this.gizmo = { axes: [], hover: -1, drag: null };
    this.syncers = []; this.frameNo = 0; this.fps = 0;
    this.$tree = document.getElementById('tree');
    this.$insp = document.getElementById('insp');
    this.$log = document.getElementById('log');
    this.$hud = document.getElementById('hud');

    let loaded = null;
    try { loaded = JSON.parse(localStorage.getItem(STORE_KEY)); } catch { /* sem storage */ }
    this.scene = loaded && loaded.entities ? Scene.fromJSON(loaded) : sampleScene();
    this.history = [JSON.stringify(this.scene.toJSON())]; this.hi = 0;

    this.bindUI();
    this.bindPointer();
    this.rebuildAll();
    this.log('Forja pronta. Botão direito: orbitar · Shift+botão direito/meio: pan · roda: zoom · W/E/R: ferramentas · F: focar');
    addEventListener('error', (e) => this.log(e.message, 'error'));
  }

  // ---------- util ----------
  log(msg, level = 'info') {
    const line = h('div', { class: 'l-' + level }, `${new Date().toLocaleTimeString()}  ${msg}`);
    this.$log.append(line); this.$log.scrollTop = this.$log.scrollHeight;
    while (this.$log.childElementCount > 300) this.$log.firstChild.remove();
  }
  sel() { return this.selId != null ? this.scene.find(this.selId) : null; }
  select(id) { this.selId = id; this.rebuildTree(); this.rebuildInspector(); }

  // ---------- histórico ----------
  commit() {
    if (this.playing) return;
    const s = JSON.stringify(this.scene.toJSON());
    if (s === this.history[this.hi]) return;
    this.history = this.history.slice(0, this.hi + 1); this.history.push(s);
    if (this.history.length > 100) this.history.shift();
    this.hi = this.history.length - 1;
    try { localStorage.setItem(STORE_KEY, s); } catch { /* ignora */ }
  }
  restoreState(s) {
    this.scene = Scene.fromJSON(JSON.parse(s));
    if (!this.sel()) this.selId = null;
    this.rebuildAll();
  }
  undo() { if (!this.playing && this.hi > 0) { this.hi--; this.restoreState(this.history[this.hi]); } }
  redo() { if (!this.playing && this.hi < this.history.length - 1) { this.hi++; this.restoreState(this.history[this.hi]); } }

  // ---------- ações de cena ----------
  addEntity(kind) {
    if (this.playing) return;
    const e = createEntity(kind);
    const sel = this.sel();
    const t = this.cam.target;
    e.position = kind === 'camera' || kind === 'sun' ? e.position : [Math.round(t[0]), Math.max(0.5, Math.round(t[1])), Math.round(t[2])];
    this.scene.add(e, null);
    this.commit(); this.select(e.id);
  }
  deleteSelected() {
    const e = this.sel(); if (!e || this.playing) return;
    this.scene.remove(e); this.selId = null; this.commit(); this.rebuildAll();
  }
  duplicateSelected() {
    const e = this.sel(); if (!e || this.playing) return;
    const c = this.scene.duplicate(e); this.commit(); this.select(c.id);
  }
  focusSelected() {
    const e = this.sel(); if (e) { this.cam.target = e.worldPosition(); this.cam.dist = Math.max(3, Math.min(this.cam.dist, 10)); }
  }
  newScene() {
    if (this.playing) return;
    this.scene = new Scene(); this.selId = null; this.commit(); this.rebuildAll();
  }
  loadSample() { if (!this.playing) { this.scene = sampleScene(); this.selId = null; this.commit(); this.rebuildAll(); } }

  exportScene() {
    const blob = new Blob([JSON.stringify(this.scene.toJSON(), null, 2)], { type: 'application/json' });
    const a = h('a', { href: URL.createObjectURL(blob), download: 'cena.forja.json' });
    a.click(); URL.revokeObjectURL(a.href);
    this.log('Cena exportada: cena.forja.json');
  }
  importScene(file) {
    file.text().then((t) => {
      const data = JSON.parse(t);
      if (data.format !== 'forja-scene') throw new Error('Arquivo não é uma cena da Forja.');
      this.scene = Scene.fromJSON(data); this.selId = null; this.commit(); this.rebuildAll();
      this.log('Cena importada: ' + file.name);
    }).catch((err) => this.log('Falha ao importar: ' + err.message, 'error'));
  }

  // ---------- play ----------
  togglePlay() {
    const btn = document.getElementById('btnPlay');
    if (!this.playing) {
      this.snapshot = JSON.stringify(this.scene.toJSON());
      this.playing = true;
      this.runtime = new Runtime(this.scene, this.input, (m, l) => this.log(m, l));
      this.runtime.start();
      document.body.classList.add('playing'); btn.textContent = '■ Parar';
      this.log('▶ Play');
    } else {
      this.playing = false; this.runtime = null;
      this.scene = Scene.fromJSON(JSON.parse(this.snapshot));
      if (!this.sel()) this.selId = null;
      document.body.classList.remove('playing'); btn.textContent = '▶ Play';
      this.rebuildAll();
      this.log('■ Parado — cena restaurada');
    }
  }

  // ---------- UI estática ----------
  bindUI() {
    const $ = (id) => document.getElementById(id);
    $('btnUndo').onclick = () => this.undo();
    $('btnRedo').onclick = () => this.redo();
    $('btnPlay').onclick = () => this.togglePlay();
    $('btnNew').onclick = () => this.newScene();
    $('btnSample').onclick = () => this.loadSample();
    $('btnExport').onclick = () => this.exportScene();
    $('btnImport').onclick = () => $('fileImport').click();
    $('fileImport').onchange = (e) => { if (e.target.files[0]) this.importScene(e.target.files[0]); e.target.value = ''; };
    $('btnClear').onclick = () => { this.$log.innerHTML = ''; };
    for (const [id, tool] of [['tMove', 'move'], ['tRot', 'rotate'], ['tScale', 'scale']]) $(id).onclick = () => this.setTool(tool);

    const menu = $('addMenu');
    $('btnAdd').onclick = (e) => { e.stopPropagation(); menu.classList.toggle('open'); };
    addEventListener('click', () => menu.classList.remove('open'));
    for (const b of menu.querySelectorAll('[data-kind]')) b.onclick = () => this.addEntity(b.dataset.kind);

    addEventListener('keydown', (e) => {
      if (/^(INPUT|TEXTAREA|SELECT)$/.test(e.target.tagName)) return;
      const ctrl = e.ctrlKey || e.metaKey;
      if (ctrl && e.code === 'KeyZ') { e.preventDefault(); e.shiftKey ? this.redo() : this.undo(); }
      else if (ctrl && e.code === 'KeyY') { e.preventDefault(); this.redo(); }
      else if (ctrl && e.code === 'KeyD') { e.preventDefault(); this.duplicateSelected(); }
      else if (ctrl && e.code === 'KeyS') { e.preventDefault(); this.exportScene(); }
      else if (e.code === 'Delete') this.deleteSelected();
      else if (!ctrl && e.code === 'KeyW') this.setTool('move');
      else if (!ctrl && e.code === 'KeyE') this.setTool('rotate');
      else if (!ctrl && e.code === 'KeyR') this.setTool('scale');
      else if (!ctrl && e.code === 'KeyF' && !this.playing) this.focusSelected();
    });
  }
  setTool(t) {
    this.tool = t;
    for (const [id, tool] of [['tMove', 'move'], ['tRot', 'rotate'], ['tScale', 'scale']]) document.getElementById(id).classList.toggle('on', tool === t);
  }

  // ---------- hierarquia ----------
  rebuildAll() { this.rebuildTree(); this.rebuildInspector(); }

  rebuildTree() {
    const root = this.$tree; root.innerHTML = '';
    const icon = (e) => (e.get('Light') ? '☀' : e.get('Camera') ? '🎥' : e.get('MeshRenderer') ? '◼' : '○');
    const row = (e, depth) => {
      const el = h('div', { class: 'row' + (e.id === this.selId ? ' sel' : '') + (e.active ? '' : ' off'), draggable: true, style: `padding-left:${8 + depth * 14}px` },
        h('span', { class: 'ico' }, icon(e)), h('span', { class: 'nm' }, e.name),
        h('button', { class: 'eye', title: 'Ativar/desativar', onclick: (ev) => { ev.stopPropagation(); e.active = !e.active; this.commit(); this.rebuildTree(); } }, e.active ? '●' : '○'));
      el.onclick = () => this.select(e.id);
      el.ondragstart = (ev) => { ev.dataTransfer.setData('text/plain', String(e.id)); };
      el.ondragover = (ev) => { ev.preventDefault(); el.classList.add('drop'); };
      el.ondragleave = () => el.classList.remove('drop');
      el.ondrop = (ev) => { ev.preventDefault(); ev.stopPropagation(); this.dropOn(ev, e); };
      root.append(el);
      for (const c of e.children) row(c, depth + 1);
    };
    for (const e of this.scene.roots) row(e, 0);
    root.ondragover = (ev) => ev.preventDefault();
    root.ondrop = (ev) => this.dropOn(ev, null);
  }
  dropOn(ev, target) {
    if (this.playing) return;
    const e = this.scene.find(Number(ev.dataTransfer.getData('text/plain')));
    if (e && this.scene.reparent(e, target)) { this.commit(); this.rebuildTree(); }
    this.$tree.querySelectorAll('.drop').forEach((n) => n.classList.remove('drop'));
  }

  // ---------- inspetor ----------
  numInput(get, set, { min, max, step = 0.1 } = {}) {
    const el = h('input', { type: 'number', step, min, max });
    const sync = () => { if (document.activeElement !== el) el.value = +(+get()).toFixed(3); };
    sync(); this.syncers.push(sync);
    el.oninput = () => { const v = parseFloat(el.value); if (!isNaN(v)) set(v); };
    el.onchange = () => this.commit();
    return el;
  }
  vec3Input(arr) {
    return h('div', { class: 'vec3' }, [0, 1, 2].map((i) => h('label', { class: 'ax ax' + i }, ['X', 'Y', 'Z'][i], this.numInput(() => arr[i], (v) => { arr[i] = v; }))));
  }
  field(comp, f) {
    let ctl;
    if (f.t === 'number') ctl = this.numInput(() => comp[f.k], (v) => { comp[f.k] = v; }, f);
    else if (f.t === 'vec3') ctl = this.vec3Input(comp[f.k]);
    else if (f.t === 'bool') {
      ctl = h('input', { type: 'checkbox', checked: !!comp[f.k] });
      ctl.onchange = () => { comp[f.k] = ctl.checked; this.commit(); };
    } else if (f.t === 'color') {
      ctl = h('input', { type: 'color', value: comp[f.k] });
      ctl.oninput = () => { comp[f.k] = ctl.value; }; ctl.onchange = () => this.commit();
    } else if (f.t === 'select') {
      ctl = h('select', {}, f.o.map((o) => h('option', { value: o, selected: o === comp[f.k] }, o)));
      ctl.onchange = () => { comp[f.k] = ctl.value; this.commit(); this.rebuildInspector(); };
    } else if (f.t === 'code') {
      ctl = h('textarea', { class: 'code', spellcheck: 'false', rows: 12 }); ctl.value = comp[f.k];
      ctl.oninput = () => { comp[f.k] = ctl.value; }; ctl.onchange = () => this.commit();
      ctl.onkeydown = (ev) => { if (ev.key === 'Tab') { ev.preventDefault(); document.execCommand('insertText', false, '  '); } };
    }
    return h('div', { class: 'field' + (f.t === 'code' ? ' wide' : '') }, h('span', { class: 'lb' }, f.label), ctl);
  }
  rebuildInspector() {
    const root = this.$insp; root.innerHTML = ''; this.syncers = [];
    const e = this.sel();
    if (!e) { root.append(h('div', { class: 'empty' }, 'Selecione um objeto na cena ou na hierarquia.')); return; }

    const name = h('input', { type: 'text', value: e.name, class: 'name' });
    name.oninput = () => { e.name = name.value; this.rebuildTree(); };
    name.onchange = () => this.commit();
    const act = h('input', { type: 'checkbox', checked: e.active });
    act.onchange = () => { e.active = act.checked; this.commit(); this.rebuildTree(); };
    root.append(h('div', { class: 'block head' }, act, name));

    root.append(h('div', { class: 'block' }, h('div', { class: 'bt' }, 'Transform'),
      h('div', { class: 'field' }, h('span', { class: 'lb' }, 'Posição'), this.vec3Input(e.position)),
      h('div', { class: 'field' }, h('span', { class: 'lb' }, 'Rotação'), this.vec3Input(e.rotation)),
      h('div', { class: 'field' }, h('span', { class: 'lb' }, 'Escala'), this.vec3Input(e.scale))));

    for (const comp of e.components) {
      const reg = Registry[comp.type];
      root.append(h('div', { class: 'block' },
        h('div', { class: 'bt' }, `${reg.icon} ${comp.type}`,
          h('button', { class: 'x', title: 'Remover', onclick: () => { e.components.splice(e.components.indexOf(comp), 1); this.commit(); this.rebuildInspector(); } }, '✕')),
        reg.fields.map((f) => this.field(comp, f))));
    }

    const have = new Set(e.components.map((c) => c.type));
    const sel = h('select', {}, h('option', { value: '' }, '+ Adicionar componente'),
      Object.keys(Registry).filter((t) => !have.has(t)).map((t) => h('option', { value: t }, t)));
    sel.onchange = () => { if (sel.value) { e.components.push(makeComponent(sel.value)); this.commit(); this.rebuildInspector(); } };
    root.append(h('div', { class: 'block' }, sel));
    root.append(h('div', { class: 'block row2' },
      h('button', { onclick: () => this.duplicateSelected() }, 'Duplicar (Ctrl+D)'),
      h('button', { class: 'danger', onclick: () => this.deleteSelected() }, 'Excluir (Del)')));
  }

  // ---------- câmera ----------
  editorCamera(aspect) {
    const { target, yaw, pitch, dist } = this.cam;
    const pos = [target[0] + dist * Math.cos(pitch) * Math.sin(yaw), target[1] + dist * Math.sin(pitch), target[2] + dist * Math.cos(pitch) * Math.cos(yaw)];
    return { view: M.lookAt(pos, target, [0, 1, 0]), proj: M.perspective(55, aspect, 0.1, 500), pos };
  }
  gameCamera(aspect) {
    for (const e of this.scene.all()) {
      const c = e.get('Camera');
      if (c && e.activeInHierarchy()) {
        const w = M.mul(M.identity(), e.worldMatrix());
        for (let col = 0; col < 3; col++) { const l = Math.hypot(w[col * 4], w[col * 4 + 1], w[col * 4 + 2]) || 1; for (let i = 0; i < 3; i++) w[col * 4 + i] /= l; }
        return { view: M.invert(w), proj: M.perspective(c.fov, aspect, c.near, c.far), pos: [w[12], w[13], w[14]] };
      }
    }
    return null;
  }

  // ---------- ponteiro ----------
  bindPointer() {
    const cv = this.canvas;
    let drag = null;
    const local = (ev) => { const r = cv.getBoundingClientRect(); return [ev.clientX - r.left, ev.clientY - r.top]; };
    cv.oncontextmenu = (e) => e.preventDefault();
    cv.onpointerdown = (ev) => {
      cv.setPointerCapture(ev.pointerId);
      const m = local(ev);
      if (ev.button === 0) {
        this.gizmoMouse = m; this.hoverGizmo(m);
        if (!this.playing && this.gizmo.hover >= 0) { this.startGizmoDrag(m); return; }
        const hit = this.pick(m[0], m[1]);
        this.select(hit ? hit.id : null);
      } else drag = { x: ev.clientX, y: ev.clientY, pan: ev.button === 1 || ev.shiftKey };
    };
    cv.onpointermove = (ev) => {
      const m = local(ev);
      if (this.gizmo.drag) { this.updateGizmoDrag(m); return; }
      if (drag) {
        const dx = ev.clientX - drag.x, dy = ev.clientY - drag.y; drag.x = ev.clientX; drag.y = ev.clientY;
        const c = this.cam;
        if (drag.pan) {
          const k = c.dist * 0.0016, right = [Math.cos(c.yaw), 0, -Math.sin(c.yaw)];
          const up = [-Math.sin(c.pitch) * Math.sin(c.yaw), Math.cos(c.pitch), -Math.sin(c.pitch) * Math.cos(c.yaw)];
          c.target = V.add(c.target, V.add(V.mul(right, -dx * k), V.mul(up, dy * k)));
        } else { c.yaw -= dx * 0.006; c.pitch = Math.max(-1.5, Math.min(1.5, c.pitch + dy * 0.006)); }
      } else this.gizmoMouse = m;
    };
    cv.onpointerup = () => { drag = null; if (this.gizmo.drag) { this.gizmo.drag = null; this.commit(); this.rebuildInspector(); } };
    cv.onpointerleave = () => { this.gizmoMouse = null; };
    cv.onwheel = (ev) => { ev.preventDefault(); this.cam.dist = Math.max(0.5, Math.min(300, this.cam.dist * Math.exp(ev.deltaY * 0.001))); };
  }

  pick(mx, my) {
    const w = this.canvas.clientWidth, hgt = this.canvas.clientHeight;
    const cam = this.viewCam || this.editorCamera(w / hgt);
    const ray = M.ray(M.mul(cam.proj, cam.view), mx, my, w, hgt);
    let best = null;
    for (const e of this.scene.all()) {
      if (!e.activeInHierarchy()) continue;
      const mr = e.get('MeshRenderer'), world = e.worldMatrix();
      let t = null;
      if (mr) {
        const inv = M.invert(world);
        t = rayBox(M.point(inv, ray.o), M.dir(inv, ray.d), boundsOf(mr.mesh));
      } else t = raySphere(ray.o, ray.d, [world[12], world[13], world[14]], 0.4);
      if (t != null && (!best || t < best.t)) best = { e, t };
    }
    return best && best.e;
  }

  // ---------- gizmo ----------
  computeGizmo(vp, camPos, w, hgt) {
    const e = this.sel(), g = this.gizmo;
    g.axes = []; g.hover = -1;
    if (!e || this.playing) return;
    const P = e.worldPosition(), k = V.len(V.sub(camPos, P)) * 0.18;
    const p0 = M.project(vp, P, w, hgt);
    if (!p0) return;
    for (let i = 0; i < 3; i++) {
      const end = V.add(P, V.mul(AXIS_DIR[i], k)), p1 = M.project(vp, end, w, hgt);
      if (p1) g.axes.push({ i, P, end, k, p0, p1 });
    }
    if (this.gizmoMouse && !g.drag) this.hoverGizmo(this.gizmoMouse);
    if (g.drag) g.hover = g.drag.axis;
  }
  hoverGizmo(m) {
    const g = this.gizmo;
    g.hover = -1;
    let best = 9;
    for (const a of g.axes) { const d = distToSeg(m, a.p0, a.p1); if (d < best) { best = d; g.hover = a.i; } }
  }
  startGizmoDrag(m) {
    const e = this.sel(), a = this.gizmo.axes.find((x) => x.i === this.gizmo.hover);
    if (!e || !a) return;
    const dx = a.p1[0] - a.p0[0], dy = a.p1[1] - a.p0[1], len = Math.hypot(dx, dy) || 1;
    this.gizmo.drag = {
      axis: a.i, start: m, dir: [dx / len, dy / len], pxPerUnit: len / a.k,
      wpos: e.worldPosition(), rot: [...e.rotation], scl: [...e.scale],
    };
  }
  updateGizmoDrag(m) {
    const d = this.gizmo.drag, e = this.sel();
    if (!d || !e) return;
    const px = (m[0] - d.start[0]) * d.dir[0] + (m[1] - d.start[1]) * d.dir[1];
    if (this.tool === 'move') e.setWorldPosition(V.add(d.wpos, V.mul(AXIS_DIR[d.axis], px / d.pxPerUnit)));
    else if (this.tool === 'rotate') e.rotation[d.axis] = d.rot[d.axis] + px * 0.6;
    else e.scale[d.axis] = Math.max(0.01, d.scl[d.axis] + px / d.pxPerUnit);
  }
  drawGizmo(ov) {
    const e = this.sel(), g = this.gizmo;
    if (!e || this.playing) return;
    for (const a of g.axes) {
      const col = g.hover === a.i ? [1, 0.95, 0.3] : AXIS_COL[a.i];
      if (this.tool === 'rotate') {
        const u = AXIS_DIR[(a.i + 1) % 3], v = AXIS_DIR[(a.i + 2) % 3];
        ov.circle(a.P, u, v, a.k * 0.9, col);
      }
      ov.add(a.P, a.end, col);
      const s = a.k * 0.08, o = AXIS_DIR[(a.i + 1) % 3], q = AXIS_DIR[(a.i + 2) % 3];
      ov.add(V.add(a.end, V.add(V.mul(o, s), V.mul(q, s))), V.sub(a.end, V.add(V.mul(o, s), V.mul(q, s))), col);
      ov.add(V.add(a.end, V.sub(V.mul(o, s), V.mul(q, s))), V.sub(a.end, V.sub(V.mul(o, s), V.mul(q, s))), col);
    }
  }

  // ---------- gizmos de cena (luzes, câmeras, seleção, grid) ----------
  sceneLines(depth, overlay, showHelpers) {
    const sel = this.sel();
    if (showHelpers) {
      for (let i = -20; i <= 20; i++) {
        const c = i === 0 ? null : [0.22, 0.23, 0.27];
        depth.add([i, 0, -20], [i, 0, 20], i === 0 ? [0.25, 0.3, 0.7] : c);
        depth.add([-20, 0, i], [20, 0, i], i === 0 ? [0.7, 0.28, 0.28] : c);
      }
    }
    for (const e of this.scene.all()) {
      if (!e.activeInHierarchy()) continue;
      const w = e.worldMatrix(), P = [w[12], w[13], w[14]], isSel = e === sel;
      const li = e.get('Light'), cam = e.get('Camera'), mr = e.get('MeshRenderer');
      if (showHelpers && li) {
        const col = [1, 0.85, 0.35], s = 0.3;
        overlay.add(V.sub(P, [s, 0, 0]), V.add(P, [s, 0, 0]), col); overlay.add(V.sub(P, [0, s, 0]), V.add(P, [0, s, 0]), col); overlay.add(V.sub(P, [0, 0, s]), V.add(P, [0, 0, s]), col);
        if (li.kind === 'directional') overlay.add(P, V.add(P, V.mul(V.norm(M.dir(w, [0, 0, -1])), 2)), col);
        else if (isSel) for (const [u, v] of [[[1, 0, 0], [0, 1, 0]], [[1, 0, 0], [0, 0, 1]], [[0, 1, 0], [0, 0, 1]]]) overlay.circle(P, u, v, li.range, [0.6, 0.5, 0.2], 48);
      }
      if (showHelpers && cam) {
        const hh = Math.tan(cam.fov * Math.PI / 360) * 1.4, ww = hh * 16 / 9, col = [0.8, 0.8, 0.9];
        const c = [[-ww, -hh], [ww, -hh], [ww, hh], [-ww, hh]].map(([x, y]) => M.point(w, [x, y, -1.4]));
        for (let i = 0; i < 4; i++) { overlay.add(P, c[i], col); overlay.add(c[i], c[(i + 1) % 4], col); }
      }
      if (isSel) {
        if (mr) overlay.box(w, boundsOf(mr.mesh), [1, 0.62, 0.2]);
        else if (!li && !cam) { const s = 0.3; overlay.add(V.sub(P, [s, 0, 0]), V.add(P, [s, 0, 0]), [1, 0.62, 0.2]); overlay.add(V.sub(P, [0, s, 0]), V.add(P, [0, s, 0]), [1, 0.62, 0.2]); }
      }
    }
  }

  // ---------- frame ----------
  frame(dt) {
    this.frameNo++;
    this.fps = this.fps * 0.9 + (1 / Math.max(dt, 1e-4)) * 0.1;
    if (this.playing) this.runtime.update(dt);

    const cv = this.canvas, w = cv.clientWidth, hgt = cv.clientHeight, aspect = w / Math.max(hgt, 1);
    const game = this.playing ? this.gameCamera(aspect) : null;
    const cam = game || this.editorCamera(aspect);
    this.viewCam = cam;
    const vp = M.mul(cam.proj, cam.view);

    const depth = new Lines(), overlay = new Lines();
    this.sceneLines(depth, overlay, !game);
    if (!game) { this.computeGizmo(vp, cam.pos, w, hgt); this.drawGizmo(overlay); } else this.gizmo.axes = [];

    this.renderer.render(this.scene, cam, { depthLines: depth, overlayLines: overlay, shadowCenter: game ? [0, 0, 0] : [this.cam.target[0], 0, this.cam.target[2]] });

    if (this.playing && this.frameNo % 6 === 0) for (const s of this.syncers) s();
    if (this.frameNo % 10 === 0) {
      const st = this.renderer.stats;
      this.$hud.textContent = `${this.playing ? '▶ PLAY' : 'EDITOR'}${game ? ' · câmera do jogo' : ''}  |  ${this.fps.toFixed(0)} fps  |  ${st.draws} draws · ${st.tris} tris`;
    }
    if (this.gizmo.drag) for (const s of this.syncers) s();
  }
}
