# 10 — Build, exportação e publicação

Como um projeto da KryVo vira **um jogo que outra pessoa baixa e joga**. Hoje ✅: `npm run publish` gera `dist/KryVo.exe` (**o editor**, autônomo, ~74 MB, single-file).
Falta separar o **jogo** (Player), empacotar assets, instalar, publicar. Marco principal: **M7**; publicação real: **M9**.

## 1. Os artefatos

| Artefato | O que é | Quem usa |
|---|---|---|
| `KryVo.exe` (editor) | Ferramenta de autoria | Equipe |
| **`KryVo.Player`** | Runtime mínimo: janela, laço, render, física, áudio, scripts **pré-compilados**; **sem** ImGui/editor | Jogador |
| **`MeuJogo.exe`** | Player renomeado + ícone + versão + dados do jogo | Jogador |
| **`MeuJogo.kpak`** | Assets cozidos ([08 §5](../03-Sistemas/08-ASSETS-E-PIPELINE.md)) | Jogador |
| `MeuJogo.Scripts.dll` | Scripts do jogo compilados | Jogador |
| `config` (manifesto) | Resolução, idioma, créditos | Jogador |

## 2. Comando de build

```
npm run build:game -- --projeto games/MeuJogo --perfil Windows --config Release
# equivale a:  kryvo build games/MeuJogo --perfil Windows --release
```
Passos (cada um falha com mensagem clara):
1. **Validar** projeto (saúde: referências, cenas incluídas, manifesto).
2. **Importar/cozinhar** assets → `.kpak`.
3. **Compilar scripts** (`dotnet build/publish`) em Release.
4. **Montar** pasta `Build/<perfil>/` com Player + dll + kpak + nativos (`glfw`, áudio) + licenças.
5. **Marcar** versão/ícone/metadata do `.exe` (recursos do Windows).
6. **Assinar** (certificado de *code signing*, quando houver — evita aviso do SmartScreen).
7. **Compactar** (`.zip`) e/ou gerar **instalador**.
8. **Teste de fumaça:** abrir o jogo por 30 s, capturar tela, checar *crash-free*.

## 3. Perfis e plataformas

| Perfil | Uso | Características |
|---|---|---|
| **Debug** | Dia a dia no editor | Sem otimização, símbolos, overlay de debug |
| **Desenvolvimento** | Playtest interno | Otimizado, log detalhado, console, *cheats* |
| **Release** | Publicação | Otimizado, sem debug, **log mínimo**, crash report opt-in |

Plataformas: **win-x64** (✅ hoje) → **linux-x64** (M9+; Silk.NET/OpenGL ajudam) → macOS 💡 → consoles (longo prazo, [02 §13](../02-Arquitetura/02-ARQUITETURA-ALVO.md)).

**Single-file self-contained** (✅) é simples e confiável. **Trimming/AOT** reduz tamanho/arranque mas **quebra reflexão** → só depois de **source generators** (M7) e testes.

## 4. Distribuição

| Canal | Quando | Como |
|---|---|---|
| **ZIP portátil** | Playtests internos | Arquivo único, descompactar e jogar |
| **itch.io** | Demos, *game jams*, protótipos | `butler push` (CLI do itch.io) **[C]**; páginas gratuitas, pague-quanto-quiser |
| **Steam** | Lançamento principal | SteamPipe (ver §5) |
| **Instalador próprio** (Inno Setup/WiX) | Fora da Steam, se necessário | Atalhos, desinstalador, VC++ redist se preciso |

## 5. Publicar na Steam (pesquisa)

Fatos confirmados na fonte oficial/guias **[F]**:
- **Taxa Steam Direct:** **US$ 100 por produto**, não paga com saldo da carteira Steam; **não reembolsável**, mas **recuperável** quando o produto atingir **US$ 1.000 de receita bruta ajustada**.
- **Prazos:** a página oficial cita **15–30 dias** para validação de impostos/identidade e **1–5 dias** para revisão de página/build; guias de terceiros citam números diferentes (2–7 dias úteis + 21 dias de espera após pagar) → **conflito: planejar com a pior hipótese e conferir na Steamworks antes de marcar data**.
- **Envio de builds:** **SteamPipe** via **Steamworks SDK** ou **SteamCMD** (depots, build IDs, *branches*).
- **Steamworks.NET:** *wrapper* C# do SDK (conquistas, placares, nuvem etc.) **[F, guia de terceiros]**.

Checklist de loja (preparar **meses** antes):

