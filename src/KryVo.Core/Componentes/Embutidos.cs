using System.Numerics;

namespace KryVo;

public enum Malha { Cubo, Esfera, Plano, Cilindro }
public enum TipoLuz { Direcional, Pontual }
public enum Projecao { Perspectiva, Ortografica }

/// <summary>Malha 3D com material simples (Blinn-Phong).</summary>
public sealed class MeshRenderer : Componente
{
    [Campo] public Malha Malha = Malha.Cubo;
    [Campo] public Vector4 Cor = new(0.85f, 0.85f, 0.85f, 1);
    [Campo(Min = 1, Max = 256, Passo = 1)] public float Brilho = 32;
    [Campo] public bool SemLuz;
    [Campo] public bool ProjetaSombra = true;
    [Campo(Min = 0, Max = 20, Dica = "Brilho próprio. Acima de 1 faz o bloom do pós-processo vazar luz.")] public float Emissao;
}

/// <summary>Quadro 2D (textura opcional). Funciona na câmera ortográfica e também no mundo 3D.</summary>
public sealed class SpriteRenderer : Componente
{
    [Campo] public Vector4 Cor = Vector4.One;
    [Campo] public Vector2 Tamanho = Vector2.One;
    [Campo(Dica = "Caminho de imagem (png/jpg). Vazio = quadrado colorido.")] public string Textura = "";
    [Campo(Dica = "Maior = desenhado por cima.")] public int Camada;
    [Campo(Dica = "Recebe luz da cena (ambiente, sol e luzes pontuais). Desligado = cor pura.")] public bool Iluminado;
    [Campo(Min = 0, Max = 20, Dica = "Brilho próprio. Acima de 1 faz o bloom vazar luz.")] public float Emissao;
}

public sealed class Luz : Componente
{
    [Campo] public TipoLuz Tipo = TipoLuz.Direcional;
    [Campo] public Vector4 Cor = new(1, 0.96f, 0.88f, 1);
    [Campo(Min = 0, Max = 20)] public float Intensidade = 1.2f;
    [Campo(Min = 0.1f, Max = 200, Passo = 0.5f)] public float Alcance = 12;
}

public sealed class Camera : Componente
{
    [Campo] public Projecao Projecao = Projecao.Perspectiva;
    [Campo(Min = 10, Max = 150, Passo = 1)] public float FOV = 60;
    [Campo(Min = 0.1f, Max = 200, Dica = "Metade da altura visível (modo ortográfico).")] public float TamanhoOrto = 5;
    [Campo(Min = 0.01f, Max = 10, Passo = 0.01f)] public float Near = 0.1f;
    [Campo(Min = 1, Max = 5000, Passo = 10)] public float Far = 500;
}
