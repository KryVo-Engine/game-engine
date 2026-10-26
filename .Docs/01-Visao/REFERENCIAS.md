# Catálogo de referências

Projetos estudados para **aprender ideias**. Regra: não copiamos código; registramos o que aprender e a licença.

| Projeto | Tech | Licença | Maturidade | O que aproveitar |
|---|---|---|---|---|
| [NexoEngine/game-engine](https://github.com/NexoEngine/game-engine) | C++ · OpenGL · CMake + vcpkg · scripts C# (.NET 9) | MIT | Em desenvolvimento, "não pronto para produção"; projeto de estudantes (EPITECH); 2.124 commits | Divisão `engine/` · `editor/` · `tests/` · `docs/` · `examples/`; **scripts C# num motor nativo** (mesma ideia da Fase 2); presets de build (debug/release/coverage); CI com testes e empacotamento (CPack: instalador NSIS no Windows); `.clang-format`/`.editorconfig` |
| [TheoBendixson/3D-Game-Engine-Template](https://github.com/TheoBendixson/3D-Game-Engine-Template) | C · Metal (Mac) + D3D11 (Win) | não declarada | Template pessoal, "bagunçado" segundo o autor | Separar **plataforma** de **código do jogo**; jogo como biblioteca recarregável |
| [morluto/rea](https://github.com/morluto/rea) | TypeScript/Node · MCP | MIT | Ferramenta de análise de binários | Só para inspecionar binários **próprios**; evitar contra software cuja licença proíbe engenharia reversa |
| Unity 6000.3.20f1 (instalado) | C++ núcleo + C# | proprietária | — | Mapa de módulos em [ESTUDO-UNITY.md](ESTUDO-UNITY.md) (observação externa, sem decompilar) |
| Engine de terceiros (print do usuário) | — | — | — | Padrão **propriedades tipadas + lista de ações** (`HIT_LINE`, `WAIT`, `SPAWN_FX`) → camada de ações por dados (Fase 4+) |

## Lições do Nexo para a KryVo

1. **Testes e CI desde cedo** — eles têm workflow "Build, test and Package". Nós já temos `npm test`; falta o workflow (Fase 7).
2. **Instalador** — gerar instalador além do `.exe` solto (Fase 5/7).
3. **Docs que mentem são piores que nenhuma** — a doc do Nexo ainda diz "RType" (resto de outro projeto). Nossos docs ficam em `.Docs/` e mudam junto com o código.
4. **Cuidado de escopo** — 96 issues abertas num projeto de 2.100 commits: engine geral é infinita. Mantemos o foco 2.5D.
5. Não é referência para **2.5D/isométrico** nem para **ImGui**: nada disso aparece na documentação deles.

## Candidatos a estudar depois (para 2.5D isométrico)

Ainda não lidos: engines/ferramentas de tilemap isométrico de código aberto (ex.: Tiled, LDtk) e engines 2D em C# (ex.: FNA/MonoGame, Stride). Sugerir links e eu os resumo aqui.
