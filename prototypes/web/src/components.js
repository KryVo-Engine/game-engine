// Registro de componentes: define defaults e o esquema que o Inspetor usa para
// montar a UI automaticamente (mesma ideia da serialização reflexiva de editores de engine).

export const DEFAULT_SCRIPT = `// Variáveis disponíveis: entity, input, log
let t = 0;

function start() {
  log('Olá de ' + entity.name);
}

function update(dt) {
  t += dt;
  entity.position[1] = 1.5 + Math.sin(t * 2) * 0.5;
}
`;

export const Registry = {
  MeshRenderer: {
    icon: '◼',
    defaults: () => ({ mesh: 'cube', color: '#d9d9d9', shininess: 32, unlit: false, castShadow: true }),
    fields: [
      { k: 'mesh', label: 'Malha', t: 'select', o: ['cube', 'sphere', 'plane', 'cylinder'] },
      { k: 'color', label: 'Cor', t: 'color' },
      { k: 'shininess', label: 'Brilho', t: 'number', min: 1, max: 256, step: 1 },
      { k: 'unlit', label: 'Sem luz', t: 'bool' },
      { k: 'castShadow', label: 'Projeta sombra', t: 'bool' },
    ],
  },
  Light: {
    icon: '☀',
    defaults: () => ({ kind: 'directional', color: '#fff4e0', intensity: 1.2, range: 12 }),
    fields: [
      { k: 'kind', label: 'Tipo', t: 'select', o: ['directional', 'point'] },
      { k: 'color', label: 'Cor', t: 'color' },
      { k: 'intensity', label: 'Intensidade', t: 'number', min: 0, max: 20, step: 0.1 },
      { k: 'range', label: 'Alcance', t: 'number', min: 0.1, max: 200, step: 0.5 },
    ],
  },
  Camera: {
    icon: '🎥',
    defaults: () => ({ fov: 60, near: 0.1, far: 200 }),
    fields: [
      { k: 'fov', label: 'FOV', t: 'number', min: 10, max: 150, step: 1 },
      { k: 'near', label: 'Near', t: 'number', min: 0.01, max: 10, step: 0.01 },
      { k: 'far', label: 'Far', t: 'number', min: 1, max: 5000, step: 10 },
    ],
  },
  Collider: {
    icon: '⬚',
    defaults: () => ({ shape: 'box' }),
    fields: [{ k: 'shape', label: 'Forma', t: 'select', o: ['box', 'sphere'] }],
  },
  RigidBody: {
    icon: '⚙',
    defaults: () => ({ mass: 1, useGravity: true, bounce: 0.3 }),
    fields: [
      { k: 'mass', label: 'Massa', t: 'number', min: 0.01, max: 1000, step: 0.1 },
      { k: 'useGravity', label: 'Gravidade', t: 'bool' },
      { k: 'bounce', label: 'Quique', t: 'number', min: 0, max: 1, step: 0.05 },
    ],
  },
  Spinner: {
    icon: '↻',
    defaults: () => ({ speed: [0, 60, 0] }),
    fields: [{ k: 'speed', label: 'Graus/s', t: 'vec3' }],
  },
  Script: {
    icon: '{}',
    defaults: () => ({ code: DEFAULT_SCRIPT }),
    fields: [{ k: 'code', label: 'Código', t: 'code' }],
  },
};

export function makeComponent(type, overrides = {}) {
  if (!Registry[type]) throw new Error('Componente desconhecido: ' + type);
  return { type, ...Registry[type].defaults(), ...overrides };
}
