# 07 — Editor, UX e tipos de projeto

Plano para o editor virar uma **ferramenta de verdade**: bonita, fácil de navegar, e que pergunta **que tipo de projeto** você quer criar.
Estado hoje ✅ e marcos em [13](../05-Producao/13-ROADMAP-MESTRE.md).

## 1. Princípios de UX

1. **Descobrível:** quem abre pela primeira vez acha o que precisa (menus claros, tooltips, paleta de comandos).
2. **Rápido:** tarefas frequentes em poucos cliques/atalhos; **nada bloqueia** (importar/compilar em segundo plano com barra de progresso).
3. **Reversível:** **tudo** desfaz (Ctrl+Z), inclusive mover assets e alterar configurações; ações destrutivas pedem confirmação **ou** são desfazíveis.
4. **Consistente:** mesma interação, mesma posição, mesma cor para a mesma coisa (cores por tipo de componente ✅, tags na hierarquia ✅).
5. **Informativo:** estado sempre visível (barra de status ✅), erros **acionáveis** ("faltou a textura X — [Localizar]"), nada de falha silenciosa.
6. **Teclado e mouse:** tudo com atalho; atalhos **configuráveis**; paleta de comandos para o resto.
7. **Personalizável:** layouts salvos, tema, escala, idioma.
8. **Seguro contra perda:** autosave + recuperação após crash.
9. **Bonito sem atrapalhar:** identidade KryVo (brasa/carvão), tipografia legível, espaçamento generoso, **sem poluição**.

## 2. O que já existe ✅

Menu · barra de ferramentas (desfazer/refazer, Mover/Girar/Escalar, 2D/3D, Play/Pausar/Passo) · Hierarquia (busca, tags, arrastar, menu de contexto) ·
vistas **Cena / Jogo / Cena+Jogo** (`1/2/3`) · Inspetor automático e **Inspetor da Cena** (ambiente, neblina, pós-processo) · painel **Projeto** com miniaturas e importação ·
Console com contagem de erros · **Paleta de comandos** (Ctrl+P) · **Atalhos** (F1) · barra de status · gizmo de mover/girar/escalar · bússola de eixos · tema escuro com acento brasa.

## 3. **Tipos de projeto (2D / 2.5D / 3D)** — o assistente de Novo Projeto (M1)

### 3.1 Hub (janela inicial)

```
┌──────────────────────────────────────────────────────────────────────────────┐
│  KryVo  ·  versão 0.3.0                                          [Configurações]│
├───────────────┬──────────────────────────────────────────────────────────────┤
│ ▸ Projetos    │  Projetos recentes                         [ Abrir… ] [ Novo ] │
│   Modelos     │  ┌──────────┐ ┌──────────┐ ┌──────────┐                        │
│   Aprender    │  │ [capa]   │ │ [capa]   │ │ [capa]   │   (cartões com         │
│   Novidades   │  │ PrimeiroJ│ │ Alabast… │ │ Teste 3D │    miniatura, tipo,    │
│               │  │ 2.5D·0.3 │ │ 2D ·0.3  │ │ 3D ·0.3  │    versão, data)       │
│               │  └──────────┘ └──────────┘ └──────────┘                        │
└───────────────┴──────────────────────────────────────────────────────────────┘
```

### 3.2 Assistente "Novo Projeto" (3 passos)

**Passo 1 — Tipo de projeto** (cartões grandes com imagem e descrição):

| Modelo | Para quê | Câmera/estilo |
|---|---|---|
| **2D Top-Down** | Aventura/RPG de ação de cima (pixel art) | Ortográfica, tilemap ortogonal |
| **2D Plataforma** | Plataforma lateral | Ortográfica lateral, física com gravidade |
| **2.5D Isométrico** | Estilo **Alabaster Dawn**: tilemap com altura + sprites + props 3D | Ortográfica isométrica, ordenação por altura, luz 2D/3D |
| **3D Terceira Pessoa** | Aventura/ação 3D | Perspectiva, CSM, PBR, física 3D |
| **3D Primeira Pessoa** 💡 | Exploração/ação em 1ª pessoa | Perspectiva, controlador FPS |
| **Vazio 2D** / **Vazio 3D** | Começar do zero | Só câmera e luz |

