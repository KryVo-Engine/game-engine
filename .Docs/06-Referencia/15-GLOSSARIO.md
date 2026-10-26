# 15 — Glossário

Termos usados nos documentos e no editor, em ordem alfabética.

| Termo | Significado |
|---|---|
| **A\*** | Algoritmo de busca de caminho em grade/grafo |
| **AABB** | Caixa alinhada aos eixos; forma de colisão mais barata |
| **Ação (input)** | Nome lógico de um comando ("Atacar") ligado a teclas/botões |
| **Ação (por dados)** | Passo de uma lista de ações editável sem código (`Esperar`, `CausarDano`…) |
| **Albedo** | Cor base de uma superfície, sem luz |
| **Âncora (sprite)** | Ponto do sprite usado como "pé" para ordenar e posicionar |
| **Asset** | Arquivo importado pela engine (imagem, som, modelo, dado) |
| **Atlas** | Imagem única com vários sprites (menos trocas de textura) |
| **Auto-tiling** | Escolha automática do tile conforme os vizinhos |
| **Batching** | Agrupar desenhos para reduzir chamadas à GPU |
| **Bloom** | Brilho que "vaza" de áreas muito claras |
| **Broadphase** | Etapa rápida de colisão que descarta pares distantes |
| **BT (árvore de comportamento)** | Estrutura de decisão de IA em árvore |
| **Buffer de input** | Janela de tempo em que um comando "pendente" ainda vale |
| **Bus (áudio)** | Canal do mixer (Música, SFX, Voz…) |
| **Camada (layer)** | Grupo para colisão, render ou ordenação |
| **Chunk** | Bloco fixo de mapa (ex.: 16×16 tiles) carregado/desenhado junto |
| **Cook (cozinhar)** | Converter assets para o formato final do jogo |
| **CSM** | Sombras em cascata para luz direcional grande |
| **Culling** | Não desenhar o que não é visível (frustum/oclusão) |
| **Dead zone** | Área em que a câmera/controle não reage a pequenas mudanças |
| **Deferred** | Técnica de render que separa geometria de iluminação |
| **Delta (save)** | Só o que mudou desde o estado original |
| **Draw call** | Uma chamada de desenho enviada à GPU |
| **ECS** | Entidades-Componentes-Sistemas: dados em arrays + lógica em sistemas |
| **Emissão** | Brilho próprio de um material/sprite |
| **Entidade** | Objeto da cena |
| **Forward / Forward+** | Render onde cada objeto calcula sua luz / com luzes classificadas por região |
| **FSM** | Máquina de estados finitos |
| **Frame graph (render graph)** | Descrição dos passes de render e suas dependências |
| **Frustum** | Pirâmide de visão da câmera |
| **Game feel** | Sensação de resposta (hitstop, shake, som) |
| **GI** | Iluminação global (luz que quica) |
| **GUID** | Identificador único estável de um asset/entidade |
| **HDR** | Cor com valores acima de 1.0 antes do tonemap |
| **Hitbox / Hurtbox** | Área que causa dano / área que recebe dano |
| **Hitstop** | Pausa curtíssima no golpe para dar peso |
| **HLOD** | Nível de detalhe hierárquico: grupo distante vira um proxy |
| **Hot-reload** | Aplicar mudança (código/asset/shader) sem reiniciar |
| **IBL** | Iluminação baseada em imagem (ambiente HDR) |
| **I-frames** | Quadros de invencibilidade |
| **Instancing** | Desenhar muitas cópias de uma malha numa chamada |
| **IntGrid** | Camada de inteiros do mapa com significado lógico (colisão, piso) |
| **Isométrico** | Projeção sem perspectiva em ângulo fixo (2:1 = losango 64×32) |
| **Jobs** | Tarefas paralelas em várias threads |
| **Kpak** | Pacote de assets cozidos da KryVo |
| **LOD** | Nível de detalhe por distância |
| **LUT (color grading)** | Tabela de cores para estilizar a imagem |
| **Material** | Shader + parâmetros/texturas de uma superfície |
| **Mipmap** | Versões reduzidas da textura para distância |
| **NavMesh** | Malha de navegação para IA em 3D |
| **Normal map** | Textura que simula relevo na iluminação |
| **Pixel-perfect** | Renderização que alinha tudo à grade de pixels |
| **Pós-processamento** | Efeitos aplicados à imagem final |
| **PBR** | Renderização baseada em física (metal/rugosidade) |
| **PPU** | Pixels por unidade de mundo |
| **Prefab** | Molde reutilizável de entidade |
| **Radiant AI** | Sistema de NPCs com rotinas do Skyrim |
| **RHI** | Camada de abstração da GPU (render hardware interface) |
| **Roslyn** | Compilador C# usado para compilar scripts em tempo real |
| **Shader** | Programa que roda na GPU |
| **Sorting (ordenação)** | Ordem de desenho de sprites/tiles |
| **SPIR-V** | Formato intermediário de shaders (Vulkan) |
| **SSAO** | Escurecimento de cantos por oclusão ambiente em tela |
| **Streaming (mundo)** | Carregar/descarregar partes do mundo por distância |
| **Tilemap** | Mapa feito de tiles em grade |
| **Tileset** | Conjunto de tiles de uma imagem, com propriedades |
| **Tonemap (ACES)** | Converter HDR em imagem exibível com realces suaves |
| **Trigger** | Área que dispara evento ao entrar/sair |
| **Vinheta** | Escurecer os cantos da imagem |
| **Vulkan** | API gráfica moderna de baixo nível |
| **Z (altura)** | Elevação do mundo em 2.5D |
