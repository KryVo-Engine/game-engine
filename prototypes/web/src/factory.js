// Fábrica de objetos (menu "Adicionar") e cena de exemplo.
import { Entity, Scene } from './scene.js';
import { makeComponent } from './components.js';

const NAMES = { cube: 'Cubo', sphere: 'Esfera', plane: 'Plano', cylinder: 'Cilindro', sun: 'Luz Direcional', point: 'Luz Pontual', camera: 'Câmera', empty: 'Vazio' };

export function createEntity(kind) {
  const e = new Entity(NAMES[kind] || kind);
  const add = (t, o) => e.components.push(makeComponent(t, o));
  switch (kind) {
    case 'cube': add('MeshRenderer', { mesh: 'cube' }); add('Collider', { shape: 'box' }); break;
    case 'sphere': add('MeshRenderer', { mesh: 'sphere' }); add('Collider', { shape: 'sphere' }); break;
    case 'plane': add('MeshRenderer', { mesh: 'plane' }); add('Collider', { shape: 'box' }); break;
    case 'cylinder': add('MeshRenderer', { mesh: 'cylinder' }); add('Collider', { shape: 'box' }); break;
    case 'sun': e.rotation = [-50, -30, 0]; e.position = [0, 8, 0]; add('Light', { kind: 'directional' }); break;
    case 'point': e.position = [0, 3, 0]; add('Light', { kind: 'point', intensity: 2, range: 10 }); break;
    case 'camera': e.position = [0, 4, 12]; e.rotation = [-15, 0, 0]; add('Camera'); break;
  }
  return e;
}

export function sampleScene() {
  const s = new Scene();
  const make = (kind, name, p, sc, color, extra) => {
    const e = createEntity(kind);
    e.name = name; e.position = p; if (sc) e.scale = sc;
    const mr = e.get('MeshRenderer'); if (mr && color) mr.color = color;
    if (extra) extra(e);
    return s.add(e);
  };
  make('cube', 'Chão', [0, -0.2, 0], [24, 0.4, 24], '#59606b');
  make('sphere', 'Esfera Quicante', [0, 6, 0], [1.2, 1.2, 1.2], '#ff7a2f', (e) => e.components.push(makeComponent('RigidBody', { bounce: 0.65 })));
  make('cube', 'Caixa Dinâmica', [0.4, 9, 0.3], null, '#4aa8ff', (e) => e.components.push(makeComponent('RigidBody', { bounce: 0.2 })));
  make('cube', 'Caixa Fixa', [3.2, 0.5, 0], null, '#c9c9d4');
  make('cube', 'Cubo Giratório', [-3.2, 1.2, 0], [1.2, 1.2, 1.2], '#e8d44d', (e) => e.components.push(makeComponent('Spinner', { speed: [30, 60, 0] })));
  make('cylinder', 'Pilar Script', [-6, 1, -2], [1, 2, 1], '#6be28a', (e) => { e.components.push(makeComponent('Script')); e.components.find((c) => c.type === 'Collider').shape = 'box'; });
  make('sun', 'Sol', [0, 8, 0]);
  make('point', 'Luz Azul', [-3, 3, 3], null, null, (e) => { const l = e.get('Light'); l.color = '#4aa8ff'; l.intensity = 2.5; });
  make('camera', 'Câmera Principal', [0, 4.5, 13]);
  return s;
}
