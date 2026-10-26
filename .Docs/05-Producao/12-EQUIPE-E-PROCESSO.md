# 12 — Equipe e processo

Como a equipe da **NakedLab Games** trabalha junta na KryVo sem se atropelar. Hoje: repositório local com **1 commit** enviado para
`github.com/KryVo-Engine/game-engine`. Tamanho da equipe: **a definir** (os planos funcionam com 1 a 5 pessoas).

## 1. Papéis (uma pessoa pode ter vários)

| Papel | Responsabilidade |
|---|---|
| **Líder técnico / engine** | Arquitetura, revisão do núcleo, ADRs, qualidade |
| **Programador de gameplay** | Scripts, sistemas do jogo (combate, IA, quests) |
| **Programador de ferramentas** | Editor, importadores, UX |
| **Artista 2D / pixel art** | Sprites, tilesets, animações (Aseprite), UI |
| **Artista 3D / técnico** | Modelos, materiais, VFX, iluminação |
| **Designer (níveis/sistemas)** | Mapas, balanceamento, diálogos, ritmo |
| **Produtor / QA** | Marcos, prioridades, playtests, bugs, loja |
| **Som/Música** | SFX, trilha (freelancer possível) |

**Regra:** o **designer e o artista são os primeiros usuários** do editor — o que eles não conseguem fazer sozinho é bug de ferramenta ([07 §8](../04-Editor/07-EDITOR-UX-E-TIPOS-DE-PROJETO.md)).

## 2. Repositório e Git

