using System.Numerics;
using System.Reflection;
using ImGuiNET;

namespace KryVo.Editor;

public sealed unsafe partial class App
{
    string _filtroComponente = "";

    void DesenharInspetor(Vector2 pos, Vector2 tam)
    {
        if (Painel("Inspetor", pos, tam))
        {
            var e = Sel;
            Titulo(e == null ? "Inspetor · Cena" : "Inspetor");
            if (e == null)
            {
                ImGui.BeginChild("##inspCena", Vector2.Zero, ImGuiChildFlags.None);
                InspetorCena();
                ImGui.EndChild();
            }
            else
            {
                ImGui.BeginChild("##insp", Vector2.Zero, ImGuiChildFlags.None);
                Cabecalho(e);
                TransformUI(e);
                for (int i = 0; i < e.Componentes.Count; i++)
                {
                    if (!ComponenteUI(e, e.Componentes[i], i)) { i--; }
                }
                ImGui.Spacing();
                AdicionarComponente(e);
                ImGui.EndChild();
            }
        }
        ImGui.End();
    }

    // ---------------- configurações da cena (quando nada está selecionado) ----------------
    bool Deslizar(string rotulo, ref float v, float min, float max, string? dica = null, string fmt = "%.2f")
    {
        Rotulo(rotulo, dica);
        bool m = ImGui.SliderFloat("##" + rotulo, ref v, min, max, fmt);
        if (ImGui.IsItemDeactivatedAfterEdit()) Commit();
        return m;
    }

    bool Marcar(string rotulo, ref bool v, string? dica = null)
    {
        Rotulo(rotulo, dica);
        bool m = ImGui.Checkbox("##" + rotulo, ref v);
        if (m) Commit();
        return m;
    }

    bool CorEdit(string rotulo, ref Vector3 v)
    {
        Rotulo(rotulo);
        bool m = ImGui.ColorEdit3("##" + rotulo, ref v, ImGuiColorEditFlags.NoInputs);
        if (ImGui.IsItemDeactivatedAfterEdit()) Commit();
        return m;
    }

    void InspetorCena()
    {
        ImGui.TextDisabled("Nada selecionado: estas são as configurações da cena.");
        ImGui.Spacing();

        if (ImGui.CollapsingHeader("Ambiente", ImGuiTreeNodeFlags.DefaultOpen))
        {
            var ceu = Cena.CorCeu; if (CorEdit("Céu", ref ceu)) Cena.CorCeu = ceu;
            var amb = Cena.CorAmbiente; if (CorEdit("Luz ambiente", ref amb)) Cena.CorAmbiente = amb;
            bool som = Cena.Sombras; if (Marcar("Sombras", ref som, "Sombras da luz direcional")) Cena.Sombras = som;
            float neb = Cena.NeblinaDensidade; if (Deslizar("Neblina", ref neb, 0, 0.15f, "0 = sem neblina", "%.3f")) Cena.NeblinaDensidade = neb;
            var cn = Cena.CorNeblina; if (CorEdit("Cor da neblina", ref cn)) Cena.CorNeblina = cn;
        }

        var p = Cena.Pos;
        if (ImGui.CollapsingHeader("Pós-processamento", ImGuiTreeNodeFlags.DefaultOpen))
        {
            Marcar("Ativo", ref p.Ativo, "Liga/desliga todos os efeitos abaixo");
            ImGui.BeginDisabled(!p.Ativo);
            Deslizar("Exposição", ref p.Exposicao, 0.2f, 3f, "Brilho geral antes do tonemap");
            Marcar("Tonemap ACES", ref p.Tonemap, "Curva de cinema: realces suaves em vez de estourar em branco");
            Marcar("Bloom", ref p.Bloom, "Brilho que vaza de áreas muito claras ou emissivas");
            ImGui.BeginDisabled(!p.Bloom);
            Deslizar("Intensidade", ref p.BloomIntensidade, 0, 2f);
            Deslizar("Limiar", ref p.BloomLimiar, 0.2f, 3f, "Acima deste brilho a luz começa a vazar");
            ImGui.EndDisabled();
            Deslizar("Vinheta", ref p.Vinheta, 0, 1f, "Escurece os cantos da imagem");
            Deslizar("Saturação", ref p.Saturacao, 0, 2f);
            Deslizar("Contraste", ref p.Contraste, 0.5f, 1.5f);
            if (ImGui.Button("Restaurar padrão")) { var d = new ConfigPosProcesso(); foreach (var f in typeof(ConfigPosProcesso).GetFields()) f.SetValue(p, f.GetValue(d)); Commit(); }
            ImGui.EndDisabled();
        }

        ImGui.Spacing();
        ImGui.TextColored(Tema.Suave, "Dica: selecione um objeto para editá-lo.\nCtrl+P abre a paleta de comandos.");
    }

    static uint CorCabecalho(Componente c) => c switch
    {
        MeshRenderer or SpriteRenderer => 0xFF7a4a2f,       // azul (ABGR)
        Luz => 0xFF2f6a7a,                                    // amarelo
        Camera => 0xFF6a4f4a,                                 // cinza-azulado
        Script => 0xFF456a2f,                                 // verde
        _ => 0xFF3a3f4a,
    };

