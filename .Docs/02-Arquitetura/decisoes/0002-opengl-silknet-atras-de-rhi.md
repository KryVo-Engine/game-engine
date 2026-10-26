# 0002 — Gráficos: OpenGL via Silk.NET, atrás de uma RHI

- **Estado:** Aceita (RHI **planejada** para o M15) · **Data:** 2026-10-26

## Contexto
Precisamos de janela, entrada e GPU agora. Silk.NET oferece *bindings* para OpenGL, Vulkan, WebGPU, OpenAL etc. (MIT) mas **não** é uma camada de abstração **[F]**.

## Opções
1. **OpenGL 3.3 core hoje** — simples, ampla compatibilidade, suficiente para N1–N3. Antigo, difícil de multithread.
2. **Vulkan já** — moderno, rápido, mas muito mais código antes de ver um sprite.
3. **WebGPU** — portátil; ecossistema .NET menos maduro.
4. **Motor de terceiros (MonoGame/Stride/Godot)** — rejeitado: queremos controle total e aprendizado.

## Decisão
**OpenGL 3.3 core** via Silk.NET agora, mantendo **uma interface de renderização (RHI)** como alvo (M15) para **Vulkan** depois ([03 §12](../../03-Sistemas/03-RENDERIZACAO.md)). Shaders em GLSL, preparados para **SPIR-V**.

## Consequências
+ Rápido para começar; trocável depois. − Hoje o código OpenGL está acoplado ao `Render` (dívida registrada); sem multithread de render.

## Quando reavaliar
Quando o perfil mostrar CPU de render como gargalo, ou ao iniciar o **N3/N4** (Forward+/GPU-driven), ou se o OpenGL ficar sem suporte em alguma plataforma-alvo.
