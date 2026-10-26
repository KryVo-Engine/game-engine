# 02 — Arquitetura-alvo

Como a KryVo deve ficar organizada quando estiver madura. O que existe **hoje** está em [ARQUITETURA.md](ARQUITETURA.md);
este documento descreve **para onde vamos** e **por quê**, marcando o que já é verdade (✅) e o que é plano (⏳).

## 1. Camadas e módulos

```
                              ┌───────────────────────────────────────────┐
  FERRAMENTAS (PC da equipe)  │ KryVo.Editor   KryVo.Cli (import/pack/build)│
                              └───────────────▲───────────────────────────┘
                                              │ usa
  RUNTIME (vai ao jogador)    ┌───────────────┴───────────────────────────┐
                              │ KryVo.Player (hospeda o jogo)               │
                              │ KryVo.Gameplay (kit: vida, inventário…) ⏳  │
                              │ KryVo.Scripting ⏳   KryVo.Ui ⏳            │
                              │ KryVo.Physics2D ⏳  KryVo.Physics3D ⏳      │
                              │ KryVo.Audio ⏳      KryVo.Assets ⏳         │
                              │ KryVo.Render ✅  ── usa ──▶ KryVo.Rhi ⏳    │
                              │                              └─ .OpenGL ✅(hoje embutido no Render)
                              │ KryVo.Platform ⏳ (janela, input, tempo)    │
                              │ KryVo.Core ✅ (cena, componentes, matemática,│
                              │                serialização, log, projeto)  │
                              └───────────────────────────────────────────┘
  JOGO                        games/<Jogo>/  (scripts, cenas, assets)  → depende só de Core (+ Gameplay)
```

### Responsabilidade de cada módulo

| Módulo | Faz | Não faz | Estado |
|---|---|---|---|
| **Core** | Matemática, entidades/componentes/cenas, `[Campo]`, serialização, projeto/Assets (caminhos), log, tempo, input (estado) | Nada de GPU, janela, arquivos de imagem | ✅ |
| **Platform** | Janela, teclado/mouse/gamepad, relógio, diálogos de arquivo, DPI, vsync | Desenhar | ⏳ (hoje no `Program.cs` do Editor) |
| **Rhi** | Interface única para a GPU: buffers, texturas, pipelines, comandos | Decidir *o que* desenhar | ⏳ |
| **Rhi.OpenGL / .Vulkan** | Implementação da interface | Lógica de jogo | OpenGL ✅ (misturado no Render) |
| **Render** | Câmeras, materiais, passes (sombra, cena, pós), 2D (sprites/tilemap), 3D (malhas), culling, debug draw | Física, gameplay | ✅ parcial |
| **Assets** | Importar (png→textura, gltf→malha), GUID, banco de assets, carregamento assíncrono, empacotamento | Desenhar | ⏳ |
| **Physics2D/3D** | Corpos, colisores, raycasts, triggers (adaptadores para Box2D/Jolt/Bepu) | Render | ⏳ |
| **Audio** | Tocar sons/músicas, 2D/3D, mixer, bus | Física | ⏳ |
| **Ui** | UI do jogo (texto, botões, layout, foco/gamepad) — **diferente** do ImGui do editor | UI do editor | ⏳ |
| **Scripting** | Compilar/carregar C# do jogo, hot-reload, erros com linha | Render | ⏳ |
| **Gameplay** | Biblioteca opcional: vida, dano, inventário, diálogo, quests, save | Depender do Editor | ⏳ |
| **Player** | Executável do jogo (sem editor): carrega pacote, roda o laço | Ferramentas | ⏳ |
| **Editor** | Autoria: hierarquia, inspetor, vistas, tilemap, assets, prefabs | Rodar no jogador | ✅ parcial |
| **Cli** | Linha de comando: importar, empacotar, build, validar | UI | ⏳ |

### Regras de dependência (lei do projeto)

```
Editor ─▶ { Render, Assets, Scripting, Physics*, Audio, Ui, Gameplay, Core }
Player ─▶ { Render, Assets, Scripting, Physics*, Audio, Ui, Gameplay, Core, Platform }
Render ─▶ { Rhi, Core }          Physics* ─▶ Core        Audio ─▶ Core        Assets ─▶ Core
Scripting ─▶ Core                Gameplay ─▶ Core        Rhi ─▶ nada (só tipos básicos)
Core ─▶ nada                     Jogo ─▶ Core (+ Gameplay)
PROIBIDO: Core → qualquer outro · Runtime → Editor · Jogo → Render/Editor
```

