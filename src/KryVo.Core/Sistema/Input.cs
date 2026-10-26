using System.Numerics;

namespace KryVo;

/// <summary>Estado de entrada exposto aos scripts. Quem hospeda o jogo (editor/player) preenche.</summary>
public static class Input
{
    public static readonly HashSet<string> Teclas = new();
    public static readonly HashSet<string> Pressionadas = new();
    public static Vector2 Mouse;

    public static bool Tecla(string nome) => Teclas.Contains(nome);
    public static bool Apertou(string nome) => Pressionadas.Contains(nome);

    public static float Eixo(string nome)
    {
        float k(string a, string b) => (Tecla(a) ? 1 : 0) - (Tecla(b) ? 1 : 0);
        float v = nome switch
        {
            "Horizontal" => k("D", "A") + k("Right", "Left"),
            "Vertical" => k("W", "S") + k("Up", "Down"),
            _ => 0,
        };
        return Math.Clamp(v, -1, 1);
    }
}