    void Cabecalho(Entidade e)
    {
        bool ativa = e.Ativa;
        if (ImGui.Checkbox("##ativa", ref ativa)) { e.Ativa = ativa; Commit(); }
        ImGui.SameLine();
        string nome = e.Nome;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.InputText("##nome", ref nome, 80)) e.Nome = nome;
        if (ImGui.IsItemDeactivatedAfterEdit()) Commit();
        ImGui.Spacing();
    }

    void Rotulo(string texto, string? dica = null)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Tema.Suave, texto);
        if (dica != null && ImGui.IsItemHovered()) ImGui.SetTooltip(dica);
        ImGui.SameLine(112);
        ImGui.SetNextItemWidth(-1);
    }

    void TransformUI(Entidade e)
    {
        if (!ImGui.CollapsingHeader("Transform", ImGuiTreeNodeFlags.DefaultOpen)) return;
        var p = e.Posicao; Rotulo("Posição");
        if (ImGui.DragFloat3("##pos", ref p, 0.05f)) e.Posicao = p;
        if (ImGui.IsItemDeactivatedAfterEdit()) Commit();
        var r = e.Rotacao; Rotulo("Rotação");
        if (ImGui.DragFloat3("##rot", ref r, 0.5f)) e.Rotacao = r;
        if (ImGui.IsItemDeactivatedAfterEdit()) Commit();
        var s = e.Escala; Rotulo("Escala");
        if (ImGui.DragFloat3("##esc", ref s, 0.02f)) e.Escala = s;
        if (ImGui.IsItemDeactivatedAfterEdit()) Commit();
    }

    /// <summary>Desenha um componente. Retorna false se ele foi removido.</summary>
    bool ComponenteUI(Entidade e, Componente c, int idx)
    {
        ImGui.PushID(idx);
        var tipo = c.GetType();
        bool script = c is Script;
        string titulo = (script ? "Script · " : "") + tipo.Name;
        ImGui.PushStyleColor(ImGuiCol.Header, CorCabecalho(c));
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, CorCabecalho(c) + 0x00101010);
        bool aberto = ImGui.CollapsingHeader(titulo + "###h", ImGuiTreeNodeFlags.DefaultOpen | ImGuiTreeNodeFlags.AllowOverlap);
        ImGui.PopStyleColor(2);
        ImGui.SameLine(ImGui.GetContentRegionMax().X - 24);
        if (ImGui.SmallButton("x")) { e.Remover(c); Commit(); ImGui.PopID(); return false; }
        if (aberto)
        {
            bool at = c.Ativo;
            Rotulo("Ativo"); if (ImGui.Checkbox("##at", ref at)) { c.Ativo = at; Commit(); }
            foreach (var f in Campos.De(tipo)) CampoUI(c, f);
        }
        ImGui.PopID();
        return true;
    }

    void CampoUI(Componente c, FieldInfo f)
    {
        var a = f.GetCustomAttribute<CampoAttribute>()!;
        object? v = f.GetValue(c);
        float min = float.IsNaN(a.Min) ? 0 : a.Min, max = float.IsNaN(a.Max) ? 0 : a.Max;
        bool mudou = false, soltou = false;
        ImGui.PushID(f.Name);
        Rotulo(f.Name, a.Dica);
        switch (v)
        {
            case bool b: mudou = ImGui.Checkbox("##v", ref b); v = b; break;
            case int i: mudou = ImGui.DragInt("##v", ref i, 1, (int)min, (int)max); v = i; break;
            case float x: mudou = ImGui.DragFloat("##v", ref x, a.Passo, min, max); v = x; break;
            case string s:
                mudou = ImGui.InputText("##v", ref s, 260);
                if (f.Name == "Textura" && ImGui.BeginDragDropTarget())
                {
                    if (ImGui.AcceptDragDropPayload("ASSET").NativePtr != null && _dragAsset != null) { s = _dragAsset; mudou = true; soltou = true; }
                    ImGui.EndDragDropTarget();
                }
                v = s; break;
            case Vector2 v2: mudou = ImGui.DragFloat2("##v", ref v2, a.Passo, min, max); v = v2; break;
            case Vector3 v3: mudou = ImGui.DragFloat3("##v", ref v3, a.Passo, min, max); v = v3; break;
            case Vector4 v4:
                mudou = f.Name.StartsWith("Cor") ? ImGui.ColorEdit4("##v", ref v4) : ImGui.DragFloat4("##v", ref v4, a.Passo, min, max); v = v4; break;
            case Enum en:
                var nomes = Enum.GetNames(en.GetType());
                int idx = Array.IndexOf(nomes, en.ToString());
                mudou = ImGui.Combo("##v", ref idx, nomes, nomes.Length);
                if (mudou) v = Enum.Parse(en.GetType(), nomes[idx]);
                break;
            default: ImGui.TextDisabled("(tipo não suportado)"); break;
        }
        if (mudou && v != null) f.SetValue(c, v);
        if (ImGui.IsItemDeactivatedAfterEdit() || soltou || (mudou && v is bool or Enum)) Commit();
        ImGui.PopID();
    }

    void AdicionarComponente(Entidade e)
    {
        float w = ImGui.GetContentRegionAvail().X;
        if (ImGui.Button("+ Adicionar componente", new Vector2(w, 0))) { ImGui.OpenPopup("addcomp"); _filtroComponente = ""; }
        if (ImGui.BeginPopup("addcomp"))
        {
            ImGui.SetNextItemWidth(220);
            ImGui.InputTextWithHint("##f", "Buscar...", ref _filtroComponente, 40);
            ImGui.Separator();
            foreach (var (nome, tipo) in Tipos.Todos.OrderBy(k => k.Key))
            {
                if (_filtroComponente != "" && !nome.Contains(_filtroComponente, StringComparison.OrdinalIgnoreCase)) continue;
                if (e.Get(tipo) != null && !typeof(Script).IsAssignableFrom(tipo)) continue; // 1 por tipo (exceto scripts)
                if (ImGui.Selectable((typeof(Script).IsAssignableFrom(tipo) ? "Script · " : "") + nome)) { e.Add(tipo); Commit(); ImGui.CloseCurrentPopup(); }
            }
            ImGui.EndPopup();
        }
    }
}