Um **teste de arquitetura** (M5) falha o build se alguém violar isso ([11 §5](../05-Producao/11-QUALIDADE-TESTES-DESEMPENHO.md)).

## 2. Modelo de cena e **a decisão sobre ECS**

### Hoje ✅
`Cena` → árvore de `Entidade` → lista de `Componente` (dados `[Campo]` + `Script` opcional). Simples, serializável, ótimo para
**milhares** de objetos feitos à mão. Scripts são componentes com `Start/Update`.

### Problema futuro
Mundos grandes têm **centenas de milhares** de coisas (vegetação, projéteis, partículas, multidões). Uma lista de objetos por entidade
não escala (cache ruim, alocações, GC).

### Decisão proposta (ADR-0006) — **híbrido, sem reescrita**
1. **Manter** o modelo atual para **objetos autorados** (o que o designer coloca e edita): milhares, com inspetor e prefabs.
2. **Adicionar** caminhos **orientados a dados** para **massa**:
   - **Instancing** de vegetação/props repetidos (um registro por instância, desenhados em lote na GPU);
   - **Sistemas de partículas** e **projéteis** com arrays de structs (sem `Entidade`);
   - **ECS de arquétipos** *opcional* (Friflo.Engine.ECS, Arch ou fennecs — todos em C#) apenas para simulações de massa (multidão, fogo).
3. **Decidir a biblioteca ECS só no M12** com **benchmark no nosso caso**. Fontes mostram resultados que variam entre benchmarks
   (Friflo e fennecs costumam liderar; Arch é mais "testado em batalha"; DefaultEcs usa sparse-set e fica atrás) **[F]**.
4. **Critério de adoção:** só vale ECS se o jogo de referência tiver >50.000 entidades ativas **e** o perfil mostrar o custo no modelo atual.

> Por quê não migrar tudo para ECS já: custo enorme, ferramentas (inspetor/prefab/undo) ficam mais difíceis, e N1–N3 não precisam.

## 3. Laço do jogo (game loop)

```
quadro N:
  1. Platform: coletar eventos (input, janela)
  2. Tempo: calcular dt (suavizado, com limite máx. 50 ms)
  3. Input: atualizar ações (Apertou/Soltou/Eixo)
  4. Scripts.Update(dt)                 ← lógica de jogo (variável)
  5. FixedUpdate × k  (passo fixo 1/60) ← física e lógica determinística (acumulador)
  6. Física: sincronizar transformações; resolver eventos (OnTrigger/OnCollision)
  7. Scripts.LateUpdate(dt)             ← câmera segue, UI de HUD
  8. Animação: avançar clipes; disparar eventos por quadro
  9. Áudio: atualizar ouvinte e fontes 3D
 10. Render: culling → sombras → cena (HDR) → pós → UI → apresentar
 11. Fim de quadro: aplicar criações/destruições pendentes (Destroy/Instantiate)
```

Regras:
- **Passo fixo** (60 Hz) para física e lógica sensível; **interpolação** na renderização para suavizar.
- **Tempo escalável** (`Tempo.Escala`: câmera lenta, pausa) separado do tempo real (UI e menus usam tempo real).
- **Criar/destruir objetos durante o quadro** é **adiado** para o passo 11 (evita invalidar iteradores — hoje o runtime itera uma cópia).
- **Ordem de scripts** configurável (prioridade) para casos como "câmera depois do jogador".

## 4. Ciclo de vida do script (alvo)

| Evento | Quando |
|---|---|
| `Awake()` | Objeto criado (antes de qualquer `Start`) |
| `Start()` | 1ª vez antes do 1º `Update` (hoje ✅) |
| `Update(dt)` / `FixedUpdate(dt)` / `LateUpdate(dt)` | Ver laço acima (`Update` hoje ✅) |
| `OnEnable()` / `OnDisable()` | Ativar/desativar objeto ou componente |
| `OnTriggerEnter/Stay/Exit`, `OnCollisionEnter/…` | Física |
| `OnDestroy()` | Antes de remover |
| `OnValidate()` | No editor, ao mudar um campo |

## 5. Serialização e versionamento

- **Autoria:** JSON legível (diff bonito no Git). **Empacotado:** binário compacto (MessagePack ou formato próprio) gerado pelo `Cli` (M7).
- **Versão** no arquivo (`"versao": N`) + **migrações** (`Migrar(v3→v4)`) testadas com arquivos antigos guardados em `tests/dados/`.
- **Referências por GUID** (não por caminho) assim que o banco de assets existir (M5). Renomear/mover não quebra nada.
- **Prefabs** guardam **sobrescritas** (overrides), não cópias completas ([04 §4](../03-Sistemas/04-MUNDO-CENAS-E-DADOS.md)).
- **Campo novo** em componente: valor padrão do código preenche cenas antigas ✅ (já funciona: testamos cenas sem pós-processo).
- **Campo removido/renomeado:** atributo `[CampoAntigo("NomeVelho")]` para migrar sozinho.

## 6. A interface de renderização (RHI)

**Por que:** hoje o `Render` chama OpenGL direto. Para Vulkan/D3D12 (necessários em N4/N5 para multithreading e desempenho) precisamos
de uma camada que isole a API. Fazer **cedo** é barato; fazer tarde custa reescrever tudo.

Esboço (C#):

```csharp
public interface IRenderDevice : IDisposable
{
    BufferHandle  CriarBuffer(BufferDesc d, ReadOnlySpan<byte> dados);
    TextureHandle CriarTextura(TextureDesc d, ReadOnlySpan<byte> pixels);
    ShaderHandle  CriarShader(ShaderDesc d);                 // bytecode SPIR-V ou fonte, conforme backend
    PipelineHandle CriarPipeline(PipelineDesc d);            // shader + estado (blend, depth, cull, formatos)
    RenderTargetHandle CriarAlvo(RenderTargetDesc d);
    ICommandList  NovaListaDeComandos();
    void Enviar(ICommandList lista);                         // executa
    void Apresentar();
}
public interface ICommandList
{
    void IniciarPasse(RenderTargetHandle alvo, ClearDesc limpar);
    void DefinirPipeline(PipelineHandle p);
    void DefinirRecursos(int slot, ResourceSetHandle r);     // texturas, uniform buffers
    void Desenhar(BufferHandle vertices, BufferHandle? indices, uint contagem, uint instancias = 1);
    void FinalizarPasse();
}
```

Decisões:
- **Handles opacos** (inteiros com geração), nunca objetos da API vazando.
- **Estado em objetos de pipeline** (como Vulkan/D3D12), não "liga/desliga estado" global (como OpenGL). O backend OpenGL **emula**.
- **Shaders:** escrever em **GLSL** (ou HLSL), compilar para **SPIR-V** no build e usar **SPIRV-Cross** para gerar GLSL do backend OpenGL **[C]**.
- **Recursos por frequência de mudança** (por quadro, por material, por objeto) → menos trocas de estado.
- **Plano de migração** em [14](14-CAMINHO-PARA-MOTOR-PROPRIO.md) §4 e [03 §12](../03-Sistemas/03-RENDERIZACAO.md).

## 7. Threading e jobs (planejado, M15)

| Fase | Modelo |
|---|---|
| Hoje | Uma thread faz tudo |
| M6–M7 | + **carregamento assíncrono** de assets (thread de IO → fila → main) |
| M15 | **Sistema de jobs** (tarefas com dependências) para culling, animação, física; **thread de render** separada com *command lists* |

Regras desde já (para não travar o futuro): **estado global mutável só em `Input`, `Tempo`, `Log`** (concentrado e documentado);
sistemas recebem dependências explícitas; nada de `static` escondido em novos módulos.

## 8. Memória e desempenho (C#)

- **Alocação por quadro ≈ 0** no caminho quente: `Span<T>`, `stackalloc`, *pools*, `struct` para dados de massa, listas reutilizadas.
  (Hoje há alocações por quadro no editor/renderizador — aceitável para N1/N2; corrigir antes do N3, medindo.)
- **GC**: modo concorrente + `GCSettings.LatencyMode = SustainedLowLatency` durante o jogo **[C]**; medir pausas (alvo < 2 ms).
- **Orçamentos** por quadro a 60 fps (16,6 ms): lógica 3 ms · física 2 ms · render CPU 4 ms · GPU 12 ms (varia). Ver [11 §3](../05-Producao/11-QUALIDADE-TESTES-DESEMPENHO.md).
- **Medir antes de otimizar**: perfil (dotnet-trace/PerfView, contadores GPU) — sem palpite.

## 9. Extensibilidade (plugins)

- **Editor:** assemblies de extensão carregados do projeto: `[CustomInspector(typeof(Luz))]`, `[MenuItem("Ferramentas/…")]`,
  janelas customizadas, **importadores** (`IAssetImporter`) e **gizmos**. Mesmo mecanismo que usamos internamente.
- **Jogo:** componentes e sistemas em C# do próprio jogo ✅ (já funciona, por reflexão de `[Campo]`).
- **Mods (N5):** pacotes de **dados** que sobrepõem registros do banco de conteúdo; scripts de mod em sandbox limitado ([06 §9](../03-Sistemas/06-SCRIPTING-E-NO-CODE.md)).

## 10. Log, erros e diagnóstico

- `Log` com **categorias** (Render, Física, Assets…) e **níveis** (Trace/Info/Aviso/Erro), arquivo rotativo por sessão, painel Console com filtro (✅ básico).
- **Asserções** no Debug; **erros recuperáveis** viram log, não exceção (jogo não cai por script com bug — ✅ script com erro é desativado).
- **Relatório de crash** (M9): captura exceção não tratada, salva *minidump* e log, mostra janela "enviar relatório?" (privacidade: opt-in).

## 11. Configuração e projetos

Cada jogo tem `projeto.kryvo.json` (**manifesto**): nome, ID, versão da engine, **tipo (2D/2.5D/3D)**, módulos ativos, resolução interna, pixels por unidade,
camadas de física/render, mapa de input, perfis de build. Detalhes em [07 §3](../04-Editor/07-EDITOR-UX-E-TIPOS-DE-PROJETO.md).
Configurações do usuário do editor (layout, tema, atalhos) ficam **fora** do projeto (`%APPDATA%\KryVo`), para não gerar conflito no Git.

## 12. Rede (opcional)

Não existe nem está no roadmap até um jogo exigir. Se vier: servidor autoritativo + cliente com predição; biblioteca pronta
(ex.: LiteNetLib/ENet **[C]**); a **lógica de jogo determinística em passo fixo** (§3) e **IDs estáveis de entidade** ([04 §2](../03-Sistemas/04-MUNDO-CENAS-E-DADOS.md)) já preparam o terreno.

## 13. Plataformas e consoles

- **Hoje:** Windows x64. **Próximo:** Linux (Silk.NET/OpenGL já ajudam).
- **Consoles:** exigem SDKs e NDAs; C#/.NET em console normalmente passa por **AOT/IL2CPP-like** → evitar **reflexão pesada e geração de código em tempo de execução**
  no runtime final (usar *source generators* para `[Campo]`: M7) e manter **Roslyn só no editor** (no jogo exportado, scripts são pré-compilados). Port de console **não** é prioridade; manter a porta aberta.

## 14. Estrutura de pastas-alvo

```
Engine/
├─ src/
│  ├─ KryVo.Core/  KryVo.Platform/  KryVo.Rhi/  KryVo.Rhi.OpenGL/  KryVo.Render/
│  ├─ KryVo.Assets/  KryVo.Physics2D/  KryVo.Physics3D/  KryVo.Audio/  KryVo.Ui/
│  ├─ KryVo.Scripting/  KryVo.Gameplay/  KryVo.Player/  KryVo.Cli/  KryVo.Editor/
├─ games/<Jogo>/   projeto.kryvo.json · Assets/ · Scripts/ · Config/
├─ templates/      2d-topdown/ · 2d-plataforma/ · 2.5d-isometrico/ · 3d-terceira-pessoa/ · vazio-2d/ · vazio-3d/
├─ tests/          unidade · integração · imagens-de-referência (golden) · benchmarks
├─ tools/          scripts de build/CI
├─ .Docs/  branding/  prototypes/
```

## 15. Critério de "arquitetura saudável" (checado a cada marco)

- [ ] Nenhuma violação de dependência (teste automático).
- [ ] Nenhum arquivo > 400 linhas sem motivo; nenhum `Utils/Helpers/Manager`.
- [ ] Todo módulo novo tem: responsabilidade em 1 frase, testes, seção neste documento.
- [ ] Todo `static` mutável novo está listado e justificado.
