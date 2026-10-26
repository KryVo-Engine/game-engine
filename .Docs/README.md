# Documentação da KryVo Engine

> **KryVo** é o motor de jogos do estúdio **NakedLab Games**, feito para a nossa equipe criar jogos do jeito que quisermos.
> Esta pasta é a **memória do projeto**: o que decidimos, por quê, como funciona hoje e o passo a passo do que vem.

## Estrutura da pasta

```
.Docs/
├─ README.md                          ← você está aqui (índice)
│
├─ 01-Visao/                          POR QUÊ e PARA ONDE
│   ├─ 00-VISAO-E-PRINCIPIOS.md         missão, níveis de ambição (N1–N5), princípios
│   ├─ 01-PESQUISA-JOGOS-ALVO.md        Alabaster Dawn, Far Cry 1–3, Skyrim: o que exigem
│   ├─ REFERENCIAS.md                   engines estudadas (Nexo, template Bendixson, rea…)
│   └─ ESTUDO-UNITY.md                  mapa de módulos do Unity (observação externa)
│
├─ 02-Arquitetura/                    COMO É ORGANIZADO
│   ├─ ARQUITETURA.md                   como está HOJE (pastas, regras KISS, fluxo de imagem)
│   ├─ 02-ARQUITETURA-ALVO.md           para ONDE vamos (módulos, RHI, ECS híbrido, jobs)
│   ├─ 14-CAMINHO-PARA-MOTOR-PROPRIO.md evolução para motor/gráfico próprio e trilha de estudo
│   └─ decisoes/                        ADRs: cada decisão com contexto, opções e "quando reavaliar"
│
├─ 03-Sistemas/                       COMO CADA PARTE DA ENGINE FUNCIONA / FUNCIONARÁ
│   ├─ 03-RENDERIZACAO.md               2D pixel art, ordenação 2.5D, luz, pós-processo, 3D, mundo aberto
│   ├─ 04-MUNDO-CENAS-E-DADOS.md        cenas, tilemap, prefabs, streaming, save, banco de conteúdo
│   ├─ 05-FISICA-COLISAO-E-IA.md        física 2D/3D, combate, navegação, IA
│   ├─ 06-SCRIPTING-E-NO-CODE.md        C# com hot-reload, ações por dados, linguagem própria?
│   ├─ 08-ASSETS-E-PIPELINE.md          GUID, importadores, atlas, animação, cook/.kpak
│   └─ 09-AUDIO-UI-INPUT.md             áudio, UI do jogo, input por ações
│
├─ 04-Editor/                         A FERRAMENTA
│   └─ 07-EDITOR-UX-E-TIPOS-DE-PROJETO.md  layout, UX, Hub e assistente de Novo Projeto (2D/2.5D/3D)
│
├─ 05-Producao/                       COMO ENTREGAMOS
│   ├─ 13-ROADMAP-MESTRE.md             ★ passo a passo completo (M0–M15, critérios de pronto, portões)
│   ├─ 10-BUILD-EXPORTACAO-PUBLICACAO.md  Player, .kpak, Steam/itch.io, CI, licenças, checklist de lançamento
│   ├─ 11-QUALIDADE-TESTES-DESEMPENHO.md  testes, orçamentos, profiling, Definition of Done
│   ├─ 12-EQUIPE-E-PROCESSO.md          papéis, Git, revisão, riscos, onboarding
│   └─ PLANO.md                         plano curto antigo (histórico; substituído pelo roadmap)
│
└─ 06-Referencia/                     CONSULTA
    ├─ 15-GLOSSARIO.md                  termos
    └─ FONTES.md                        links, o que foi verificado, pesquisas pendentes
```

> **Os números nos nomes (00–15) são o ID do documento**, usado nas referências cruzadas (`[04 §3]`, `[13 §3]`). Eles **não** mudam ao mover o arquivo de pasta.

## Como ler (por objetivo)

