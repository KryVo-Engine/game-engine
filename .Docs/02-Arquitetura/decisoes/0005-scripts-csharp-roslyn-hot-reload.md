# 0005 — Scripts em C# com Roslyn + hot-reload

- **Estado:** Aceita (implementação no **M3**) · **Data:** 2026-10-26

## Contexto
Queremos scripts "simples" em C# e iteração instantânea. Hoje scripts são compilados junto com o jogo.

## Opções
1. **Roslyn + `AssemblyLoadContext` coletável** — compila e descarrega em tempo real **[F]**. Armadilhas: referências que impedem o descarregamento **[F]**.
2. **`dotnet watch`/Hot Reload do .NET** — só corpos de método **[C]**.
3. **Lua/JS embutido** — hot-reload trivial; segunda linguagem; perde tipos/ferramentas.
4. **Linguagem própria** — controle total; custo enorme ([06 §6](../../03-Sistemas/06-SCRIPTING-E-NO-CODE.md)).

## Decisão
**Roslyn + ALC coletável** no **editor**; **pré-compilar** scripts no release (sem Roslyn no jogo). Regras anti-vazamento ([06 §2.2](../../03-Sistemas/06-SCRIPTING-E-NO-CODE.md)) com **teste automático**. **Linguagem própria: não agora**; só mini-linguagem de **expressões** e **DSL de diálogo**.

## Consequências
+ Uma linguagem, debugger, IDE. − Complexidade de descarregamento; sandbox inexistente (scripts = código confiável; mods → [06 §9](../../03-Sistemas/06-SCRIPTING-E-NO-CODE.md)).

## Quando reavaliar
Se o descarregamento se mostrar instável em escala, ou ao iniciar **modding (N5)** (precisa de linguagem restrita).