| Tema | Decisão |
|---|---|
| **Onde** | `github.com/KryVo-Engine/game-engine` (engine + exemplos + docs) — **monorepo por enquanto** |
| **Jogos** | Em `games/` no início. Quando houver >1 jogo ou equipe separada: **repositório próprio por jogo** consumindo a engine por **NuGet/artefatos** ou *submodule* (ADR) |
| **Branches** | `main` **sempre verde** (protegida) · `feat/…`, `fix/…`, `docs/…` · PR obrigatório com **1 revisão** · *squash merge* |
| **Commits** | **Convencionais:** `feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `perf:`, `chore:` (+ escopo: `feat(render): bloom em mip-chain`) → gera CHANGELOG |
| **Tags** | SemVer `v0.3.0` (engine) |
| **Binários** | **Git LFS** para arte/áudio/modelos ([08 §9](../03-Sistemas/08-ASSETS-E-PIPELINE.md)) |
| **Ignorar** | `artifacts/ dist/ Library/ Build/ .vs/ imgui.ini` ✅ (já no `.gitignore`) |
| **Conflitos** | Cenas/prefabs em JSON **ordenado** e granular reduzem conflitos; *lock* de arquivo (LFS locks) para binários 💡 |

## 3. Revisão de código (checklist)

- [ ] Resolve o problema descrito e **só ele** (sem mudanças de escopo escondidas)
- [ ] Respeita as **dependências** ([02 §1](../02-Arquitetura/02-ARQUITETURA-ALVO.md)) e as **regras KISS** ([ARQUITETURA](../02-Arquitetura/ARQUITETURA.md))
- [ ] **Testes** (ou captura) e **Definition of Done** ([11 §6](11-QUALIDADE-TESTES-DESEMPENHO.md))
- [ ] Nomes claros em PT-BR; sem `Utils/Helpers/Manager`; funções curtas
- [ ] **Sem alocação** em laço quente (se aplicável); sem `static` mutável novo
- [ ] **Docs** atualizados; **ADR** se a decisão for grande
- [ ] **Desfazer** funciona (se for edição de editor); mensagens de erro acionáveis
- [ ] Sem segredos, caminhos pessoais ou dados privados

## 4. Documentação como código

- Tudo em `.Docs/` (Markdown, em subpastas por assunto). **Mudou o comportamento → muda o doc no mesmo PR.**
- **ADR** (`.Docs/02-Arquitetura/decisoes/NNNN-titulo.md`) para decisões: contexto, opções, decisão, consequências, **quando reavaliar**.
- **CHANGELOG.md** (por versão), **.Docs/05-Producao/migracoes/** para mudanças incompatíveis.
- **README de cada módulo** (1 página: o que é, como usar, o que NÃO faz).
- Marcar em cada documento o **estado** (✅🔄⏳💡) e a **confiança** das fontes ([README](../README.md)).

## 4b. Planejamento e acompanhamento

- **Marcos M#** ([13](13-ROADMAP-MESTRE.md)) como *milestones* do GitHub; cada tarefa = *issue* com **critério de pronto**.
- **Quadro** (GitHub Projects): `Backlog → Pronto p/ fazer → Fazendo → Revisão → Feito`. Máx. **2 itens "Fazendo" por pessoa**.
- **Estimativa:** P/M/G (≈ 1 / 3 / 8 dias) + **30% de folga** por marco. Reestimar a cada marco com dados reais (velocidade).
- **Ritmo:** semanas curtas; **demo interna** ao fim de cada marco (mostrar funcionando, não slides); **retrospectiva** de 30 min (o que manter/parar/começar).
- **Portões de decisão** ([13 §3](13-ROADMAP-MESTRE.md)): ao fim de cada nível, decidir continuar/ajustar/parar o motor.

## 5. Onboarding de uma pessoa nova (meta: produtiva em 1 dia)

1. Ler [README](../../README.md) e [.Docs/README](../README.md) (15 min). 2. `npm run setup` (instala .NET/Node se faltar, restaura, compila, roda testes). 3. Abrir o editor, criar projeto 2.5D (assistente), dar Play.
4. Fazer a **tarefa de boas-vindas** (*good first issue*): corrigir um texto/ícone no editor com PR. 5. Conhecer a equipe e o quadro.

## 6. Segurança e privacidade do projeto

- **Nunca** commitar: chaves da Steam, certificados, senhas, tokens, caminhos pessoais (varredura automática no CI; já varremos antes do 1º push ✅).
- Segredos só em **GitHub Secrets**; certificado de assinatura em cofre (ex.: gerenciador de senhas da empresa).
- **Dependências:** adicionar biblioteca nova exige **verificar licença** e registrar no `THIRD-PARTY-NOTICES`; ativar *Dependabot* **[C]**.
- **Backups:** o GitHub não é backup de arte pesada — espelho/backup periódico dos binários (LFS + disco externo/nuvem).

## 7. Colaboração com IA (regras do estúdio)

- A IA **propõe e explica**; **só altera arquivos, roda comandos, commita ou publica quando um humano pede ou autoriza** naquela conversa.
- Mudanças feitas com IA passam pelo **mesmo PR e revisão humana**; commits com a co-autoria registrada.
- Não colar segredos nem dados de terceiros em ferramentas de IA.
- Código gerado por IA vale como código nosso: **testes, licenças e entendimento** obrigatórios.

## 8. Riscos do projeto (revisar todo mês)

| Risco | Prob. | Impacto | Mitigação |
|---|:-:|:-:|---|
| **Escopo explode** (motor sem jogo) | Alta | Alto | Regra de ouro; marcos jogáveis; portões de decisão; backlog "💡" separado |
| **Dependência de 1 pessoa** (*bus factor*) | Alta | Alto | Docs, ADRs, revisões cruzadas, onboarding, pair programming |
| **Dívida técnica** (atalhos acumulam) | Média | Médio | "Dívidas conhecidas" nos docs; 20% do tempo de cada marco para limpeza |
| **Hot-reload instável/vazando** | Média | Médio | Testes de vazamento; fallback "reiniciar"; Roslyn só no editor |
| **Desempenho do C#/GC** | Média | Médio | Orçamentos, pools, medir cedo, N3 com atenção |
| **Mudança de biblioteca** (abandono) | Média | Médio | Interfaces (RHI, física, áudio); evitar acoplamento |
| **Perda de dados do usuário** | Baixa | **Muito alto** | Autosave, recuperação, testes de salvar/carregar, backups |
| **Desmotivação/cansaço** | Média | Alto | Demos frequentes, entregas visíveis, escopo realista, descanso |
| **Questões legais** (marca, licenças) | Baixa | Alto | Auditoria de licenças; INPI; contratos |
| **Mercado** (jogo não vende) | Alta | Alto | Jogo pequeno e polido; wishlists cedo; demo; custo baixo |

## 9. Mapa por marco

| Marco | Entrega de processo |
|---|---|
| M0 | Repositório publicado ✅, `main` protegida, modelo de PR/issue, `CODEOWNERS`, `npm run setup` |
| M1 | Convenção de commits + CHANGELOG automático, quadro de projeto, ADRs 0001–0006 |
| M5 | CI completo (build, testes, imagem, arquitetura) |
| M7 | Release automatizado, `THIRD-PARTY-NOTICES` |
| contínuo | Retro a cada marco, revisão mensal de riscos |
