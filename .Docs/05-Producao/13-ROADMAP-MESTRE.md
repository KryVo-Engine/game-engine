# 13 — Roadmap mestre (passo a passo)

O plano **completo e ordenado** para a KryVo virar uma engine usável de verdade e produzir jogos — do estado de hoje até mundos abertos.
Cada **marco (M#)** tem: objetivo · entregas numeradas · tarefas em ordem · testes · docs a atualizar · **critério de pronto** · dependências · estimativa.

Leitura rápida: §1 resume tudo; §2 mostra a ordem e o caminho crítico; **§4 em diante é o passo a passo**; §14 mostra os **primeiros 30 dias**.

---

## 1. Resumo (uma página)

| Marco | Nome | Resultado visível | Nível | Semanas* |
|---|---|---|:-:|:-:|
| **M0** ✅ | Fundação + editor usável | Editor com vistas Cena/Jogo, pós-processo, painel Projeto, 13 testes, `.exe` | — | feito |
| **M1** | Projetos e assistente | **Hub + "Novo Projeto" (2D/2.5D/3D/vazio)**, manifesto, configurações, ícone | N1 | 2–3 |
| **M2** | Núcleo 2.5D | **Tilemap** + câmera pixel-perfect/isométrica + animação de sprite + atlas | N1/N2 | 5–6 |
| **M3** | Scripts de verdade | **Hot-reload C#**, erros com linha, input por ações, mundo de teste | N1 | 3–4 |
| **M4** | Física 2D e personagem | Colisão, gatilhos, controlador top-down, altura (z) | N1/N2 | 3–4 |
| **M5** | Ferramentas profissionais | **Docking, undo por comando, GUID/assets, prefabs, pincel de tiles, animação, CI** | N2 | 8–10 |
| **M6** | Base de jogo | **Áudio, UI do jogo, save/load, localização, eventos, kit Gameplay** | N2 | 5–6 |
| **M7** | Player e exportação | **`MeuJogo.exe` sem editor**, `.kpak`, perfis de build, ZIP | N1/N2 | 4 |
| **M8** | **Primeiro jogo (vertical slice)** | Combate, IA, diálogo, itens, 1 mapa jogável do início ao fim | **N2** | 8–10 |
| **M9** | Polimento e demo pública | Profiler, sombras 2D, LUT, crash report, **demo no itch.io**, página Steam | N2 | 5–6 |
| ◆ **G1** | *Portão de decisão 1* | Continuar o motor? Ajustar? | | |
| **M10** | Fundação 3D | glTF, PBR, IBL, CSM, SSAO, culling, Forward+, **física 3D**, template 3D | **N3** | 10–12 |
| **M11** | Mistura 2.5D + 3D polida | Props 3D em mapas isométricos, toon/outline | N3 | 3–4 |
| ◆ **G2** | *Portão 2* | | | |
| **M12** | Mundo grande | Terreno, vegetação, céu, água, **streaming**, LOD/HLOD | **N4** | 16–20 |
| **M13** | Mundo vivo | NavMesh, IA com percepção, BT, NPCs com rotina, quests, dados moddáveis | N4/N5 | 12–16 |
| **M14** | Ferramentas de mundo | Editor de terreno/vegetação/navmesh, grafo visual (opcional) | N4/N5 | 8–12 |
| **M15** | RHI + Vulkan + jobs | Backend moderno e multithread | N4/N5 | 10–14 |
| ◆ **G3** | *Portão 3* | Caminho para o **motor próprio** ([14](../02-Arquitetura/14-CAMINHO-PARA-MOTOR-PROPRIO.md)) | | |

\* **Semanas de 1 pessoa focada, ±50%.** Com 3 pessoas em paralelo (§2.3), M1–M9 cabem em **~5–7 meses**; com 1 pessoa, **~11–15 meses**.
M12+ são **projetos de anos** — entram no mapa para guiar a arquitetura, não para marcar data.

---

## 2. Ordem, caminho crítico e paralelismo

### 2.1 Dependências

```
M0 ✅ ─▶ M1 ─▶ M2 ─┬─▶ M4 ─┐
                   ├─▶ M3 ─┤
                   └───────┴─▶ M5 ─▶ M6 ─▶ M7 ─▶ M8 ─▶ M9 ─▶ ◆G1 ─▶ M10 ─▶ M11 ─▶ ◆G2 ─▶ M12 ─▶ M13 ─▶ M14
                                                                              └──────────────────────▶ M15 ─▶ ◆G3
```
**Caminho crítico até o 1º jogo:** M1 → M2 → M3/M4 → M5 → M6 → M7 → M8 → M9.
M3 e M4 podem andar **juntos** depois do M2. M6 pode começar parte (áudio) cedo.

### 2.2 Trilhas (para equipe)

| Trilha | Quem | Marcos |
|---|---|---|
| **A — Engine/Render** | Líder técnico | M2 (render), M9 (grafo/LUT/sombras 2D), M10+ |
| **B — Ferramentas/Editor** | Programador de ferramentas | M1, M5, M9 |
| **C — Gameplay/Scripts** | Programador de gameplay | M3, M4, M6 (Gameplay), M8 |
| **D — Conteúdo** | Artista + designer | Arte de teste, tilesets, 1º mapa, validação de UX (desde o M2) |

### 2.3 Cenários de calendário (estimativa grosseira até o fim do M9)

| Equipe | Prazo | Observação |
|---|---|---|
| 1 pessoa | ~11–15 meses | Sem paralelismo; prioridade estrita |
| 2 pessoas | ~7–9 meses | Trilhas A+C e B+D |
| 3–4 pessoas | ~5–7 meses | Todas as trilhas |

---

## 3. Portões de decisão

| Portão | Quando | Pergunta | Critérios para **continuar** | Se não... |
|---|---|---|---|---|
| **G1** | Após M9 | "O motor entrega jogo 2.5D bom, com a nossa equipe, mais rápido que alternativas?" | Demo jogável publicada; iteração < 5 s; 0 crashes S0; equipe prefere a KryVo; custo de manter < 20% do tempo | Fazer o jogo em outra engine e manter a KryVo como ferramenta; ou reduzir escopo |
| **G2** | Após M11 | "Vale investir em 3D/mundo aberto no nosso motor?" | Jogo 1 publicado; receita/validação; plano de equipe para N4; protótipo 3D bom | Ficar em N2/N3; usar motor de mercado para N4 |
| **G3** | Após M15 | "Seguir para o motor próprio em C++/Rust?" | Gargalo comprovado do C#/arquitetura; equipe com expertise | Continuar em C# (já é nativo o bastante para a maioria dos jogos) |

Registrar cada portão em ADR com **dados** (métricas de [00 §6](../01-Visao/00-VISAO-E-PRINCIPIOS.md)).

---

## M0 ✅ — Fundação e editor usável (feito)

Estrutura (src/games/tests/docs), `npm run dev/test/publish`, 13 testes, `KryVo.exe`; editor com Hierarquia, Inspetor, vistas Cena/Jogo, Play/Pausa/Passo, undo/redo, painel Projeto (Assets),
paleta (Ctrl+P), atalhos (F1), status, pós-processamento HDR, sprites iluminados, cenas 3D/2D/isométrica; logo; docs; repositório no GitHub.
**Pendências de M0 a fechar no M1:** `main` protegida, modelos de PR/issue, `npm run setup`.

---

## M1 — Projetos e assistente de Novo Projeto  *(2–3 semanas)*

**Objetivo:** abrir a KryVo e **escolher o tipo de projeto** (2D, 2.5D isométrico, 3D, vazio), como pediu. Base de todos os próximos marcos.
**Doc:** [07 §3](../04-Editor/07-EDITOR-UX-E-TIPOS-DE-PROJETO.md).

### Entregas
- **M1.1** Manifesto `projeto.kryvo.json` (esquema, leitura/escrita, versão, migração).
- **M1.2** Estrutura de projeto padrão (`Assets/`, `Scripts/`, `Config/`) + `Projeto.Abrir` usando o manifesto.
- **M1.3** **Hub** (janela inicial): recentes (com miniatura/tipo/data), Abrir, Novo, versão.
- **M1.4** **Assistente Novo Projeto** (3 passos) com **modelos**: *2D Top-Down*, *2D Plataforma*, *2.5D Isométrico*, *3D Terceira Pessoa*, *Vazio 2D*, *Vazio 3D*.
- **M1.5** **Modelos como dados** em `templates/` (cópia + aplicação das respostas ao manifesto).
- **M1.6** Painel **Configurações do Projeto** (render, física, camadas, input, build) e **Preferências do Editor** (tema, escala, idioma, atalhos).
- **M1.7** **Ícone/logo** da KryVo na janela e no `.exe`; barra de título com projeto/cena.
- **M1.8** Processo: `main` protegida, modelo de PR/issue, `CODEOWNERS`, **`npm run setup`**, ADR-0001..0006 ([decisoes/](../02-Arquitetura/decisoes/)).

### Tarefas (ordem)
1. Definir classes `ManifestoDoProjeto` (Core) + JSON + testes (ida e volta, migração v1→v2 fictícia).
2. `Projeto.Abrir(manifesto)`; pastas padrão; mover **scripts do jogo** para `Scripts/` (ajustar `.csproj` do jogo).
3. Criar `templates/` com os 6 modelos (cena de exemplo + assets de teste + manifesto).
4. Implementar Hub (ImGui, sem projeto aberto) e fluxo "abrir projeto" (diálogo de pasta — adicionar *file dialog* simples ou usar `Win32` via biblioteca pequena).
5. Implementar assistente (estado de 3 passos, validação de nome/pasta, pré-visualização da estrutura).
6. Aplicar **layout padrão por tipo** (ex.: 2D → vista Cena em 2D; 3D → 3D) ao abrir.
7. Painéis de configurações; salvar manifesto; recarregar configurações.
8. Ícone (recurso do `.exe` + `SetWindowIcon`); título.
9. Processo/CI mínimo (build+testes no GitHub Actions).

### Testes
Manifesto (leitura/escrita/migração/validação); criar cada modelo em pasta temporária e **abrir** (smoke); `Projeto.Resolver` com manifestos diferentes.

### Critério de pronto
✅ Abrir o editor → **Novo Projeto → 2.5D Isométrico → Criar** → cai numa cena de exemplo funcional → **Play** — em **< 2 min**, por alguém que nunca viu a engine. Idem para 2D e 3D (3D com cena simples).
✅ Reabrir pelo Hub mostra o projeto nos recentes. ✅ `npm test` verde e CI verde.

**Depende de:** M0. **Docs a atualizar:** 07, 02 §11, README.

---

## M2 — Núcleo 2.5D: tilemap, câmera e animação  *(5–6 semanas)*

**Objetivo:** montar e ver um mapa isométrico/top-down com personagem animado na ordem certa. **Decide se o visual 2.5D fica bom.**
**Docs:** [03 §3–4](../03-Sistemas/03-RENDERIZACAO.md), [04 §3](../03-Sistemas/04-MUNDO-CENAS-E-DADOS.md), [08 §2–4](../03-Sistemas/08-ASSETS-E-PIPELINE.md).

### Entregas
- **M2.1 Câmera 2D de jogo:** pixel-perfect (resolução interna fixa, escala inteira, câmera arredondada ao pixel), seguir alvo com *dead zone*/suavização, limites, zoom inteiro.
- **M2.2 Câmera isométrica** (ortográfica) com conversão **mundo↔tela** (matemática em `Core`, **testada**).
- **M2.3 Sprite pipeline:** importador (opções: filtro, PPU, pivô), **sprite sheet**, **atlas** (packing + extrusão), referência (atlas, retângulo).
- **M2.4 Batching** de sprites (instancing/buffer dinâmico) — **meta 10.000 sprites < 2 ms CPU**.
- **M2.5 Animação de sprite:** `ClipeSprite` (quadros, duração, loop, eventos), `AnimadorSprite`, preview no inspetor.
- **M2.6 Tilemap (dados):** `Tilemap` (grade ortogonal/isométrica), **chunks 16×16**, **camadas**, **tileset** (propriedades por tile: colisão, altura, animação), IntGrid; serialização.
- **M2.7 Tilemap (render):** malha por chunk/textura, culling por chunk, tiles animados.
- **M2.8 Ordenação 2.5D:** âncora por sprite, altura z, chave de ordenação unificada tiles+atores+props, tiles que "cobrem" (fade/dither).
- **M2.9 Edição mínima de tiles:** pincel 1×1, borracha, conta-gotas, paleta de tiles no editor (o pincel completo vem no M5).
- **M2.10 Cena de referência** `Sala Isométrica` (herói animado, paredes, escada, caixas, tocha) como **teste de imagem**.

### Tarefas (ordem)
1. Math iso + testes (mundo↔tela, ordem de chaves) → 2. Câmera 2D/iso no `Render` (+ resolução interna) → 3. Importador de sprite/atlas → 4. Batching →
5. Animação → 6. Modelo de tilemap (Core) + serialização + testes → 7. Render de tilemap → 8. Ordenação com âncora/altura → 9. Paleta e pincel mínimo → 10. Cena de referência + captura.

### Testes
Unidade: conversões iso (ida e volta em grades 2:1 e 1:1), chunk indexação, serialização de tilemap, ordem de desenho; **captura** da sala de referência; *benchmark* de 10.000 sprites.

### Critério de pronto
✅ Sala isométrica de 40×40 tiles com **personagem animado** passando **atrás e na frente** de paredes e caixas, escada incluída, **sem artefato de ordem**, a **60 fps** em GPU integrada;
✅ pixel art **nítido** em 3 resoluções de janela (escala inteira); ✅ mapa salvo/aberto idêntico; ✅ pintar um tile e ver na hora na vista de Jogo.

**Depende de:** M1. **Riscos:** ordenação em casos extremos (objetos grandes/multi-tile) → plano B: profundidade por pixel ([03 §4](../03-Sistemas/03-RENDERIZACAO.md)).

---

## M3 — Scripts de verdade  *(3–4 semanas)*

**Objetivo:** iteração instantânea de código, com erros úteis. **Doc:** [06](../03-Sistemas/06-SCRIPTING-E-NO-CODE.md).

### Entregas
- **M3.1** Módulo `KryVo.Scripting`: **Roslyn** compila `Scripts/*.cs` em memória (+PDB) com referências corretas.
- **M3.2** **Hot-reload** com `AssemblyLoadContext` coletável: preserva estado (`[Campo]`/`[Salvar]`), recria componentes; Play contínuo.
- **M3.3** **Diagnósticos** no Console (arquivo:linha:coluna), clique abre no IDE (`code -g`/Visual Studio); mantém versão antiga se houver erro.
- **M3.4** Editor refaz **lista de componentes** e Inspetor ao recarregar (já refaz `Tipos` ✅).
- **M3.5** **Input por ações** v1 (`Config/input.json`, contextos, `Input.Apertou("Atacar")`) mantendo compatibilidade.
- **M3.6** **`MundoDeTeste`** (sem janela) para testes de integração.
- **M3.7** **Templates de script** (em branco, comportamento, gatilho) e atributos novos (`[Cabecalho]`, `[Intervalo]`, `[RequerComponente]`, `[Salvar]`).
- **M3.8** Analisadores Roslyn da engine (avisos).

### Tarefas
Compilar → Carregar → Descarregar (provar com teste de vazamento) → Preservar estado → Diagnósticos → Integração no editor (watcher + debounce) → Input por ações → `MundoDeTeste` → templates/atributos.

### Critério de pronto
✅ Alterar a velocidade de um script e **ver no jogo em < 3 s** sem fechar o editor, **em Play**; ✅ erro de sintaxe mostra `Arquivo.cs(12,5): …` e o jogo continua com a versão anterior;
✅ **20 recarregamentos seguidos sem vazamento** (teste com `WeakReference`) ✅ projeto com 100 scripts recompila em < 3 s.

**Depende de:** M1 (estrutura `Scripts/`), M2 (nada técnico, mas a cena de referência ajuda). **Riscos:** descarregamento bloqueado por referências → regras de [06 §2.2](../03-Sistemas/06-SCRIPTING-E-NO-CODE.md); fallback "reiniciar".

---

## M4 — Física 2D e personagem  *(3–4 semanas)*

**Objetivo:** andar, bater em paredes, acionar gatilhos. **Doc:** [05 §3](../03-Sistemas/05-FISICA-COLISAO-E-IA.md).

### Entregas
- **M4.1** `Fisica2D`: formas (AABB, círculo, cápsula), **broadphase** em grade, consultas (raio, sobreposição, varredura).
- **M4.2** **Colisão com tilemap** (formas por tile do tileset, polígonos mesclados por chunk).
- **M4.3** **Camadas e matriz** de colisão nas Configurações do Projeto.
- **M4.4** Eventos: **Trigger** enter/stay/exit, **Colisão** enter/exit; callbacks nos scripts.
- **M4.5** **Altura (z):** corpos com `z`/`altura`, degraus, rampas, queda.
- **M4.6** **Controlador top-down** (aceleração, atrito, dash com i-frames, empurrão) e **mapeamento isométrico** do input.
- **M4.7** **Depuração**: desenhar colisores/gatilhos no editor e no jogo.
- **M4.8** *(opcional)* adaptador Box2D se algum template pedir.

### Critério de pronto
✅ Herói anda na Sala Isométrica, **desliza em quinas**, sobe a escada, atravessa **gatilho** (porta abre), e **500 projéteis** em cena mantêm 60 fps ✅ testes de unidade de colisão (≥ 30 casos) e *benchmark* registrado.

**Depende de:** M2 (tilemap), M3 (eventos em scripts). **Pode andar em paralelo com** M3.

---

## M5 — Ferramentas profissionais  *(8–10 semanas; dividir em 5A/5B/5C)*

**Objetivo:** a engine fica **agradável e segura** para a equipe produzir conteúdo. **Docs:** [07](../04-Editor/07-EDITOR-UX-E-TIPOS-DE-PROJETO.md), [08](../03-Sistemas/08-ASSETS-E-PIPELINE.md), [04](../03-Sistemas/04-MUNDO-CENAS-E-DADOS.md), [11](11-QUALIDADE-TESTES-DESEMPENHO.md).

### 5A — Dados e segurança (3–4 sem.)
- **M5.1 GUID + `.meta` + `Library/`**: referências por GUID, mover/renomear preservam, reparo de `.meta` órfão, reimportação, hot-reload de assets.
- **M5.2 Undo por comando** (em vez de snapshot da cena): `Comando.Fazer/Desfazer`, agrupamento por gesto, histórico visível.
- **M5.3 Prefabs**: criar/instanciar/aninhar/variantes, sobrescritas, reverter/aplicar, edição isolada.
- **M5.4 Versionamento de formatos** com migrações + `tests/dados/` de versões antigas.
- **M5.5 Autosave + recuperação de crash.**
- **M5.6 CI completo**: build + testes + **imagens de referência** + **teste de arquitetura** + *smoke*.

### 5B — Editor de produção (3–4 sem.)
- **M5.7 Docking** (decisão em ADR: Hexa.NET.ImGui vs próprio) + presets de layout (Mapa/Animação/Código/Iluminação/Depuração).
- **M5.8 Tilemap completo**: pincel N×N, retângulo, balde, carimbos, **auto-tiling**, camadas (travar/ocultar/andar), seleção/copiar/colar, visualização de colisão/altura.
- **M5.9 Animação**: linha do tempo de clipes, eventos por quadro, **máquina de estados** de animação.
- **M5.10 Asset browser** completo (filtros, tags, busca, preview, "usado por", "saúde do projeto").
- **M5.11 Inspetor avançado**: multi-edição, copiar/colar componente, resetar, `[CustomInspector]`, validações.
- **M5.12 Busca global** (Ctrl+Shift+F), histórico de seleção, favoritos, atalhos configuráveis (keymap).

### 5C — Visual e interop (2 sem.)
- **M5.13 Normais em sprites** (`_n`) + luzes 2D com cone/cookie; **sombras "blob"** de sprites.
- **M5.14 Hot-reload de shader** + painel de erros.
- **M5.15 Importadores LDtk e Tiled** (após **verificar** isométrico [?]).
- **M5.16 Ícones** no editor (set vetorial embutido) e fonte livre embutida (Inter/OFL).

### Critério de pronto
✅ Equipe monta uma sala 20×20 com **prefabs** de portas/inimigos em **< 10 min**, **desfaz 50 ações** corretamente, **renomeia assets** sem quebrar referências, **mata o editor** no meio e **recupera** (perda < 2 min).
✅ CI falha ao violar dependência/imagem diferente. ✅ Layout salvo/restaurado. ✅ Teste de usabilidade #1 com a equipe (tarefas de [07 §8](../04-Editor/07-EDITOR-UX-E-TIPOS-DE-PROJETO.md)) com ≥ 80% das metas.

**Depende de:** M2, M3, M4. **Riscos:** docking (biblioteca); migração de snapshot→comando em undo (fazer incremental, manter fallback).

---

## M6 — Base de jogo: áudio, UI, save, localização  *(5–6 semanas)*

**Docs:** [09](../03-Sistemas/09-AUDIO-UI-INPUT.md), [04 §6, §8, §9](../03-Sistemas/04-MUNDO-CENAS-E-DADOS.md), [06 §4.1](../03-Sistemas/06-SCRIPTING-E-NO-CODE.md).

### Entregas
- **M6.1 Áudio:** spike (SoLoud vs OpenAL) → `IDispositivoDeAudio`; SFX 2D/3D, música com loop/crossfade, **mixer/buses**, pool de vozes, importador de áudio, painel Mixer.
- **M6.2 UI do jogo v1:** Canvas, layout (âncoras/pilhas/grade), Texto (bitmap/MSDF), Imagem, Botão, Barra, Slider, Toggle, foco/navegação por teclado e gamepad, 9-slice, tweens.
- **M6.3 Fontes:** importador (bitmap e MSDF), acentos PT-BR.
- **M6.4 Save/load:** slots, autosave, deltas, escrita segura (temp+rename+checksum), `[Salvar]`, migrações, testes.
- **M6.5 Localização:** chaves, CSV/JSON por idioma, plurais, pseudo-localização.
- **M6.6 Eventos** tipados (`Eventos.Publicar/Assinar`).
- **M6.7 Corrotinas** (`Iniciar`, `Esperar`).
- **M6.8 Input:** rebind em runtime, gamepad (zonas mortas), glifos.
- **M6.9 `KryVo.Gameplay` v1:** `Vida`, `Dano`, `Coletavel`, `Gatilho`, `Porta`, `Spawner`, `Teleporte`, `CameraSegue`, `Dialogo` (esqueleto).
- **M6.10 Telas-padrão:** Menu principal, Pausa, Opções (áudio/vídeo/controles).

### Critério de pronto
✅ Um **jogo mínimo** completo sem escrever código novo: menu → fase com coleta e porta → vitória, com **som, música, HUD, save e idioma PT/EN**.
✅ Salvar→fechar→abrir restaura estado (teste automatizado) ✅ sem *crackling* de áudio a 60 fps.

**Depende de:** M5 (GUID/prefab para UI e áudio como assets; undo).

---

## M7 — Player e exportação  *(4 semanas)*

**Doc:** [10](10-BUILD-EXPORTACAO-PUBLICACAO.md).

### Entregas
- **M7.1** `KryVo.Player` (sem ImGui/editor; scripts pré-compilados).
- **M7.2** `KryVo.Cli` (`kryvo build/import/validate`) + `npm run build:game`.
- **M7.3** **Cook + `.kpak`** (índice por GUID, compressão, dependências a partir das cenas incluídas) e **carregamento assíncrono**.
- **M7.4** **Source generators** para `[Campo]`/registro de componentes (sem reflexão no release).
- **M7.5** Perfis (Debug/Desenvolvimento/Release), ícone/versão/metadata do `.exe`, `THIRD-PARTY-NOTICES`.
- **M7.6** ZIP portátil + CI de release (tag → artefato).
- **M7.7** Opções de vídeo no Player (tela cheia, resolução, vsync) e **log de sessão**.

### Critério de pronto
✅ `kryvo build` gera `MeuJogo.exe` que roda em **máquina limpa** (sem .NET/VS), **sem o editor**, com tamanho razoável e **mesmo visual** do editor (teste de imagem) ✅ tag no GitHub gera Release automático.

**Depende de:** M6.

---

## M8 — **Primeiro jogo: vertical slice estilo Alabaster Dawn**  *(8–10 semanas)*

**Objetivo:** a prova de fogo. Um trecho **jogável do início ao fim (~10–15 min)** feito 100% na KryVo. Todo bug de ferramenta achado aqui vira *issue* prioritária.
**Docs:** [01](../01-Visao/01-PESQUISA-JOGOS-ALVO.md), [05 §5–6](../03-Sistemas/05-FISICA-COLISAO-E-IA.md), [06 §4–5](../03-Sistemas/06-SCRIPTING-E-NO-CODE.md).

### Escopo do slice (definir com o designer antes de começar — *Documento de Design de 3 páginas*)
1 área explorável (3–5 salas com altura) · herói com **combate** (ataque combo, esquiva com i-frames, 1 habilidade) · **3 tipos de inimigo + 1 chefe** · **diálogo** com 2 NPCs · **itens** (cura, chave) e **inventário simples** · **save** · **menu/pausa** · música e SFX · iluminação (tochas), pós-processo estilizado.

### Entregas técnicas
- **M8.1 Combate:** hitbox/hurtbox por quadro (eventos de animação), `Dano`, knockback, i-frames, **hitstop**, screen shake, janelas de ação e buffer de input.
- **M8.2 IA:** FSM de inimigos, **percepção** (visão/audição/memória), **A\*** em grade, desvio, alerta de grupo; chefe com fases.
- **M8.3 Ações por dados v1** (editor de listas, biblioteca de passos, depuração passo a passo) + **mini-linguagem de expressões**.
- **M8.4 Diálogo** (DSL estilo Yarn/Ink, editor com preview, localização, retratos/voz).
- **M8.5 Banco de conteúdo mínimo:** itens, inimigos, ataques, diálogos como assets de dados + editor de tabelas.
- **M8.6 Inventário/HUD:** grade com arrastar, barras, minimapa simples, tooltips, glifos.
- **M8.7 Efeitos:** partículas 2D, luz curta no golpe, decals/poeira.
- **M8.8 Câmera de jogo:** zonas, travas, shake, transições de sala.
- **M8.9 Ferramentas de design:** ver colisores/hitboxes/IA/navegação; **modo de câmera lenta e passo**.

### Critério de pronto
✅ Um **testador externo** joga do menu até derrotar o chefe, **sem crash**, **sem tela de debug**, em 60 fps na máquina de referência, com **save/load**, **áudio** e **UI** completos ✅
**Lista de "o que faltou na engine" registrada** (insumo do M9 e do G1) ✅ vídeo de gameplay gravado.

**Depende de:** M5, M6, M7. **Riscos:** escopo de design explodir → **congelar o slice** e cortar; tempo de arte (usar arte provisória).

---

## M9 — Polimento, desempenho e demo pública  *(5–6 semanas)*

### Entregas
- **M9.1 Grafo de passes** de render + **bloom em mip-chain** + **LUT 3D** + **volumes de pós-processo**.
- **M9.2 Sombras 2D** por *casters* (tiles/objetos) + luzes com máscaras de camada; dia/noite por curva.
- **M9.3 Profiler** no editor (escopos, chamas, contadores) + **regressão de desempenho noturna**.
- **M9.4 Crash report** (opt-in) para editor e Player; **log** de sessão.
- **M9.5 Instalador/itch.io** (`butler`), **assinatura** (se houver certificado), *Linux* experimental.
- **M9.6 Acessibilidade/UX:** daltonismo, legendas, remapeamento completo, tour de primeiro uso, **teste de usabilidade #2**.
- **M9.7 Demo pública** do jogo no **itch.io**; **página "Coming Soon" na Steam** ([10 §5](10-BUILD-EXPORTACAO-PUBLICACAO.md)).
- **M9.8 Documentação final do 1.0 da engine**: guia "faça seu primeiro jogo", referência de API, notas de migração.

### Critério de pronto
✅ Demo baixada e jogada por **≥ 20 pessoas externas** com relatório de crashes ≈ 0 ✅ perfil mostra orçamentos cumpridos ✅ **G1 realizado** com dados.

---

## M10 — Fundação 3D  *(10–12 semanas)* — N3

**Docs:** [03 §7–9](../03-Sistemas/03-RENDERIZACAO.md), [05 §4](../03-Sistemas/05-FISICA-COLISAO-E-IA.md), [08 §2](../03-Sistemas/08-ASSETS-E-PIPELINE.md).

- **M10.1** Importador **glTF** (SharpGLTF) → malhas/materiais/esqueleto/clipes; *Assimp.NET* só se precisarmos de FBX/OBJ.
- **M10.2** **Materiais PBR** (ORM), **IBL**, céu/skybox HDR; **hot-reload de shader**; *keywords*.
- **M10.3** **Animação esquelética** em GPU, mistura de clipes, **máquina de estados**.
- **M10.4** **Sombras CSM**, spot/pontual; **SSAO**; **AA** (FXAA/SMAA).
- **M10.5** **Frustum culling**, instancing básico, **Forward+ clusterizado**.
- **M10.6** **Física 3D** (spike de 2 dias: Jolt vs Bepu → ADR) + **controlador 3D** + raycast/shape-cast + triggers.
- **M10.7** **Template "3D Terceira Pessoa"** completo (câmera órbita, personagem, arena) + editor: gizmos 3D, painel **Materiais**, pré-visualização de modelo.
- **M10.8** Testes de imagem 3D; *benchmarks*; orçamentos de N3.

**Pronto quando:** arena 3D com personagem animado, **sombras em cascata**, física, 60 fps na GTX 1060-classe; um **protótipo de 1 nível 3D** feito só no editor.

## M11 — Mistura 2.5D + 3D polida  *(3–4 semanas)*

Props 3D em mapas isométricos com **profundidade correta** ([03 §4.6](../03-Sistemas/03-RENDERIZACAO.md)); **toon/cel shading** e **outline**; sombras de 3D sobre sprites e vice-versa; câmera ortográfica "inclinada" com objetos 3D; **template 2.5D com 3D**.
**Pronto quando:** cena isométrica com **árvores/estátuas 3D** convivendo com tiles e atores 2D sem artefato, estilo coerente.

## M12 — Mundo grande  *(16–20 semanas)* — N4

**Docs:** [03 §10–11](../03-Sistemas/03-RENDERIZACAO.md), [04 §5](../03-Sistemas/04-MUNDO-CENAS-E-DADOS.md).
Terreno (chunks, clipmaps/CDLOD, splat maps, triplanar) · **vegetação** instanciada com LOD/billboards/vento · **céu** procedural + dia/noite + clima · **água** · **streaming por células** com delta de save e origem flutuante · **HLOD** · culling por oclusão · **avaliação de ECS** com *benchmark* (ADR-0006) · **terreno editável** (esculpir/pintar) básico · *budgets* N4.
**Pronto quando:** **voar/andar por 4 km²** sem *pop-in* visível nem engasgo, 30–60 fps na RTX 2060-classe, com dia/noite e vegetação.

## M13 — Mundo vivo  *(12–16 semanas)*

**NavMesh** (geração + agentes + links) · **IA com percepção completa** + **BT** com editor visual · **NPCs com rotina** (agenda/pacotes de IA) · **sistema de quests/eventos** de história · **banco de conteúdo** com **camadas de sobreposição (mods)** e validação · **inventário/itens** avançados · **save robusto** em mundo persistente · (💡) simulação de fogo/clima.
**Pronto quando:** vila com **15 NPCs com rotinas**, 1 missão ramificada, 1 acampamento inimigo com patrulhas; **save/load** preserva tudo; **um mod de dados** altera um item/NPC sem tocar em código.

## M14 — Ferramentas de mundo  *(8–12 semanas)*

Editor de **terreno** (pincéis, estradas), **vegetação** (pintura de densidade), **navmesh** (visualizar/bake), **células** (grade, carregar/descarregar), **grafo visual** (💡), editor de **quests/diálogos** em grafo, **iluminação** (probes/baking simples).
**Pronto quando:** um designer cria uma ilha de 1 km² **sem programador**.

## M15 — RHI + Vulkan + jobs  *(10–14 semanas)*

Seguir **[03 §12](../03-Sistemas/03-RENDERIZACAO.md)**: `IRenderDevice` → mover OpenGL para backend → *command lists* → **GLSL→SPIR-V** → backend **Vulkan** → *golden tests* iguais → multithread (jobs: culling/animação/física; thread de render).
**Pronto quando:** mesmas cenas, **imagens equivalentes** nos dois backends; **+30% de desempenho** em cena pesada; **G3** decidido.

---

## 13. Backlog 💡 (fora do plano, só se um jogo pedir)

Rede/multiplayer · hexágonos · esqueleto 2D (Spine) · grafo visual · ragdoll/veículos/destruição · GI dinâmica · mobile/console/web · editor de código embutido · luzes de área · *replay* determinístico · realidade virtual · loja de assets interna.

## 14. Os primeiros 30 dias (depois da sua aprovação)

| Semana | Foco | Resultado |
|---|---|---|
| **1** | M1.1–M1.2: manifesto + estrutura + migrar scripts p/ `Scripts/`; M1.8 processo (proteger `main`, modelos, `npm run setup`, ADRs) | Projeto abre por manifesto; CI roda |
| **2** | M1.3–M1.5: Hub + assistente + 6 modelos | "Novo Projeto → Play" em < 2 min |
| **3** | M1.6–M1.7 + início M2.1–M2.2 (câmera 2D/iso + matemática iso testada) | Configurações; câmera pixel-perfect |
| **4** | M2.3–M2.4: importador de sprite/atlas + batching | 10.000 sprites em < 2 ms; **fim do M1, M2 a 30%** |

**Antes da semana 1 (decisões rápidas, 1 hora, com a equipe):** tamanho da equipe · **máquina mínima** de referência · estilo de arte do 1º jogo (resolução interna/PPU) ·
quem é o **designer do slice** · se o jogo terá **console** no horizonte (muda M7/M15).

## 15. Como manter este roadmap vivo

- Ao **fechar** um marco: marcar ✅, registrar **data real**, **tempo gasto vs estimado**, **lições** (retro) e **ajustar** as estimativas seguintes.
- Ao **mudar** uma decisão: novo **ADR** + atualizar este documento no mesmo PR.
- A cada marco: **rever §3 (portões)** e **[12 §8 (riscos)]**.
- Este arquivo é **a fonte da verdade do "o que fazer a seguir"**: se não está aqui, não está no plano.
