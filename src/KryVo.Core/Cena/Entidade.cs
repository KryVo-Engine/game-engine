using System.Numerics;

namespace KryVo;

public sealed class Entidade
{
    static int _proximoId = 1;
    internal static void GarantirId(int visto) => _proximoId = Math.Max(_proximoId, visto + 1);

    public int Id { get; internal set; } = _proximoId++;
    public string Nome;
    public Entidade? Pai { get; internal set; }
    public List<Entidade> Filhos { get; } = new();
    public Vector3 Posicao;
    public Vector3 Rotacao;                 // graus (X=pitch, Y=yaw, Z=roll). Em 2D, só Z importa.
    public Vector3 Escala = Vector3.One;
    public bool Ativa = true;
    public List<Componente> Componentes { get; } = new();

    public Entidade(string nome = "Entidade") { Nome = nome; }

    public T? Get<T>() where T : Componente => Componentes.OfType<T>().FirstOrDefault();
    public Componente? Get(Type t) => Componentes.FirstOrDefault(c => t.IsInstanceOfType(c));

    public T Add<T>() where T : Componente, new() => (T)Add(typeof(T));
    public Componente Add(Type t)
    {
        var c = (Componente)Activator.CreateInstance(t)!;
        c.Entidade = this;
        Componentes.Add(c);
        return c;
    }
    public void Remover(Componente c) => Componentes.Remove(c);

    public Matrix4x4 MatrizLocal => Mat.Trs(Posicao, Rotacao, Escala);
    public Matrix4x4 MatrizMundo => Pai != null ? MatrizLocal * Pai.MatrizMundo : MatrizLocal;

    public Vector3 PosicaoMundo
    {
        get { var m = MatrizMundo; return new Vector3(m.M41, m.M42, m.M43); }
        set => Posicao = Pai != null ? Mat.Ponto(Mat.Inversa(Pai.MatrizMundo), value) : value;
    }

    public bool AtivaNaHierarquia => Ativa && (Pai == null || Pai.AtivaNaHierarquia);
    public bool EhDescendenteDe(Entidade outra) { for (var p = Pai; p != null; p = p.Pai) if (p == outra) return true; return false; }
}
