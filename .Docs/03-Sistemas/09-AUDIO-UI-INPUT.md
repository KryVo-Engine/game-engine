# 09 — Áudio, UI do jogo e input

Hoje ✅: `Input` com teclas por nome (`Tecla("W")`, `Apertou`, `Eixo("Horizontal")`) e pasta `Assets/Audio` vazia. Áudio e UI do jogo **não existem**; o ImGui é só do editor.

---

## 1. Áudio (M6)

### Requisitos
SFX 2D e **3D posicional** · música com *loop*, **crossfade** e streaming · **mixer** com *buses* (Master, Música, SFX, UI, Voz) e volumes salvos ·
efeitos (low-pass ao pausar, reverb por área) · **ducking** (música abaixa na fala) · pool de vozes com **prioridade** · pausa/escala de tempo · formatos WAV/OGG.

### Opções de biblioteca (pesquisa)

| Opção | O que é | Prós | Contras |
|---|---|---|---|
| **SoLoud** via **SoLoudSharp** (0.2.0) | Motor de áudio C++ (zlib) com *bindings* .NET; binários nativos para win/linux/osx/Android; usa miniaudio por baixo **[F]** | Fácil, leve, 3D, filtros, grupos de voz **[F]** | API de baixo nível espelhando o C; "não tem tudo que FMOD/Wwise têm, sem ferramentas para artistas" (dito pelo autor) **[F]** |
| **OpenAL (Soft)** via **Silk.NET.OpenAL** | API padrão aberta | Já usamos Silk.NET (que lista OpenAL entre as *bindings*) **[F]** | Mais trabalho (streaming, mixer, formatos) |
| **miniaudio** (bindings) | Biblioteca C de áudio em arquivo único | Excelente base | *Bindings* .NET **não verificados** **[?]** |
| **FMOD / Wwise** | Middleware profissional | Ferramenta para sound designers, adaptativo | **Licença comercial** (verificar termos para indie) **[?]**, mais peso |

### Decisão proposta
**Abstrair** (`IDispositivoDeAudio`) e começar com **SoLoud** (ou OpenAL se preferirmos zero dependência nativa nova) — **spike de 1 dia** no início do M6 comparando: latência, 3D, streaming, facilidade.
FMOD só se contratarmos sound designer que o peça. ADR.

### Componentes e API
`FonteDeAudio` (clipe, volume, pitch, loop, 3D, bus, prioridade) · `OuvinteDeAudio` (na câmera/jogador) · `Audio.Tocar(som, vol, pos)` · `Audio.Musica(faixa, fade)` · **eventos de animação** disparam sons (passos).
Variações (escolha aleatória entre N clipes, *pitch* aleatório) e **pools** para evitar "metralhadora" de sons idênticos.
Editor: **pré-visualizar** áudio, forma de onda, painel **Mixer** (M6), indicador de picos.

---

## 2. UI do jogo (M6 → M9)

**Não é o ImGui.** O ImGui é perfeito para ferramentas; a UI do jogo precisa de **estilo próprio**, animações, navegação por gamepad, localização e resolução variável.

### Componentes
`Canvas` (raiz, escala por resolução) · **layout** (âncoras, margens, pilhas horizontal/vertical, grade, *scroll*) · widgets: **Texto**, **Imagem**, **Botão**, **Barra** (vida/XP), **Slider**, **Toggle**, **Lista**, **Caixa de texto**, **Caixa de diálogo** (efeito máquina de escrever, retrato, escolhas), **Tooltip**, **Inventário (grade com arrastar)** ·
**9-slice** · **estilos/temas** · **animações** (tweens: fade, deslizar, "pulso") · **foco/navegação** por teclado/gamepad (essencial p/ console) · **localização** ([04 §8](04-MUNDO-CENAS-E-DADOS.md)).

### Texto e fontes
- **Pixel art:** fonte **bitmap** (atlas em tamanho inteiro, nitidez perfeita).
- **HD:** **MSDF/SDF** (nítido em qualquer escala) **[C]**. Suporte a acentos do PT-BR e a idiomas extras; quebra de linha, alinhamento, cores/ênfase por marcação (`<cor=#f00>…</cor>`).

### Implementação
Sistema **retido** próprio, desenhado pelo **mesmo batch de sprites** (mesmo estilo de arte, pós-processo opcional desligado). Dados em **assets** (`.ui.json`/prefab de UI) editáveis em um **designer visual** (M9).
Telas-padrão fornecidas: **Menu principal, Pausa, Opções (áudio/vídeo/controles), Créditos, Salvar/Carregar, Inventário, Diálogo**.
**Depuração:** o ImGui pode aparecer **dentro do jogo** (overlay de debug) — só em build de desenvolvimento.

### Resolução e proporção
Alvo interno fixo + **escala inteira** (pixel art) ou **escala contínua** (HD); **áreas seguras** (TV); **ultrawide**: UI ancorada às bordas, mundo com *letterbox*/expansão configurável.

---

## 3. Input (M3 → M6)

### Modelo por **ações**
```json
// Config/input.json
{ "acoes": {
    "Mover":   { "tipo": "eixo2d", "teclado": ["WASD","Setas"], "gamepad": ["StickEsquerdo"] },
    "Atacar":  { "tipo": "botao",  "teclado": ["J"], "mouse": ["Esquerdo"], "gamepad": ["X"] },
    "Esquivar":{ "tipo": "botao",  "teclado": ["Espaco"], "gamepad": ["B"] }
  },
  "contextos": { "Jogo": ["Mover","Atacar","Esquivar"], "Menu": ["Navegar","Confirmar","Voltar"] } }
```
- **Contextos**: ligar/desligar conjuntos (diálogo suprime movimento).
- **Rebind em tempo de execução** (tela de Opções) salvo **por usuário**; detecção de conflito.
- **Gamepad**: zonas mortas, curvas, gatilhos, vibração; **glifos dinâmicos** (Xbox/PlayStation/Teclado) nas dicas de UI; Silk.NET.Input oferece gamepads/joysticks **[C]**.
- **Buffers e combos** (janela de 100–200 ms para "apertar antes de poder") — vital em jogos de ação ([05 §5](05-FISICA-COLISAO-E-IA.md)).
- **Acessibilidade:** *hold → toggle*, sensibilidade, remapear tudo, evitar *button mashing* quando possível.
- **API:** `Input.Apertou("Atacar")` · `Input.Segurando(...)` · `Input.Soltou(...)` · `Input.Eixo("Mover")` (`Vector2`) · `Input.TempoSegurando(...)`.
- **Múltiplos jogadores** 💡 (co-op local): dispositivos atribuídos a jogador.
- Hoje ✅ a API por **nome de tecla** continua funcionando como compatibilidade, mas será **substituída** por ações (migração assistida no M6).

### Entrada no editor vs jogo
O editor só repassa teclas ao jogo **quando a vista de Jogo está em foco** e o Play está ativo (evita atalhos do editor disparando ações). Teclas do editor ficam **ignoradas** durante digitação em campos de texto ✅.

---

## 4. Mapa por marco

| Marco | Entrega |
|---|---|
| M3 | Input por ações v1 (arquivo + API), contexto |
| M6 | Áudio (SFX/música/mixer/3D), UI do jogo v1 (texto, imagem, botão, barra, layout), fontes, rebind, localização, save |
| M8 | Diálogo, inventário, HUD de combate, glifos de gamepad |
| M9 | Designer visual de UI, polimento, acessibilidade, telas-padrão |