**Passo 2 — Configurações** (já vêm preenchidas pelo modelo; o usuário ajusta):
nome · pasta · **estilo de arte** (*Pixel art* → filtro Nearest, resolução interna, escala inteira · *HD* → Linear) · **resolução interna** (ex.: 480×270) ·
**pixels por unidade** (16/32/64) · **física** (própria 2D / Box2D / Jolt) · **iluminação** (2D / 3D / ambas) · **pós-processamento inicial** (nenhum / suave / estilizado) · **idioma** · **controle de versão** (criar repositório Git + `.gitignore`).

**Passo 3 — Revisar e criar:** mostra a estrutura que será criada; botão **Criar**; abre o editor já com **cena de exemplo** e **layout adequado**.

### 3.3 O que cada modelo configura

| Aspecto | 2D Top-Down | 2D Plataforma | **2.5D Isométrico** | 3D Terceira Pessoa | Vazio 2D / 3D |
|---|---|---|---|---|---|
| Câmera padrão | Ortográfica, pixel-perfect | Ortográfica, segue com *dead zone* | Ortográfica isométrica 2:1 | Perspectiva órbita | conforme o tipo |
| Grade do tilemap | Ortogonal 16 px | Ortogonal 16 px | **Isométrica 64×32** | — | — |
| PPU / resolução | 16 / 480×270 | 16 / 480×270 | 64 / 640×360 | — / 1920×1080 | — |
| Filtro de textura | Nearest | Nearest | Nearest | Linear + mipmaps | — |
| Física | Própria (grade/AABB) | Própria + gravidade (ou Box2D) | Própria + altura (z) | Jolt/Bepu | — |
| Iluminação | 2D (pontual/cone) | 2D | **2D + 3D**, normais em sprites | 3D (CSM, IBL) | — |
| Pós-processo | Bloom leve, vinheta | Vinheta | Bloom + LUT + vinheta | Bloom, tonemap, SSAO | desligado |
| Camadas de física | Jogador, Inimigo, Parede, Projétil | + Plataforma | + Andares | + Ambiente | padrão |
| Input | WASD/setas + gamepad | A/D + pulo | WASD (mapeado para diagonais) | WASD + mouse | vazio |
| Layout do editor | **Mapa** (Cena 2D + Paleta de tiles) | Mapa | **Mapa** + Luz | **Cena 3D + Materiais** | Padrão |
| Cena de exemplo | Sala com herói e inimigo | Fase curta | Sala isométrica com herói, caixas e tocha | Arena com personagem | vazia |
| Módulos ativos | Render2D, Fisica2D | Render2D, Fisica2D | Render2D+3D, Fisica2D(z) | Render3D, Fisica3D | mínimo |

### 3.4 Manifesto do projeto — `projeto.kryvo.json`

```json
{
  "formato": "kryvo-projeto", "versao": 1,
  "nome": "Alabaster Clone", "id": "com.nakedlab.alabasterclone", "versaoDoJogo": "0.1.0",
  "engine": { "versao": "0.3.0" },
  "tipo": "2.5D-isometrico",                       // 2d-topdown | 2d-plataforma | 2.5d-isometrico | 3d-terceira-pessoa | vazio-2d | vazio-3d
  "modulos": ["Render2D", "Render3D", "Fisica2D", "Audio", "Ui", "Gameplay"],
  "render": { "estiloArte": "pixel", "resolucaoInterna": [640, 360], "pixelsPorUnidade": 64,
              "iluminacao": "2d+3d", "posProcesso": "estilizado", "escalaInteira": true },
  "fisica": { "backend": "propria-2d", "passoFixo": 60, "camadas": ["Jogador","Inimigo","Parede","Projetil","Gatilho"],
              "matriz": { "Jogador": ["Inimigo","Parede","Gatilho"], "Projetil": ["Inimigo","Parede"] } },
  "input": "Config/input.json",
  "cenaInicial": "Cenas/Sala01",
  "build": { "perfis": [ { "nome": "Windows", "plataforma": "win-x64", "icone": "Assets/icone.png" } ] }
}
```
- **Versionado** e migrável (a engine atualiza manifestos antigos com aviso).
- **Mudar o tipo depois?** Permitido **2D → 2.5D** (liga o módulo 3D e a luz 3D). **3D → 2D** é desencorajado (aviso: perde-se configurações); fazer por *conversão assistida*.

### 3.5 Estrutura de pasta criada

