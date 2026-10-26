# 04 — Mundo, cenas e dados

Como o conteúdo dos jogos é **representado, editado, salvo e carregado**. Estado atual ✅ e marcos em [13](../05-Producao/13-ROADMAP-MESTRE.md).

## 1. Conceitos

```
Projeto (projeto.kryvo.json)
 ├─ Assets  (imagens, sons, modelos, shaders, fontes, dados)
 ├─ Cenas   (.kryvo.json)     ← um "nível"/tela: árvore de Entidades
 │    └─ Entidade → Componentes (dados [Campo]) → Scripts
 ├─ Prefabs (.prefab.json)    ← Entidade reutilizável (com sobrescritas)
 └─ Banco de conteúdo         ← itens, NPCs, quests, diálogos (dados puros)  [N2+]
```

| Termo | Significado |
|---|---|
| **Entidade** | Objeto da cena: nome, transformação, ativo, filhos, componentes |
| **Componente** | Peça de dados/comportamento (MeshRenderer, SpriteRenderer, Luz, Camera, scripts) |
| **Cena** | Conjunto de entidades + configurações (céu, ambiente, pós-processo) |
| **Prefab** | Molde de entidade; instâncias herdam e podem sobrescrever campos |
| **Asset** | Arquivo importado (identificado por GUID) |

## 2. Formato de cena

### Hoje ✅ (`kryvo-cena`, versão 1)
JSON com `config` (céu, ambiente, sombras, neblina, pós-processo) e `entidades` em pré-ordem com `pai` por **id inteiro**,
`pos/rot/esc`, `componentes` com `tipo` e `campos`. Campos ausentes recebem o valor padrão do código (compatibilidade para frente).

