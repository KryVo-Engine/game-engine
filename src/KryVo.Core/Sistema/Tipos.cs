using System.Reflection;

namespace KryVo;

/// <summary>Registro dos tipos de componente disponíveis (embutidos + scripts do jogo).</summary>
public static class Tipos
{
    static Dictionary<string, Type>? _mapa;

    // Quando um assembly novo carrega (o do jogo, ou um script recarregado), a lista é refeita na próxima consulta.
    static Tipos() => AppDomain.CurrentDomain.AssemblyLoad += (_, _) => _mapa = null;

    public static IReadOnlyDictionary<string, Type> Todos => _mapa ??= Varrer();
    public static void Invalidar() => _mapa = null;
    public static Type? Achar(string nome) => Todos.TryGetValue(nome, out var t) ? t : null;

    static Dictionary<string, Type> Varrer()
    {
        var map = new Dictionary<string, Type>();
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] tipos;
            try { tipos = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { tipos = e.Types.Where(t => t != null).ToArray()!; }
            foreach (var t in tipos)
                if (!t.IsAbstract && t.IsSubclassOf(typeof(Componente)) && t.IsPublic) map[t.Name] = t;
        }
        return map;
    }
}
