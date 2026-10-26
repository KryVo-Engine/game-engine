# 01 — Pesquisa dos jogos-alvo

Objetivo: descobrir **o que cada jogo-alvo exige de um motor**, para decidir o que construir, em que ordem, e o que evitar.
Legenda de confiança: **[F]** confirmado em fonte consultada · **[C]** conhecimento geral, não verificado agora · **[?]** verificar antes de decidir.
Links em [FONTES](../06-Referencia/FONTES.md). Esta pesquisa foi feita em 2026-10; datas de lançamento em fontes de fã devem ser reconfirmadas.

---

## 1. Alabaster Dawn (nosso alvo do N2)

### O que é
- RPG de ação **top-down 2.5D em pixel art**, da **Radical Fish Games** (alemã, autora de **CrossCode**), **auto-publicado** **[F]**.
- Combate inspirado (segundo a imprensa) em Devil May Cry, Kingdom Hearts e CrossCode **[F]**.
- Anunciado em agosto de 2024 para PC e consoles, com Early Access na Steam previsto para 2025 **[F]**. Uma wiki de fãs cita lançamento
  em Early Access em 2026-05-07 para Windows e Linux **[?]** (fonte de fã — confirmar na Steam).

### Tecnologia (o que se sabe)
- **Motor próprio** **[F]**. Fontes descrevem como baseado em **HTML5**, com **WebGL** para suportar gráficos 3D, e relatam
  reescrita de **JavaScript para TypeScript** para facilitar o port para consoles **[F, de segunda mão]**.
- **CrossCode** (jogo anterior): o desenvolvedor afirmou que era 100% HTML5/JavaScript, um motor customizado **originalmente baseado em impact.js**
  e muito modificado, usando **Canvas2D (sem WebGL)**, e que isso "não foi uma boa ideia"; esperava migrar para WebGL em projetos futuros **[F]**.
  Empacotado com NW.js **[F, de segunda mão]**. Portar para console foi descrito como trabalhoso **[F]**.
- Detalhes finos (formato de mapas, ordenação, iluminação) **não estão documentados publicamente** nas fontes encontradas → **[?]**.
  Nós **inferimos** o que é necessário pelo resultado visual e por técnicas conhecidas.

### O que ele exige de um motor (inferido + técnicas conhecidas)

| Capacidade | Por quê | Técnica conhecida | Onde no nosso plano |
|---|---|---|---|
| Pixel art nítido em qualquer resolução | O estilo é pixel art | Resolução interna fixa + escala inteira; câmera "pixel-perfect"; filtro *nearest*; sem sub-pixel | [03 §3](../03-Sistemas/03-RENDERIZACAO.md), M2 |
| **Tilemap com altura** (andares, escadas, rampas) | 2.5D: o mundo tem elevação | Grade (x,y) + camada de altura (z); colisão por altura; tiles de rampa | [04 §3](../03-Sistemas/04-MUNDO-CENAS-E-DADOS.md), M2 |
| **Ordenação por profundidade** correta | Personagem passa atrás/na frente de paredes | Ordenar por eixo (Y em tela); ou **máscaras de profundidade** / profundidade por pixel | [03 §4](../03-Sistemas/03-RENDERIZACAO.md), M2 |
| **Mistura 2D + 3D** (props, efeitos 3D) | "2.5D" com elementos 3D no mundo 2D | Um só renderizador desenha malhas e sprites no mesmo buffer de profundidade | já existe (base), M11 |
| Iluminação dinâmica em pixel art | Atmosfera | Luzes 2D (pontual/cone) por pixel, mapas de normais em sprites, sombras 2D | [03 §5](../03-Sistemas/03-RENDERIZACAO.md), M5/M9 |
| Pós-processo (bloom, vinheta, correção de cor) | Acabamento | Passe HDR + bloom + tonemap + LUT | ✅ base pronta |
| Combate de ação com "game feel" | Núcleo do jogo | *Hitstop*, *screen shake*, *i-frames*, janelas de ação, buffers de input, hitboxes/hurtboxes por quadro de animação | [05 §5](../03-Sistemas/05-FISICA-COLISAO-E-IA.md), M8 |
| Animação de sprite com eventos | Ataques sincronizados | Atlas + clipes + eventos por quadro (ativar hitbox, tocar som) | [08 §4](../03-Sistemas/08-ASSETS-E-PIPELINE.md), M2/M8 |
| IA de inimigos | Combate | Máquina de estados / árvore de comportamento; percepção; grupos | [05 §6](../03-Sistemas/05-FISICA-COLISAO-E-IA.md), M8 |
| Diálogo, quests simples, inventário, save | RPG | Sistema de dados + UI + eventos + serialização versionada | [04 §6–7](../03-Sistemas/04-MUNDO-CENAS-E-DADOS.md), [09](../03-Sistemas/09-AUDIO-UI-INPUT.md), M8 |
| Editor de mapas **bom** | A produção de conteúdo é o gargalo | Pincel de tilemap, camadas, prefabs, entidades no mapa (ex.: LDtk/Tiled como inspiração) | [07](../04-Editor/07-EDITOR-UX-E-TIPOS-DE-PROJETO.md), M5 |
| Porta para console | Mercado | Evitar dependências que não existem em console; abstrair plataforma | [10 §8](../05-Producao/10-BUILD-EXPORTACAO-PUBLICACAO.md), longo prazo |

