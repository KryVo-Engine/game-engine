# Arquitetura e organização

> Este documento descreve a arquitetura **como está hoje**. Para **onde vamos** (módulos futuros, RHI, ECS híbrido, threads,
> migração para motor próprio) veja **[02 — Arquitetura-alvo](02-ARQUITETURA-ALVO.md)**; decisões em [decisoes/](decisoes/) (ADRs).

## Mapa de pastas (para se achar rápido)

```
Engine/
├─ package.json            comandos: npm run dev | build | test | publish | shot | clean
├─ KryVo.slnx              solução (abre no Visual Studio / Rider)
├─ Directory.Build.props   regras de build comuns (versão do .NET, saída em /artifacts)
├─ .editorconfig           estilo de código
│
├─ src/                    A ENGINE (cada pasta = um módulo)
│  ├─ KryVo.Core/          dados e regras puras: cena, componentes, serialização, projeto, input, log. SEM gráficos
│  │  ├─ Matematica/       matrizes, projeção, raio
│  │  ├─ Cena/             Entidade, Cena, Fabrica, PosProcessamento (configuração dos efeitos)
│  │  ├─ Componentes/      Componente, Script + componentes embutidos (MeshRenderer, SpriteRenderer, Luz, Camera)
│  │  ├─ Serializacao/     cena ⇄ JSON
│  │  └─ Sistema/          [Campo], Tipos, Projeto (pasta Assets), Log, Input, Tempo
│  ├─ KryVo.Render/        OpenGL
│  │  ├─ Gpu/              buffers, texturas, framebuffers (incl. HDR), linhas
│  │  ├─ Cena/             RenderizadorDeCena (sombras, luzes, sprites) e PosProcessador (bloom, tonemap, vinheta)
│  │  └─ Shaders/          código GLSL
│  └─ KryVo.Editor/        o app KryVo.exe
│     ├─ App.cs            estado: cena aberta, seleção, undo, Play, layout
│     ├─ Paineis/          Menu (menu, barra, status) · Hierarquia · Inspetor · Vistas (Cena/Jogo) · Viewport (câmera, gizmo,
│     │                    picking) · Inferior (abas) · PainelProjeto (assets) · Paleta (Ctrl+P, diálogos, atalhos)
│     ├─ Tema/             cores e estilo
│     └─ Projeto/          AssetsDeExemplo (sprites gerados na 1ª execução)
│
├─ games/                  OS JOGOS (um por pasta)
│  └─ PrimeiroJogo/        Scripts.cs, Exemplos.cs, Assets/ (Cenas · Sprites · Audio — o painel Projeto mostra esta pasta)
│
├─ tests/KryVo.Tests/      testes automáticos (xunit)
├─ .Docs/                  documentação em subpastas (01-Visao · 02-Arquitetura · 03-Sistemas · 04-Editor · 05-Producao · 06-Referencia)
├─ branding/               logo e folha de marca do KryVo
├─ prototypes/web/         protótipo antigo em JavaScript (referência, não é mais o caminho)
├─ artifacts/              (gerado) bin/obj de tudo — pode apagar
└─ dist/                   (gerado) o .exe publicado
```

Módulos que **ainda vão nascer** (só quando a fase pedir): `KryVo.Scripting` (Fase 2), `KryVo.Physics2D` (Fase 3),
`KryVo.Player` (Fase 5).

## Regras KISS

1. **Uma pasta = um assunto.** Se não sabe onde um arquivo vai, o módulo está mal dividido.
2. **Dependência só desce:** `Editor → Render → Core` e `Jogo → Core`. O **Core nunca** depende de Render/Editor/Jogo.
3. **Um arquivo = uma ideia** (≈ até 300 linhas). Passou disso, divida por assunto.
4. **Nada de `Utils`, `Helpers`, `Manager`.** Nome diz o que faz (`Serializacao`, `Fabrica`).
5. **Dados separados de comportamento:** componentes guardam dados `[Campo]`; sistemas (render, física) agem sobre eles.
6. **Só entra o que o primeiro jogo precisa.** Funcionalidade sem uso = fica no `PLANO.md`, não no código.
7. **Todo comportamento importante tem teste** em `tests/`. Bug corrigido vira teste.
8. **Nomes em português** no que o usuário vê/escreve (API de script, campos); inglês só em termos técnicos consagrados.

## Como a imagem é produzida

```
Cena ─► sombras (shadow map da luz direcional)
     ─► passe principal em HDR (RGBA16F): malhas (Blinn-Phong) + sprites (opcionalmente iluminados) + emissão + neblina
     ─► PosProcessador: bloom (brilho → desfoque em meia resolução) → exposição → tonemap ACES → sRGB → vinheta/saturação/contraste
     ─► alvo (textura) ─► grade e gizmos por cima (só na vista de Cena) ─► mostrado no painel pelo ImGui
```

Cores do jogo são sRGB; entram nos shaders com `pow(c, 2.2)` e só voltam a sRGB no último passo.
A vista **Cena** usa a câmera do editor; a vista **Jogo** usa a primeira `Camera` ativa — cada uma tem seu próprio alvo.

## Fluxo de dados

```
games/*/Scripts.cs ──┐
                     ▼
 Cena (Core) ──► Serializacao ◄──► arquivo .kryvo.json  (em games/<Jogo>/Assets/Cenas)
     │
     ├─► Editor (UI sobre a cena) ──► Undo (snapshots JSON) / Play (snapshot → executa → restaura)
     └─► Render (desenha a cena num framebuffer) ──► vistas Cena e Jogo
```

Caminhos de assets guardados na cena são **relativos a `Assets/`** (ex.: `Sprites/heroi.png`).

## Dívidas conhecidas (planejadas, não esquecidas)

- O Editor referencia o jogo diretamente (temporário) → o Scripting carregará a DLL do jogo (Fase 2).
- Física inexistente na versão nativa → Fase 3.
- Layout de painéis fixo (com divisores arrastáveis), sem docking → Fase 4.
- Undo guarda a cena inteira como JSON (simples, mas pesado em cenas enormes) → comandos/diffs na Fase 4.
- `Tipos` refaz o registro quando um assembly carrega; falta tratar assemblies **descarregados** (hot-reload, Fase 2).
