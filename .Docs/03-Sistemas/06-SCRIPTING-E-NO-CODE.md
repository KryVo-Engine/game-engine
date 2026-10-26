# 06 — Scripting e fluxo "sem código"

Meta: **programadores** escrevem C# com iteração instantânea; **designers e artistas** criam comportamento **sem escrever código**;
os dois caminhos usam as **mesmas peças**.

## 1. Estado atual ✅

- Scripts são classes C# que herdam `Script` (um `Componente`), com `Start()` e `Update(dt)`.
- Campos públicos com `[Campo(Min, Max, Passo, Dica)]` aparecem no **Inspetor** e são **salvos na cena** (tipos: `bool`, `int`, `float`, `string`, `enum`, `Vector2/3/4`).
- O script aparece em *Adicionar componente* por **reflexão** (registro `Tipos`, que **refaz a lista quando um assembly carrega** ✅).
- Script com exceção é **desativado** e o erro vai ao Console (o jogo continua) ✅.
- **Limitação:** scripts são compilados junto com o jogo (`dotnet build`); mudar um script exige recompilar/reiniciar o editor.

## 2. Alvo: hot-reload de verdade (M3)

### 2.1 Fluxo
```
você salva  Scripts/Inimigo.cs
   │  FileSystemWatcher (debounce ~200 ms)
   ▼
Roslyn compila TODOS os .cs de Scripts/ → assembly em memória (+ PDB)
   ├─ erros?  → Console: "Inimigo.cs(42,17): CS1002 ; esperado"  (clique abre o arquivo na linha) · mantém o código antigo rodando
   └─ ok?     → 1. (em Play) guarda o estado dos scripts ([Campo] e [Salvar]) por entidade
              2. descarrega o AssemblyLoadContext antigo
              3. carrega o novo (AssemblyLoadContext coletável)
              4. recria os componentes e restaura o estado
              5. Console: "Scripts recarregados em 0,8 s"
```

### 2.2 Tecnologia
- **Roslyn** (`Microsoft.CodeAnalysis.CSharp`) compila para um *assembly* em memória; referências = assemblies do runtime + `KryVo.Core`/`KryVo.Gameplay`.
- **`AssemblyLoadContext` coletável** (`isCollectible: true`): permite **descarregar** a versão antiga (disponível desde o .NET Core 3.0) **[F]**.
- **Armadilhas confirmadas** **[F]**: o descarregamento só acontece se **nenhuma referência** aos tipos/instâncias do contexto sobreviver — campos estáticos, eventos assinados, *threads*, pilha/registradores, e **o GC segura um *handle* forte durante o descarregamento**.
  Também: a saída do Roslyn tem restrições de API conforme os *targets*; e engines com IL2CPP precisam de interpretador (não temos esse caso) **[F]**.
- **Regras para evitar vazamento** (valem para engine e jogo):
  1. A engine **nunca** guarda `Type`/instâncias de script em `static`; guarda **nomes** e resolve de novo (já fazemos em `Tipos`).
  2. Eventos/assinaturas de script são removidos em `OnDisable/OnDestroy`.
  3. Nenhuma *thread* de script sobrevive ao descarregamento (corrotinas rodam no laço do jogo).
  4. Teste automático: recarregar 20× e checar com `WeakReference` que o contexto antigo foi coletado ([11 §2](../05-Producao/11-QUALIDADE-TESTES-DESEMPENHO.md)).
  5. Se o descarregamento falhar → aviso claro "reinicie o editor para limpar memória" (degradação segura).
- **Alternativa/complemento:** *Hot Reload* do .NET (`dotnet watch`) edita **corpos de método** sem reiniciar **[C]**, mas não cobre tudo (campos novos, tipos novos). Usaremos Roslyn próprio como caminho principal.

### 2.3 Desempenho
Primeira compilação ~1–3 s (aquecer o Roslyn ao abrir o editor, em segundo plano); recompilações incrementais reaproveitando a `Compilation` anterior (trocar só as `SyntaxTree` mudadas).
**Meta:** salvar → ver no jogo **< 3 s** em projeto com 100 scripts.

### 2.4 Depuração
Emitir **PDB portátil** junto do assembly em memória → **breakpoints** funcionam ao anexar Visual Studio/Rider ao processo do editor **[C]**.
Painel "Depurar" mostra exceções com **pilha clicável**. *Log* com `Log.Info/Erro` e **filtro por entidade**.

### 2.5 Jogo exportado
No **release**, scripts são **pré-compilados** no build (`dotnet build`) para o assembly do jogo — **sem Roslyn** no runtime (menor, mais rápido, compatível com AOT) ([10](../05-Producao/10-BUILD-EXPORTACAO-PUBLICACAO.md)).
Para evitar **reflexão em tempo de execução**, gerar código de registro/serialização com **source generators** (M7).

## 3. API de scripts (superfície alvo)

