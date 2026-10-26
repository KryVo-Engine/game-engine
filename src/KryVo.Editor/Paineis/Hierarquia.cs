using System.Numerics;
using ImGuiNET;

namespace KryVo.Editor;

/// <summary>Painel Hierarquia: árvore de objetos com busca, tags por tipo, arrastar para reparentar e menu de contexto.</summary>
public sealed unsafe partial class App
{
    string _filtroHierarquia = "";
    int _dragId = -1;
    string _renomearTxt = "";

    void IniciarRenomear(Entidade e) { _selId = e.Id; _renomearTxt = e.Nome; _abrirRenomear = true; }

    void DesenharHierarquia(Vector2 pos, Vector2 tam)
    {
        if (Painel("Hierarquia", pos, tam))
        {
            Titulo($"Hierarquia  ({Cena.Todas().Count()})");
            ImGui.SetNextItemWidth(tam.X - 100);
            ImGui.InputTextWithHint("##filtro", "Buscar...", ref _filtroHierarquia, 64);
            ImGui.SameLine();
            if (ImGui.Button("+ Novo")) ImGui.OpenPopup("add");
            if (ImGui.BeginPopup("add")) { MenuAdicionar(); ImGui.EndPopup(); }

            ImGui.BeginChild("##arvore", Vector2.Zero, ImGuiChildFlags.None);
            if (!Cena.Raizes.Any()) ImGui.TextDisabled("Cena vazia. Use \"+ Novo\" ou Ctrl+P.");
            foreach (var r in Cena.Raizes.ToArray()) NoHierarquia(r);
            // soltar no espaço vazio = virar raiz
            ImGui.Dummy(new Vector2(ImGui.GetContentRegionAvail().X, Math.Max(24, ImGui.GetContentRegionAvail().Y)));
            if (ImGui.BeginDragDropTarget())
            {
                if (ImGui.AcceptDragDropPayload("ENT").NativePtr != null && Cena.Achar(_dragId) is { } d && Cena.Reparentar(d, null)) Commit();
                ImGui.EndDragDropTarget();
            }
            if (ImGui.IsItemClicked()) Selecionar(null);
            ImGui.EndChild();
        }
        ImGui.End();
    }

    bool CasaFiltro(Entidade e) =>
        _filtroHierarquia == "" || e.Nome.Contains(_filtroHierarquia, StringComparison.OrdinalIgnoreCase) || e.Filhos.Any(CasaFiltro);

    static uint CorTag(string t) => t switch
    {
        "MESH" => Cor(0x5b8def), "SPRITE" => Cor(0x3fc1b0), "LUZ" => Cor(0xe8c64a), "CAM" => Cor(0xa0a8c0),
        "C#" => Cor(0x4fb477), "FIS" => Cor(0xd9825b), _ => Cor(0x8b92a3),
    };

    static IEnumerable<string> Tags(Entidade e)
    {
        if (e.Get<MeshRenderer>() != null) yield return "MESH";
        if (e.Get<SpriteRenderer>() != null) yield return "SPRITE";
        if (e.Get<Luz>() != null) yield return "LUZ";
        if (e.Get<Camera>() != null) yield return "CAM";
        if (e.Componentes.OfType<Script>().Any()) yield return "C#";
    }

    void NoHierarquia(Entidade e)
    {
        if (!CasaFiltro(e)) return;
        var flags = ImGuiTreeNodeFlags.OpenOnArrow | ImGuiTreeNodeFlags.SpanAvailWidth | ImGuiTreeNodeFlags.DefaultOpen;
        if (e.Filhos.Count == 0) flags |= ImGuiTreeNodeFlags.Leaf;
        if (e.Id == _selId) flags |= ImGuiTreeNodeFlags.Selected;
        ImGui.PushID(e.Id);
        if (!e.Ativa) ImGui.PushStyleColor(ImGuiCol.Text, Tema.Suave);
        if (e.Filhos.Count > 8) ImGui.SetNextItemOpen(false, ImGuiCond.Once);   // grupos grandes começam fechados
        bool aberto = ImGui.TreeNodeEx(e.Nome, flags);
        if (!e.Ativa) ImGui.PopStyleColor();

        bool clicado = ImGui.IsItemClicked(ImGuiMouseButton.Left) && !ImGui.IsItemToggledOpen();
        bool duplo = ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);
        var min = ImGui.GetItemRectMin(); var max = ImGui.GetItemRectMax();

        // tags de tipo, alinhadas à direita da linha
        var dl = ImGui.GetWindowDrawList();
        float x = max.X - 8;
        foreach (var t in Tags(e).Reverse())
        {
            var s = ImGui.CalcTextSize(t) * 0.82f;
            x -= s.X + 8;
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 0.82f, new Vector2(x, min.Y + (max.Y - min.Y - s.Y) / 2), CorTag(t), t);
        }

        if (clicado) Selecionar(e);
        if (duplo) { Selecionar(e); if (!_jogando) Focar(); }

        if (ImGui.BeginPopupContextItem())
        {
            Selecionar(e);
            if (ImGui.MenuItem("Renomear", "F2")) IniciarRenomear(e);
            if (ImGui.MenuItem("Duplicar", "Ctrl+D")) Duplicar();
            if (ImGui.MenuItem("Focar na Cena", "F")) Focar();
            if (ImGui.BeginMenu("Adicionar filho"))
            {
                foreach (var t in Fabrica.MenuAdicionar.Where(t => t != "-" && t != "Camera 3D" && t != "Camera 2D"))
                    if (ImGui.MenuItem(t) && !_jogando) { var f = Fabrica.Criar(t); f.Posicao = Vector3.Zero; Cena.Adicionar(f, e); Selecionar(f); Commit(); }
                ImGui.EndMenu();
            }
            ImGui.Separator();
            if (ImGui.MenuItem(e.Ativa ? "Desativar" : "Ativar")) { e.Ativa = !e.Ativa; Commit(); }
            if (ImGui.MenuItem("Excluir", "Del")) Excluir();
            ImGui.EndPopup();
        }
        if (ImGui.BeginDragDropSource())
        {
            _dragId = e.Id; ImGui.SetDragDropPayload("ENT", IntPtr.Zero, 0);
            ImGui.Text(e.Nome); ImGui.EndDragDropSource();
        }
        if (ImGui.BeginDragDropTarget())
        {
            if (ImGui.AcceptDragDropPayload("ENT").NativePtr != null && !_jogando && Cena.Achar(_dragId) is { } d && Cena.Reparentar(d, e)) Commit();
            ImGui.EndDragDropTarget();
        }
        if (aberto) { foreach (var f in e.Filhos.ToArray()) NoHierarquia(f); ImGui.TreePop(); }
        ImGui.PopID();
    }
}
