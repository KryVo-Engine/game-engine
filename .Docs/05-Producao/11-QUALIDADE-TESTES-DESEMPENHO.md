# 11 — Qualidade, testes e desempenho

Regra: **o que não é testado quebra em silêncio**; **o que não é medido não melhora**.
Hoje ✅: **13 testes** (xunit) cobrindo matemática, cena, serialização (3D/2D/isométrico/pós-processo), `Projeto`; `--screenshot` para capturas; `Directory.Build.props`; `.editorconfig`.

## 1. Pirâmide de testes

```
              ▲   poucos, lentos, valem muito
        Usabilidade (equipe) · Smoke do editor/jogo (abre, renderiza, fecha)
      Imagem de referência (golden) · Integração sem janela (MundoDeTeste)
   Unidade: matemática, tilemap, física, serialização, expressões, ações      ← MUITOS, rápidos
```

| Camada | O que cobre | Ferramenta | Marco |
|---|---|---|---|
| **Unidade** | Lógica pura (Core): matemática, projeções (mundo↔tela iso), tilemap, física 2D, serialização, migrações, expressões, ações | xunit ✅ | contínuo |
| **Dados de teste** | Cenas/saves/manifestos de **versões antigas** em `tests/dados/` (devem abrir sempre) | xunit | M5 |
| **Integração** | `MundoDeTeste` **sem janela**: carrega cena, roda N quadros, afirma estado (ex.: "inimigo morre após 3 golpes") | xunit | M3 |
| **Imagem (golden)** | Renderiza cenas fixas (iso, 3D, pós-processo) com `--screenshot` e **compara com referência** (tolerância por pixel/PSNR); falha mostra *diff* | xunit + CLI | M5 |
| **Smoke** | Abrir editor/Player, 40 quadros, capturar, fechar sem exceção (✅ já fazemos manualmente) | CI | M5 |
| **Propriedades/fuzz** | Serialização com dados aleatórios; entradas inválidas não derrubam | FsCheck/loop **[C]** | M6 |
| **Hot-reload** | Recarregar scripts 20× e checar com `WeakReference` que o contexto antigo foi coletado ([06 §2](../03-Sistemas/06-SCRIPTING-E-NO-CODE.md)) | xunit | M3 |
| **Arquitetura** | Falha se um módulo violar dependências ([02 §1](../02-Arquitetura/02-ARQUITETURA-ALVO.md)) | Teste por reflexão/NetArchTest **[C]** | M5 |
| **Desempenho** | *Benchmarks* de matemática, tilemap, física, culling, batch | BenchmarkDotNet **[C]** | M4+ |
| **Usabilidade** | Tarefas cronometradas com a equipe ([07 §8](../04-Editor/07-EDITOR-UX-E-TIPOS-DE-PROJETO.md)) | humano | M5, M9 |

**Política:** bug corrigido **vira teste**; PR sem teste para lógica nova **não entra** (exceto UI visual — nesse caso, captura anexada).

## 2. Teste de imagem (golden) — como

1. Cena fixa + câmera fixa + `--screenshot=out.png` com semente de tempo fixa.
2. Comparar com `tests/imagens/<nome>.png`: diferença média < 1% e nenhum bloco > 5% (ajustável por teste).
3. Falhou? Gerar `diff.png` e abrir no relatório do CI. **Atualizar referência** é um comando explícito (`npm run golden:atualizar`) revisado em PR.
4. Diferenças entre GPUs: usar **tolerância** e rodar no CI em **renderizador de software** (Mesa llvmpipe) **[C]** para estabilidade; GPU real só local.

## 3. Orçamentos de desempenho

| Item | Alvo (60 fps = 16,6 ms) |
|---|---|
| Lógica de jogo (scripts) | ≤ 3 ms |
| Física | ≤ 2 ms |
| Animação | ≤ 1 ms |
| Preparação de render (CPU) | ≤ 3–4 ms |
| GPU | ≤ 12 ms (placa de referência) |
| Alocação de memória por quadro | **~0 bytes** (N3+); N2 tolera pequenas |
| Pausa de GC | < 2 ms |
| Abrir projeto (2.5D de referência) | < 5 s |
| Salvar script → ver no jogo | < 3 s |
| Editor com 10.000 objetos | ≥ 60 fps |

