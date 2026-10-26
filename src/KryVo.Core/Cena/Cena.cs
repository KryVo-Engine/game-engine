using System.Numerics;

namespace KryVo;

public sealed class Cena
{
    public List<Entidade> Raizes { get; } = new();
    public Vector3 CorCeu = new(0.106f, 0.133f, 0.188f);
    public Vector3 CorAmbiente = new(0.35f, 0.39f, 0.47f);
    public bool Sombras = true;
    public float NeblinaDensidade;                       // 0 = sem neblina
    public Vector3 CorNeblina = new(0.5f, 0.55f, 0.65f);
    public ConfigPosProcesso Pos { get; } = new();

    public IEnumerable<Entidade> Todas()
    {
        static IEnumerable<Entidade> Andar(IEnumerable<Entidade> lista)
        {
            foreach (var e in lista) { yield return e; foreach (var f in Andar(e.Filhos.ToArray())) yield return f; }
        }
        return Andar(Raizes.ToArray());
    }

    public Entidade? Achar(int id) => Todas().FirstOrDefault(e => e.Id == id);

    public Entidade Adicionar(Entidade e, Entidade? pai = null)
    {
        Desanexar(e);
        e.Pai = pai;
        (pai?.Filhos ?? Raizes).Add(e);
        return e;
    }

    void Desanexar(Entidade e)
    {
        (e.Pai?.Filhos ?? Raizes).Remove(e);
        e.Pai = null;
    }

    public void Remover(Entidade e) => Desanexar(e);

    /// <summary>Troca o pai preservando a posição no mundo. Recusa ciclos.</summary>
    public bool Reparentar(Entidade e, Entidade? pai)
    {
        if (pai == e || (pai != null && pai.EhDescendenteDe(e))) return false;
        var mundo = e.PosicaoMundo;
        Adicionar(e, pai);
        e.PosicaoMundo = mundo;
        return true;
    }

    public Entidade Duplicar(Entidade e)
    {
        Entidade Copia(Entidade src, Entidade? pai, bool raiz)
        {
            var n = new Entidade(raiz ? src.Nome + " (cópia)" : src.Nome)
            { Posicao = src.Posicao, Rotacao = src.Rotacao, Escala = src.Escala, Ativa = src.Ativa };
            foreach (var c in src.Componentes)
            {
                var nc = n.Add(c.GetType());
                Campos.Copiar(c, nc);
            }
            Adicionar(n, pai);
            foreach (var f in src.Filhos.ToArray()) Copia(f, n, false);
            return n;
        }
        return Copia(e, e.Pai, true);
    }
}
