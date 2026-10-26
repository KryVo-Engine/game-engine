using System.Reflection;

namespace KryVo;

/// <summary>Marca um campo público para aparecer no Inspetor e ser salvo na cena.</summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class CampoAttribute : Attribute
{
    public string? Dica { get; set; }
    public float Min { get; set; } = float.NaN;
    public float Max { get; set; } = float.NaN;
    public float Passo { get; set; } = 0.1f;
}

public static class Campos
{
    public static IEnumerable<FieldInfo> De(Type t) =>
        t.GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.GetCustomAttribute<CampoAttribute>() != null);

    public static void Copiar(Componente de, Componente para)
    {
        para.Ativo = de.Ativo;
        foreach (var f in De(de.GetType())) f.SetValue(para, f.GetValue(de));
    }
}