### Lições
1. **Um motor 2.5D "de verdade" pode ser pequeno.** O estúdio fez o CrossCode com Canvas2D. O nosso OpenGL/HDR já está **à frente** em recursos gráficos.
2. **A produção de conteúdo (mapas, animações, diálogos) é o custo real.** Ferramentas de edição valem mais que recursos de render.
3. **Console é uma restrição de arquitetura desde o dia 1**, não um "depois": separar plataforma de jogo (nosso `Player`) ajuda.
4. **Ordenação e iluminação do 2.5D são as partes técnicas difíceis** — validar cedo (M2) com protótipo.

---

## 2. Far Cry 1 (2004) — CryEngine 1 (alvo do N4, parte 1)

- Motor: **CryEngine 1**, da Crytek **[F]**.
- Técnicas destacadas em fontes da época **[F]**:
  - **PolyBump**: gera mapas de normais a partir de um modelo de alta resolução (exemplo citado: ~250.000 polígonos) aplicado a um de baixa (~1.500) — relevo sem custo de geometria.
  - **Terreno** por mapa de altura otimizado + **oclusão** + **LOD ativo** para **grandes distâncias de visão** (sem depender de névoa para esconder o corte).
  - Iluminação e sombras em tempo real; física do ambiente; transição **interior/exterior** contínua.
- **O que exige de nós:** terreno com LOD e culling; mapas de normais; sombras dinâmicas; interior/exterior sem tela de carregamento → **streaming**.
- **Para o nosso caso:** mapas de normais são baratos e entram cedo (M10). Terreno + LOD é o M12.

## 3. Far Cry 2 (2008) — Dunia Engine (N4, parte 2)

- **Dunia**: motor proprietário da Ubisoft, descrito como **CryEngine muito modificado** **[F]**.
- Recursos marcantes **[F]**: **ciclo dia/noite completo**; **fogo que se propaga** influenciado pelo clima e pelo vento (usado taticamente); vegetação destrutível (fontes divergem sobre **regeneração** **[?]**).
- **O que exige de nós:** **simulação de sistemas** (fogo como sistema de células/partículas sobre o terreno e a vegetação), **céu/clima** dinâmicos,
  iluminação que muda ao longo do dia (exige **iluminação dinâmica global simples** — sem baking fixo).
- **Streaming** de mundo: as fontes consultadas **não** descrevem como era feito **[?]**.

## 4. Far Cry 3 (2012) — Dunia 2 (N4, parte 3)

- **Dunia 2** **[F]**: iluminação volumétrica, fogo melhorado, texturas de mapas maiores, IA "não roteirizada" melhorada, água melhor, novo sistema de animação.
- Algumas fontes citam **iluminação global** e dependência de DirectX 11 **[F, marketing]** → **[?]** sobre a técnica exata.
- Física via **Havok** **[F]**.
- **O que exige de nós:** pipeline de render moderno (deferred/forward+), volumétricos, água, IA com percepção, animação com *blending*.

## 5. The Elder Scrolls V: Skyrim (2011) — Creation Engine (alvo do N5)

- **Creation Engine**: motor proprietário da Bethesda, escrito em C++, **baseado no Gamebryo** **[F]**.
- **Havok Behavior** para animação (mistura/camadas; permite conversar andando) **[F]**.
- **Radiant AI**: NPCs com "trabalhos/tarefas" (agricultura, mineração…) em vez de ações fixas; **Radiant Story**: camada que adapta missões secundárias ao jogador **[F]**.
- **Mundo em células**: o mundo é dividido em uma grade de **células**; o jogo carrega as vizinhas ao redor do jogador. Um blog técnico cita uma grade de **5×5 células** em volta do jogador **[F, blog de terceiros]**;
  a configuração clássica é conhecida na comunidade de modding **[C]** — **verificar** antes de nos basearmos nisso.
- **Scripting**: Skyrim usa a linguagem **Papyrus** (scripts anexados a objetos/quests, orientados a eventos) **[C]** — as fontes consultadas **não** confirmaram; **[?]**.
- **Dados orientados a registros**: o jogo é um conjunto de "plugins" (.esm/.esp) com registros editáveis; é isso que viabiliza **mods** **[C]**.
- **O que exige de nós:** mundo em células/streaming, **banco de dados de conteúdo** (itens, NPCs, quests) editável, scripts por evento, IA de rotinas, save que sobrevive a mudanças, **modding** (formato de dados aberto).