**Máquina de referência mínima** (a definir com a equipe): 1 GPU integrada (N2) e 1 GTX 1060-classe (N3).

## 4. Profiling

- **No motor:** painel **Profiler** (M9): escopos `Perfil.Escopo("Fisica")` → **gráfico de chamas por quadro**, histórico, contadores (draw calls, triângulos, sprites, luzes, entidades, alocações/quadro, GC).
- **Externo:** `dotnet-trace`/`dotnet-counters`/PerfView para CPU/GC **[C]**; **RenderDoc** para capturar quadros de GPU **[C]**; **GPU timers** (queries) por passe de render.
- **Método:** (1) reproduzir cena lenta, (2) medir, (3) achar o maior custo, (4) corrigir, (5) medir de novo, (6) registrar no *benchmark*. **Nada de otimizar por palpite.**
- **Alertas de regressão:** *benchmarks* noturnos comparam com a semana anterior; > 10% pior abre *issue* automática.

## 5. Qualidade de código

- `.editorconfig` ✅; `Nullable` ✅; **analisadores Roslyn** (regras da engine: `GetComponent` em `Update`, alocação em laço quente, campo `[Campo]` não suportado).
- **Avisos como erros** gradualmente (primeiro no Core).
- **Cobertura:** acompanhar no Core (alvo ≥ 70% nas regras puras); **não** perseguir 100%.
- **Revisão de código**: checklist ([12 §3](12-EQUIPE-E-PROCESSO.md)).
- **Documentação XML** em API pública; **.Docs/** atualizados no mesmo PR.

## 6. Definition of Done

**Uma tarefa está pronta quando:**
- [ ] Funciona (demonstrado no editor/jogo) · [ ] Tem teste (ou captura, se visual) · [ ] Sem regressão nos testes existentes
- [ ] Doc atualizado · [ ] Sem avisos novos · [ ] Revisada por outra pessoa · [ ] Desempenho dentro do orçamento
- [ ] Desfazer funciona (se for edição no editor) · [ ] Nenhum `static` mutável novo sem justificativa

**Um marco está pronto quando** o *critério de pronto* em [13](13-ROADMAP-MESTRE.md) passa **numa máquina limpa**, o CI está verde, a demonstração foi feita à equipe e o *retro* foi registrado.

## 7. Gestão de bugs

| Severidade | Definição | Prazo |
|---|---|---|
| **S0 — Perda de dados/crash no editor** | Perde trabalho do usuário | Corrigir **antes de qualquer feature** |
| **S1 — Bloqueia um fluxo** | Não dá para concluir uma tarefa | Próximo ciclo |
| **S2 — Atrapalha** | Há contorno | Planejado |
| **S3 — Cosmético** | | Quando der |

Etiquetas: `bug`, `ux`, `perf`, `docs`, `s0..s3`, `modulo:render`… Todo S0/S1 ganha teste de regressão.

## 8. Ambiente de teste

- **CI:** Windows (principal) + Linux (a partir do M9).
- Máquinas físicas: 1 integrada, 1 intermediária, 1 forte; **teste em máquina limpa** (sem SDK) a cada release.
- **Dados de teste** versionados; **sementes** fixas em tudo aleatório dos testes.

## 9. Mapa por marco

| Marco | Entrega |
|---|---|
| M3 | `MundoDeTeste`, teste de vazamento de hot-reload |
| M4 | Benchmarks de física/tilemap |
| M5 | Golden images, teste de arquitetura, dados de versões antigas, smoke no CI |
| M6 | Fuzz de serialização |
| M9 | Profiler no editor, regressão de desempenho noturna, usabilidade |
