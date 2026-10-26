using System.Numerics;

namespace PrimeiroJogo;

public static class Exemplos
{
    static Entidade Mk(Cena s, string tipo, string nome, Vector3 pos, Vector4? cor = null, Vector3? esc = null)
    {
        var e = Fabrica.Criar(tipo);
        e.Nome = nome; e.Posicao = pos;
        if (esc.HasValue) e.Escala = esc.Value;
        if (cor.HasValue) { var m = e.Get<MeshRenderer>(); if (m != null) m.Cor = cor.Value; var sp = e.Get<SpriteRenderer>(); if (sp != null) sp.Cor = cor.Value; }
        return s.Adicionar(e);
    }

    static Vector4 Hex(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1);
    static Vector3 Rgb(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

    /// <summary>Sprite com imagem da pasta Assets (caminho relativo a Assets/) e iluminação ligada.</summary>
    static SpriteRenderer Sprite(Cena s, string nome, string textura, Vector3 pos, Vector2 tamanho, int camada = 0, float emissao = 0)
    {
        var e = Mk(s, "Sprite", nome, pos);
        var sp = e.Get<SpriteRenderer>()!;
        sp.Textura = textura; sp.Tamanho = tamanho; sp.Camada = camada; sp.Iluminado = true; sp.Emissao = emissao;
        return sp;
    }

    // ---------------------------------------------------------------- 3D
    public static Cena Cena3D()
    {
        var s = new Cena { NeblinaDensidade = 0.014f };
        Mk(s, "Cubo", "Chão", new(0, -0.2f, 0), Hex(0x59606b), new(24, 0.4f, 24));
        var esfera = Mk(s, "Esfera", "Esfera", new(0, 1.2f, 0), Hex(0xff7a2f), new(1.4f, 1.4f, 1.4f));
        esfera.Add<Flutuar>(); esfera.Get<MeshRenderer>()!.Emissao = 0.5f;
        Mk(s, "Cubo", "Cubo Giratório", new(-3.2f, 1.2f, 0), Hex(0xe8d44d), new(1.2f, 1.2f, 1.2f)).Add<Girar>().Velocidade = new(30, 60, 0);
        Mk(s, "Cubo", "Caixa", new(3.2f, 0.5f, 0), Hex(0xc9c9d4));
        Mk(s, "Cilindro", "Pilar", new(-6, 1, -2), Hex(0x6be28a), new(1, 2, 1)).Add<DizerOla>().Mensagem = "Pilar pronto!";
        Mk(s, "Sprite", "Sprite no mundo 3D", new(0, 3.2f, -3), Hex(0x4aa8ff), new(2, 2, 1));
        Mk(s, "Luz Direcional", "Sol", new(0, 8, 0));
        var azul = Mk(s, "Luz Pontual", "Luz Azul", new(-3, 3, 3)).Get<Luz>()!; azul.Cor = Hex(0x4aa8ff); azul.Intensidade = 2.5f;
        // lâmpada: esfera pequena MUITO emissiva (>1) — é ela que faz o bloom "vazar" luz
        var lampada = Mk(s, "Esfera", "Lâmpada", new(-3, 3, 3), Hex(0x4aa8ff), new(0.35f, 0.35f, 0.35f)).Get<MeshRenderer>()!;
        lampada.Emissao = 8; lampada.ProjetaSombra = false;
        Mk(s, "Camera 3D", "Câmera Principal", new(0, 4.5f, 13));
        return s;
    }

    // ---------------------------------------------------------------- 2D (top-down simples)
    public static Cena Cena2D()
    {
        var s = new Cena { CorCeu = new(0.09f, 0.1f, 0.14f), CorAmbiente = new(0.55f, 0.57f, 0.68f) };
        s.Pos.Tonemap = false; s.Pos.Vinheta = 0.2f; s.Pos.Contraste = 1f;   // 2D chapado: sem tonemap para manter as cores
        for (int i = -6; i <= 6; i++)
            Mk(s, "Sprite", $"Chão {i}", new(i, -3, 0), Hex(i % 2 == 0 ? 0x3b4252 : 0x434c5e)).Get<SpriteRenderer>()!.Iluminado = true;
        Mk(s, "Sprite", "Plataforma", new(2.5f, -1, 0), Hex(0x5e81ac), new(3, 0.5f, 1)).Get<SpriteRenderer>()!.Iluminado = true;
        var moeda = Mk(s, "Sprite", "Moeda", new(2.5f, 0, 0), Hex(0xebcb8b), new(0.6f, 0.6f, 1));
        moeda.Add<Flutuar>(); moeda.Get<SpriteRenderer>()!.Emissao = 2.2f;     // brilha e faz bloom
        var p = Mk(s, "Sprite", "Jogador", new(-3, -2, 0), Hex(0xff7a2f), new(1, 1.4f, 1));
        p.Get<SpriteRenderer>()!.Camada = 5; p.Get<SpriteRenderer>()!.Iluminado = true;
        p.Add<MoverComTeclado>();
        var estrela = Mk(s, "Sprite", "Estrela", new(-1, 1.5f, 0), Hex(0xa3be8c), new(0.8f, 0.8f, 1));
        estrela.Add<Girar>().Velocidade = new(0, 0, 90);
        Mk(s, "Luz Direcional", "Luz geral", new(0, 8, 0)).Get<Luz>()!.Intensidade = 0.5f;
        var tocha = Mk(s, "Luz Pontual", "Tocha", new(-3, -1.2f, 2)).Get<Luz>()!; tocha.Cor = Hex(0xffa860); tocha.Intensidade = 4; tocha.Alcance = 7;
        Mk(s, "Camera 2D", "Câmera 2D", new(0, 0, 10));
        return s;
    }

    // ---------------------------------------------------------------- isométrico (prévia do estilo do primeiro jogo)
    public static Cena CenaIso()
    {
        var s = new Cena { CorCeu = new(0.06f, 0.07f, 0.11f), CorAmbiente = new(0.5f, 0.53f, 0.7f) };
        s.Pos.BloomIntensidade = 0.55f; s.Pos.Vinheta = 0.4f; s.Pos.Saturacao = 1.1f;

        const int N = 8;
        // grade isométrica: cada losango tem 1 x 0.5 unidades (64x32 pixels). Quem está "atrás" (y maior) é desenhado primeiro.
        Vector3 Iso(float i, float j, float z = 0) => new((i - j) * 0.5f, (i + j) * 0.25f - (N - 1) * 0.25f + z, 0);
        var piso = Mk(s, "Vazio", "Piso", Vector3.Zero);   // agrupa os 64 tiles: a hierarquia fica curta
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
                s.Adicionar(Sprite(s, $"Piso {i},{j}", (i + j) % 3 == 0 ? "Sprites/tile-pedra.png" : "Sprites/tile-grama.png", Iso(i, j), new(1, 0.5f)).Entidade, piso);

        foreach (var (i, j) in new[] { (2, 5), (5, 2), (6, 6) })
            Sprite(s, $"Caixa {i},{j}", "Sprites/caixa.png", Iso(i, j, 0.38f), new(0.75f, 0.75f), camada: 1);

        var heroi = Sprite(s, "Herói", "Sprites/heroi.png", Iso(3, 3, 0.4f), new(0.5f, 0.75f), camada: 1);
        heroi.Entidade.Add<MoverComTeclado>().Velocidade = 2.5f;

        var cristal = Mk(s, "Sprite", "Cristal", Iso(4, 5, 0.35f), Hex(0x5ce1ff), new(0.35f, 0.55f, 1));
        var cs = cristal.Get<SpriteRenderer>()!; cs.Camada = 1; cs.Emissao = 5; cs.Iluminado = true;
        cristal.Add<Flutuar>().Altura = 0.06f;

        var sol = Mk(s, "Luz Direcional", "Luz da lua", new(0, 8, 0)).Get<Luz>()!; sol.Cor = Hex(0x9fb4ff); sol.Intensidade = 0.45f;
        var tocha = Mk(s, "Luz Pontual", "Tocha", Iso(4, 4, 0.5f) + new Vector3(0, 0, 1.5f)).Get<Luz>()!;
        tocha.Cor = Hex(0xffa050); tocha.Intensidade = 2.6f; tocha.Alcance = 4.5f;
        var azul = Mk(s, "Luz Pontual", "Luz do cristal", Iso(4, 5, 0.35f) + new Vector3(0, 0, 1.2f)).Get<Luz>()!;
        azul.Cor = Hex(0x5ce1ff); azul.Intensidade = 3; azul.Alcance = 3;

        var cam = Mk(s, "Camera 2D", "Câmera Isométrica", new(0, 0, 10)).Get<Camera>()!; cam.TamanhoOrto = 3.2f;
        return s;
    }
}
