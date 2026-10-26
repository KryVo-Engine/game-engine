# 14 — Caminho para o motor próprio (nosso motor gráfico)

Você pediu para **registrar tudo** para que, no futuro, a KryVo sirva de **base** para um **motor próprio, com motor gráfico nosso**, capaz de jogos no nível de **Alabaster Dawn** e, depois, **Far Cry 1–3 / Skyrim**.
Este documento define **o que significa "próprio"**, **o que reaproveitamos**, **como migrar sem parar de fazer jogos** e **o que estudar**.

## 1. Os níveis de "próprio"

| Nível | Descrição | Hoje? |
|---|---|:-:|
| **P1** | Engine **nossa** (cena, editor, fluxo, formatos) sobre bibliotecas prontas (Silk.NET, ImGui, StbImage) em C# | ✅ **estamos aqui** |
| **P2** | **Camada de GPU própria (RHI)** com backends OpenGL/Vulkan/D3D12; shaders e *render graph* nossos | ⏳ M15 |
| **P3** | **Núcleo de alto desempenho nativo** (C++/Rust) para as partes quentes (render, física, jobs, ECS), com C# nos scripts/editor | 💡 após G3 |
| **P4** | **Tudo nosso**, inclusive editor e ferramentas, em linguagem nativa, sem runtime gerenciado | 💡 longo prazo (talvez nunca) |

> **A KryVo já é um motor próprio (P1).** O "motor gráfico próprio" (P2–P3) é uma **evolução opcional**, decidida por **evidência** no portão **G3**
> ([13 §3](../05-Producao/13-ROADMAP-MESTRE.md)), não por vaidade. C# em .NET moderno já é rápido o bastante para a maioria dos jogos — incluindo grandes jogos 2D/2.5D.

## 2. O que é **reaproveitável** em qualquer evolução

| Ativo | Por que sobrevive | Cuidado hoje para preservá-lo |
|---|---|---|
| **Documentação** (esta pasta, ADRs) | Independe de linguagem | Manter atualizada |
| **Formatos de dados** (cenas, prefabs, tilemaps, manifesto, `.kpak`) | JSON/binário **documentado e versionado** | Esquema escrito em [04](../03-Sistemas/04-MUNDO-CENAS-E-DADOS.md); migrações testadas; **sem tipos .NET vazando** no arquivo |
| **Assets** (arte, som) e `.meta` | Formatos abertos | GUIDs estáveis |
| **Shaders** (GLSL/HLSL → SPIR-V) | Portáveis entre backends | Autorar em GLSL, **compilar para SPIR-V** (M15) |
| **Testes de imagem (golden)** | Comparam **resultado**, não implementação | Manter cenas de referência |
| **Design do editor** (UX, painéis, fluxos) | É conhecimento, não código | [07](../04-Editor/07-EDITOR-UX-E-TIPOS-DE-PROJETO.md) |
| **Matemática/algoritmos** (iso, tilemap, física própria) | Portáveis (com testes) | Testes de unidade como "especificação executável" |
| **Arquitetura em camadas e interfaces** | Permite trocar peça por peça | Regras de dependência ([02 §1](02-ARQUITETURA-ALVO.md)) com teste |

## 3. Princípios para **não nos trancarmos** (valem desde já)

1. **Dados independentes da linguagem:** nada de serializar objetos .NET "como são"; esquema explícito e versionado.
2. **Tudo atrás de interface** quando for trocável (RHI, física, áudio, assets, plataforma).
3. **Handles opacos** (inteiros) em vez de referências a objetos nas APIs de baixo nível — viram *handles* nativos sem mudar o chamador.
4. **Dados orientados a dados** nos caminhos quentes (structs em arrays, sem herança profunda) — mapeiam 1:1 para C/C++/Rust.
5. **Sem reflexão em runtime** no jogo final (source generators) — mesmo motivo (AOT e portabilidade).
6. **Núcleo sem estado global escondido** — facilita *threading* e portar.
7. **ABI C estável** para plugins/módulos nativos no futuro (funções `extern "C"` + structs *blittable*); P/Invoke e *function pointers* em C# fazem a ponte.
8. **Cada módulo com testes** que descrevem o comportamento esperado.
9. **ADRs** explicam **por quê** — o conhecimento mais caro de perder.

