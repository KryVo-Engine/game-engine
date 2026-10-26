using System.Numerics;

namespace PrimeiroJogo;

// ============================================================================
// Scripts do jogo. Regras:
//   - herde de Script
//   - campos públicos com [Campo] aparecem no Inspetor e são salvos na cena
//   - Start() roda ao apertar Play; Update(dt) roda todo quadro
// ============================================================================

/// <summary>Gira o objeto continuamente (graus por segundo).</summary>
public sealed class Girar : Script
{
    [Campo(Dica = "Graus por segundo em X, Y, Z")] public Vector3 Velocidade = new(0, 60, 0);

    public override void Update(float dt) => Entidade.Rotacao += Velocidade * dt;
}

/// <summary>Faz o objeto subir e descer.</summary>
public sealed class Flutuar : Script
{
    [Campo(Min = 0)] public float Altura = 0.5f;
    [Campo(Min = 0)] public float Velocidade = 2;
    float _baseY;

    public override void Start() => _baseY = Entidade.Posicao.Y;
    public override void Update(float dt) =>
        Entidade.Posicao = new Vector3(Entidade.Posicao.X, _baseY + MathF.Sin(Tempo.Total * Velocidade) * Altura, Entidade.Posicao.Z);
}

/// <summary>Move com WASD / setas, em XY (2D) ou XZ (3D).</summary>
public sealed class MoverComTeclado : Script
{
    [Campo(Min = 0)] public float Velocidade = 5;
    [Campo(Dica = "Ligado: move em X/Y (jogo 2D). Desligado: X/Z (3D).")] public bool Modo2D = true;

    public override void Update(float dt)
    {
        float h = Input.Eixo("Horizontal"), v = Input.Eixo("Vertical");
        var d = Modo2D ? new Vector3(h, v, 0) : new Vector3(h, 0, -v);
        if (d != Vector3.Zero) Entidade.Posicao += Vector3.Normalize(d) * Velocidade * dt;
    }
}

/// <summary>Mostra uma mensagem no Console quando o jogo começa.</summary>
public sealed class DizerOla : Script
{
    [Campo] public string Mensagem = "Olá, KryVo!";
    public override void Start() => Log.Info($"[{Entidade.Nome}] {Mensagem}");
}

