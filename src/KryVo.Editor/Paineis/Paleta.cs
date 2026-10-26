using System.Numerics;
using ImGuiNET;
using PrimeiroJogo;

namespace KryVo.Editor;

/// <summary>Paleta de comandos (Ctrl+P), diálogos (salvar/abrir/renomear) e a lista de atalhos (F1).</summary>
public sealed unsafe partial class App
{
    string _paletaFiltro = "";
    int _paletaSel;
    bool _paletaFoco;

    record Comando(string Rotulo, string Atalho, Action Acao);

    IEnumerable<Comando> Comandos()
    {
        yield return new("Play / Parar", "", AlternarPlay);
        yield return new("Salvar cena", "Ctrl+S", SalvarRapido);
        yield return new("Abrir cena...", "", () => _abrirAbrir = true);
        yield return new("Desfazer", "Ctrl+Z", Desfazer);
        yield return new("Refazer", "Ctrl+Y", Refazer);
        yield return new("Duplicar objeto", "Ctrl+D", Duplicar);
        yield return new("Excluir objeto", "Del", Excluir);
        yield return new("Focar no objeto", "F", Focar);
        yield return new("Vista: Cena", "1", () => _vista = Vista.Cena);
        yield return new("Vista: Jogo", "2", () => _vista = Vista.Jogo);
        yield return new("Vista: Cena + Jogo", "3", () => _vista = Vista.Dividido);
        yield return new("Cena em 2D", "", () => _cam2D = true);
        yield return new("Cena em 3D", "", () => _cam2D = false);
        yield return new("Alternar pós-processamento", "", () => { Cena.Pos.Ativo = !Cena.Pos.Ativo; Commit(); });
        yield return new("Alternar sombras", "", () => { Cena.Sombras = !Cena.Sombras; Commit(); });
        yield return new("Abrir exemplo 3D", "", () => NovaCena(Exemplos.Cena3D()));
        yield return new("Abrir exemplo 2D", "", () => { NovaCena(Exemplos.Cena2D()); _cam2D = true; });
        yield return new("Abrir exemplo isométrico", "", () => { NovaCena(Exemplos.CenaIso()); _cam2D = true; });
        yield return new("Mostrar atalhos de teclado", "F1", () => _abrirAtalhos = true);
        foreach (var t in Fabrica.MenuAdicionar.Where(t => t != "-"))
        {
            var tipo = t;
            yield return new($"Adicionar: {tipo}", "", () => Adicionar(tipo));
        }
    }

    void DesenharPaleta()
    {
        if (_abrirPaleta) { ImGui.OpenPopup("##paleta"); _abrirPaleta = false; _paletaFiltro = ""; _paletaSel = 0; _paletaFoco = true; }

        var vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(new Vector2(vp.Size.X / 2, vp.Size.Y * 0.18f), ImGuiCond.Always, new Vector2(0.5f, 0));
        ImGui.SetNextWindowSize(new Vector2(560, 0));
        if (!ImGui.BeginPopup("##paleta", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.AlwaysAutoResize)) return;

        if (_paletaFoco) { ImGui.SetKeyboardFocusHere(); _paletaFoco = false; }
        ImGui.SetNextItemWidth(-1);
        if (ImGui.InputTextWithHint("##q", "Digite um comando...  (Enter executa · Esc fecha)", ref _paletaFiltro, 64)) _paletaSel = 0;

        var lista = Comandos().Where(c => _paletaFiltro == "" || c.Rotulo.Contains(_paletaFiltro, StringComparison.OrdinalIgnoreCase)).Take(12).ToList();
        if (ImGui.IsKeyPressed(ImGuiKey.DownArrow)) _paletaSel = Math.Min(_paletaSel + 1, Math.Max(lista.Count - 1, 0));
        if (ImGui.IsKeyPressed(ImGuiKey.UpArrow)) _paletaSel = Math.Max(_paletaSel - 1, 0);
        _paletaSel = Math.Clamp(_paletaSel, 0, Math.Max(lista.Count - 1, 0));

        ImGui.Separator();
        Comando? executar = null;
        for (int i = 0; i < lista.Count; i++)
        {
            if (ImGui.Selectable($"{lista[i].Rotulo}##{i}", i == _paletaSel)) executar = lista[i];
            if (lista[i].Atalho != "")
            {
                ImGui.SameLine(ImGui.GetWindowWidth() - ImGui.CalcTextSize(lista[i].Atalho).X - 16);
                ImGui.TextColored(Tema.Suave, lista[i].Atalho);
            }
        }
        if (lista.Count == 0) ImGui.TextDisabled("Nenhum comando encontrado.");
        if (ImGui.IsKeyPressed(ImGuiKey.Enter) && lista.Count > 0) executar = lista[_paletaSel];

        if (executar != null) { ImGui.CloseCurrentPopup(); executar.Acao(); }
        ImGui.EndPopup();
    }

