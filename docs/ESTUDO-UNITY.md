# Estudo: Unity 6000.3.20f1 → técnicas para a KryVo

Versão analisada: Unity Editor 6000.3.20f1 (instalação local, só pela estrutura de pastas e nomes de módulos).

## Método (e limites)

Este estudo usa apenas **observação externa**: nomes de arquivos/módulos da instalação, a lista de pacotes
embutidos e a API pública documentada. **Não houve decompilação nem cópia de código do Unity.**
O EULA da Unity restringe engenharia reversa do software; por isso o caminho adotado é *clean-room*:
inventariar **o que** existe, aprender **como** o problema é resolvido pela literatura pública
(Game Engine Architecture, Real-Time Rendering, docs/talks da Unity, código aberto como Godot/Bevy) e
escrever implementação própria. A ferramenta [rea](https://github.com/morluto/rea) (análise de .NET/nativo)
fica como opção para inspecionar *binários seus*, ou para inspeção que você confirme ser permitida
na sua licença. Eu a evitaria contra `UnityEditor.dll`/`Unity.exe`.

## Mapa de módulos observado → equivalente na KryVo

| Área (módulos da instalação) | O que faz | Status na KryVo |
|---|---|---|
| `CoreModule` (GameObject, Transform, Component, Scene) | Modelo de cena, hierarquia, ciclo de vida | ✅ `scene.js`, `components.js` |
| `PropertiesModule`, `JSONSerializeModule` | Serialização reflexiva, inspetor automático | ✅ esquema `Registry` → inspetor; cena em JSON |
| `SceneViewModule`, `GridAndSnapModule`, `HierarchyModule` | Viewport, gizmos, grid, hierarquia | ✅ `editor.js` (sem snap ainda) |
| `PhysicsModule` (PhysX), `Physics2DModule` | Rigidbody, colliders | ✅ mini-física AABB/esfera · 🔜 rotação, joints, 2D |
| `PlayModeModule` | Play/Stop com restauração da cena | ✅ snapshot → run → restore |
| `UnityEngine.Scripting` / Mono + IL2CPP | Scripts de gameplay | ✅ JS com `start/update` · 🔜 hot-reload, API tipada |
| `UIElementsModule`, `UIBuilder`, `IMGUI` | UI do editor e do jogo | ◐ UI do editor em DOM · 🔜 UI in-game |
| URP / HDRP (`render-pipelines.*`) | Pipelines de renderização | ◐ forward + shadow map PCF · 🔜 PBR, HDR, bloom |
| `ShaderCompilationModule`, Shader Graph | Shaders e grafo visual | 🔜 |
| `AnimationModule`, `DirectorModule` (Timeline) | Animação, timeline | 🔜 |
| `AudioModule` | Áudio, mixer | 🔜 (WebAudio) |
| `ParticleSystemModule`, VFX Graph | Partículas | 🔜 |
| `TerrainModule`, `TilemapModule`, `SpriteShape` | Mundo/2D | 🔜 |
| `GIModule`, `LightBaker.exe`, Umbra | Lightmaps, occlusion | 🔜 (pesquisar) |
| `AssetBundleModule`, `ContentLoad`, `BuildProfile`, `PlaybackEngines` | Assets, build multiplataforma | 🔜 export como página web |
| Package Manager (`com.unity.*`), `test-framework`, `Bee` (build) | Pacotes, testes, build incremental | ◐ testes com `node --test` |
| ECS (`feature.ecs`) | Dados orientados a dados | 🔜 (a KryVo já separa dados de sistemas) |

Observações estruturais úteis tiradas só do layout: o editor é **modular** (um assembly por módulo),
com um núcleo nativo (C++, `Unity.exe`) e uma camada gerenciada (C#) para scripts/editor; ferramentas
pesadas ficam em **processos separados** (`UnityShaderCompiler.exe`, `LightBaker.exe`, `bee_backend.exe`,
`UnityYAMLMerge.exe`) — boa prática de isolamento e paralelismo a imitar quando a KryVo crescer.

## Técnicas implementadas (e onde estudar mais)

- **Entidades + componentes de dados, sistemas separados** — componente é JSON puro; comportamento vive em
  `renderer`, `physics`, `runtime`. Torna serialização, undo e Play/Stop triviais.
- **Undo por snapshot de cena** — simples e robusto; evoluir para comandos/diffs quando cenas ficarem grandes.
- **Play Mode = snapshot → executar → restaurar** — nunca persistir mudanças feitas durante o jogo.
- **Inspetor guiado por esquema** — `Registry.fields` gera a UI; novo componente = só declarar campos.
- **Shadow map direcional** (ortográfico, PCF 3x3, bias por inclinação, polygon offset).
- **Picking** por raio contra OBB no espaço local (matriz inversa do mundo).
- **Gizmo** por distância tela→segmento e projeção do arrasto no eixo em pixels.
- **Física** com integração semi-implícita de Euler + impulso + correção posicional iterativa.

## Próximos passos sugeridos (por valor/esforço)

1. Sistema de **assets** (importar glTF/OBJ, texturas) e painel de projeto.
2. **PBR** (metallic/roughness, IBL) + HDR + bloom.
3. **Prefabs** e cenas aninhadas.
4. Física com rotação (OBB/GJK) e raycasts expostos aos scripts.
5. **Animação** (keyframes + esqueleto) e **áudio**.
6. **Build/export** do jogo como página autônoma (runtime sem editor).
7. Migrar o núcleo para TypeScript e/ou WebGPU quando a API estabilizar.
