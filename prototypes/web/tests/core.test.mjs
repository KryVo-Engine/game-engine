import test from 'node:test';
import assert from 'node:assert/strict';
import { M, V } from '../src/math.js';
import { Scene, Entity } from '../src/scene.js';
import { makeComponent } from '../src/components.js';
import { physicsStep } from '../src/physics.js';
import { createEntity, sampleScene } from '../src/factory.js';

const near = (a, b, eps = 1e-4) => assert.ok(Math.abs(a - b) < eps, `${a} !~ ${b}`);

test('M.invert: A · A⁻¹ = I', () => {
  const a = M.trs([1, 2, 3], [30, 45, 60], [2, 1, 0.5]);
  const p = M.mul(a, M.invert(a));
  for (let i = 0; i < 16; i++) near(p[i], i % 5 === 0 ? 1 : 0);
});

test('rotação: luz com rotX(-50) aponta para baixo (-Z local vira -Y)', () => {
  const d = M.dir(M.trs([0, 0, 0], [-50, 0, 0], [1, 1, 1]), [0, 0, -1]);
  assert.ok(d[1] < -0.7);
});

test('picking/projeção: project e ray são inversos', () => {
  const vp = M.mul(M.perspective(60, 1.5, 0.1, 100), M.lookAt([0, 3, 8], [0, 0, 0], [0, 1, 0]));
  const s = M.project(vp, [1, 0.5, -1], 900, 600);
  const r = M.ray(vp, s[0], s[1], 900, 600);
  const t = V.len(V.sub([1, 0.5, -1], r.o));
  const q = V.add(r.o, V.mul(r.d, t));
  near(q[0], 1, 1e-2); near(q[1], 0.5, 1e-2); near(q[2], -1, 1e-2);
});

test('cena: serialização ida e volta + hierarquia', () => {
  const s = sampleScene();
  const filho = createEntity('cube'); s.add(filho, s.roots[0]);
  const json = JSON.parse(JSON.stringify(s.toJSON()));
  const s2 = Scene.fromJSON(json);
  assert.deepEqual(s2.toJSON(), s.toJSON());
  assert.equal([...s2.all()].length, [...s.all()].length);
});

test('cena: reparent recusa ciclo e preserva posição no mundo', () => {
  const s = new Scene(), a = s.add(new Entity('a')), b = s.add(new Entity('b'), a);
  assert.equal(s.reparent(a, b), false);
  a.position = [5, 0, 0]; b.position = [1, 0, 0];
  const antes = b.worldPosition();
  s.reparent(b, null);
  near(b.worldPosition()[0], antes[0]);
});

test('física: esfera cai e repousa sobre o chão; caixa também', () => {
  const s = new Scene();
  const chao = createEntity('cube'); chao.position = [0, -0.5, 0]; chao.scale = [20, 1, 20]; s.add(chao);
  const bola = createEntity('sphere'); bola.position = [0, 4, 0]; bola.components.push(makeComponent('RigidBody')); s.add(bola);
  const caixa = createEntity('cube'); caixa.position = [3, 4, 0]; caixa.components.push(makeComponent('RigidBody', { bounce: 0 })); s.add(caixa);
  for (let i = 0; i < 400; i++) physicsStep(s, 1 / 60);
  near(bola.worldPosition()[1], 0.5, 0.05);
  near(caixa.worldPosition()[1], 0.5, 0.05);
});