    void DesenharModais()
    {
        if (_abrirSalvar) { ImGui.OpenPopup("Salvar cena"); _abrirSalvar = false; }
        if (_abrirAbrir) { ImGui.OpenPopup("Abrir cena"); _abrirAbrir = false; }
        if (_abrirRenomear) { ImGui.OpenPopup("Renomear objeto"); _abrirRenomear = false; _paletaFoco = true; }
        if (_abrirAtalhos) { ImGui.OpenPopup("Atalhos de teclado"); _abrirAtalhos = false; }

        var centro = ImGui.GetMainViewport().Size / 2;
        ImGui.SetNextWindowPos(centro, ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));

        if (ImGui.BeginPopupModal("Salvar cena", ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.TextColored(Tema.Suave, PastaCenas);
            ImGui.InputText("Nome", ref _nomeSalvar, 64);
            if (ImGui.Button("Salvar") && _nomeSalvar.Trim() != "") { Salvar(_nomeSalvar.Trim()); ImGui.CloseCurrentPopup(); }
            ImGui.SameLine(); if (ImGui.Button("Cancelar")) ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
        }

        ImGui.SetNextWindowPos(centro, ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        if (ImGui.BeginPopupModal("Abrir cena", ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.TextColored(Tema.Suave, PastaCenas);
            var arqs = Directory.GetFiles(PastaCenas, "*.kryvo.json");
            if (arqs.Length == 0) ImGui.TextDisabled("Nenhuma cena salva ainda.");
            foreach (var a in arqs)
                if (ImGui.Selectable(Path.GetFileName(a))) { Abrir(a); ImGui.CloseCurrentPopup(); }
            if (ImGui.Button("Fechar")) ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
        }

        ImGui.SetNextWindowPos(centro, ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        if (ImGui.BeginPopupModal("Renomear objeto", ImGuiWindowFlags.AlwaysAutoResize))
        {
            if (_paletaFoco) { ImGui.SetKeyboardFocusHere(); _paletaFoco = false; }
            bool enter = ImGui.InputText("##nome", ref _renomearTxt, 80, ImGuiInputTextFlags.EnterReturnsTrue | ImGuiInputTextFlags.AutoSelectAll);
            if ((enter || ImGui.Button("OK")) && Sel is { } e && _renomearTxt.Trim() != "") { e.Nome = _renomearTxt.Trim(); Commit(); ImGui.CloseCurrentPopup(); }
            ImGui.SameLine(); if (ImGui.Button("Cancelar") || ImGui.IsKeyPressed(ImGuiKey.Escape)) ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
        }

        ImGui.SetNextWindowPos(centro, ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        if (ImGui.BeginPopupModal("Atalhos de teclado", ImGuiWindowFlags.AlwaysAutoResize))
        {
            void Grupo(string t, params (string k, string d)[] itens)
            {
                ImGui.TextColored(Tema.Brasa, t);
                foreach (var (k, d) in itens) { ImGui.TextColored(Tema.BrasaClara, k.PadRight(18)); ImGui.SameLine(190); ImGui.Text(d); }
                ImGui.Spacing();
            }
            Grupo("Geral", ("Ctrl+P", "Paleta de comandos"), ("F1", "Esta lista"), ("Ctrl+S", "Salvar cena"), ("Ctrl+Z / Ctrl+Y", "Desfazer / Refazer"));
            Grupo("Objetos", ("Ctrl+D", "Duplicar"), ("Del", "Excluir"), ("F2", "Renomear"), ("F ou duplo clique", "Focar na Cena"));
            Grupo("Ferramentas", ("W / E / R", "Mover / Girar / Escalar"), ("1 / 2 / 3", "Vista Cena / Jogo / Cena + Jogo"));
            Grupo("Câmera da Cena", ("Botão direito", "Orbitar (3D)"), ("Shift + direito", "Pan"), ("Botão do meio", "Pan"), ("Roda do mouse", "Zoom"));
            if (ImGui.Button("Fechar") || ImGui.IsKeyPressed(ImGuiKey.Escape)) ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
        }
    }
}
