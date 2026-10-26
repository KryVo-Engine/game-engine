namespace KryVo;

/// <summary>Efeitos de imagem aplicados depois que a cena é desenhada. Salvo junto com a cena.</summary>
public sealed class ConfigPosProcesso
{
    public bool Ativo = true;
    public float Exposicao = 1.0f;          // brilho geral antes do tonemap
    public bool Tonemap = true;             // curva ACES: realces suaves em vez de estourar em branco
    public bool Bloom = true;               // brilho que "vaza" de áreas muito claras / emissivas
    public float BloomIntensidade = 0.35f;
    public float BloomLimiar = 1.0f;        // acima deste brilho começa a vazar
    public float Vinheta = 0.25f;           // escurece os cantos
    public float Saturacao = 1.05f;
    public float Contraste = 1.05f;
}
