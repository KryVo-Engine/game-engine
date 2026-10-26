# 00 — Visão e princípios

## 1. Missão

Construir a **KryVo Engine**: um motor de jogos **nosso**, para o estúdio **NakedLab Games**, que permita à equipe
**criar qualquer tipo de jogo que a gente imaginar** — começando por 2D e 2.5D (top-down/isométrico), passando por 3D,
e chegando, no longo prazo, a mundos abertos. O motor existe para **servir os nossos jogos**, não para competir com Unity ou Unreal.

> Regra de ouro: **um motor é medido pelos jogos que sai dele.** Cada recurso nasce porque um jogo nosso precisa dele.

## 2. Para quem

- **Equipe interna do estúdio** (programadores, artistas, designers). Não é produto para terceiros (por enquanto).
- Por isso podemos: aceitar arestas em recursos raros, priorizar **o nosso fluxo de trabalho**, e escolher tecnologia pela
  **velocidade da nossa equipe**, não pelo mercado.

## 3. Níveis de ambição

A engine cresce em **níveis**. Cada nível termina com **um jogo ou protótipo real**, nunca com "infraestrutura pronta".

| Nível | Tipo de jogo | Referência | O que a engine precisa ganhar | Marcos |
|---|---|---|---|---|
| **N1** | 2D top-down simples (aventura, arcade) | clássicos 2D | Sprites, tilemap, colisão 2D, scripts, áudio, UI, exportar `.exe` | M1–M7 |
| **N2** | **2.5D isométrico/top-down com elementos 3D**, pixel art, iluminação e pós-processo | **Alabaster Dawn** | Câmera iso, tilemap com altura, ordenação, luz 2D/3D, combate, IA, diálogo, save, polimento | M8–M9 |
| **N3** | 3D de escopo médio (corredores, arenas, terceira pessoa) | jogos indie 3D | glTF, PBR, animação esquelética, sombras em cascata, física 3D, controlador de personagem | M10–M11 |
| **N4** | **Mundo aberto** com terreno, vegetação, clima, dia/noite | **Far Cry 1, 2, 3** | Terreno, streaming, LOD, culling, céu/clima/água, IA com percepção, física, ferramentas de mundo | M12–M14 |
| **N5** | **RPG de mundo aberto** com missões, diálogos, inventário, modding | **Skyrim** | Mundo em células, scripts de eventos, quests, inventário, save robusto, ferramentas de conteúdo, modding | M15+ |

**Honestidade sobre o N4/N5:** são o trabalho de **estúdios inteiros por anos**. Eles estão no mapa para orientar
decisões de arquitetura **agora** (para não nos trancarmos num beco), mas o foco real é **N1 → N2 → N3**.
Ver [01 — Pesquisa dos jogos-alvo](01-PESQUISA-JOGOS-ALVO.md) para o que cada um exige de verdade.

## 4. Princípios

1. **Jogo primeiro.** Nada de "infraestrutura por infraestrutura". Cada marco entrega algo jogável ou visível.
2. **Simples antes de rápido, rápido antes de bonito.** Primeiro funciona e é fácil de entender; depois otimiza (com medição).
3. **Dados puros, comportamento nos sistemas.** Componentes guardam dados; sistemas agem sobre eles. Facilita serializar, desfazer, testar e (um dia) paralelizar.
4. **Tudo editável no editor.** Se precisa abrir JSON na mão, o recurso não terminou.
5. **Código e "sem código" convivem.** Programador escreve C#; designer/artista monta no editor. O mesmo recurso serve aos dois.
6. **Dependências só descem** (`Editor → Render → Core`; `Jogo → Core`). O núcleo nunca depende de GPU nem de janela.
7. **Tudo atrás de uma interface quando for trocável** (renderização, física, áudio). Hoje OpenGL; amanhã Vulkan. Ver [02](../02-Arquitetura/02-ARQUITETURA-ALVO.md) §6.
8. **Testável.** Lógica do núcleo tem teste automático. Bug corrigido vira teste.
9. **Documentado junto do código.** Doc desatualizado é bug.
10. **Reversível.** Decisões importantes viram ADR com o "porquê" e o "quando mudar de ideia".
11. **Nada de confiar em magia.** Cada recurso externo (biblioteca) tem licença verificada e plano de troca.
12. **Pedir antes de agir** (regra de colaboração com a IA): propor, esperar o "sim", só então alterar arquivos ou publicar.

## 5. O que a KryVo **não** é (por enquanto)

- Não é um motor **multiplataforma completo** (consoles, mobile, web). Hoje: Windows. Linux/macOS: possível (Silk.NET), não prioritário.
- Não é um motor de **multijogador online**. Rede entra só se um jogo nosso exigir ([02](../02-Arquitetura/02-ARQUITETURA-ALVO.md) §12).
- Não é um **substituto de Unity/Unreal** para terceiros: sem loja de assets, sem suporte, sem estabilidade de API garantida.
- Não tem (ainda) **renderização fotorrealista AAA**: N4/N5 pedem meses de trabalho só em gráficos.

## 6. Critérios de sucesso

| Prazo | Sucesso significa |
|---|---|
| Curto | Alguém da equipe cria um projeto 2D, monta um mapa com tiles, escreve um script, aperta Play e depois gera um `.exe` — **sem ajuda do autor da engine** |
| Médio | **Primeiro jogo publicado** (itch.io ou Steam) feito 100% na KryVo, com loop completo, save e menu |
| Longo | Dois ou mais jogos publicados; novo jogo começa em **dias**, não meses; a equipe prefere a KryVo a motores prontos **para o nosso estilo** |

Métricas de saúde (acompanhar a cada marco): tempo do "projeto novo → Play" (meta < 5 min), tempo de iteração
"salvar script → ver no jogo" (meta < 3 s), quadros por segundo no jogo de referência (meta ≥ 60 fps na máquina mínima), nº de crashes por hora de uso do editor (meta ~0).

## 7. Por que construir um motor próprio (e quando não)

**A favor:** controle total do fluxo; aprendizado profundo; identidade (visual e de ferramentas); sem royalties/licenças de terceiros;
base para um **motor gráfico próprio** no futuro ([14](../02-Arquitetura/14-CAMINHO-PARA-MOTOR-PROPRIO.md)).

**Contra:** custo de oportunidade enorme; manter editor + runtime + ferramentas é muito trabalho; risco de nunca terminar um jogo.

**Mitigação:** o plano é **guiado por jogos** (regra de ouro), com **portões de decisão** ([13](../05-Producao/13-ROADMAP-MESTRE.md) §3):
ao fim de cada nível pergunta-se "ainda vale continuar o motor, ou o jogo já se faz melhor em outra engine?".
Isso é uma decisão **saudável**, não um fracasso.

## 8. Modelo mental: três camadas

```
┌────────────────────────────────────────────────────────────────────┐
│  FERRAMENTAS  (editor, importadores, empacotador)  — roda no PC da equipe
├────────────────────────────────────────────────────────────────────┤
│  RUNTIME      (núcleo, render, física, áudio, scripts) — roda no jogo do jogador
├────────────────────────────────────────────────────────────────────┤
│  JOGO         (scripts, cenas, assets)             — o conteúdo de cada título
└────────────────────────────────────────────────────────────────────┘
```

O **runtime** é a parte que vai para o jogador (precisa ser enxuta e estável). As **ferramentas** podem ser mais pesadas.
O **jogo** é dado + código que roda sobre o runtime. Hoje o editor e o runtime moram juntos; o marco M7 os separa.
