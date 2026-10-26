# Forja Engine (MVP)

Engine 3D + editor próprios, em JavaScript puro (ES modules) e WebGL2. **Sem dependências, sem build.**
Projeto de estudo: entender como uma engine tipo Unity funciona construindo a sua.

## Rodar

```bash
npm start      # http://localhost:5173
npm test       # testes do núcleo (matemática, cena, física)
```

Requer Node 22+ e um navegador com WebGL2.

## O que já funciona

- **Editor**: hierarquia (arrastar para reparentar, ativar/desativar), inspetor automático, console,
  viewport com grid, câmera orbital (botão direito orbita · Shift/meio pan · roda zoom · `F` foca).
- **Ferramentas**: mover/girar/escalar com gizmo (`W`/`E`/`R`), seleção por clique, duplicar (`Ctrl+D`),
  excluir (`Del`), undo/redo (`Ctrl+Z`/`Ctrl+Y`), autosave no navegador, exportar/importar cena JSON.
- **Componentes**: MeshRenderer (cubo, esfera, plano, cilindro), Light (direcional com sombra / pontual),
  Camera, Collider, RigidBody, Spinner, **Script** (JS com `start()` e `update(dt)`).
- **Play Mode**: executa scripts e física, usa a câmera do jogo e restaura a cena ao parar.
- **Renderer**: forward Blinn-Phong, shadow map PCF, até 8 luzes pontuais, tonemapping filmic.

Convenções: mão direita, Y para cima, "frente" = −Z, rotação em graus (ordem Y·X·Z).

## Estrutura

```
index.html · style.css · server.mjs
src/math.js        vetores/matrizes, projeção, raio
src/scene.js       Entity, Scene, serialização
src/components.js  registro de componentes + esquema do inspetor
src/meshes.js      malhas procedurais
src/renderer.js    WebGL2 (sombras, luzes, linhas)
src/physics.js     rigid bodies + colisão AABB/esfera
src/runtime.js     loop de jogo, scripts, input
src/editor.js      UI do editor, gizmos, undo, play mode
src/factory.js     menu Adicionar + cena de exemplo
tests/             node --test
docs/ESTUDO-UNITY.md   inventário do Unity 6000.3.20 e roteiro
```

## Escrevendo um script

```js
// no componente Script — disponíveis: entity, input, log
function start() { log('oi'); }
function update(dt) {
  entity.position[0] += input.axis('Horizontal') * 5 * dt;
}
```

## Limitações conhecidas (MVP)

Colisores ignoram rotação (AABB), sem assets/texturas, sem animação/áudio/partículas, sem prefabs,
undo guarda a cena inteira, scripts rodam sem sandbox (são seus). Veja o roteiro em `docs/ESTUDO-UNITY.md`.
