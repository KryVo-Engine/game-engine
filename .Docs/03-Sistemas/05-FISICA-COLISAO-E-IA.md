# 05 — Física, colisão e IA

Estado hoje: **não existe** física na versão nativa (a do protótipo web não foi portada). Tudo aqui é plano (M4, M8, M10, M13).

## 1. Princípios

- **Passo fixo** (1/60 s) para física ([02 §3](../02-Arquitetura/02-ARQUITETURA-ALVO.md)); renderização interpola.
- **Camadas e matriz de colisão** configuráveis no projeto (`Jogador`, `Inimigo`, `Parede`, `Projétil`, `Gatilho`…): quem colide com quem.
- **Física atrás de interface** (`IMundoFisico2D`, `IMundoFisico3D`) → trocar a biblioteca sem tocar no jogo.
- **Transform é do jogo; física é um serviço**: corpos *cinemáticos* seguem o transform; corpos *dinâmicos* escrevem no transform.
- **Triggers** (sensores) separados de colisores sólidos.

## 2. Escolha de bibliotecas (pesquisa)

| Opção | Dimensão | Linguagem | Licença | Notas |
|---|---|---|---|---|
| **Box2D** (via `Box2D.NET` 3.1.0, *bindings* gerados) | 2D | C → bindings C# | MIT **[C]** | Padrão da indústria 2D; *sem wrapper de alto nível* ainda (só *bindings* de baixo nível) **[F]** |
| **BepuPhysics v2** | **3D** | **C# puro**, SIMD | Apache 2.0 **[F]** | Alto desempenho, ótima integração .NET, **sem modo 2D** **[F]** |
| **Jolt Physics** (via `JoltPhysicsSharp` 2.8.0, .NET 8/9) | 3D | C++ → *bindings* (joltc) | MIT **[C]** | Moderno, usado em jogos grandes **[C]**; depende de pacote nativo; **[?]** estabilidade das *bindings* |
| **Física própria 2D (tiles/AABB)** | 2D | C# | nossa | Mais simples, previsível; ideal para **top-down/tilemap** |

### Recomendação
- **N1/N2 (top-down/isométrico): física própria em grade/AABB + varredura (sweep)** — simples, 100% previsível, perfeita para tilemaps, **sem dependência nativa**.
  Opcional: adaptador para **Box2D** se um jogo precisar de corpos rígidos/juntas/empilhamento (plataforma com física).