| Área | API (nomes em português) |
|---|---|
| Objeto | `Entidade`, `Transform` (`Posicao`, `Rotacao`, `Escala`, `Pai`, `Filhos`), `Get<T>()`, `Add<T>()`, `Ativa` |
| Mundo | `Mundo.Instanciar(prefab, pos)`, `Mundo.Destruir(e, atraso)`, `Mundo.Achar(nome)`, `Mundo.AcharPorTag(tag)`, `Mundo.CarregarCena(nome)` |
| Tempo | `Tempo.Delta`, `Tempo.Fixo`, `Tempo.Total`, `Tempo.Escala` |
| Input | `Input.Apertou("Pular")`, `Input.Segurando(...)`, `Input.Eixo("Mover")` → `Vector2`, `Input.Gamepad` — **ações** configuráveis ([09 §3](09-AUDIO-UI-INPUT.md)) |
| Física | `Fisica.Raio(...)`, `Fisica.SobreposicaoCirculo(...)`, eventos `OnTriggerEnter`… |
| Animação | `Animador.Tocar("ataque")`, eventos por quadro |
| Áudio | `Audio.Tocar(som, volume, pos)`, `Audio.Musica(...)` |
| UI | `Ui.MostrarDialogo(...)`, `Ui.Abrir("menu")` |
| Dados | `Banco.Obter<ItemDef>("espada_ferro")` |
| Eventos | `Eventos.Publicar<T>`, `Eventos.Assinar<T>` |
| Save | `[Salvar]` em campos; `Salvar.Escrever/Ler` |
| Depuração | `Log.*`, `Debug.DesenharLinha/Circulo/Texto` (só editor) |

### Atributos
`[Campo]` ✅ · `[Salvar]` · `[Cabecalho("…")]` · `[Espaco]` · `[Intervalo(a,b)]` (slider) · `[Dica("…")]` · `[Oculto]` ·
`[RequerComponente(typeof(X))]` (adiciona automaticamente) · `[ExecutarNoEditor]` (roda sem Play) · `[Ordem(n)]` · `[Menu("Gameplay/Vida")]` · `[CampoAntigo("NomeVelho")]` (migração).

### Corrotinas (sequências no tempo)
```csharp
public override void Start() => Iniciar(Piscar());

IEnumerator Piscar()
{
    for (int i = 0; i < 6; i++) { Sprite.Cor = Cor.Branco; yield return Esperar(0.05f); Sprite.Cor = Cor.Normal; yield return Esperar(0.05f); }
}
```
Rodam no laço do jogo (cancelam ao destruir/desativar). `async/await` **não** é recomendado dentro de scripts (contexto de sincronização e descarregamento complicam); se necessário, adaptador explícito.

## 4. Fluxo sem código

Três camadas, do mais simples ao mais flexível. **Regra:** tudo que dá para fazer com a camada de cima, **não exige** a de baixo.

### 4.1 Componentes prontos (biblioteca `KryVo.Gameplay`)
Montar jogos arrastando e configurando no Inspetor. Catálogo inicial (M6–M8):

| Grupo | Componentes |
|---|---|
| Movimento | `Mover`, `Seguir`, `Patrulhar`, `Orbitar`, `ControleTopDown`, `ControlePlataforma` |
| Estado | `Vida`, `Dano`, `Coletavel`, `Inventario`, `Empurravel`, `Interagivel` |
| Mundo | `Porta`, `Alavanca`, `Gatilho`, `Spawner`, `Teleporte`, `PontoDeSalvamento`, `Armadilha` |
| Efeitos | `EfeitoAoAcertar`, `ParticulasAoMorrer`, `TremerCamera`, `LuzPiscando` |
| Câmera | `CameraSegue`, `CameraZona`, `CameraLimites` |
| Narrativa | `Dialogo`, `Missao`, `NPC` |
| Já existem ✅ | `Girar`, `Flutuar`, `MoverComTeclado`, `DizerOla` |

### 4.2 **Ações por dados** (listas de ações) — o equivalente do print que você analisou
Uma **lista ordenada de passos** editável no Inspetor, executada em sequência/paralelo, **sem código**. Inspirado em sistemas data-driven de ação (ex.: `WAIT`, `SPAWN_FX`, `HIT_LINE`… **[do seu print — ideia, não cópia]**).

```
Ação "Ataque do Esqueleto"
 1. TocarAnimacao   clipe: "ataque"
 2. Esperar         0.30 s
 3. CriarEfeito     prefab: "golpe_fx"   em: "mao"
 4. CausarDano      forma: linha(0→2.5)  valor: 12  tipo: Corte  knockback: 2
 5. TocarSom        "espada_01"
 6. Esperar         0.25 s
 7. Se              Vida < 30%  → [ChamarAcao "Enfurecer"]
```

Modelo de dados (JSON no asset `AcaoDef` ou no componente `Executor`):
```json
{ "nome": "Ataque do Esqueleto", "passos": [
  { "tipo": "TocarAnimacao", "clipe": "ataque" },
  { "tipo": "Esperar", "segundos": 0.3 },
  { "tipo": "CausarDano", "forma": { "tipo": "Linha", "de": [0,0], "para": [2.5,0] }, "valor": 12 }
]}
```

