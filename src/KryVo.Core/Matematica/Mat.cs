using System.Numerics;

namespace KryVo;

/// <summary>
/// Convenções da KryVo: mão direita, Y para cima, "frente" = -Z, rotação em graus (ordem Y·X·Z).
/// Matrizes são System.Numerics (vetor-linha: v * M). Projeções usam profundidade estilo OpenGL [-1,1].
/// </summary>
public static class Mat
{
    public const float Deg2Rad = MathF.PI / 180f;

    public static Matrix4x4 Perspectiva(float fovGraus, float aspecto, float near, float far)
    {
        float t = 1f / MathF.Tan(fovGraus * Deg2Rad / 2f);
        return new Matrix4x4(
            t / aspecto, 0, 0, 0,
            0, t, 0, 0,
            0, 0, (far + near) / (near - far), -1,
            0, 0, 2 * far * near / (near - far), 0);
    }

    public static Matrix4x4 Ortografica(float l, float r, float b, float t, float near, float far) => new(
        2 / (r - l), 0, 0, 0,
        0, 2 / (t - b), 0, 0,
        0, 0, -2 / (far - near), 0,
        -(r + l) / (r - l), -(t + b) / (t - b), -(far + near) / (far - near), 1);

    public static Matrix4x4 Trs(Vector3 pos, Vector3 rotGraus, Vector3 escala) =>
        Matrix4x4.CreateScale(escala)
        * Matrix4x4.CreateFromYawPitchRoll(rotGraus.Y * Deg2Rad, rotGraus.X * Deg2Rad, rotGraus.Z * Deg2Rad)
        * Matrix4x4.CreateTranslation(pos);

    public static Vector3 Ponto(in Matrix4x4 m, Vector3 p) => Vector3.Transform(p, m);
    public static Vector3 Direcao(in Matrix4x4 m, Vector3 d) => Vector3.TransformNormal(d, m);

    public static Matrix4x4 Inversa(in Matrix4x4 m) => Matrix4x4.Invert(m, out var r) ? r : Matrix4x4.Identity;

    /// <summary>Projeta ponto do mundo para pixels do viewport. false se estiver atrás da câmera.</summary>
    public static bool Projetar(in Matrix4x4 vp, Vector3 p, float w, float h, out Vector2 tela)
    {
        var c = Vector4.Transform(new Vector4(p, 1), vp);
        tela = default;
        if (c.W < 1e-4f) return false;
        tela = new Vector2((c.X / c.W * 0.5f + 0.5f) * w, (1 - (c.Y / c.W * 0.5f + 0.5f)) * h);
        return true;
    }

    /// <summary>Raio do mundo a partir de um pixel do viewport.</summary>
    public static (Vector3 origem, Vector3 dir) Raio(in Matrix4x4 vp, float mx, float my, float w, float h)
    {
        var inv = Inversa(vp);
        float x = mx / w * 2 - 1, y = 1 - my / h * 2;
        Vector3 Un(float z) { var v = Vector4.Transform(new Vector4(x, y, z, 1), inv); return new Vector3(v.X, v.Y, v.Z) / v.W; }
        var o = Un(-1);
        return (o, Vector3.Normalize(Un(1) - o));
    }
}
