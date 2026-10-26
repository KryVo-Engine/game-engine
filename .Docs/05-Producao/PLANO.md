# Plano de ação — KryVo 2.5D

> ⚠️ **Documento histórico.** O plano vigente, completo e passo a passo é o **[Roadmap mestre](13-ROADMAP-MESTRE.md)**
> (índice de toda a documentação em [README](../README.md)). Este arquivo fica só como registro do plano curto anterior.

**Meta:** uma engine que você usa de verdade para fazer jogos **top-down e isométricos**, com pequenos elementos 3D,
**boa iluminação e pós-processamento**, editor próprio e um fluxo de trabalho que aceita **código e também "sem código"**.
O primeiro jogo é a prova de que a engine funciona.

## Onde estamos (atualizado)

| | Estado |
|---|---|
| Estrutura profissional (src/ games/ tests/ .Docs/), `npm run dev/test/publish`, `KryVo.exe` | ✅ |
| Editor: hierarquia (busca, tags, reparentar), inspetor automático por `[Campo]`, undo/redo, salvar/abrir, Play/Pausa/Passo | ✅ |
| **Vistas Cena / Jogo / Cena + Jogo** (a vista de Jogo mostra a câmera do jogo, também sem Play) | ✅ |
| Navegação: paleta de comandos (Ctrl+P), atalhos (F1), barra de status, gizmos, bússola de eixos | ✅ |
| Painel **Projeto** (Assets): pastas, miniaturas, importar arrastando do Explorer, arrastar imagem → cria Sprite | ✅ |
| **Iluminação**: sol com sombra, luzes pontuais, sprites iluminados, emissão, neblina | ✅ |
| **Pós-processamento** (HDR): bloom, tonemap ACES, vinheta, saturação, contraste | ✅ |
| Exemplos: 3D, 2D e **isométrico** (já com sprites, luz de tocha e cristal brilhante) | ✅ |
| Câmera isométrica de verdade, **Tilemap**, pintar mapas | ⏳ Fase 1 |
| Scripts com hot-reload e erros com linha | ⏳ Fase 2 |
| Física/colisão, áudio, UI do jogo | ⏳ Fase 3 |
| Exportar só o jogo (`Player`), primeiro jogo | ⏳ Fases 5–6 |

## 1. O que "2.5D isométrico" significa

O mundo é uma **grade 2D com altura**, desenhada com **sprites**, e pode misturar **objetos 3D** (malhas) onde fizer sentido.

```
tela.x = (x - y) * (larguraTile / 2)
tela.y = (x + y) * (alturaTile  / 4) - z * alturaDegrau        (z = altura)
ordem de desenho = quem está "atrás" (y maior) primeiro
```

O renderizador único já desenha malhas 3D e sprites na mesma cena, e já ordena sprites por altura em câmeras ortográficas.

## 2. Fluxo de trabalho: com código e sem código

| Caminho | Para quê | Como |
|---|---|---|
| **Com código (C#)** | Regras próprias: IA, inventário, chefes | Classe `Script` em `games/<Jogo>/`; campos `[Campo]` viram controles no Inspetor |
| **Sem código** | Comportamentos comuns e conteúdo | Componentes prontos (`Girar`, `Flutuar`, `MoverComTeclado`…) + cenas montadas no editor + prefabs (Fase 4) |
| **Híbrido** | O melhor dos dois | Lista de **ações por dados** (esperar, tocar efeito, causar dano…) editável no Inspetor, que pode chamar um método C# seu (Fase 4+) |

Princípio: **todo recurso novo nasce como componente com campos no Inspetor**; código só quando o componente não basta.

## 3. Linguagem de script

Decisão atual: **C# (Roslyn + hot-reload)**. Uma linguagem própria só vale como a camada de **ações por dados** acima.
A engine inteira é C# para scripts e editor serem a mesma linguagem; ver [REFERENCIAS.md](../01-Visao/REFERENCIAS.md).

## 4. Fases

| Fase | Entrega | Pronto quando |
|---|---|---|
| **0. Fundação** ✅ | Estrutura, scripts npm, testes, `.exe` | `npm test` verde · `dist/KryVo.exe` abre |
| **0.5 Editor usável** ✅ | Vistas Cena/Jogo, paleta, painel Projeto, pós-processo, iluminação | Dá para montar e ver uma cena bonita sem tocar em JSON |
| **1. Núcleo 2.5D** | **Tilemap** (grade + altura, tileset de imagem) · câmera isométrica (seguir jogador, zoom) · animação de sprite · ordenação por altura com objetos altos · importação por GUID | Sala isométrica de tiles com personagem animado passando atrás/na frente de paredes |
| **2. Scripts de verdade** | `KryVo.Scripting`: compila `games/*/*.cs`, **hot-reload**, erros com arquivo:linha no Console, abrir script no editor de código | Salvar um `.cs` e ver o jogo mudar sem reiniciar |
| **3. Gameplay base** | Colisão 2D (grade/AABB) · movimento top-down · raycast · câmera que segue · ações de input · áudio · UI/texto no jogo | Anda, bate nas paredes, coleta item, ouve som |
| **4. Ferramentas** | **Pincel de tilemap** · prefabs · undo por comandos · painéis acopláveis · ações por dados · luzes 2D com sombra | Montar um mapa pintando tiles; criar inimigo reutilizável sem código |
| **5. Player e exportação** | `KryVo.Player` (só o jogo) · `npm run publish` gera `SeuJogo.exe` | Dar o `.exe` a alguém e rodar |
| **6. Primeiro jogo** | Vertical slice top-down/isométrico: 1 mapa, inimigos simples, itens, porta/chave, menu | Jogável do início ao fim (~10 min) |
| **7. Polimento** | Documentação, CI, instalador, modelos de projeto | Outra pessoa cria um jogo seguindo o README |

**Próximo passo recomendado: Fase 1** — porque decide se o visual isométrico fica bom, antes de investir em ferramentas.

## 5. Riscos

- **Escopo**: cada recurso só entra se o *primeiro jogo* precisar.
- **Ordenação isométrica** (objetos altos, vários andares): validar na Fase 1 com o exemplo isométrico.
- **Hot-reload em C#**: guardar só dados em `[Campo]`, recriar o resto no `Start`.
- **Pós-processo custa GPU**: o Inspetor da Cena permite desligar efeitos; manter o bloom em meia resolução.
- **Docking**: o ImGui.NET oficial não traz docking funcional; avaliar `Hexa.NET.ImGui` na Fase 4.
- **Só Windows por enquanto**: OpenGL/Silk.NET já é multiplataforma; testar em outro SO só se necessário.

## 6. Rotina de trabalho

`npm run dev` enquanto edita · `npm test` antes de seguir · commits pequenos por funcionalidade ·
um doc curto em `.Docs/` por decisão importante · cada fase fecha com uma captura (`npm run shot`).
