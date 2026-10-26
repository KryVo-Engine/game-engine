# KryVo Engine

Engine **2.5D** (top-down / isométrica) com editor próprio, feita em **C# / .NET 10 / OpenGL**, para criar seus próprios jogos.
Mistura sprites e pequenos elementos 3D, com **iluminação** e **pós-processamento** (bloom, tonemap, vinheta).

## Começar

Requer: .NET 10 SDK e Node.js (só para os atalhos `npm run`).

```bash
npm run dev        # abre o editor e recarrega ao salvar código
npm start          # abre o editor (Release)
npm test           # testes automáticos
npm run build      # compila tudo
npm run publish    # gera dist/KryVo.exe (independente, não precisa de .NET instalado)
npm run shot       # abre o editor, tira uma captura em artifacts/captura.png e fecha
npm run clean      # apaga artifacts/ e dist/
```

## O editor

```
┌ menu ─────────────────────────────────────────────────────────────────────────┐
│ barra:  Desfazer Refazer │ Mover Girar Escalar │ 2D 3D │ Play Pausar Passo    │
├ Hierarquia ┬ [Cena | Jogo | Cena+Jogo]  Grade Gizmos Sombras Pós-proc. ┬ Inspetor
│ (busca,    │  vista Cena  │  vista Jogo (câmera do jogo + pós-proc.)   │ (objeto ou
│  tags)     ├──────────────┴────────────────────────────────────────────┤  configurações
│            │ Projeto (assets)  │  Console                                │  da cena)
└────────────┴───────────────────────────────────────────────────────────┴ status ──
```

- **Vistas**: `1` Cena · `2` Jogo · `3` Cena + Jogo. A vista de **Jogo** mostra o que a `Camera` da cena enxerga, mesmo sem Play.
  Ao apertar Play, o editor mostra as duas lado a lado; você pode inspecionar a Cena enquanto o jogo roda.
- **Paleta de comandos** (`Ctrl+P`): digite para achar qualquer ação (adicionar objeto, salvar, trocar vista, abrir exemplos…).
- **Atalhos** (`F1`): lista completa. Principais: `W/E/R` ferramentas · `F` focar · `F2` renomear · `Ctrl+D` duplicar · `Del` excluir · `Ctrl+Z/Y` desfazer.
- **Inspetor da Cena** (clique no espaço vazio): céu, luz ambiente, sombras, neblina e **pós-processamento** (exposição, bloom, vinheta, saturação, contraste).
- **Painel Projeto**: pastas e miniaturas de `games/<Jogo>/Assets/`. Solte arquivos do Explorer na janela para importar;
  arraste uma imagem para a Cena (cria um Sprite) ou para o campo **Textura**; duplo clique abre cenas.

## Escrever um script

Em `games/PrimeiroJogo/Scripts.cs`:

```csharp
public sealed class Girar : Script
{
    [Campo(Dica = "Graus por segundo")] public Vector3 Velocidade = new(0, 60, 0);
    public override void Update(float dt) => Entidade.Rotacao += Velocidade * dt;
}
```

Campos `[Campo]` aparecem no Inspetor e são salvos na cena. A classe aparece em *Adicionar componente*.

## Exemplos

Menu **Arquivo**: *Exemplo 3D* (luz azul + lâmpada com bloom), *Exemplo 2D* (plataforma) e *Exemplo isométrico*
(losangos de chão, caixas, herói, tocha e cristal brilhante — prévia do estilo do primeiro jogo).

## Onde está o quê

**📚 [.Docs/README.md](.Docs/README.md) — índice de toda a documentação** (visão, pesquisa dos jogos-alvo, arquitetura-alvo, renderização, mundo,
física/IA, scripting, editor e **tipos de projeto 2D/3D**, assets, áudio/UI/input, publicação, qualidade, equipe, **[roadmap mestre passo a passo](.Docs/05-Producao/13-ROADMAP-MESTRE.md)**,
caminho para o motor próprio, glossário, decisões (ADR) e fontes).
Como está hoje: **[.Docs/02-Arquitetura/ARQUITETURA.md](.Docs/02-Arquitetura/ARQUITETURA.md)** · engines estudadas: **[.Docs/01-Visao/REFERENCIAS.md](.Docs/01-Visao/REFERENCIAS.md)** · `branding/` (logo).

## Estado

Fases 0 e 0.5 concluídas (fundação + editor usável). Próxima: **Fase 1 — núcleo 2.5D** (câmera isométrica, tilemap, animação de sprite).
O protótipo web antigo está em `prototypes/web/`.