- **N3 (3D): Jolt** (preferência) ou **Bepu** (se preferirmos C# puro). **Decidir no início do M10 com um protótipo de 2 dias** (peças: caixa caindo, personagem andando em rampa, raycast, 1.000 corpos).
- Registrar a escolha como ADR.

## 3. Física 2D própria (M4)

### 3.1 Formas e consultas
- **Formas:** AABB, círculo, cápsula 2D, polígono convexo (opcional), **grade de tiles** como forma estática.
- **Consultas:** `Raio(origem, direção, maxDist, camadas)`, `SobreposicaoCaixa/Circulo`, `Varredura(forma, delta)` (*shape cast*), `PontoDentro`.
- **Resolução de movimento top-down:** mover **eixo a eixo** (X depois Y) com *sweep* contra tiles/objetos → desliza em paredes, sem tremedeira.
- **Broadphase:** grade espacial (hash) de células de 2–4 tiles; só testa vizinhas.
- **Eventos:** `Trigger enter/stay/exit`, `Colisão enter/exit` (com normal e ponto).
- **Corpos:** *Estático*, *Cinemático*, *Dinâmico simples* (velocidade, atrito, quique opcional). **Sem juntas** na v1.

### 3.2 2.5D (altura)
- Cada corpo tem `z` e `altura`; colisão **só entre corpos que se sobrepõem em z**.
- **Degraus/rampas:** subir se `|Δz| ≤ passoMax`; **cair** se não há chão (gravidade em z) — útil para plataformas isométricas e pulos.
- **Projéteis** com altura (acertam alvos na faixa de z).

### 3.3 Controlador de personagem top-down (M4)
- Velocidade alvo + **aceleração/desaceleração** + atrito; **dash** com *i-frames*; **buffers** de input e *coyote time* (pulo/dash) **[C]**.
- Movimento em 8 direções normalizado; em isométrico, **mapear eixos** (input "cima" = diagonal na tela) configurável.
- Empurrão (knockback) como velocidade temporária que decai.

**Critério de pronto (M4):** personagem anda em sala com paredes/portas/escada, desliza em quinas, aciona gatilho, e 500 projéteis em tela mantêm 60 fps.

## 4. Física 3D (M10)

- Corpos: estático/cinemático/dinâmico; formas: caixa, esfera, cápsula, malha convexa, **malha triangular (só estática)**, *height-field* (terreno).
- **Controlador de personagem** (cápsula, passo/rampa/escorregar), **raycast/shape-cast**, triggers, camadas, **juntas** (dobradiça, mola), **ragdoll** (💡).
- **Veículos** (N4) e **destruição** (💡): somente se um jogo pedir.
- **Determinismo:** não prometer entre máquinas; se rede for necessária, isolar.

## 5. Combate (M8) — foco no estilo Alabaster Dawn / ação

| Peça | Detalhe |
|---|---|
| **Hitbox/Hurtbox** | Formas ativadas por **quadro de animação** (evento de animação liga/desliga) |
| **Dano** | `Dano { valor, tipo, origem, knockback, estagger, critico }` → `Vida.Receber(Dano)`; resistências/fraquezas por tipo |
| **Janelas de ação** | *Startup / Ativo / Recuperação* (frames); **cancelamento** (cancel windows) para combos **[C]** |
| **Game feel** | **Hitstop** (congelar 2–6 quadros), **screen shake**, *flash* branco, partículas, som, luz curta |
| **I-frames** | Invencibilidade em dash/esquiva/ao ser atingido |
| **Alvo/Mira** | Trava de alvo opcional; projéteis com mira em 8/360° |
| **Status** | Veneno, lentidão, atordoamento (componentes com duração) |
| **Dados** | Ataques como **assets** (`AtaqueDef`): animação, hitboxes por frame, dano, custo, efeitos — editáveis sem código |
| **Testes** | Simulações determinísticas: "ataque X em alvo Y causa Z" |

## 6. IA

### 6.1 Navegação
- **2D/2.5D:** **A\*** em grade de custos (do tilemap), com *smoothing* (linha de visão) e **desvio local** (steering) entre agentes; atualização de bloqueios dinâmicos.
- **3D (M10/M13):** **NavMesh** (gerar a partir da geometria — *Recast/Detour* via *bindings* ou implementação própria **[C]**), `NavAgent` com `Destino`, *off-mesh links* (pulo, escada).
- **Custo:** orçamento de caminhos/quadro; caminhos em fila (assíncrono); cache.

### 6.2 Decisão (escolher por inimigo)
| Técnica | Para quê |
|---|---|
| **Máquina de estados (FSM)** | Inimigos simples (patrulha → perseguir → atacar) — **começar aqui (M8)** |
| **Árvore de comportamento (BT)** | Chefes e inimigos com variações — editor visual em M13 |
| **Utility AI** | Escolha por pontuação (NPC com necessidades) — N5 |
| **Planejamento (GOAP)** 💡 | Comportamentos emergentes (N5) |

### 6.3 Percepção
**Visão** (cone + alcance + oclusão por *raycast*), **audição** (eventos de ruído com raio), **memória** (última posição conhecida, tempo de esquecimento), **alerta compartilhado** (grupo).
Far Cry 2/3 destacaram IA "não roteirizada" **[F]**: percepção + táticas sobre mundo simulado.

### 6.4 NPCs com rotina (N5)
Inspirado no Radiant AI (NPCs com "trabalhos/tarefas" em vez de ações fixas) **[F]**: **agenda** (horário → atividade → local), **pacotes de IA** (`Trabalhar`, `Dormir`, `Comer`, `Patrulhar`), interrupções (combate, diálogo). Dados editáveis no banco de conteúdo ([04 §7](04-MUNDO-CENAS-E-DADOS.md)).

### 6.4b Diretor de conteúdo (💡)
Camada que adapta missões secundárias ao jogador (Radiant Story **[F]**): só depois de existir quest system sólido.

## 7. Ferramentas de depuração (M4/M8)

Desenhar colisores/gatilhos (editor e jogo), **grade de navegação**, **caminhos**, **cones de visão**, **hitboxes ativas**, e **câmera lenta/passo** (já temos Pausar/Passo ✅ no editor).

## 8. Mapa por marco

| Marco | Entrega |
|---|---|
| M4 | Física 2D própria, camadas, triggers, controlador top-down, altura (z) básica |
| M8 | Combate (hit/hurt boxes por frame, dano, game feel), FSM de inimigos, percepção simples, A* em grade |
| M10 | Física 3D (Jolt/Bepu), controlador 3D, raycast/shape-cast |
| M13 | NavMesh, BT editor, percepção completa, NPCs com rotina |
