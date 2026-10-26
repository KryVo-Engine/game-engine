namespace KryVo;

/// <summary>
/// O projeto (jogo) aberto. Estrutura:
///   &lt;Raiz&gt;/Assets/Cenas · Sprites · Audio …
/// Caminhos de assets guardados nas cenas são RELATIVOS a Assets/ (ex.: "Sprites/heroi.png"),
/// assim o projeto continua funcionando se a pasta for movida ou copiada.
/// </summary>
public static class Projeto
{
    public static readonly string[] PastasPadrao = { "Cenas", "Sprites", "Audio" };

    public static string Raiz { get; private set; } = "";
    public static string Assets => Path.Combine(Raiz, "Assets");
    public static string PastaCenas => Path.Combine(Assets, "Cenas");

    public static void Abrir(string raiz)
    {
        Raiz = Path.GetFullPath(raiz);
        foreach (var p in PastasPadrao) Directory.CreateDirectory(Path.Combine(Assets, p));
    }

    /// <summary>Acha a pasta do jogo: argumento explícito, ou a 1ª pasta dentro de "games/" acima do executável.</summary>
    public static string Localizar(string? argumento)
    {
        if (!string.IsNullOrWhiteSpace(argumento)) return argumento;
        foreach (var inicio in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            for (var d = new DirectoryInfo(inicio); d != null; d = d.Parent)
            {
                var jogos = Path.Combine(d.FullName, "games");
                if (!Directory.Exists(jogos)) continue;
                var primeiro = Directory.GetDirectories(jogos).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
                if (primeiro != null) return primeiro;
            }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "KryVo", "Projeto");
    }

    /// <summary>Caminho de asset (relativo a Assets/ ou absoluto) → caminho no disco.</summary>
    public static string Resolver(string caminho) =>
        Path.IsPathRooted(caminho) ? caminho : Path.Combine(Assets, caminho.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>Caminho no disco → caminho relativo a Assets/ (com "/").</summary>
    public static string Relativo(string absoluto) => Path.GetRelativePath(Assets, absoluto).Replace('\\', '/');
}