### Alvo (M5)
| Mudança | Por quê |
|---|---|
| **GUID** estável por entidade (além do id numérico de sessão) | Prefabs, referências entre objetos e entre cenas, rede/save |
| Referências a assets por **GUID** + dica de caminho | Renomear/mover sem quebrar |
| **Versão do formato** + migrações | Cenas antigas abrem sempre |
| **Ordem estável** e chaves ordenadas | Diffs limpos no Git; merge mais fácil |
| `"origem": "prefab:GUID"` + `sobrescritas` | Prefabs ([§4](#4-prefabs)) |
| Campos `[Campo]` com **tipos ricos**: `Cor`, `Referencia<T>`, `Curva`, `Lista<T>`, `Dicionario<K,V>`, `Evento` | Inspetor/serialização para dados reais de jogo |

Exemplo (alvo):

```json
{
  "formato": "kryvo-cena", "versao": 3,
  "config": { "ceu": [0.06,0.07,0.11], "posProcesso": { "bloom": true, "lut": "guid:9f2c…" } },
  "entidades": [
    { "guid": "a1…", "nome": "Herói", "pai": null, "pos": [0,0,0],
      "origem": "prefab:7b…", "sobrescritas": { "Vida.Maxima": 120 },
      "componentes": [ { "tipo": "SpriteRenderer", "campos": { "Textura": "guid:3d…", "Camada": 1 } } ] }
  ]
}
```

## 3. Tilemap (M2 → M5) — o coração do 2D/2.5D

### 3.1 Modelo de dados

```
Tilemap (componente numa Entidade)
 ├─ Grade: tipo (Ortogonal | Isométrica 2:1 | Isométrica 1:1 | Hexagonal 💡), tamanho do tile (px), PPU
 ├─ Camadas[]: nome, ordem, andar (z), visível, bloqueia?, opacidade, parallax
 │    └─ Chunks 16×16 (esparsos)  → células: { tileId(ushort), flags(flip/rot), alturaExtra? }
 ├─ Tileset (asset): imagem(ns), tamanho do tile, por tile: colisão, altura, animação, regras, tags
 ├─ Camada de entidades/objetos: spawns, gatilhos, regiões (retângulos/polígonos com dados)
 └─ IntGrid (camada de inteiros): metadados lógicos (colisão, tipo de piso, água, perigo) — como LDtk
```

- **Chunks esparsos de 16×16** → mapas grandes sem custo; edição/render/streaming por chunk.
- **Tile** guarda só `ushort` + flags (compacto). Propriedades vivem no **tileset**, não em cada célula.
- **Altura (z)**: cada camada pertence a um **andar** (z inteiro); tiles de **rampa/escada** têm regras de transição de altura.
- **Animação**: tile animado = lista de quadros + duração (compartilhado no tileset).
- **Auto-tiling**: *regras* (vizinhos → variante) para paredes/água/terra; editor aplica ao pintar.

### 3.2 Matemática isométrica (2:1, tile 64×32 px, PPU 64)

```
mundo (i, j, z) → tela (x, y):
  x = (i − j) · (L/2)            L = largura do tile em unidades (1.0)
  y = (i + j) · (A/2) + z · H    A = altura do losango (0.5);  H = altura de 1 andar
tela (x, y) → mundo (i, j) no andar z:
  i = ( x/(L/2) + (y − z·H)/(A/2) ) / 2
  j = ( (y − z·H)/(A/2) − x/(L/2) ) / 2
chave de ordenação = (i + j) + z·ε     (maior = mais atrás ou à frente conforme a convenção; fixar em teste)
```
Cobrir com **testes** de ida e volta (mundo↔tela) em cada tipo de grade.

### 3.3 Renderização
- **Um lote por chunk e por textura** (malha estática de quads, reconstruída só quando o chunk muda).
- Sprites/atores **intercalados** com tiles pela chave de ordenação ([03 §4](03-RENDERIZACAO.md)): tiles altos (paredes) entram no mesmo "leito" de ordenação dos atores.
- Culling por chunk contra a câmera. Alvo: 100×100 tiles visíveis em < 1 ms de CPU.

### 3.4 Colisão a partir do tilemap
- **Colisão por célula** (caixa cheia, meia, rampa) definida no tileset; geração de **polígonos mesclados** por chunk (menos formas) para o motor de física.
- Em 2.5D: **colisão por andar** (z). Personagem sobe rampas se `|Δz| ≤ passo`.
- **Navegação:** grade de custos derivada das camadas (A* em grade) — [05 §6](05-FISICA-COLISAO-E-IA.md).

### 3.5 Ferramentas de edição (M5) — [07 §5](../04-Editor/07-EDITOR-UX-E-TIPOS-DE-PROJETO.md)
Pincel (1×1, N×N), retângulo, balde, borracha, conta-gotas, **carimbos** (padrões), camadas, **auto-tiling**, preencher por regra, seleção/mover/copiar, **undo por comando**, visualização de colisão/altura/ordenação.

### 3.6 Interoperabilidade
**LDtk** (JSON documentado; camadas IntGrid/entidades flexíveis; *export Tiled é paliativo* segundo a própria documentação) e **Tiled** (JSON/TMX, formato mais difundido) **[F]**.
Plano: **importador de LDtk e Tiled** (M5) para usar o editor deles se a equipe preferir — **verificar suporte a mapas isométricos** em cada um **[?]** antes de prometer.

## 4. Prefabs

- **Definição:** uma entidade (com filhos) salva como asset. **Instância** na cena guarda `origem` + **sobrescritas** por caminho de campo.
- **Aninhados** (prefab dentro de prefab) e **variantes** (prefab que herda de prefab).
- **Edição:** abrir prefab em modo isolado; mudanças propagam para instâncias, **exceto campos sobrescritos**.
- **Reverter** sobrescrita por campo; **aplicar** sobrescritas de volta ao prefab.
- **Em código:** `Mundo.Instanciar(prefab, posicao)`; fila de criação processada no fim do quadro ([02 §3](../02-Arquitetura/02-ARQUITETURA-ALVO.md)).
- **Teste:** alterar prefab e conferir propagação/sobrescritas preservadas.

## 5. Mundos grandes e streaming (N4/N5, M12–M13)

Fontes confirmam o padrão: **mundo dividido em células de grade carregadas/descarregadas por distância de uma fonte** (World Partition) **[F]**,
com **HLOD** para o distante **[F]**, **carga preditiva** e **terreno progressivo** **[F, blog]**; Skyrim usa grade de células ao redor do jogador **[F, blog; C]**.

### Projeto proposto
```
Mundo
 ├─ Persistente: jogador, sistemas globais, quests ativas, clima/hora
 └─ Grade de Células (ex.: 64×64 m ou 128×128 m)
      Célula = arquivo(s): terreno (chunk), objetos estáticos, vegetação (mapa de densidade),
               navmesh, entidades vivas (spawn), luzes, áudio ambiente, estado salvo (delta)
```

| Aspecto | Decisão |
|---|---|
| **Fonte de streaming** | Jogador (e câmeras extras); raio de carga > raio de descarga (histerese) |
| **Estados** | Descarregada → Carregando (assíncrono) → Ativa → Descarregando |
| **Orçamento** | Máx. N células carregando por vez; ms por quadro para "ativar" (sem engasgo) |
| **Distante** | **HLOD**/proxy por grupo de células; terreno em LODs; sem atores |
| **Persistência** | Entidades com **ID estável**; ao descarregar, salvar **delta** (o que mudou); ao recarregar, aplicar |
| **Origem flutuante** | Reposicionar o mundo em torno do jogador ao se afastar muito (precisão de `float`) |
| **Transições** | Sem tela de carregamento; para interiores/portas pode usar célula separada |
| **Editor** | Visualizar grade, carregar/descarregar células, editar uma célula por vez |
| **Teste** | Voar pelo mundo a alta velocidade sem pop-in, sem vazamento de memória |

> Para o **N2** (Alabaster Dawn-like) basta **troca de mapa/sala** (cenas separadas com porta/transição) — sem streaming contínuo.

## 6. Save/load (M6)

| Tema | Decisão |
|---|---|
| **Slots** | N slots + autosave + "continuar"; metadados (nome, tempo, captura, versão do jogo/engine) |
| **O que salvar** | **Estado**, não a cena inteira: variáveis globais, inventário, quests, posição, **deltas** dos mapas (portas abertas, inimigos mortos, baús) |
| **Identificação** | Entidades persistentes têm **ID estável** (GUID da cena) |
| **Formato** | JSON legível em desenvolvimento; binário/compactado em release; **versão** + migrações |
| **Segurança de escrita** | Gravar em arquivo temporário → *flush* → renomear; manter 1 backup; **checksum** para detectar corrupção |
| **Nuvem** | Steam Cloud (pastas de save) [C]; formato independente de caminho absoluto |
| **API** | `Salvar.Escrever(chave, valor)` / `Salvar.Ler<T>(chave)`; atributo `[Salvar]` em campos de scripts |
| **Testes** | Salvar → recarregar → comparar; carregar saves de versões antigas (arquivos guardados) |

## 7. Banco de conteúdo (estilo "registros") (M8 → M13)

Inspirado no modelo de dados do Skyrim (jogo = conjunto de registros editáveis; **mods** sobrepõem registros) **[C]**:

- Definições de **itens, inimigos, NPCs, habilidades, quests, diálogos, tabelas de loot** como **assets de dados** (`.kryvo.json`/`.dados`) com **esquema** tipado em C# (`[Campo]`).
- **Referências por ID** (`item:espada_ferro`), validadas por ferramenta (nenhuma referência quebrada).
- **Camadas de sobreposição**: `base` < `expansão` < `mod` (último vence, por campo) → base do **modding** (N5).
- **Editor de dados**: tabelas editáveis (como planilha) + inspetor; busca; "onde é usado?".
- **Balanceamento** em CSV/planilha importável.

## 8. Localização (M7)

Textos por **chave** (`ui.menu.jogar`); arquivos por idioma (`pt-BR`, `en-US`) CSV/JSON; fonte por idioma (glifos); **plurais**; formatação de números/datas;
extração automática das chaves usadas; modo "pseudo-localização" para achar texto cortado. Nunca texto fixo em script de jogo.

## 9. Eventos e mensagens

Barramento de eventos tipado (`Eventos.Publicar(new InimigoMorreu(...))`/`Eventos.Assinar<InimigoMorreu>(...)`) para desacoplar sistemas (quests, UI, áudio).
Regras: assinaturas removidas em `OnDestroy`; eventos disparados no quadro entram em fila e rodam em ponto definido do laço ([02 §3](../02-Arquitetura/02-ARQUITETURA-ALVO.md)).

## 10. Mapa por marco

| Marco | Dados |
|---|---|
| M2 | Tilemap (modelo, render, colisão básica, grade ortogonal/isométrica) |
| M5 | GUID, prefabs, importadores LDtk/Tiled, versionamento de formato, pincel de tilemap |
| M6 | Save/load, localização, eventos |
| M8 | Banco de conteúdo mínimo (itens/inimigos/diálogos) |
| M12 | Mundo em células, streaming, delta de save |
| M13 | Quests/eventos de história, camadas de sobreposição (mods) |
