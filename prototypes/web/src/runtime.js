// Runtime de jogo: loop de gameplay (scripts, comportamentos) + física em passo fixo.
import { physicsStep } from './physics.js';

export class Input {
  constructor() {
    this.keys = new Set();
    this.pressed = new Set();
    const typing = (e) => /^(INPUT|TEXTAREA|SELECT)$/.test(e.target.tagName);
    addEventListener('keydown', (e) => { if (typing(e)) return; if (!this.keys.has(e.code)) this.pressed.add(e.code); this.keys.add(e.code); });
    addEventListener('keyup', (e) => this.keys.delete(e.code));
    addEventListener('blur', () => this.keys.clear());
  }
  key(code) { return this.keys.has(code); }
  down(code) { return this.pressed.has(code); }
  axis(name) {
    const k = (a, b) => (this.key(a) ? 1 : 0) - (this.key(b) ? 1 : 0);
    if (name === 'Horizontal') return k('KeyD', 'KeyA') || k('ArrowRight', 'ArrowLeft');
    if (name === 'Vertical') return k('KeyW', 'KeyS') || k('ArrowUp', 'ArrowDown');
    return 0;
  }
  endFrame() { this.pressed.clear(); }
}

export class Runtime {
  constructor(scene, input, log) {
    this.scene = scene; this.input = input; this.log = log; this.acc = 0;
  }

  start() {
    for (const e of this.scene.all()) {
      const sc = e.get('Script');
      if (!sc) continue;
      try {
        const factory = new Function('entity', 'input', 'log', sc.code +
          '\n;return { start: typeof start === "function" ? start : null, update: typeof update === "function" ? update : null };');
        sc._inst = factory(e, this.input, (m) => this.log(`[${e.name}] ${m}`));
        if (sc._inst.start) sc._inst.start();
      } catch (err) {
        sc._inst = null;
        this.log(`Script de "${e.name}": ${err.message}`, 'error');
      }
    }
  }

  update(dt) {
    for (const e of this.scene.all()) {
      if (!e.activeInHierarchy()) continue;
      const sp = e.get('Spinner');
      if (sp) for (let i = 0; i < 3; i++) e.rotation[i] += sp.speed[i] * dt;
      const sc = e.get('Script');
      if (sc && sc._inst && sc._inst.update) {
        try { sc._inst.update(dt); } catch (err) { sc._inst = null; this.log(`Script de "${e.name}": ${err.message}`, 'error'); }
      }
    }
    this.acc += dt;
    while (this.acc >= 1 / 60) { physicsStep(this.scene, 1 / 60); this.acc -= 1 / 60; }
  }
}
