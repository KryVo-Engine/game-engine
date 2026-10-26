using System.Numerics;
using ImGuiNET;
using PrimeiroJogo;

namespace KryVo.Editor;

/// <summary>Menu superior, barra de ferramentas e barra de status.</summary>
public sealed unsafe partial class App
{
    enum Ferramenta { Mover, Girar, Escalar }
    Ferramenta _ferramenta = Ferramenta.Mover;
    bool _abrirSalvar, _abrirAbrir, _abrirPaleta, _abrirAtalhos, _abrirRenomear;
    float _fps = 60;

    string NomeCena => _arquivoAtual == "" ? "sem título" : Path.GetFileName(_arquivoAtual).Replace(".kryvo.json", "");

    // ---------------- menu ----------------
    float DesenharMenu()
    {
        float h = 0;
        if (ImGui.BeginMainMenuBar())
        {
            ImGui.TextColored(Tema.Brasa, "KryVo"); ImGui.Dummy(new(6, 0));
            if (ImGui.BeginMenu("Arquivo"))
            {
                if (ImGui.MenuItem("Nova cena vazia")) NovaCena(new Cena());
                if (ImGui.MenuItem("Exemplo 3D")) NovaCena(Exemplos.Cena3D());
                if (ImGui.MenuItem("Exemplo 2D")) { NovaCena(Exemplos.Cena2D()); _cam2D = true; }
                if (ImGui.MenuItem("Exemplo isométrico")) { NovaCena(Exemplos.CenaIso()); _cam2D = true; }
                ImGui.Separator();
                if (ImGui.MenuItem("Abrir...")) _abrirAbrir = true;
                if (ImGui.MenuItem("Salvar", "Ctrl+S")) SalvarRapido();
                if (ImGui.MenuItem("Salvar como...")) _abrirSalvar = true;
                ImGui.EndMenu();
            }
            if (ImGui.BeginMenu("Editar"))
            {
                if (ImGui.MenuItem("Desfazer", "Ctrl+Z")) Desfazer();
                if (ImGui.MenuItem("Refazer", "Ctrl+Y")) Refazer();
                ImGui.Separator();
                if (ImGui.MenuItem("Duplicar", "Ctrl+D")) Duplicar();
                if (ImGui.MenuItem("Renomear", "F2")) { if (Sel != null) IniciarRenomear(Sel); }
                if (ImGui.MenuItem("Excluir", "Del")) Excluir();
                ImGui.EndMenu();
            }
            if (ImGui.BeginMenu("Adicionar")) { MenuAdicionar(); ImGui.EndMenu(); }
            if (ImGui.BeginMenu("Vista"))
            {
                if (ImGui.MenuItem("Cena", "1", _vista == Vista.Cena)) _vista = Vista.Cena;
                if (ImGui.MenuItem("Jogo", "2", _vista == Vista.Jogo)) _vista = Vista.Jogo;
                if (ImGui.MenuItem("Cena + Jogo", "3", _vista == Vista.Dividido)) _vista = Vista.Dividido;
                ImGui.Separator();
                ImGui.MenuItem("Grade", null, ref _mostrarGrade);
                ImGui.MenuItem("Gizmos", null, ref _mostrarGizmos);
                ImGui.EndMenu();
            }
            if (ImGui.BeginMenu("Ajuda"))
            {
                if (ImGui.MenuItem("Paleta de comandos", "Ctrl+P")) _abrirPaleta = true;
                if (ImGui.MenuItem("Atalhos de teclado", "F1")) _abrirAtalhos = true;
                ImGui.EndMenu();
            }
            h = ImGui.GetWindowHeight();
            ImGui.EndMainMenuBar();
        }
        return h;
    }

    void MenuAdicionar()
    {
        foreach (var t in Fabrica.MenuAdicionar)
        {
            if (t == "-") ImGui.Separator();
            else if (ImGui.MenuItem(t)) Adicionar(t);
        }
    }