## 4. Estratégia de migração: "estrangulamento" (*strangler*)

Nunca reescrever tudo de uma vez. Trocar **um módulo por vez**, atrás da interface, mantendo jogos funcionando e **imagens iguais**:

```
1. RHI (interface) + backend OpenGL (comportamento idêntico)            [M15.1]  ← sem mudar visual
2. Backend Vulkan (novo), comparado por golden tests                    [M15.4–5]
3. Render graph + jobs (multithread)                                    [M15.6]
4. Física/áudio: trocar adaptadores por nativos (se perfil exigir)      [P3]
5. ECS/cena de massa em núcleo nativo (se perfil exigir)                [P3]
6. Assets/cook em ferramenta nativa (se tempo de build exigir)          [P3]
7. Player nativo (sem .NET), mantendo scripts em C# (via hospedagem) ou migrando scripts [P3/P4]
```
**Cada passo** só começa com **dados de desempenho** mostrando gargalo real e termina com: testes verdes, *golden* iguais, jogo de referência rodando.

### Opções de interoperabilidade C# ↔ nativo
| Técnica | Uso |
|---|---|
| **P/Invoke** (`DllImport`/`LibraryImport`) | Chamar módulo nativo a partir do C# |
| **Ponteiros de função / `delegate* unmanaged`** | *Callbacks* sem custo de *marshalling* |
| **Hospedar o .NET** no executável nativo (`hostfxr`) | Player nativo que roda scripts C# |
| **Native AOT** | Compilar C# para nativo (restrições de reflexão) |
| **Source generators** | Gerar *bindings*/registros sem reflexão |

## 5. Linguagem do núcleo nativo (quando chegar a hora)

| Linguagem | Prós | Contras | Veredito |
|---|---|---|---|
| **C++** | Ecossistema de engines (Unreal, bibliotecas, ferramentas de depuração/profiling), contratação, referências (Jolt/Box2D/SDKs de console) | Segurança de memória, builds lentos, complexidade | **Mais provável** se houver console/AAA |
| **Rust** | Segurança de memória, ótimo para sistemas, `wgpu`, ECS (Bevy), concorrência segura | Curva de aprendizado, SDKs de console em C/C++ | Boa opção se a equipe gostar |
| **C (estilo "Handmade")** | Simples, ABI estável, rápido de compilar | Pouca abstração | Para módulos pequenos |
| **Zig** 💡 | Simples, interoperável com C | Ecossistema jovem | Só experimento |

> Regra: **só migrar o que o perfil provar que precisa.** Reescrever "porque nativo é melhor" é o caminho para nunca terminar um jogo.

## 6. O que seria o "motor gráfico próprio" (P2) em etapas