```
MeuJogo/
├─ projeto.kryvo.json
├─ Assets/   Cenas/ · Sprites/ · Tilesets/ · Modelos/ · Materiais/ · Shaders/ · Audio/ · Fontes/ · Prefabs/ · Dados/ · UI/
├─ Scripts/  (C#)  + MeuJogo.Scripts.csproj (referências prontas p/ IDE)
├─ Config/   input.json · camadas.json · build.json
├─ .gitignore · .gitattributes (LFS p/ binários) · README.md
```
*(Hoje: scripts ficam na raiz do projeto de jogo e `Assets/` tem Cenas/Sprites/Audio ✅ — a migração acontece no M1.)*

### 3.6 Modelos como dados
Os modelos vivem em `templates/<nome>/` (um projeto completo + `modelo.json` com descrição, passos e campos do assistente).
Criar projeto = **copiar** + **aplicar** as respostas do passo 2 no manifesto. **A equipe pode criar modelos próprios** (ex.: "NakedLab — RPG de Ação").

## 4. Layout e painéis

### 4.1 Painéis (alvo)
Hierarquia ✅ · Inspetor ✅ · Cena ✅ · Jogo ✅ · Projeto (assets) ✅ · Console ✅ ·
**Paleta de Tiles** (M2/M5) · **Animação/Linha do tempo** (M5) · **Materiais** (M10) · **Iluminação/Ambiente** · **Ações** (editor de listas, M8) ·
**Dados** (tabelas do banco de conteúdo, M8) · **Profiler** (M9) · **Depurador de física/IA** (M4/M8) · **Build** (M7) · **Configurações do Projeto** (M1) · **Preferências do Editor** (M1).

### 4.2 Layout padrão (2D / 2.5D)

```
┌ menu ─────────────────────────────────────────────────────────────────────────┐
│ barra:  ↶ ↷ │ Mover Girar Escalar │ Pincel Borracha Balde │ 2D 3D │ ▶ ⏸ ⏭    │
├ Hierarquia ┬ [Cena | Jogo | Cena+Jogo] ──────────────────────────┬ Inspetor ───┤
│ (busca,    │                                                       │ (objeto /   │
│  tags)     │            viewport (câmera do editor)                │  cena)      │
│            │                                                       ├ Paleta Tiles┤
│            ├──────────────────────────────────────────────────────┤ (pincel)    │
│            │ [Projeto | Console | Animação | Ações | Dados]        │             │
└────────────┴────────────────────────────────────────────────────────┴ status ────┘
```

### 4.3 Presets de layout por fluxo
**Mapa** (tilemap em foco) · **Animação** (timeline grande) · **Código** (Console + Inspetor de scripts) · **Iluminação** (Cena + Jogo lado a lado + Ambiente) · **Depuração** (Profiler + Console + física/IA).
Trocar por menu/atalho (`Ctrl+1..5`); **salvar/restaurar/redefinir**; um por usuário, fora do projeto.

### 4.4 Docking (M5)
Painéis **acopláveis** (arrastar aba para dividir/empilhar/flutuar), **multi-monitor**, persistência de layout.
Pesquisa: ImGui.NET oficial **não traz docking funcional** → avaliar **Hexa.NET.ImGui** (traz docking/viewports) ou implementar divisões próprias. Decidir em ADR antes do M5.

## 5. Ferramentas do editor

### 5.1 Viewport
Gizmos com **snap** (grade configurável, ângulo, escala), **pivô** (centro/âncora) e **espaço** (local/mundo); **seleção múltipla** e por caixa;
**câmera**: foco (F ✅), marcadores de câmera, zoom ao cursor, "voltar à vista anterior"; **régua** e **guias**; **medir distâncias**; **wireframe/colisores/altura/ordenação** (visualizações);
**HUD** com custo (✅ draws/tris). Em 2D: **mão** (espaço+arrastar), **zoom** inteiro de pixel.

### 5.2 Tilemap (M2/M5)
Pincel 1×1/N×N, retângulo, balde, borracha, conta-gotas, carimbo, **auto-tiling**, camadas (mostrar/ocultar/travar/ordem/andar), **seleção** (mover/copiar/colar), visualização de **colisão/altura**, **atalhos de uma tecla** (B pincel, E borracha, G balde). Tudo **desfazível por comando**.

### 5.3 Assets (M5)
Grade/lista, **filtros por tipo**, **tags e favoritos**, **busca**, **pré-visualização** (imagem, áudio com *play*, modelo girando), arrastar para Cena/Inspetor ✅(parcial),
**renomear/mover atualiza referências** (GUID), **"usado por…"**, importação com **opções** (filtro, PPU, atlas, compressão), **reimportar**, painel de **configurações do importador**.