- [ ] Conta Steamworks, **dados fiscais e bancários** (empresa NakedLab Games), assinatura de acordos
- [ ] Taxa paga; App ID criado
- [ ] **Página da loja** em *Coming Soon* (para acumular *wishlists* — **o fator nº 1 de sucesso** **[C]**)
- [ ] Arte da cápsula (vários tamanhos), **trailer** (≤ 60 s, gameplay nos primeiros 5 s), **5+ capturas**, descrição, tags, idiomas, requisitos mínimos
- [ ] **Classificação indicativa** (questionário IARC/Steam **[C]**; no Brasil, confirmar obrigações de **ClassInd** **[?]**)
- [ ] Build de **release** no SteamPipe, **teste em máquina limpa** (sem .NET, sem VS)
- [ ] **Conquistas**, **nuvem de saves**, overlay (Steamworks.NET)
- [ ] **Demo** (opcional) e participação em eventos de demos **[C]**
- [ ] Política de **privacidade** (se coletar telemetria), **EULA** (se necessário)
- [ ] Data de lançamento ≥ 2 semanas após a revisão final

## 6. CI/CD (GitHub Actions) (M5/M7)

```
a cada push/PR:   restore → build → testes (13+) → testes de imagem → analisadores → upload do relatório
a cada tag vX.Y.Z: build Release → publish editor + Player → zip → GitHub Release (+ notas) → (opcional) itch.io/Steam
noturno:          build completo + benchmarks + teste de vazamento de hot-reload
```
Regras: `main` **sempre verde**; tags **SemVer** (`0.3.0`); `CHANGELOG.md` gerado de commits convencionais ([12](12-EQUIPE-E-PROCESSO.md)); **segredos** (Steam, certificado) só em *secrets* do CI.

## 7. Versionamento

- **Engine:** SemVer (`0.x` = API instável). **Jogo:** versão própria no manifesto. **Compatibilidade:** o manifesto guarda a versão da engine; abrir projeto em engine mais nova **migra** com aviso e **backup**; mais antiga **recusa** com explicação.
- **Notas de migração** em `.Docs/05-Producao/migracoes/` a cada mudança incompatível.

## 8. Crash e telemetria (M9)

- **Crash report**: capturar exceção/*minidump*, log e info do sistema; tela "o jogo fechou — enviar relatório?" (**opt-in**). Destino: *endpoint* próprio simples ou serviço (ex.: Sentry **[C]**).
- **Telemetria** (opcional, **opt-in**, anônima): versão, GPU, resolução, tempo de jogo, quedas. **LGPD/GDPR**: aviso claro, direito de recusar, sem dados pessoais.
- Para o **editor**: relatório de crash com a cena aberta (se o usuário permitir) → ajuda a corrigir.

## 9. Licenças de terceiros

| Componente | Licença | Obrigação |
|---|---|---|
| Silk.NET | MIT **[F]** | Manter aviso de copyright |
| Dear ImGui / ImGui.NET | MIT **[C]** | Aviso (só no editor) |
| StbImageSharp / StbImageWriteSharp | Domínio público/MIT **[C]** | Aviso |
| SoLoud (se usado) | **zlib** **[F]** | Aviso (zlib permissiva) |
| BepuPhysics v2 (se usado) | **Apache 2.0** **[F]** | Aviso + NOTICE |
| Jolt, Box2D (se usados) | MIT **[C]** | Aviso |
| Fonte do editor: **Segoe UI** | **Proprietária da Microsoft** | **Não redistribuir** → no Player/instalador usar fonte livre (**Inter/OFL**) |
| .NET runtime | MIT **[C]** | Aviso (incluído no *self-contained*) |

Gerar **`THIRD-PARTY-NOTICES.txt`** automaticamente no build; **auditar** antes de cada release. Assets de terceiros (arte/som/fonte) **só com licença comercial** registrada em `.Docs/06-Referencia/licencas-assets.md`.

## 10. Questões legais e de negócio (consultar contador/advogado)

- **Empresa** (NakedLab Games, CNPJ) para recebimento e impostos (recebimento internacional via Steam: formulários W-8BEN etc. **[C]**).
- **Marcas:** registrar **KryVo** e o nome do jogo no **INPI** (classes 9 e 42) e conferir nas bases internacionais antes do lançamento ([nome já checado superficialmente: nenhuma colisão exata na busca web; **não** substitui busca de marca]).
- **Direitos autorais** de código, arte e música; **contratos** com freelancers (cessão de direitos).
- **Privacidade** (LGPD) se houver dados de usuários.

## 11. Checklist de lançamento (resumo)

1. Congelar escopo (4 semanas antes) · 2. Playtest externo (≥ 20 pessoas) · 3. Zerar crashes conhecidos · 4. Build em 3 máquinas limpas ·
5. Página da loja completa · 6. Notas de versão · 7. Plano de pós-lançamento (patch 1 em 1–2 semanas) · 8. Canal de suporte (Discord/e-mail) · 9. Backup de tudo (código, assets, chaves).

## 12. Mapa por marco

| Marco | Entrega |
|---|---|
| M7 | `KryVo.Player`, `kryvo build`, `.kpak`, perfis, ícone/versão, ZIP, `THIRD-PARTY-NOTICES`, CI de build |
| M9 | Instalador/itch.io, crash report, assinatura, demo pública |
| Lançamento do 1º jogo | Steam (checklist §5), SemVer 1.0 do jogo |
