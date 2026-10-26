# 08 — Assets e pipeline

Como arquivos de arte, som e dados viram coisas que o jogo carrega. Hoje ✅: pasta `Assets/` (Cenas, Sprites, Audio), PNG/JPG/BMP/TGA via StbImageSharp,
caminhos relativos a `Assets/`, importação por arrastar do Explorer, miniaturas. Faltam: GUID, importadores com opções, atlas, animação, empacotamento.

## 1. Modelo

```
Assets/Sprites/heroi.png          ← arquivo de trabalho (o artista edita este)
Assets/Sprites/heroi.png.meta     ← JSON: guid, importador, opções  (vai para o Git, ao lado do asset)
Library/                          ← cache gerado (texturas prontas, atlas)  — NÃO vai para o Git
Build/ → pacote .kpak             ← para o jogo exportado
```

- **GUID** estável por asset (no `.meta`). Cenas/prefabs referenciam **por GUID**; renomear/mover pelo editor atualiza o `.meta` junto → nada quebra.
  (Decisão com ADR: *sidecar `.meta`* — bom para Git — vs banco central.)
- **Mover fora do editor** (Explorer) separa asset e `.meta` → ferramenta de **reparo** ("encontrei .meta órfão — reconectar?").
- **Library** é descartável: apagar = reimportar tudo.

## 2. Tipos de asset e importadores

| Tipo | Origem | Resultado | Opções do importador | Marco |
|---|---|---|---|---|
| **Textura/Sprite** | png, jpg, tga, bmp ✅ | Textura GPU (+ mipmaps opcional) | Filtro (Nearest/Linear), *wrap*, **PPU**, pivô, sRGB/linear, compressão (BC/ASTC no release), *premultiply alpha* | M2 |
| **Sprite sheet** | png em grade, **Aseprite** (`.ase/.aseprite` ou JSON exportado) | Sprites + **clipes** de animação | Tamanho da célula, nomes, *tags* → clipes | M2 |
| **Atlas** | vários sprites | Atlas + retângulos | Padding/**extrusão** (evita "sangrar" nas bordas), tamanho máx., rotação | M2 |
| **Tileset** | imagem + tamanho do tile | Asset `Tileset` (colisão/altura/animação por tile) | Margem/espaçamento, auto-tile | M2 |
| **Mapa externo** | **LDtk**/**Tiled** (JSON) | Cena/Tilemap | Mapeamento de camadas/entidades | M5 |
| **Modelo 3D** | **glTF 2.0** (`.gltf/.glb`) via **SharpGLTF** **[F]**; FBX/OBJ via **Assimp.NET** **[F]** | Malhas, materiais, esqueleto, clipes | Escala, eixos, normais/tangentes, LODs, comprimir | M10 |
| **Material** | `.material.json` | Material PBR/2D | Shader + parâmetros/texturas | M10 |
| **Áudio** | wav, ogg (mp3 se licença ok) | Clip PCM/streaming | Streaming vs memória, loop, normalizar, 3D | M6 |
| **Fonte** | ttf/otf | Atlas **MSDF** (HD) ou bitmap (pixel) | Tamanho, caracteres, *hinting* | M6 |
| **Shader** | glsl/hlsl | Programa (SPIR-V no futuro) | *keywords*, variantes | M5 |
| **Dados** | json/csv | Asset de dados tipado | Esquema | M8 |
| **Cena/Prefab/Ação/Diálogo** | formatos KryVo | — | — | M5–M8 |

Cada importador implementa `IAssetImporter` (interface pública; o jogo pode adicionar importadores — [02 §9](../02-Arquitetura/02-ARQUITETURA-ALVO.md)).

## 3. Atlas e batching

- **Atlas por grupo** (ex.: um por mapa/personagem) para reduzir trocas de textura; o importador empacota (algoritmo de *rectangle packing*, ex.: MaxRects **[C]**).
- **Extrusão de borda** 1–2 px por sprite → sem "linhas" por filtragem/subpixel.
- Sprites referenciam **(atlas, retângulo)**; trocar a textura de um sprite = trocar a referência (o inspetor mostra miniatura).
- **Meta:** ≥ 90% dos sprites do jogo de referência em ≤ 10 atlas.

## 4. Animação de sprite (M2)

