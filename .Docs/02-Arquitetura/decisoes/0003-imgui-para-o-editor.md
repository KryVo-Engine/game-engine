# 0003 — Editor com Dear ImGui

- **Estado:** Aceita (docking pendente) · **Data:** 2026-10-26

## Contexto
O editor precisa de painéis, viewports 3D e inspetores gerados por reflexão. Foi considerado WPF/WinForms/Avalonia.

## Opções
1. **Dear ImGui (ImGui.NET + Silk.NET)** — mesmo laço do jogo, viewport e UI sem brigar, cada ferramenta nova custa pouco, multiplataforma; estilo exige tema próprio; **docking não funciona no ImGui.NET oficial**.
2. **WPF/WinForms** — Windows apenas; viewport OpenGL embutido é problemático.
3. **Avalonia** — multiplataforma e rico; integração de viewport mais complexa.

## Decisão
**ImGui** para o editor (UI do **jogo** será outro sistema — [09 §2](../../03-Sistemas/09-AUDIO-UI-INPUT.md)). Layout fixo com divisores hoje; **docking** no M5 via **Hexa.NET.ImGui** ou solução própria (decidir em ADR separado).

## Consequências
+ Iteração rápida de ferramentas. − Aparência exige trabalho (tema, ícones, fonte livre); acessibilidade limitada vs UI nativa.

## Quando reavaliar
Se telas "de aplicativo" (assistentes complexos, tabelas grandes) ficarem sofridas → considerar **Avalonia** só para essas telas.