| Se você quer... | Leia |
|---|---|
| Entender o **porquê** e a ambição do projeto | [00 — Visão e princípios](01-Visao/00-VISAO-E-PRINCIPIOS.md) |
| Ver **o que cada jogo-alvo exige** (Alabaster Dawn, Far Cry 1–3, Skyrim) | [01 — Pesquisa dos jogos-alvo](01-Visao/01-PESQUISA-JOGOS-ALVO.md) |
| Saber **como a engine é/será dividida** | [02 — Arquitetura-alvo](02-Arquitetura/02-ARQUITETURA-ALVO.md) · [Arquitetura atual](02-Arquitetura/ARQUITETURA.md) |
| Planejar **gráficos** | [03 — Renderização](03-Sistemas/03-RENDERIZACAO.md) |
| Planejar **mundo, cenas e dados** | [04 — Mundo, cenas e dados](03-Sistemas/04-MUNDO-CENAS-E-DADOS.md) |
| Planejar **física, colisão e IA** | [05 — Física, colisão e IA](03-Sistemas/05-FISICA-COLISAO-E-IA.md) |
| Planejar **scripts e fluxo sem código** | [06 — Scripting e no-code](03-Sistemas/06-SCRIPTING-E-NO-CODE.md) |
| Planejar o **editor, o layout e os tipos de projeto (2D/3D)** | [07 — Editor, UX e tipos de projeto](04-Editor/07-EDITOR-UX-E-TIPOS-DE-PROJETO.md) |
| Planejar **assets e importação** | [08 — Assets e pipeline](03-Sistemas/08-ASSETS-E-PIPELINE.md) |
| Planejar **áudio, UI e input** | [09 — Áudio, UI e input](03-Sistemas/09-AUDIO-UI-INPUT.md) |
| **Publicar** um jogo (Steam/itch.io, instalador, CI) | [10 — Build, exportação e publicação](05-Producao/10-BUILD-EXPORTACAO-PUBLICACAO.md) |
| Garantir **qualidade e desempenho** | [11 — Qualidade, testes e desempenho](05-Producao/11-QUALIDADE-TESTES-DESEMPENHO.md) |
| Organizar a **equipe e o processo** | [12 — Equipe e processo](05-Producao/12-EQUIPE-E-PROCESSO.md) |
| Ver o **passo a passo completo** (marcos, tarefas, critérios de pronto) | [**13 — Roadmap mestre**](05-Producao/13-ROADMAP-MESTRE.md) |
| Saber como **evoluir para um motor próprio** | [14 — Caminho para o motor próprio](02-Arquitetura/14-CAMINHO-PARA-MOTOR-PROPRIO.md) |
| Consultar termos | [15 — Glossário](06-Referencia/15-GLOSSARIO.md) |
| Ver **decisões registradas** | [Decisões (ADRs)](02-Arquitetura/decisoes/README.md) |
| Ver **fontes e o que foi verificado** | [FONTES](06-Referencia/FONTES.md) |
| Conhecer **engines estudadas** | [REFERENCIAS](01-Visao/REFERENCIAS.md) · [ESTUDO-UNITY](01-Visao/ESTUDO-UNITY.md) |

## Convenções desta documentação

- **Estado** de cada item: ✅ feito · 🔄 em andamento · ⏳ planejado · 💡 ideia/opcional.
- **Confiança** de uma afirmação técnica externa: **[F]** confirmada em fonte consultada (ver [FONTES](06-Referencia/FONTES.md)) ·
  **[C]** conhecimento geral, não verificado nesta pesquisa · **[?]** precisa ser verificado antes de decidir.
- **Estimativas** são em *semanas de 1 pessoa focada*, com margem de ±50%. Ajustar quando soubermos o tamanho da equipe.
- Todo marco tem **critério de pronto** testável. Sem critério, não é marco.
- Quando uma decisão importante for tomada, ela vira um **ADR** curto em [02-Arquitetura/decisoes/](02-Arquitetura/decisoes/README.md).
- **Onde colocar um documento novo?** Pergunta "isso explica o **porquê** (01), a **estrutura** (02), uma **parte da engine** (03), o **editor** (04), a **entrega** (05) ou é **consulta** (06)?"
  Não coloque arquivos soltos na raiz de `.Docs/` além deste índice.
- Documento desatualizado é pior que nenhum: **quem muda o comportamento muda o doc no mesmo commit**.

## Estado resumido (hoje)

✅ Editor nativo em C#/OpenGL (ImGui) · vistas Cena/Jogo · inspetor automático por `[Campo]` · undo/redo · Play/Pausa/Passo ·
painel Projeto (assets) · iluminação (sol com sombra, luzes pontuais, sprites iluminados) · pós-processamento HDR
(bloom, tonemap ACES, vinheta) · cenas 3D/2D/isométrica de exemplo · 13 testes · `KryVo.exe` autônomo.

⏳ Tudo o mais: ver o [roadmap mestre](05-Producao/13-ROADMAP-MESTRE.md).