### 5.4 Inspetor
**Edição múltipla**, **copiar/colar componente**, **resetar** campo, **inspetores personalizados** (`[CustomInspector]`), **travar** inspeção, modo **Depurar** (campos privados/estado em Play),
**validações** (aviso amarelo/erro vermelho com explicação), **cabeçalhos/grupos/recolhíveis** (via atributos), curvas e gradientes.

### 5.5 Animação (M5)
Linha do tempo com **clipes de sprite** (quadros, duração, eventos), editor de **curvas**, **máquina de estados** de animação, **pré-visualização** com *scrubbing*.

### 5.6 Navegação global
**Paleta de comandos** ✅ (Ctrl+P) · **Busca global** (Ctrl+Shift+F: objetos, assets, scripts, comandos, configurações) · **histórico de seleção** (voltar/avançar) ·
**favoritos** · "Mostrar no Projeto" · "Mostrar na Hierarquia" · "Ir para o script" · **breadcrumbs** no Inspetor.

## 6. Qualidade de vida (todos os marcos)

- **Autosave** (a cada 2 min) em arquivos de recuperação + **restauração após crash** (M5).
- **Toasts** e **barras de progresso** para importar/compilar/build; **Console** com filtros, agrupamento e clique para localizar.
- **Mensagens de erro acionáveis** (o quê, onde, como corrigir).
- **Primeiro uso:** tour curto de 5 passos + **projeto tutorial** "Sala 01"; **Dicas do dia**.
- **Tema:** escuro (padrão) / claro / alto contraste; **escala de UI** (DPI) e **fonte**; **modo daltônico** (paletas alternativas).
- **Atalhos configuráveis** (editor de *keymap*) + presets "estilo Unity/Godot" para quem vem de lá.
- **Idioma do editor:** PT-BR e EN.
- **Confirmações inteligentes:** perguntar só o que não dá para desfazer.
- **Performance do editor:** 60 fps com 10.000 objetos na cena (virtualizar hierarquia/lista de assets).

## 7. Identidade visual

- Cores: **Brasa** `#ff7a2f` (acento), **Carvão** `#14161b`/`#1b1e25` (fundos), texto `#d7dae2` (paleta em `branding/`).
- Fonte: Segoe UI hoje; avaliar **Inter** embutida (consistência entre máquinas) + **ícones** (set de ícones vetoriais embutido: Lucide/Phosphor **[C]**) — **hoje não há ícones**, só texto.
- Logo: **K em contorno** (isométrico 30°) ✅ em `branding/`; usar como **ícone da janela e do `.exe`** (M1).
- Regras: espaçamento múltiplo de 4 px; raio de borda 4 px; no máximo 1 cor de acento por tela; ícone **e** texto nos botões principais.

## 8. Como medimos a usabilidade

Testes com a equipe a cada 2 marcos (5 pessoas, tarefas cronometradas). **Metas:**

| Tarefa | Meta |
|---|---|
| Criar projeto 2.5D e dar Play | < 2 min |
| Pintar uma sala 10×10 com paredes | < 3 min |
| Adicionar inimigo (prefab) e fazê-lo perseguir | < 5 min (sem código) |
| Trocar a textura de um sprite | < 20 s |
| Achar um objeto pelo nome | < 5 s |
| Desfazer uma série de 20 alterações | 100% corretas |
| Recuperar trabalho após crash forçado | 100% (perda < 2 min) |

Registrar problemas de usabilidade como *issues* com a etiqueta `ux` e priorizar por frequência × gravidade.

## 9. Mapa por marco

| Marco | Entrega de editor |
|---|---|
| **M1** | **Hub + assistente de Novo Projeto + manifesto + modelos 2D/2.5D/3D/vazios**, Configurações do Projeto, Preferências, ícone/logo |
| M2 | Paleta de Tiles e pincel básico, câmera pixel-perfect no Jogo |
| M3 | Console com clique para abrir script na linha, templates de script |
| M4 | Visualizadores de colisão/gatilho |
| **M5** | **Docking**, undo por comando, asset browser com GUID, prefabs, animação, importadores, autosave/recuperação, keymap |
| M6 | Editor de ações/eventos básico |
| M8 | Editor de ações completo, editor de dados |
| M9 | Profiler, polimento geral, tour de primeiro uso, testes de usabilidade |
