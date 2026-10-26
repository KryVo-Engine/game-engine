# 0006 — Cena orientada a objetos + caminhos de dados para massa; ECS só com benchmark

- **Estado:** Proposta (decisão final no **M12**) · **Data:** 2026-10-26

## Contexto
O modelo atual (Entidade com lista de componentes) é ótimo para milhares de objetos **autorados**. Mundos grandes têm centenas de milhares de instâncias (vegetação, partículas, multidões).

## Opções
1. **Migrar tudo para ECS de arquétipos** — melhor cache/escala; custo alto, editor/prefabs/undo mais difíceis.
2. **Manter só o modelo atual** — simples; não escala no N4.
3. **Híbrido** — manter para autorado; **instancing/partículas/structs** para massa; **ECS opcional** só em simulações grandes.

## Decisão
**Híbrido.** Escolher biblioteca ECS (Friflo.Engine.ECS, Arch, fennecs — todas C#; resultados de benchmark **variam** **[F]**) **apenas no M12**, com **benchmark na nossa carga**, e só se houver > 50.000 entidades ativas **e** perfil mostrando o custo.

## Consequências
+ Sem reescrita precoce; caminho claro para escala. − Dois modelos coexistindo exigem disciplina (regras em [02 §2](../02-ARQUITETURA-ALVO.md)).

## Quando reavaliar
Início do M12, ou se N2/N3 revelarem gargalo de entidades.
