# 03 — Renderização

Plano técnico dos gráficos da KryVo, do 2D pixel art ao mundo aberto. Estado **hoje** (✅) e **marcos** (M#) em [13](../05-Producao/13-ROADMAP-MESTRE.md).

## 1. Estado atual ✅

- OpenGL 3.3 core via Silk.NET; ImGui para o editor.
- Um **renderizador único** desenha **malhas 3D** (cubo/esfera/plano/cilindro) e **sprites** na mesma cena e no mesmo buffer de profundidade.
- **Luz:** 1 direcional com **sombra** (shadow map 2048, PCF 3×3) + até 8 pontuais; **Blinn-Phong**; ambiente hemisférico; **neblina** exponencial.
- **Sprites** com textura PNG/JPG, cor, camada, **iluminação opcional** (ambiente + sol + pontuais) e **emissão**.
- **HDR (RGBA16F)** → **pós-processo**: bloom (brilho → desfoque gaussiano em meia resolução ×3), **tonemap ACES**, exposição, vinheta, saturação, contraste.
- Ordenação de sprites: **camada → altura (Y)** em câmera ortográfica; **distância** em perspectiva.
- Linhas (grade, gizmos) por cima, reaproveitando a profundidade.
- Duas vistas independentes (Cena e Jogo) com alvos próprios.

Limitações conhecidas: sem *batching* (1 draw por sprite), sem atlas, sem câmera pixel-perfect, sem normais em sprites, sem sombra 2D, sem PBR,
sem cascatas, sem culling, sem instancing, sem RHI.

## 2. Pipeline de quadro (alvo)

```
        ┌─ Culling (frustum; depois oclusão) ─ lista de visíveis por tipo
        ├─ Sombras: CSM (direcional) · atlas (spot/point) · sombras 2D (casters)
        ├─ Passe de profundidade/normais (opcional: SSAO, 2.5D com normais)
        ├─ Passe principal HDR: opacos → máscara (alpha test) → transparentes → sprites
        ├─ Pós-processo (grafo): SSAO → bloom → grading (LUT) → tonemap → AA → vinheta/CRT → saída
        ├─ UI do jogo (por cima, sem pós)
        └─ Apresentação (escala inteira + barras para pixel art)
```

Implementar como **grafo de passes** (*frame graph*) a partir do M9: cada passe declara entradas/saídas; o grafo aloca e reaproveita alvos temporários.

## 3. 2D e pixel art (M2)

| Tema | Decisão | Detalhe |
|---|---|---|
| **Resolução interna** | Fixa por projeto (ex.: 480×270, 640×360) | Render no alvo interno → **escala inteira** para a tela (×2, ×3, ×4) com barras → pixels nítidos |
| **Filtragem** | `Nearest` para pixel art; `Linear` para arte HD | Por textura (campo no importador) |
| **Câmera pixel-perfect** | Posição da câmera **arredondada** ao pixel; sprites alinhados à grade | Evita tremida ("shimmer") no movimento |
| **Pixels por unidade (PPU)** | Por projeto (padrão 16 ou 32) | 1 unidade de mundo = PPU pixels; exemplo isométrico usa 64×32 ⇒ PPU 64 |
| **Atlas de texturas** | Empacotar sprites em atlas (retângulos com padding 1–2 px) | Menos trocas de textura; importador gera atlas ([08 §3](08-ASSETS-E-PIPELINE.md)) |
| **Batching** | **Instancing**/buffer dinâmico: 1 draw por (textura, material, camada) | Meta: 10.000 sprites em < 2 ms de CPU |
| **9-slice, repetição, flip** | Suportar | UI e plataformas |
| **Animação** | Clipes por quadros + eventos (§ [08 §4](08-ASSETS-E-PIPELINE.md)) | Frame atual escolhe retângulo do atlas |
| **Sub-pixel** | Proibido em pixel art; permitido em arte HD | Opção por projeto |

## 4. Ordenação 2.5D (M2) — o ponto técnico mais delicado

**Problema:** em tilemap isométrico/top-down todos os tiles têm o mesmo Z; o hardware de profundidade não ordena.
Fontes mostram duas abordagens: **ordenar por altura na tela (eixo Y)** (Unity usa eixo de ordenação personalizado (0,1,0) — e o modo "Individual" custa desempenho) e
**profundidade por pixel** com máscaras em shader **[F]**.

### Estratégia em camadas (do simples ao completo)

1. **(✅ feito)** Ordenar por **camada → Y de base**. Resolve 90% (personagem atrás/na frente de caixas).
2. **Âncora de ordenação** por sprite (ponto "pé" configurável) em vez do centro → objetos altos (árvore, pilar) ordenam pela base.
3. **Altura Z** do mundo (andares): chave de ordenação = `y_tela − z * passoDeAltura` + camadas por andar.
4. **Tiles/objetos que cobrem o jogador:** "tiles de oclusão" com **transparência por proximidade** (fade) ou **recorte** (dither) quando o jogador está atrás.
5. **Profundidade por pixel** (quando 1–4 não bastarem): cada sprite grande tem **mapa de profundidade** (textura auxiliar ou canal) escrito no buffer de profundidade → ordem correta **dentro** do mesmo sprite
   (ex.: personagem no degrau de uma escada). Custo: shader extra + arte extra (ferramenta gera a partir da altura do tile).
6. **Mistura com 3D:** props 3D desenhados normalmente (profundidade real); o chão 2D escreve profundidade aproximada para ocultar corretamente.

**Critério de pronto (M2):** cena isométrica com personagem, caixas, paredes e uma escada; personagem nunca "atravessa" visualmente (teste de captura).

## 5. Iluminação (M5 → M9)

### 5.1 Luzes 2D/2.5D

| Passo | Técnica |
|---|---|
| ✅ Pontual/direcional em sprites | Iluminação por pixel com normal fixa (virada para a câmera) |
| **Normais em sprites** (M5) | Textura `_n` ao lado do sprite (normal tangente); shader usa para dar volume. Ferramenta gera normais a partir de altura/forma |
| **Tipos de luz 2D** | Pontual (raio, queda), **cone** (spot), **global** (sol/lua), **cookie** (máscara de forma, ex.: janela, chama) |
| **Sombras 2D** (M9) | *Casters*: polígonos/segmentos dos tiles sólidos → *ray casting 2D* por luz (mapa de sombra radial 1D) ou **vísibilidade por polígono** |
| **Camadas/máscaras** | Luz afeta só certas camadas; luzes de HUD separadas |
| **Custo** | **Luzes por tile/cluster** (limite de N luzes por pixel); luzes estáticas "assadas" em textura quando possível |
| **Dia/noite** | Curva de cor ambiente + intensidade do sol ao longo do tempo (dados no projeto) |

### 5.2 3D
Luzes direcional/pontual/spot, **IBL** (probe de ambiente), sombras cascateadas (§8). **GI:** começar com **light probes** (esféricos) e ambient oclusion (SSAO);
evitar GI dinâmica completa (cara). Para N4: probes por região + *skylight* dinâmico (céu) — como Far Cry 2/3 **[C]**.

## 6. Pós-processamento (grafo)

| Efeito | Estado | Notas |
|---|---|---|
| Bloom | ✅ | Evoluir para **bloom em mip-chain** (mais suave e barato) no M9 |
| Tonemap ACES | ✅ | Adicionar *Reinhard*, *AgX*/*Khronos PBR Neutral* **[C]** como opções |
| Exposição, saturação, contraste, vinheta | ✅ | |
| **Color grading por LUT 3D** | ⏳ M9 | Artista pinta/importa LUT 32³; transição entre LUTs (dia/noite, áreas) |
| **AA** (FXAA/SMAA) | ⏳ M10 | Pixel art usa escala inteira, **sem** AA |
| **SSAO/GTAO** | ⏳ M10 | Só 3D |
| **Filtros de estilo** | 💡 | Scanlines/CRT, aberração cromática, ondulação (água), outline |
| **Profundidade de campo, motion blur** | 💡 | Só se um jogo pedir |
| **Volumes de pós** | ⏳ M9 | Regiões (caixas) com configurações próprias que se misturam |

Regras: tudo em **HDR linear** até o tonemap; ordem fixa e documentada; cada efeito com **liga/desliga** e custo medido.

## 7. 3D PBR (M10)

- **Materiais:** albedo, normal, **ORM** (oclusão/rugosidade/metal) e emissivo — mapeamento direto do **glTF 2.0**.
- **BRDF:** Cook-Torrance GGX + Smith + Schlick **[C]** (referência: pbr-book.org e LearnOpenGL).
- **IBL:** irradiância difusa (harmônicos esféricos), *prefilter* especular, LUT de BRDF; *skybox* HDR/céu procedural.
- **Variantes de shader:** por *keywords* (com/sem normal map, skin, instanced…), compiladas no build; **hot-reload de shader** no editor (M5).
- **Animação esquelética:** *skinning* em GPU (até 4 ossos/vértice); clipes + *blending*; glTF (SharpGLTF) **[F]** ([08](08-ASSETS-E-PIPELINE.md)).
- **Estilo híbrido:** *toon/cel shading* e **outline** opcionais para combinar 3D com pixel art (M11).

## 8. Sombras

| Tipo | Técnica | Marco |
|---|---|---|
| Direcional | **CSM** (3–4 cascatas, divisão logarítmica/PSSM, estabilizar por texel), PCF/PCSS | M10 |
| Spot | Shadow map único | M10 |
| Pontual | Cubemap ou atlas de 6 faces (caro: limitar nº de luzes com sombra) | M10 |
| Sprites | Projetam sombra "falsa" (elipse/*blob*) ou sombra por altura | M5 |
| 2D | Ver §5.1 | M9 |
| Hoje ✅ | 1 mapa 2048, PCF 3×3, bias por inclinação, centro seguindo a câmera | |

## 9. Estratégia de renderização (decisão por nível)

| Estratégia | Vantagem | Custo | Quando |
|---|---|---|---|
| **Forward** (atual) | Simples; transparência fácil; MSAA | Luzes limitadas por objeto | N1–N2 |
| **Forward+ / clustered** | Muitas luzes; mantém forward | Passe de classificação de luzes | **N3 (alvo)** |
| **Deferred** | Muitas luzes; efeitos de tela | Banda larga; transparência separada; sem MSAA simples | N4 se muitos efeitos de tela |
| **Visibility buffer / GPU-driven** | Muito eficiente em cenas enormes | Complexo | N4/N5+ (pesquisa) |

**Recomendação:** ficar em *forward* até o M10; ir a **Forward+ clustered** no N3; reavaliar deferred no N4 com dados de desempenho.

## 10. Culling, LOD e instancing (M12)

1. **Frustum culling** por AABB (hierarquia simples/grade) — barato, entra no M10.
2. **Oclusão** (Hi-Z ou *software rasterizer* pequeno **[C]**) — N4.
3. **LOD** por distância: malhas (LOD0..N) e **billboards** para vegetação distante; **HLOD** para grupos distantes (proxy único) **[F]**.
4. **Instancing GPU** (`DrawElementsInstanced`) para repetidos; **indirect draw** quando migrar a RHI moderna.
5. **Batching** de sprites e de pequenas malhas estáticas.

## 11. Mundo aberto: terreno, vegetação, céu, água (N4, M12)

| Sistema | Técnica | Observações |
|---|---|---|
| **Terreno** | Mapa de altura em **chunks** + **clipmaps** ou **CDLOD** (LOD contínuo) **[F, blog]**; camadas de textura por **splat map** com *texture arrays*; **triplanar** em penhascos | Far Cry 1: heightmap + oclusão + LOD ativo para grandes distâncias **[F]** |
| **Vegetação** | **Instancing** + LOD + billboards; vento por *vertex shader*; pintura por mapa de densidade; culling por chunk | Far Cry 2: vegetação destrutível (regeneração: **[?]**) |
| **Céu** | Atmosfera procedural (Preetham/Hillaire), sol/lua, estrelas, nuvens (volumétricas ou *scrolling*), **hora do dia** | Dia/noite completo foi marca do Dunia **[F]** |
| **Água** | Superfície com ondas (Gerstner), refração/reflexão (planar/SSR), espuma na costa, **oclusão de luz** subaquática | |
| **Volumétricos** | Neblina volumétrica/raios de luz (grade 3D de froxels) | Dunia 2 citou iluminação volumétrica **[F]** |
| **Fogo/efeitos** | Partículas GPU + luz dinâmica; **simulação** de propagação em grade | Dunia: fogo se propaga com vento/clima **[F]** |

## 12. Migração para RHI e Vulkan (M15, ver [14](../02-Arquitetura/14-CAMINHO-PARA-MOTOR-PROPRIO.md))

Ordem **segura** (cada passo termina com o jogo funcionando e o teste de imagem igual):

1. Introduzir `IRenderDevice` e mover **todo** o código OpenGL do `Render` para `KryVo.Rhi.OpenGL` (mesmo comportamento).
2. Trocar chamadas diretas por *command lists* (o backend OpenGL executa em ordem).
3. Migrar shaders para **GLSL→SPIR-V** (+ SPIRV-Cross para o GL).
4. Escrever o backend **Vulkan** (Silk.NET tem *bindings* Vulkan 1.4 **[F]**; Silk.NET **não** é uma camada de abstração — a abstração é nossa **[F]**).
5. Comparar imagens (*golden tests*) entre backends; só então fazer Vulkan o padrão.
6. Multithreading: gravar *command lists* em jobs paralelos.

WebGPU (Silk.NET tem *bindings* **[F]**) fica como opção futura para executáveis portáteis.

## 13. Pipeline de shaders

- Arquivos `.glsl`/`.hlsl` em `Assets/Shaders` com `#include` e *keywords*; **importador** valida e compila; erros aparecem no Console com **arquivo:linha**.
- **Hot-reload de shader** (recompilar ao salvar) — enorme ganho de iteração (M5).
- Cache de variantes em disco; no jogo exportado, só variantes usadas (*shader stripping*).
- Hoje ✅: shaders são strings em `Fontes.cs` (aceitável até o M5).

## 14. Ferramentas de depuração gráfica (M5/M9)

Modo **wireframe**, **overdraw**, visualização de **normais**, **profundidade**, **cobertura de luz**, **contagem de draw calls/triângulos** (✅ básico no HUD),
**GPU timers** (queries OpenGL/Vulkan) por passe, **captura de quadro** (integração com RenderDoc **[C]**).

## 15. Orçamentos de desempenho (alvos)

| Cenário | Alvo |
|---|---|
| 2D/2.5D (N2) | 60 fps em GPU integrada; ≤ 300 draw calls; ≤ 3 ms CPU de render |
| 3D médio (N3) | 60 fps em GTX 1060-classe; ≤ 2.000 draw calls; 3–4 cascatas |
| Mundo aberto (N4) | 30–60 fps em RTX 2060-classe; instancing/HLOD obrigatórios |

## 16. Mapa por marco

| Marco | Entrega de render |
|---|---|
| M2 | Câmera pixel-perfect, atlas, batching, ordenação com âncora e altura |
| M5 | Normais em sprites, hot-reload de shader, sombras "blob" |
| M9 | Grafo de passes, LUT, volumes de pós, sombras 2D, bloom em mip-chain |
| M10 | glTF + PBR + IBL, CSM, SSAO, frustum culling, Forward+ |
| M11 | Mistura 2D/3D polida, toon/outline |
| M12 | Terreno, vegetação, céu, água, LOD/HLOD, instancing |
| M15 | RHI + Vulkan, multithreading |
