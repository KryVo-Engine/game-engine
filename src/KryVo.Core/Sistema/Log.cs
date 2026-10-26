namespace KryVo;

/// <summary>Console da engine. O editor mostra estas linhas no painel Console.</summary>
public static class Log
{
    public record Linha(DateTime Hora, string Texto, bool Erro);

    public static readonly List<Linha> Linhas = new();

    public static void Info(string t) => Adicionar(t, false);
    public static void Erro(string t) => Adicionar(t, true);

    static void Adicionar(string t, bool erro)
    {
        lock (Linhas) { Linhas.Add(new Linha(DateTime.Now, t, erro)); if (Linhas.Count > 500) Linhas.RemoveAt(0); }
        Console.WriteLine((erro ? "[ERRO] " : "") + t);
    }
}