Requisitos:
- **Biblioteca de passos extensível**: um programador cria um passo novo em C# (`[Passo("Teleportar")] class PassoTeleportar : PassoDeAcao`), e ele aparece no editor com seus campos — **designers ganham o recurso sem tocar em código**.
- **Fluxo**: `Esperar`, `Paralelo { … }`, `Repetir n`, `Se/Senão` (com **expressões** — §6), `Loop`, `ChamarAcao`, `Parar`.
- **Variáveis** (locais da ação, da entidade, globais) e **referências** (`self`, `alvo`, `jogador`, `pai`, tag).
- **Execução**: máquina de tempo no laço do jogo; **cancelável**; **depuração passo a passo** (destacar passo atual, pausar, avançar).
- **Editor**: lista com cabeçalho **legível** (um resumo por passo na linha), **recolher/expandir**, arrastar para reordenar, **buscar**, **duplicar**, **validação** (campos vazios em amarelo). *(Aprender com o print: densidade alta é útil, mas precisa de agrupar e buscar — ver [07](../04-Editor/07-EDITOR-UX-E-TIPOS-DE-PROJETO.md).)*
- **Chamar C#**: passo `ChamarMetodo(componente, método, argumentos)` → ponte entre os mundos.

### 4.3 Eventos e gatilhos no editor
Componente `Gatilho`/`Evento` com campos **"Ao entrar / Ao sair / Ao interagir / Ao morrer" → lista de ações**. Liga mundo (portas, armadilhas, cutscenes simples) sem script.

### 4.4 Máquinas de estado e (depois) grafos visuais
- **Máquina de estados visual** (animação e IA): nós = estados, setas = transições com condições; cada estado executa uma lista de ações (M8/M13).
- **Visual scripting em grafo** 💡 (M14+): mesmo **catálogo de passos** vira nós; só se a equipe pedir.

## 5. Narrativa e diálogo (M8)
Formato **textual simples** estilo **Yarn Spinner/Ink** **[C]** (linhas de fala, escolhas, variáveis, condições) importado como asset `Dialogo`;
editor com **pré-visualização**; integração com **localização** ([04 §8](04-MUNDO-CENAS-E-DADOS.md)) e **voz** (arquivos de áudio por linha).

## 6. Linguagem própria? Expressões?

| Pergunta | Resposta |
|---|---|
| Fazer uma **linguagem de script própria** completa? | **Não agora.** Custo alto (parser, erros, depuração, editor) e perde o ecossistema C#. Reavaliar **só se**: (a) precisarmos de **mods seguros** (N5), ou (b) designers pedirem texto sem compilar |
| Mini-linguagem de **expressões** (condições e fórmulas nas ações)? | **Sim (M8):** `Vida < 30% && TemItem("chave")`, `dano = base * (1 + forca/100)`. Pequena, segura, interpretada — parte do passo `Se` e de campos "fórmula" |
| **Diálogo/narrativa**? | **DSL de diálogo** (Yarn/Ink-like) — pequena e específica |
| **Mods** (N5)? | Dados + **linguagem restrita** (Lua via *bindings* **[C]**) ou WebAssembly; **C# de mod não é seguro** (um `AssemblyLoadContext` **não** é sandbox) |

## 7. Qualidade de scripts

- **Templates** (menu *Novo script*): `Script em branco`, `Comportamento com Update`, `Gatilho`, `Inimigo FSM`, `Coletável`.
- **Analisadores Roslyn** da engine: avisar `GetComponent` dentro de `Update` (use cache), alocações por quadro, campos `[Campo]` de tipo não suportado.
- **Testes de script**: lógica pura em classes sem `Script` (testável com xunit); `MundoDeTeste` **sem janela** para simular quadros e checar resultados ([11](../05-Producao/11-QUALIDADE-TESTES-DESEMPENHO.md)).
- **Documentação gerada** da API (XML docs → site/markdown) e **autocompletar** no editor de código externo (Visual Studio/Rider/VS Code) via projeto de scripts com referências corretas.

## 8. Editor de código
**Fase 1:** abrir no editor externo (`code -g arquivo:linha` / Visual Studio) a partir do Console/Inspetor (M3).
**Fase 2 (💡):** painel de código embutido (ImGui com realce de sintaxe) — só para edições rápidas; **não** substituir o IDE.

## 9. Segurança
Scripts do **jogo** são código confiável (da equipe). **Scripts de terceiros/mods** nunca em C# livre (§6). Importar projeto de fora → aviso "este projeto contém código".

## 10. Mapa por marco

| Marco | Entrega |
|---|---|
| **M3** | Roslyn + hot-reload, erros com linha, abrir no IDE, templates, PDB, teste de vazamento |
| M6 | Atributos novos, corrotinas, `[Salvar]`, eventos, `Gameplay` v1 (Vida, Gatilho, Spawner…) |
| M7 | Source generators (sem reflexão no release) |
| **M8** | **Ações por dados** v1, expressões, diálogo, FSM visual simples |
| M13 | FSM/BT visual completos, scripts por evento para quests |
| M14+ | 💡 Grafo visual |
