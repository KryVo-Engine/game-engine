using StbImageWriteSharp;

namespace KryVo.Editor;

/// <summary>Cria alguns sprites de exemplo na 1ª execução, para a pasta Assets não começar vazia.</summary>
static class AssetsDeExemplo
{
    public static void Garantir()
    {
        var pasta = Path.Combine(Projeto.Assets, "Sprites");
        Directory.CreateDirectory(pasta);
        if (Directory.EnumerateFiles(pasta, "*.png").Any()) return;

        Png(Path.Combine(pasta, "tile-grama.png"), 64, 32, (x, y) => Losango(x, y, 64, 32, (104, 178, 74), (66, 124, 52)));
        Png(Path.Combine(pasta, "tile-pedra.png"), 64, 32, (x, y) => Losango(x, y, 64, 32, (150, 154, 166), (96, 100, 112)));
        Png(Path.Combine(pasta, "heroi.png"), 32, 48, Heroi);
        Png(Path.Combine(pasta, "caixa.png"), 48, 48, (x, y) =>
            x < 3 || y < 3 || x >= 45 || y >= 45 ? Pix(92, 58, 30) : x == y || x + y == 47 ? Pix(120, 80, 44) : Pix(168, 116, 62));
        Log.Info("Sprites de exemplo criados em " + pasta);
    }

    static (byte r, byte g, byte b, byte a) Pix(int r, int g, int b, int a = 255) => ((byte)r, (byte)g, (byte)b, (byte)a);

    static (byte, byte, byte, byte) Losango(int x, int y, int w, int h, (int r, int g, int b) topo, (int r, int g, int b) borda)
    {
        float d = MathF.Abs((x + 0.5f - w / 2f) / (w / 2f)) + MathF.Abs((y + 0.5f - h / 2f) / (h / 2f));
        if (d > 1) return Pix(0, 0, 0, 0);
        var c = d > 0.9f ? borda : topo;
        return Pix(c.r, c.g, c.b);
    }

    static (byte, byte, byte, byte) Heroi(int x, int y)
    {
        float hx = x + 0.5f - 16, hy = y + 0.5f - 12;
        if (hx * hx + hy * hy <= 81) return (y < 11 && MathF.Abs(hx) < 8) ? Pix(70, 46, 28) : Pix(242, 202, 162);   // cabeça + cabelo
        if (x >= 8 && x < 24 && y >= 22 && y < 42) return Pix(255, 122, 47);                                         // corpo
        if (((x >= 10 && x < 14) || (x >= 18 && x < 22)) && y >= 42) return Pix(40, 44, 58);                         // pernas
        return Pix(0, 0, 0, 0);
    }

    static void Png(string caminho, int w, int h, Func<int, int, (byte r, byte g, byte b, byte a)> pixel)
    {
        var dados = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var (r, g, b, a) = pixel(x, y);
                int i = (y * w + x) * 4;
                dados[i] = r; dados[i + 1] = g; dados[i + 2] = b; dados[i + 3] = a;
            }
        using var fs = File.Create(caminho);
        new ImageWriter().WritePng(dados, w, h, ColorComponents.RedGreenBlueAlpha, fs);
    }
}
