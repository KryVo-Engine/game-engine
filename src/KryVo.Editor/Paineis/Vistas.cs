using System.Numerics;
using ImGuiNET;
using KryVo.Render;

namespace KryVo.Editor;

/// <summary>
/// A área central tem duas vistas, como nas engines profissionais:
///   Cena  = câmera do editor (livre), com grade e gizmos, para montar o mundo;
///   Jogo  = o que a Câmera do jogo enxerga, com pós-processamento. Funciona mesmo sem apertar Play (pré-visualização).
/// "Dividido" mostra as duas lado a lado, ideal durante o Play.
/// </summary>
public sealed unsafe partial class App
{
    enum Vista { Cena, Jogo, Dividido }
    Vista _vista = Vista.Dividido;

    void DesenharVistas(Vector2 pos, Vector2 tam)
    {
        DesenharCabecalhoVistas(pos, new Vector2(tam.X, AltCabVistas));
        var p = pos + new Vector2(0, AltCabVistas);
        var t = new Vector2(tam.X, tam.Y - AltCabVistas);
        switch (_vista)
        {
            case Vista.Cena: DesenharVistaCena(p, t); break;
            case Vista.Jogo: DesenharVistaJogo(p, t); break;
            default:
                float metade = MathF.Floor(t.X / 2);
                DesenharVistaCena(p, new Vector2(metade, t.Y));
                DesenharVistaJogo(p + new Vector2(metade, 0), new Vector2(t.X - metade, t.Y));
                break;
        }
    }

    void DesenharCabecalhoVistas(Vector2 pos, Vector2 tam)
    {
        if (Painel("##cabVistas", pos, tam, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            ImGui.SetCursorPosY(4);
            int v = (int)_vista;
            if (Segmento(new[] { "Cena", "Jogo", "Cena + Jogo" }, ref v,
                new[] { "Vista de edição, câmera livre (1)", "O que a câmera do jogo enxerga (2)", "As duas lado a lado (3)" })) _vista = (Vista)v;

            Separador();
            if (Alternavel("Grade", _mostrarGrade)) _mostrarGrade = !_mostrarGrade; Dica("Mostrar a grade na Cena");
            ImGui.SameLine(0, 4);
            if (Alternavel("Gizmos", _mostrarGizmos)) _mostrarGizmos = !_mostrarGizmos; Dica("Mostrar ícones de luz/câmera e a ferramenta de mover");
            ImGui.SameLine(0, 4);
            if (Alternavel("Sombras", Cena.Sombras)) { Cena.Sombras = !Cena.Sombras; Commit(); }
            ImGui.SameLine(0, 4);
            if (Alternavel("Pós-proc.", Cena.Pos.Ativo)) { Cena.Pos.Ativo = !Cena.Pos.Ativo; Commit(); }
            Dica("Pós-processamento: bloom, tonemap, vinheta. Ajuste em Cena > Inspetor (clique no vazio)");

            ImGui.SameLine(ImGui.GetWindowWidth() - 150);
            if (ImGui.Button("Focar (F)")) Focar(); Dica("Centraliza a Cena no objeto selecionado");
        }
        ImGui.End();
    }

    /// <summary>Ponto do chão (y=0) para onde a câmera olha — centro da área de sombras do jogo.</summary>
    static Vector3 CentroSombraJogo(in DadosCamera c)
    {
        var f = Vector3.Normalize(Mat.Direcao(Mat.Inversa(c.View), -Vector3.UnitZ));
        if (f.Y < -0.05f) { var p = c.Pos + f * Math.Min(-c.Pos.Y / f.Y, 80); return new Vector3(p.X, 0, p.Z); }
        return new Vector3(c.Pos.X, 0, c.Pos.Z);
    }

    void DesenharVistaJogo(Vector2 pos, Vector2 tam)
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        if (Painel("Jogo", pos, tam, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            var avail = ImGui.GetContentRegionAvail();
            int w = Math.Max(1, (int)avail.X), h = Math.Max(1, (int)avail.Y);
            var origem = ImGui.GetCursorScreenPos();
            var dl = ImGui.GetWindowDrawList();

            if (CameraDoJogo(w / (float)h) is { } cam)
            {
                _alvoJogo.Redimensionar(w, h);
                _render.Renderizar(Cena, cam, _alvoJogo, new OpcoesRender { CentroSombra = CentroSombraJogo(cam) });
                ImGui.Image((IntPtr)_alvoJogo.Cor, new Vector2(w, h), new Vector2(0, 1), new Vector2(1, 0));
                if (ImGui.IsItemHovered()) Input.Mouse = ImGui.GetIO().MousePos - origem;

                string txt = _jogando ? (_pausado ? "JOGO · pausado" : "JOGO · ao vivo") : "JOGO · pré-visualização (Play para executar)";
                var tsz = ImGui.CalcTextSize(txt);
                dl.AddRectFilled(origem + new Vector2(8, 8), origem + new Vector2(20, 12) + tsz, 0xAA000000, 4);
                dl.AddText(origem + new Vector2(14, 10), _jogando ? Cor(0xff7a2f) : 0xFFE5E7EB, txt);
            }
            else
            {
                dl.AddRectFilled(origem, origem + new Vector2(w, h), Cor(0x14161b));
                ImGui.Dummy(new Vector2(w, h));
                const string a = "Nenhuma câmera ativa na cena";
                const string b = "A vista de Jogo mostra o que a câmera do jogo enxerga.";
                var c = origem + new Vector2(w, h) / 2;
                dl.AddText(c - new Vector2(ImGui.CalcTextSize(a).X / 2, 42), Cor(0xd7dae2), a);
                dl.AddText(c - new Vector2(ImGui.CalcTextSize(b).X / 2, 18), Cor(0x8b92a3), b);
                ImGui.SetCursorScreenPos(c + new Vector2(-150, 14));
                if (ImGui.Button("Criar câmera 3D", new Vector2(142, 0))) Adicionar("Camera 3D");
                ImGui.SameLine(); if (ImGui.Button("Criar câmera 2D", new Vector2(142, 0))) Adicionar("Camera 2D");
            }
            if (_jogando) dl.AddRect(origem, origem + new Vector2(w, h), ImGui.ColorConvertFloat4ToU32(Tema.Brasa), 0, ImDrawFlags.None, 3);
        }
        ImGui.End();
        ImGui.PopStyleVar();
    }
}
