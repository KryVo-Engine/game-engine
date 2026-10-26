# Fontes e verificação

Pesquisa feita em **2026-10-26** com busca na web. **Fontes de fã, blogs e sites de venda são de baixa autoridade**; onde havia divergência, ela está marcada nos documentos.
Convenção: **[F]** confirmado numa fonte abaixo · **[C]** conhecimento geral, **não** verificado nesta pesquisa · **[?]** precisa verificar antes de decidir.

## Alabaster Dawn e CrossCode
- [Alabaster Dawn: An "Evolution" Inheriting the DNA of CrossCode — Inven Global](https://labs.invenglobal.com/articles/21925/alabaster-dawn-an-evolution-inheriting-the-dna-of-crosscode) — gênero, tecnologia (HTML5/WebGL citados)
- [CrossCode developer announces Alabaster Dawn — Gematsu](https://www.gematsu.com/2024/08/crosscode-developer-radical-fish-games-announces-action-rpg-alabaster-dawn-for-consoles-pc) — anúncio, plataformas
- [Radical Fish Games announces 2.5D pixel-art action RPG Alabaster Dawn — RPG Site](https://www.rpgsite.net/news/16135-radical-fish-games-announces-25d-pixel-art-action-rpg-alabaster-dawn-set-to-release-for-steam-early-access-in-2025) — 2.5D, pixel art, Early Access
- [Steam: discussão com o desenvolvedor de CrossCode sobre o motor](https://steamcommunity.com/app/368340/discussions/0/1291817208507901095) — HTML5/JavaScript, impact.js modificado, Canvas2D (sem WebGL)
- [CrossCode developer reflects on six years — Siliconera](https://www.siliconera.com/crosscode-developer-reflects-rpgs-six-years-evolution/)
- ⚠️ Data de Early Access (2026-05-07, wiki de fãs) e detalhes do motor do Alabaster Dawn (TypeScript/WebGL) vêm de fontes de segunda mão → **[?]**

## Far Cry (CryEngine / Dunia) e Skyrim (Creation Engine)
- [CryEngine — Wikipedia](https://en.wikipedia.org/wiki/CryEngine) · [GDC 2003: Far Cry engine details — GameSpot](https://www.gamespot.com/articles/gdc-2003-far-cry-engine-details-movie/1100-2912307/) · [Far Cry developer Q&A (2004) — WorthPlaying](https://www.worthplaying.com/article/2004/2/20/interviews/15379-far-cry-developer-qa/) — PolyBump, terreno, LOD, oclusão
- [Dunia Engine — Giant Bomb](https://giantbomb.com/wiki/Concepts/Dunia_Engine) · [PCGH Technical Q&A: Far Cry 2](https://extreme.pcgameshardware.de/threads/pcgh-technical-q-a-far-cry-2-dominic-guay.8308/) · [Far Cry 3 performance — TechSpot](https://www.techspot.com/review/615-far-cry-3-performance/) · [Far Cry 3: digital survivors — fxguide](https://www.fxguide.com/?p=38283)
- [Creation Engine — Wikipedia](https://en.wikipedia.org/wiki/Creation_Engine) · [The Technology Behind Skyrim — Game Informer](https://gameinformer.com/games/the_elder_scrolls_v_skyrim/b/pc/archive/2011/01/17/the-technology-behind-the-elder-scrolls-v-skyrim.aspx) · [The technology of Skyrim — Nexus Mods](https://www.nexusmods.com/news/3415)
- ⚠️ Streaming do Dunia, **Papyrus** e detalhes de **células** do Skyrim **não** foram confirmados em fonte primária → **[?]** (próximo passo: documentação do Creation Kit/UESP)

## Mundo aberto, ordenação isométrica
- [World Partition — Unreal Engine docs](https://dev.epicgames.com/documentation/unreal-engine/world-partition-in-unreal-engine) · [World Partition — HLOD](https://dev.epicgames.com/documentation/unreal-engine/world-partition---hierarchical-level-of-detail-in-unreal-engine)
- [Open world browser, parte 4: streaming antes do requinte — Cinevva (blog)](https://app.cinevva.com/blog/2026-02-25-open-world-browser-part-04-streaming-before-fancy) — números (64 m, 5×5) usar só como ilustração
- [Isometric 2D environments with Tilemap — Unity](https://unity.com/blog/engine-platform/isometric-2d-environments-with-tilemap) · [Isometric render modes — Unity manual](https://docs.unity3d.com/2023.1/Documentation/Manual/Tilemap-Isometric-RenderModes.html)

## Bibliotecas .NET
- Física: [BepuPhysics2](https://github.com/bepu/bepuphysics2) (C# puro, 3D, Apache-2.0 **[F]** via listagens; repositório oficial **[C]**) · [JoltPhysicsSharp 2.8.0 (NuGet)](https://www.nuget.org/packages/JoltPhysicsSharp/2.8.0) · [Box2D.NET.Bindings (NuGet)](https://www.nuget.org/packages/Box2D.NET.Bindings.Release/)
- ECS: [Friflo.Engine.ECS](https://www-1.nuget.org/packages/Friflo.Engine.ECS) · [Arch](https://nuget.org/packages/Arch/1.2.7) · [fennecs](https://github.com/outfox/fennecs) — benchmarks **variam**; medir com nossa carga
- Scripts em tempo real: [Unloadability — Microsoft Learn](https://learn.microsoft.com/en-us/dotNET/standard/assembly/unloadability) · [Collectible assemblies — Strathweb](https://strathweb.com/2019/01/collectible-assemblies-in-net-core-3-0/) · [Hot reload — Unity](https://docs.unity3d.com/Packages/com.unity.pipeline@0.6/manual/hot-reload.html)
- Gráficos: [Silk.NET (NuGet)](https://www.nuget.org/packages/Silk.NET/2.18.0) — *bindings* de OpenGL/Vulkan/WebGPU/OpenAL…, **não** é abstração
- 3D: [SharpGLTF.Toolkit](https://www-0.nuget.org/packages/SharpGLTF.Toolkit/1.0.0-alpha0014) · [SharpGLTF.Runtime](https://packages.nuget.org/packages/SharpGLTF.Runtime/) — "preview"; **[?]** suporte a esqueleto/animação a confirmar
- Áudio: [SoLoudSharp (NuGet)](https://www.nuget.org/packages/SoLoudSharp) · [SoLoud (autor)](https://solhsa.com/soloud/soloud_20200207.html)
- Mapas: [LDtk](https://deepnight.itch.io/ldtk) · [LDtk: exportar Tiled/TMX](https://ldtk.io/docs/game-dev/exporting-tiled-tmx/) — suporte isométrico **[?]**

## Publicação
- [Steam Direct — Steamworks (oficial)](https://partner.steamgames.com/steamdirect) — taxa US$ 100/produto, recuperável com US$ 1.000 de receita bruta ajustada; prazos divergem de guias de terceiros → **conferir antes de datar o lançamento**

## Conhecimento geral **[C]** (não verificado nesta pesquisa)
Livros e sites de estudo (Gregory *Game Engine Architecture*; Nystrom *Game Programming Patterns* — gameprogrammingpatterns.com; *Real-Time Rendering*; pbr-book.org; learnopengl.com; vulkan-tutorial.com; *Data-Oriented Design*);
técnicas (CSM, Forward+, GGX, SSAO, CDLOD, MaxRects, MSDF, LZ4/Zstd, RenderDoc, BenchmarkDotNet, Yarn/Ink, Lua); desenvolvimento de Skyrim/Far Cry (equipes/prazos) e a origem do Far Cry numa demo técnica da Crytek.

## Pesquisas pendentes (fazer **antes** do marco indicado)
| Antes de | Verificar |
|---|---|
| M5 | Tiled e LDtk suportam **mapas isométricos** (formato/exportação)? Docking no ImGui: Hexa.NET.ImGui |
| M6 | *Bindings* de miniaudio para .NET; licença/termos FMOD para indie |
| M10 | SharpGLTF: skinning/animação; JoltPhysicsSharp: maturidade; Bepu: ergonomia |
| M12 | Streaming do Dunia (palestras GDC 2008), células do Skyrim (Creation Kit/UESP), técnicas CDLOD/clipmap |
| Lançamento | Prazos/obrigações da Steam; classificação indicativa no Brasil; registro de marca no INPI |