| Etapa | O que | Estudo base |
|---|---|---|
| **G-R1** | RHI + backend OpenGL | Learn OpenGL, [03 §12](../03-Sistemas/03-RENDERIZACAO.md) |
| **G-R2** | Backend **Vulkan** (instância, dispositivo, *swapchain*, *command buffers*, sincronização, *descriptor sets*) | Vulkan Tutorial, especificação |
| **G-R3** | **Render graph** (passos com dependências, alocação de alvos temporários, barreiras automáticas) | Palestras "FrameGraph" (Frostbite) **[C]** |
| **G-R4** | **Pipeline de shaders** (GLSL/HLSL → SPIR-V, reflexão, variantes, *hot-reload*) | glslang/shaderc/SPIRV-Cross/Slang **[C]** |
| **G-R5** | **Materiais e iluminação avançada** (clusterizada, IBL, *probes*, sombras em cascata/VSM) | Real-Time Rendering, PBR Book |
| **G-R6** | **GPU-driven rendering** (*indirect draw*, culling na GPU, *bindless*), *visibility buffer* | Palestras GPU-driven (Assassin's Creed Unity, Nanite) **[C]** |
| **G-R7** | **Terreno/vegetação/água/atmosfera** em escala (N4) | GPU Gems, papers de CDLOD/Hillaire |
| **G-R8** | **Ray tracing** opcional (sombras/reflexos) | DXR/Vulkan RT **[C]** |

## 7. Laboratórios (`labs/`) — aprender sem risco

Pasta **fora do caminho de produção** com experimentos pequenos e descartáveis; cada um com `README` do que provou:

| Lab | Objetivo |
|---|---|
| `lab-vulkan-triângulo` | Entender Vulkan do zero (1–2 semanas) |
| `lab-render-graph` | Protótipo de grafo de passes em OpenGL |
| `lab-ecs-bench` | Comparar Friflo/Arch/fennecs/estrutura própria com nossa carga ([02 §2](02-ARQUITETURA-ALVO.md)) |
| `lab-terreno-clipmap` | Terreno com clipmap/CDLOD |
| `lab-navmesh` | Geração de navmesh simples |
| `lab-physics-spike` | Jolt vs Bepu (decisão do M10) |
| `lab-audio-spike` | SoLoud vs OpenAL (decisão do M6) |

Regra: **lab não vira produção** sem entrar no roadmap (ADR + testes).

## 8. Trilha de estudo (ordem sugerida)

1. **Game Engine Architecture** — Jason Gregory (visão geral de todas as camadas) **[C]**
2. **Game Programming Patterns** — Robert Nystrom (grátis online; padrões de código de jogo) **[C]**
3. **Learn OpenGL** (learnopengl.com) → **Vulkan Tutorial** (vulkan-tutorial.com) **[C]**
4. **Real-Time Rendering** (Akenine-Möller et al.) e **Physically Based Rendering** (pbr-book.org) **[C]**
5. **Data-Oriented Design** — Richard Fabian; palestras de Mike Acton **[C]**
6. **Motores de código aberto** para ler código: **Godot** (C++), **Bevy** (Rust), **Stride** (C#), **O3DE** **[C]**; bibliotecas: **Jolt**, **Box2D**, **Recast/Detour**
7. **GDC Vault / SIGGRAPH / Digital Dragons**: Frostbite (FrameGraph, PBR), Unreal (Nanite/Lumen), Bungie, id Tech **[C]**
8. **Ferramentas:** RenderDoc, Tracy, PIX, Nsight

## 9. Realismo sobre Far Cry e Skyrim

- Eram **estúdios grandes por anos** (Far Cry 1 nasceu de uma **demo técnica** da Crytek **[C]**; Skyrim exigiu centenas de milhares de objetos e um banco de conteúdo editado por muitos designers **[C]**).
- Para uma equipe pequena, o equivalente é **escopo reduzido**: **uma ilha**, **um bioma**, **2–4 horas**, **poucos tipos de inimigo**, **conteúdo procedural** onde der. O motor **não** é o gargalo — **conteúdo** é.
- Estratégia: **N2 (Alabaster Dawn) → publicar → N3 (3D pequeno) → publicar → só então decidir N4**. Cada publicação gera aprendizado, receita e portfólio.

## 10. Critérios do portão **G3** (decidir se vamos para P3)

Responder com **dados**:
- Há **gargalo comprovado** (perfil) em C#/arquitetura que **não** se resolve com *pooling*, Span, jobs, SIMD (`System.Numerics`), ou Native AOT?
- A equipe tem **expertise** (ou contratação) em C++/Rust e em depuração nativa?
- O jogo seguinte **precisa** disso (N4/N5) ou só queremos?
- Custo: quantos meses até **paridade** com o que já temos? Podemos **pausar jogos** esse tempo?
- Riscos: perder produtividade do editor C#; segurança de memória; build mais lento.

Se **sim** → começar por **P2 (RHI/Vulkan)** — ganho grande, risco baixo — e só depois P3. Se **não** → **continuar em C#** e investir em conteúdo.
