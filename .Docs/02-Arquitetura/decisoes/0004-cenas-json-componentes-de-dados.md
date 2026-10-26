# 0004 — Cenas em JSON, componentes de dados

- **Estado:** Aceita · **Data:** 2026-10-26

## Contexto
Precisamos serializar cenas, fazer undo/Play-Stop, ter diffs legíveis no Git e manter os dados independentes de linguagem ([14 §3](../14-CAMINHO-PARA-MOTOR-PROPRIO.md)).

## Decisão
- Cena = árvore de **Entidades** com **Componentes** que guardam **dados** (campos `[Campo]`), serializada em **JSON** legível (`kryvo-cena`, versionado).
- Comportamento vive em **sistemas** (render, física) e em **scripts**; componente ≠ lógica pesada.
- Campos novos têm padrão no código (cenas antigas abrem). Versão do formato + migrações testadas.
- **Alvo:** GUIDs, prefabs com sobrescritas, formato binário cozido para release ([04](../../03-Sistemas/04-MUNDO-CENAS-E-DADOS.md)).

## Consequências
+ Undo/Play-Stop triviais (snapshot), ferramentas simples, diffs bons. − Snapshot da cena inteira é pesado em cenas enormes (→ **undo por comando** no M5).

## Quando reavaliar
Se a serialização virar gargalo (cenas > 50 MB) ou se o ECS de massa exigir outro formato para chunks.