---

## 6. Técnicas gerais que a pesquisa confirmou

### 6.1 Streaming de mundo
- **Grade de células carregadas por distância** (Unreal World Partition) **[F]**: um nível persistente é dividido em células; carrega/descarrega por distância de uma "fonte de streaming". Só células próximas contam na memória **[F]**.
- **LOD hierárquico (HLOD)**: conteúdo distante é substituído por **um proxy** (malha+material por grupo), reduzindo *draw calls* **[F]**.
- **Chunks uniformes** (ex.: 64×64 m), carregar à frente e descarregar atrás; **carga preditiva** pela velocidade; **terreno progressivo** (heightmap grosso → refinado) e **clipmaps** **[F, blog — usar números como ilustração]**.
- **Para nós:** N2 não precisa; N4 sim. Detalhes em [04 §5](../03-Sistemas/04-MUNDO-CENAS-E-DADOS.md).

### 6.2 Isométrico e ordenação
- Em mapas isométricos todos os tiles ficam no mesmo plano Z → o motor **não consegue** ordenar por profundidade; usa-se **ordenação por altura na tela (eixo Y)** **[F]**
  (ex.: Unity: "eixo de ordenação transparente" personalizado (0,1,0); modo "Individual" custa desempenho por desenhar sprite a sprite **[F]**).
- **Profundidade por pixel** (máscaras de profundidade em shader) resolve sobreposição fina **[F, produto de terceiros]**.
- **Iluminação 2.5D "deferida"**: renderizar *albedo* + *normal* em alvos e iluminar em shader com profundidade por altura **[F, ideia de fórum — não comprovada]**.
- **Para nós:** já ordenamos por Y em câmeras ortográficas ✅. Profundidade por pixel e luz com normais em M2/M5 (ver [03](../03-Sistemas/03-RENDERIZACAO.md)).

### 6.3 O que os grandes motores têm em comum (Gregory, *Game Engine Architecture*) **[C]**
Camadas: plataforma → núcleo (memória, jobs, matemática) → recursos/assets → render → física → animação → áudio → UI → gameplay (objetos, eventos, scripting) → ferramentas.
Isso inspira nosso [02](../02-Arquitetura/02-ARQUITETURA-ALVO.md).

---

## 7. Matriz: recursos × jogos-alvo

| Recurso | Alabaster Dawn (N2) | 3D médio (N3) | Far Cry 1 (N4) | Far Cry 2/3 (N4) | Skyrim (N5) |
|---|:-:|:-:|:-:|:-:|:-:|
| Sprites, tilemap, câmera pixel-perfect | **●** | | | | |
| Ordenação 2.5D, altura | **●** | | | | |
| Pós-processo (bloom, LUT, vinheta) | **●** | ● | ● | ● | ● |
| Luz 2D / normais em sprite | **●** | | | | |
| Animação de sprite com eventos | **●** | | | | |
| glTF, PBR, animação esquelética | ○ (props 3D) | **●** | ● | ● | ● |
| Sombras em cascata (CSM) | ○ | **●** | ● | ● | ● |
| Terreno + LOD + culling | | | **●** | ● | ● |
| Vegetação instanciada | | | ● | **●** | ● |
| Céu, clima, dia/noite | ○ | ○ | ● | **●** | ● |
| Água | | | ● | ● | ● |
| Streaming de mundo | | | ● | ● | **●** |
| Física 3D + veículos | | ● | ● | ● | ○ |
| IA com percepção + navmesh | ○ | ● | ● | **●** | **●** |
| Simulação (fogo etc.) | | | | **●** | |
| Quests/diálogos/inventário/save | **●** | ○ | ○ | ○ | **●** |
| Scripts por evento + banco de conteúdo | ● | ○ | ○ | ○ | **●** |
| Modding | | | | | **●** |

**●** essencial · ○ útil/opcional.

## 8. Conclusões para o plano

1. **O caminho N1 → N2 → N3 é realista** e cada passo entrega jogo. N4/N5 informam a arquitetura, não o calendário.
2. **Investir primeiro em conteúdo e ferramentas** (tilemap, animação, prefabs, diálogos), não em render extremo.
3. **Manter o renderizador atrás de uma interface (RHI)** desde cedo: Far Cry/Skyrim-nível exigem API moderna e multithreading ([03 §9](../03-Sistemas/03-RENDERIZACAO.md), [14](../02-Arquitetura/14-CAMINHO-PARA-MOTOR-PROPRIO.md)).
4. **Dados abertos e versionados** (formatos de cena, banco de conteúdo) desde já: é o que viabiliza ferramentas, save robusto e modding.
5. **Pesquisa pendente [?]** (antes dos marcos citados): formato isométrico em Tiled/LDtk (M5), Papyrus/células do Skyrim (M13), streaming do Dunia (M12).
