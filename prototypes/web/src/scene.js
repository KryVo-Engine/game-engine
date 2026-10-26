// Modelo de cena: Entidades em hierarquia + componentes de dados puros (JSON).
// Comportamento mora em sistemas (renderer, physics, runtime), não nos componentes.
import { M } from './math.js';

let nextId = 1;

export class Entity {
  constructor(name = 'Entidade') {
    this.id = nextId++;
    this.name = name;
    this.parent = null;
    this.children = [];
    this.position = [0, 0, 0];
    this.rotation = [0, 0, 0];
    this.scale = [1, 1, 1];
    this.active = true;
    this.components = [];
  }
  get(type) { return this.components.find((c) => c.type === type); }
  localMatrix() { return M.trs(this.position, this.rotation, this.scale); }
  worldMatrix() {
    const l = this.localMatrix();
    return this.parent ? M.mul(this.parent.worldMatrix(), l) : l;
  }
  worldPosition() { const m = this.worldMatrix(); return [m[12], m[13], m[14]]; }
  setWorldPosition(p) {
    this.position = this.parent ? M.point(M.invert(this.parent.worldMatrix()), p) : [p[0], p[1], p[2]];
  }
  activeInHierarchy() { return this.active && (!this.parent || this.parent.activeInHierarchy()); }
  isDescendantOf(other) { for (let p = this.parent; p; p = p.parent) if (p === other) return true; return false; }
}

export class Scene {
  constructor() {
    this.roots = [];
    this.settings = { sky: '#1b2230', ambient: '#5a6478', shadows: true };
  }

  *all() {
    const walk = function* (list) { for (const e of list) { yield e; yield* walk(e.children); } };
    yield* walk(this.roots);
  }
  find(id) { for (const e of this.all()) if (e.id === id) return e; return null; }

  add(e, parent = null) {
    this.detach(e);
    e.parent = parent;
    (parent ? parent.children : this.roots).push(e);
    return e;
  }
  detach(e) {
    const list = e.parent ? e.parent.children : this.roots;
    const i = list.indexOf(e);
    if (i >= 0) list.splice(i, 1);
    e.parent = null;
  }
  remove(e) { this.detach(e); }

  /** Muda o pai preservando a posição no mundo. Recusa ciclos. */
  reparent(e, parent) {
    if (parent === e || (parent && parent.isDescendantOf(e))) return false;
    const wp = e.worldPosition();
    this.add(e, parent);
    e.setWorldPosition(wp);
    return true;
  }

  duplicate(e) {
    const copy = (src, parent) => {
      const n = new Entity(parent ? src.name : src.name + ' (cópia)');
      n.position = [...src.position]; n.rotation = [...src.rotation]; n.scale = [...src.scale]; n.active = src.active;
      n.components = JSON.parse(JSON.stringify(src.components, (k, v) => (k[0] === '_' ? undefined : v)));
      this.add(n, parent);
      for (const c of src.children) copy(c, n);
      return n;
    };
    return copy(e, e.parent);
  }

  toJSON() {
    const entities = [];
    for (const e of this.all()) {
      entities.push({
        id: e.id, name: e.name, parent: e.parent ? e.parent.id : null,
        position: e.position, rotation: e.rotation, scale: e.scale, active: e.active,
        components: JSON.parse(JSON.stringify(e.components, (k, v) => (k[0] === '_' ? undefined : v))),
      });
    }
    return { format: 'forja-scene', version: 1, settings: this.settings, entities };
  }

  static fromJSON(data) {
    const s = new Scene();
    s.settings = { ...s.settings, ...(data.settings || {}) };
    const byId = new Map();
    let maxId = 0;
    for (const d of data.entities || []) {
      const e = new Entity(d.name);
      e.id = d.id; maxId = Math.max(maxId, d.id);
      e.position = [...d.position]; e.rotation = [...d.rotation]; e.scale = [...d.scale];
      e.active = d.active !== false; e.components = d.components || [];
      byId.set(e.id, e);
      s.add(e, d.parent != null ? byId.get(d.parent) || null : null);
    }
    nextId = Math.max(nextId, maxId + 1);
    return s;
  }
}
