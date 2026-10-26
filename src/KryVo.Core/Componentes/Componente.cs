namespace KryVo;

/// <summary>Peça de comportamento/dados anexada a uma Entidade.</summary>
public abstract class Componente
{
    public Entidade Entidade { get; internal set; } = null!;
    public bool Ativo = true;

    public virtual void Start() { }
    public virtual void Update(float dt) { }
}

/// <summary>Base dos scripts do jogo. Herde, marque campos com [Campo] e sobrescreva Start/Update.</summary>
public abstract class Script : Componente { }
