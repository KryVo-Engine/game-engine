# 0001 — Linguagem: C# / .NET

- **Estado:** Aceita · **Data:** 2026-10-26

## Contexto
Precisamos de editor, runtime e scripts. O estúdio quer scripts "simples" em C#, iteração rápida e **terminar jogos**. .NET 10 já está instalado; não há CMake/vcpkg configurados.

## Opções
1. **C# / .NET** — compila em segundos, depuração fácil, mesma linguagem para engine e scripts, hot-reload viável (Roslyn), ótimas ferramentas (VS/Rider), bibliotecas (Silk.NET, ImGui.NET). Coletor de lixo exige cuidado em laços quentes.
2. **C++** — desempenho máximo, padrão da indústria; builds lentos, segurança de memória, scripts precisariam de outra linguagem.
3. **Rust** — seguro e rápido; curva de aprendizado; scripts em outra linguagem.
4. **JavaScript/TypeScript (web)** — foi o protótipo; Alabaster Dawn/CrossCode usam tecnologia web **[F]**; mas console/desempenho exigem trabalho extra.

## Decisão
**C#** para engine, editor e scripts. Núcleo e dados desenhados para **não nos trancar** ([14](../14-CAMINHO-PARA-MOTOR-PROPRIO.md)): interfaces, dados independentes de linguagem, sem reflexão no release.

## Consequências
+ Produtividade alta e uma só linguagem. − Controle fino de memória limitado (mitigar: `Span`, pools, structs). − Console exige AOT/restrições (longo prazo).

## Quando reavaliar
Portão **G3**: gargalo comprovado de desempenho/arquitetura que **não** se resolve em C#, ou exigência de console/AAA.
