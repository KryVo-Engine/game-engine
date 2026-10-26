# 0007 — Física 2D própria; 3D por adaptador (Jolt/Bepu a decidir)

- **Estado:** Proposta (2D no **M4**, 3D no **M10**) · **Data:** 2026-10-26

## Contexto
Top-down/isométrico em tilemap precisa de colisão previsível, deslizar em quinas e altura (z), não de corpos rígidos empilhados. Para 3D, bibliotecas maduras existem.

## Opções
- **2D:** (a) **própria** em grade/AABB com *sweep*; (b) **Box2D** via `Box2D.NET` (bindings de baixo nível, 3.1.0 **[F]**).
- **3D:** (c) **Jolt** via `JoltPhysicsSharp` 2.8.0 (.NET 8/9; depende de pacote nativo **[F]**); (d) **BepuPhysics v2** (C# puro, SIMD, Apache-2.0, sem 2D **[F]**).

## Decisão
- **2D: própria** (M4), atrás de `IMundoFisico2D`; adaptador **Box2D** opcional se um jogo precisar de física de corpos rígidos.
- **3D: decidir no início do M10** com **spike de 2 dias** (caixa caindo, personagem em rampa, raycast, 1.000 corpos). Preferência inicial: **Jolt**; **Bepu** se priorizarmos C# puro.

## Consequências
+ 2D previsível, sem dependência nativa; 3D com solução madura. − Manutenção da física 2D é nossa; 2 backends diferentes entre 2D e 3D.

## Quando reavaliar
Se um jogo 2D pedir empilhamento/juntas/rope → adotar Box2D. Se o spike mostrar problemas de empacotamento nativo no Jolt → Bepu.