    // ---------------- componentes de UI reutilizáveis ----------------
    static void Dica(string texto)
    {
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.DelayNormal)) ImGui.SetTooltip(texto);
    }

    /// <summary>Botão que fica "aceso" (laranja) quando ligado.</summary>
    static bool Alternavel(string nome, bool ligado)
    {
        if (ligado)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, Tema.Brasa); ImGui.PushStyleColor(ImGuiCol.ButtonHovered, Tema.BrasaClara);
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.1f, 0.05f, 0.01f, 1));
        }
        bool r = ImGui.Button(nome);
        if (ligado) ImGui.PopStyleColor(3);
        return r;
    }

    /// <summary>Grupo de botões colados onde só um está ativo (como abas ou rádio).</summary>
    static bool Segmento(string[] nomes, ref int atual, string[]? dicas = null)
    {
        bool mudou = false;
        for (int i = 0; i < nomes.Length; i++)
        {
            if (i > 0) ImGui.SameLine(0, 2);
            if (Alternavel(nomes[i], i == atual) && i != atual) { atual = i; mudou = true; }
            if (dicas != null) Dica(dicas[i]);
        }
        return mudou;
    }

    static void Separador() { ImGui.SameLine(0, 14); var p = ImGui.GetCursorScreenPos(); ImGui.GetWindowDrawList().AddLine(p + new Vector2(0, 2), p + new Vector2(0, 26), 0x553a4150); ImGui.SameLine(0, 14); }

    // ---------------- barra de ferramentas ----------------
    void DesenharBarra(Vector2 pos, Vector2 tam)
    {
        if (Painel("##barra", pos, tam, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            ImGui.SetCursorPosY(8);
            if (ImGui.Button("Desfazer")) Desfazer(); Dica("Ctrl+Z");
            ImGui.SameLine(0, 4); if (ImGui.Button("Refazer")) Refazer(); Dica("Ctrl+Y");

            Separador();
            int ferr = (int)_ferramenta;
            if (Segmento(new[] { "Mover", "Girar", "Escalar" }, ref ferr, new[] { "Mover (W)", "Girar (E)", "Escalar (R)" })) _ferramenta = (Ferramenta)ferr;

            Separador();
            int modo = _cam2D ? 0 : 1;
            if (Segmento(new[] { "2D", "3D" }, ref modo, new[] { "Câmera da Cena em modo 2D (ortográfica)", "Câmera da Cena em modo 3D (perspectiva)" })) _cam2D = modo == 0;

            Separador();
            ImGui.PushStyleColor(ImGuiCol.Button, _jogando ? new Vector4(0.62f, 0.18f, 0.18f, 1) : new Vector4(0.12f, 0.42f, 0.25f, 1));
            if (ImGui.Button(_jogando ? "  Parar  " : "  Play  ")) AlternarPlay();
            ImGui.PopStyleColor();
            Dica(_jogando ? "Parar e restaurar a cena" : "Executar os scripts do jogo");
            ImGui.SameLine(0, 4);
            ImGui.BeginDisabled(!_jogando);
            if (Alternavel("Pausar", _pausado)) _pausado = !_pausado;
            ImGui.SameLine(0, 4);
            ImGui.BeginDisabled(!_pausado);
            if (ImGui.Button("Passo")) AtualizarJogo(1f / 60f);
            Dica("Avança um quadro (jogo pausado)");
            ImGui.EndDisabled(); ImGui.EndDisabled();

            // direita: nome da cena
            string nome = NomeCena + (_sujo ? "  (alterada)" : "");
            ImGui.SameLine(ImGui.GetWindowWidth() - ImGui.CalcTextSize(nome).X - 20);
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(_sujo ? Tema.BrasaClara : Tema.Suave, nome);
        }
        ImGui.End();
    }

    // ---------------- barra de status ----------------
    void DesenharStatus(Vector2 pos, Vector2 tam)
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(12, 4));
        if (Painel("##status", pos, tam, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            ImGui.TextColored(Tema.Suave, $"Projeto: {Path.GetFileName(Projeto.Raiz)}");
            ImGui.SameLine(0, 28);
            var sel = Sel;
            ImGui.TextColored(Tema.Suave, sel == null ? "Nada selecionado" : $"Selecionado: {sel.Nome}  ({sel.Componentes.Count} componentes)");
            string estado = _jogando ? (_pausado ? "PAUSADO" : "JOGANDO") : "EDITANDO";
            string dir = $"{estado}   {_fps:0} fps   {Cena.Todas().Count()} objetos";
            ImGui.SameLine(ImGui.GetWindowWidth() - ImGui.CalcTextSize(dir).X - 14);
            ImGui.TextColored(_jogando ? Tema.Brasa : Tema.Suave, dir);
        }
        ImGui.End();
        ImGui.PopStyleVar();
    }
}
