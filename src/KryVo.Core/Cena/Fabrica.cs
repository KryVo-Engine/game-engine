using System.Numerics;

namespace KryVo;

/// <summary>Cria objetos prontos (menu "Adicionar").</summary>
public static class Fabrica
{
    public static readonly string[] Tipos3D = { "Cubo", "Esfera", "Cilindro", "Plano" };

    public static Entidade Criar(string tipo)
    {
        var e = new Entidade(tipo);
        switch (tipo)
        {
            case "Cubo": e.Add<MeshRenderer>().Malha = Malha.Cubo; break;
            case "Esfera": e.Add<MeshRenderer>().Malha = Malha.Esfera; break;
            case "Cilindro": e.Add<MeshRenderer>().Malha = Malha.Cilindro; break;
            case "Plano": e.Add<MeshRenderer>().Malha = Malha.Plano; break;
            case "Sprite": e.Add<SpriteRenderer>(); break;
            case "Luz Direcional":
                e.Posicao = new(0, 8, 0); e.Rotacao = new(-50, -30, 0); e.Add<Luz>(); break;
            case "Luz Pontual":
                e.Posicao = new(0, 3, 0); { var l = e.Add<Luz>(); l.Tipo = TipoLuz.Pontual; l.Intensidade = 2; l.Alcance = 10; } break;
            case "Camera 3D":
                e.Nome = "Câmera 3D"; e.Posicao = new(0, 4.5f, 13); e.Rotacao = new(-15, 0, 0); e.Add<Camera>(); break;
            case "Camera 2D":
                e.Nome = "Câmera 2D"; e.Posicao = new(0, 0, 10); { var c = e.Add<Camera>(); c.Projecao = Projecao.Ortografica; } break;
        }
        return e;
    }

    public static readonly string[] MenuAdicionar =
        { "Cubo", "Esfera", "Cilindro", "Plano", "-", "Sprite", "-", "Luz Direcional", "Luz Pontual", "-", "Camera 3D", "Camera 2D", "-", "Vazio" };
}
