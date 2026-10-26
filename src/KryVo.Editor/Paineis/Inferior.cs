using System.Numerics;
using ImGuiNET;

namespace KryVo.Editor;

/// <summary>Painel inferior com abas: Projeto (assets) e Console.</summary>
public sealed unsafe partial class App
{
    void DesenharInferior(Vector2 pos, Vector2 tam)
    {
        if (Painel("Inferior", pos, tam))
        {
            int erros; lock (Log.Linhas) erros = Log.Linhas.Count(l => l.Erro);
            if (ImGui.BeginTabBar("##abas"))
            {
                if (ImGui.BeginTabItem("Projeto")) { ConteudoProjeto(); ImGui.EndTabItem(); }

                if (erros > 0) ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1, 0.5f, 0.5f, 1));
                bool abaConsole = ImGui.BeginTabItem(erros > 0 ? $"Console ({erros} erros)###console" : "Console###console");
                if (erros > 0) ImGui.PopStyleColor();
                if (abaConsole) { ConteudoConsole(); ImGui.EndTabItem(); }
                ImGui.EndTabBar();
            }
        }
        ImGui.End();
    }

    void ConteudoConsole()
    {
        if (ImGui.SmallButton("limpar")) lock (Log.Linhas) Log.Linhas.Clear();
        ImGui.BeginChild("##log", Vector2.Zero, ImGuiChildFlags.None);
        lock (Log.Linhas)
        {
            foreach (var l in Log.Linhas)
                ImGui.TextColored(l.Erro ? new Vector4(1, 0.45f, 0.45f, 1) : new Vector4(0.84f, 0.86f, 0.89f, 1), $"{l.Hora:HH:mm:ss}  {l.Texto}");
            if (Log.Linhas.Count != _logVisto) { ImGui.SetScrollHereY(1); _logVisto = Log.Linhas.Count; }
        }
        ImGui.EndChild();
    }
}
