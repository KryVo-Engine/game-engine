# Registro de decisões (ADR)

Cada decisão importante vira um arquivo curto aqui. **Por quê?** Daqui a 1 ano ninguém lembra por que escolhemos X; o ADR guarda o contexto, as opções e **quando mudar de ideia**.

| Nº | Decisão | Estado |
|---|---|---|
| [0001](0001-csharp-dotnet.md) | Linguagem: C# / .NET | Aceita |
| [0002](0002-opengl-silknet-atras-de-rhi.md) | Gráficos: OpenGL via Silk.NET, atrás de uma RHI | Aceita (RHI planejada) |
| [0003](0003-imgui-para-o-editor.md) | Editor com Dear ImGui | Aceita (docking pendente) |
| [0004](0004-cenas-json-componentes-de-dados.md) | Cenas em JSON, componentes de dados | Aceita |
| [0005](0005-scripts-csharp-roslyn-hot-reload.md) | Scripts em C# com Roslyn + hot-reload | Aceita (a implementar no M3) |
| [0006](0006-ecs-hibrido.md) | Cena orientada a objetos + caminhos de dados para massa; ECS só com benchmark | Proposta |
| [0007](0007-fisica-propria-2d-e-adaptador-3d.md) | Física 2D própria; 3D por adaptador (Jolt/Bepu a decidir) | Proposta |
| [0008](0008-nome-e-marca-kryvo.md) | Nome e identidade: KryVo | Aceita |

## Modelo

```markdown
# NNNN — Título
- **Estado:** Proposta | Aceita | Substituída por NNNN | Rejeitada
- **Data:** AAAA-MM-DD
## Contexto
O problema e as restrições.
## Opções
1. A — prós/contras  2. B — prós/contras
## Decisão
O que escolhemos e por quê.
## Consequências
O que melhora, o que piora, o que fica para depois.
## Quando reavaliar
Sinais objetivos que nos fariam mudar (métrica, evento).
```