```
ClipeSprite (asset): nome, FPS ou duração por quadro, loop (sim/não/pingpong), quadros[] {sprite, duração, pivô, eventos[]}
Evento: { quadro, nome: "AtivarHitbox", parametros }   ← dispara no quadro (acende hitbox, toca passo, cria poeira)
AnimadorSprite (componente): clipe atual, velocidade, espelhar, MáquinaDeEstados (M5)
```
- **Máquina de estados** de animação: nós (clipes), transições com condições (`velocidade>0.1`, `atacando`), **mistura** não existe em sprite (corte seco ou *cross-fade* de alfa opcional).
- **Esqueleto 2D** 💡 (Spine/DragonBones/cutout) — só se um jogo pedir.
- **Aseprite:** importar *tags* como clipes e camadas/*slices* como retângulos — fluxo típico de pixel art **[C]**.

## 5. Cozimento (cook) e empacotamento (M7)

```
Assets → (importar) → Library → (cozinhar p/ plataforma) → Build/MeuJogo.kpak
```
- **.kpak**: arquivo único, **índice por GUID**, blocos comprimidos (LZ4 ou Zstd **[C]**), alinhados para leitura rápida; versão do formato; *hash* por bloco.
- **Somente o necessário**: varrer a partir das **cenas incluídas** (dependências transitivas por GUID); sem assets não usados.
- **Cozinhar por plataforma**: formato de textura (BC7 em desktop), áudio (Vorbis), etc.
- **Modo desenvolvimento:** o `Player` lê direto de `Assets/` + `Library/` (sem empacotar) para iterar rápido.

## 6. Carregamento em tempo de execução

```csharp
var tex  = Assets.Carregar<Textura>(guid);                 // síncrono (pequeno)
var cena = await Assets.CarregarAsync<Cena>(guid, progresso); // assíncrono (grande)
Assets.Liberar(tex);                                       // contagem de referências
```
- **Cache** com contagem de referência; descarregar quando 0 (com *grace period*).
- **Assíncrono** em thread de IO → fila → thread principal faz o *upload* para a GPU (limite de MB/quadro para não engasgar).
- **Hot-reload de asset** no editor: reimporta → atualiza instâncias vivas (textura, som, material, shader) sem reiniciar.

## 7. Cor, gama e convenções

| Dado | Espaço | Observação |
|---|---|---|
| Cor/albedo/sprite | **sRGB** | Convertido para linear no shader (✅ `pow 2.2`) |
| Normais, ORM, máscaras, LUT, dados | **Linear** | Marcar no importador (erro comum: normal map em sRGB) |
| Unidades 3D | **1 unidade = 1 metro**, eixo **Y para cima**, **−Z** para frente | Importador converte de DCCs |
| Pixel art | Tamanho do tile potência de 2 (16/32/64); paleta consistente; **sem rotação fracionada** | |
| Áudio | **44,1 kHz**, OGG para música/SFX longos, WAV para SFX curtos; **−1 dBFS** de pico | |
| Nomes | `snake_case` sem acento/espaço (`spr_heroi_idle_01.png`); pastas por tipo/área | Evita problemas entre sistemas |

## 8. Validação e ferramentas

Painel **"Saúde do projeto"** (M5): assets **não usados**, **referências quebradas**, texturas gigantes, nomes duplicados/fora do padrão, atlas desperdiçando espaço, sprites sem PPU, áudio sem normalizar, cenas sem câmera.
Corrigir automaticamente o que for seguro; **"onde é usado?"** para cada asset.

## 9. Git e binários

- `.gitattributes` com **Git LFS** para `*.png *.psd *.ase *.wav *.ogg *.fbx *.glb *.ttf` (repositório fica rápido) **[C]**.
- `.meta` e cenas/prefabs em **texto** (diff legível). `Library/` e `Build/` no `.gitignore`.
- Arquivos-fonte de arte (PSD/Aseprite/Blender) ficam em `ArtSource/` **fora** de `Assets/` (não entram no build).

## 10. Mapa por marco

| Marco | Entrega |
|---|---|
| M2 | Importador de sprite/sheet/atlas/tileset (opções), animação de sprite, PPU |
| M5 | **GUID + `.meta`**, Library, reimportação, hot-reload de assets, "usado por", saúde do projeto, importadores LDtk/Tiled |
| M6 | Áudio e fontes (importadores) |
| M7 | Cook + `.kpak` + carregamento assíncrono |
| M10 | glTF (SharpGLTF), materiais, esqueleto, texturas comprimidas |
