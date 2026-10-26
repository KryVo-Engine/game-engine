using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace KryVo;

/// <summary>Cena &lt;-&gt; JSON. Salva Transform + todos os campos [Campo] de cada componente.</summary>
public static class Serializacao
{
    static JsonArray Arr(params float[] v) { var a = new JsonArray(); foreach (var x in v) a.Add(JsonValue.Create(x)); return a; }
    static float[] Floats(JsonNode? n) => n is JsonArray a ? a.Select(x => x!.GetValue<float>()).ToArray() : Array.Empty<float>();

    static JsonNode? Escrever(object? v) => v switch
    {
        null => null,
        bool b => JsonValue.Create(b),
        int i => JsonValue.Create(i),
        float f => JsonValue.Create(f),
        string s => JsonValue.Create(s),
        Enum e => JsonValue.Create(e.ToString()),
        Vector2 a => Arr(a.X, a.Y),
        Vector3 a => Arr(a.X, a.Y, a.Z),
        Vector4 a => Arr(a.X, a.Y, a.Z, a.W),
        _ => null,
    };

    static object? Ler(JsonNode? n, Type t)
    {
        if (n == null) return null;
        if (t == typeof(bool)) return n.GetValue<bool>();
        if (t == typeof(int)) return n.GetValue<int>();
        if (t == typeof(float)) return n.GetValue<float>();
        if (t == typeof(string)) return n.GetValue<string>();
        if (t.IsEnum) return Enum.TryParse(t, n.GetValue<string>(), out var e) ? e : null;
        var f = Floats(n);
        if (t == typeof(Vector2) && f.Length >= 2) return new Vector2(f[0], f[1]);
        if (t == typeof(Vector3) && f.Length >= 3) return new Vector3(f[0], f[1], f[2]);
        if (t == typeof(Vector4) && f.Length >= 4) return new Vector4(f[0], f[1], f[2], f[3]);
        return null;
    }

    // objetos de configuração simples (campos públicos): ConfigPosProcesso etc.
    static JsonObject ObjetoParaJson(object o)
    {
        var j = new JsonObject();
        foreach (var f in o.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)) j[f.Name] = Escrever(f.GetValue(o));
        return j;
    }

    static void JsonParaObjeto(JsonNode? n, object o)
    {
        if (n is not JsonObject j) return;
        foreach (var f in o.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            if (j.TryGetPropertyValue(f.Name, out var v) && Ler(v, f.FieldType) is { } val) f.SetValue(o, val);
    }

    public static string Salvar(Cena cena)
    {
        var ents = new JsonArray();
        foreach (var e in cena.Todas())
        {
            var comps = new JsonArray();
            foreach (var c in e.Componentes)
            {
                var campos = new JsonObject();
                foreach (var f in Campos.De(c.GetType())) campos[f.Name] = Escrever(f.GetValue(c));
                comps.Add(new JsonObject { ["tipo"] = c.GetType().Name, ["ativo"] = c.Ativo, ["campos"] = campos });
            }
            ents.Add(new JsonObject
            {
                ["id"] = e.Id, ["nome"] = e.Nome, ["pai"] = e.Pai?.Id,
                ["pos"] = Escrever(e.Posicao), ["rot"] = Escrever(e.Rotacao), ["esc"] = Escrever(e.Escala),
                ["ativa"] = e.Ativa, ["componentes"] = comps,
            });
        }
        var raiz = new JsonObject
        {
            ["formato"] = "kryvo-cena", ["versao"] = 1,
            ["config"] = new JsonObject
            {
                ["ceu"] = Escrever(cena.CorCeu), ["ambiente"] = Escrever(cena.CorAmbiente), ["sombras"] = cena.Sombras,
                ["neblina"] = cena.NeblinaDensidade, ["corNeblina"] = Escrever(cena.CorNeblina),
                ["posProcesso"] = ObjetoParaJson(cena.Pos),
            },
            ["entidades"] = ents,
        };
        return raiz.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    public static Cena Carregar(string json)
    {
        var raiz = JsonNode.Parse(json)!.AsObject();
        if (raiz["formato"]?.GetValue<string>() != "kryvo-cena") throw new InvalidDataException("Arquivo não é uma cena da KryVo.");
        var cena = new Cena();
        if (raiz["config"] is JsonObject cfg)
        {
            if (Ler(cfg["ceu"], typeof(Vector3)) is Vector3 ceu) cena.CorCeu = ceu;
            if (Ler(cfg["ambiente"], typeof(Vector3)) is Vector3 amb) cena.CorAmbiente = amb;
            cena.Sombras = cfg["sombras"]?.GetValue<bool>() ?? true;
            cena.NeblinaDensidade = cfg["neblina"]?.GetValue<float>() ?? 0;
            if (Ler(cfg["corNeblina"], typeof(Vector3)) is Vector3 cn) cena.CorNeblina = cn;
            JsonParaObjeto(cfg["posProcesso"], cena.Pos);
        }
        var porId = new Dictionary<int, Entidade>();
        foreach (var n in raiz["entidades"]!.AsArray())
        {
            var o = n!.AsObject();
            var e = new Entidade(o["nome"]!.GetValue<string>()) { Id = o["id"]!.GetValue<int>() };
            Entidade.GarantirId(e.Id);
            e.Posicao = (Vector3)(Ler(o["pos"], typeof(Vector3)) ?? Vector3.Zero);
            e.Rotacao = (Vector3)(Ler(o["rot"], typeof(Vector3)) ?? Vector3.Zero);
            e.Escala = (Vector3)(Ler(o["esc"], typeof(Vector3)) ?? Vector3.One);
            e.Ativa = o["ativa"]?.GetValue<bool>() ?? true;
            foreach (var cn in o["componentes"]!.AsArray())
            {
                var co = cn!.AsObject();
                var nome = co["tipo"]!.GetValue<string>();
                var tipo = Tipos.Achar(nome);
                if (tipo == null) { Log.Erro($"Componente '{nome}' não encontrado (script removido?) em '{e.Nome}'."); continue; }
                var c = e.Add(tipo);
                c.Ativo = co["ativo"]?.GetValue<bool>() ?? true;
                if (co["campos"] is JsonObject campos)
                    foreach (var f in Campos.De(tipo))
                        if (campos.TryGetPropertyValue(f.Name, out var v) && Ler(v, f.FieldType) is { } val) f.SetValue(c, val);
            }
            porId[e.Id] = e;
            Entidade? pai = o["pai"] is JsonNode p && porId.TryGetValue(p.GetValue<int>(), out var pe) ? pe : null;
            cena.Adicionar(e, pai);
        }
        return cena;
    }
}
