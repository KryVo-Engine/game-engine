using System.Diagnostics;
using System.Numerics;
using ImGuiNET;

namespace KryVo.Editor;

/// <summary>Painel "Projeto": navegador da pasta Assets (árvore de pastas + grade de arquivos com miniaturas).</summary>
public sealed unsafe partial class App
{
    enum TipoAsset { Pasta, Imagem, Cena, Script, Som, Outro }

    static readonly string[] ExtImagens = { ".png", ".jpg", ".jpeg", ".bmp", ".tga" };
    static readonly string[] ExtSons = { ".wav", ".ogg", ".mp3" };

    string _pastaAtual = "";
    string? _assetSel;
    string? _dragAsset;                    // asset sendo arrastado (caminho relativo a Assets/)
    float _tamMiniatura = 84;
    string _novaPasta = "";
    readonly List<string> _subpastas = new();
    readonly List<string> _arquivos = new();
    double _ultimaLeitura = -10;

    static TipoAsset TipoDe(string caminho)
    {
        if (caminho.EndsWith(".kryvo.json", StringComparison.OrdinalIgnoreCase)) return TipoAsset.Cena;
        var ext = Path.GetExtension(caminho).ToLowerInvariant();
        if (ExtImagens.Contains(ext)) return TipoAsset.Imagem;
        if (ExtSons.Contains(ext)) return TipoAsset.Som;
        return ext == ".cs" ? TipoAsset.Script : TipoAsset.Outro;
    }

    static uint Cor(int rgb, int a = 255) => (uint)(a << 24 | (rgb & 0xFF) << 16 | (rgb >> 8 & 0xFF) << 8 | (rgb >> 16 & 0xFF));

    // ---------------- aba Projeto ----------------
    void ConteudoProjeto()
    {
        if (_pastaAtual == "" || !Directory.Exists(_pastaAtual)) _pastaAtual = Projeto.Assets;

        if (ImGui.Button("Atualizar")) _ultimaLeitura = -10;
        ImGui.SameLine(); if (ImGui.Button("+ Pasta")) ImGui.OpenPopup("novapasta");
        ImGui.SameLine(); if (ImGui.Button("Abrir no Explorer")) AbrirNoExplorer(_pastaAtual);
        ImGui.SameLine();
        var rel = Projeto.Relativo(_pastaAtual);
        ImGui.TextColored(Tema.Suave, rel == "." ? "Assets" : "Assets/" + rel);
        ImGui.SameLine(Math.Max(ImGui.GetCursorPosX() + 10, ImGui.GetContentRegionMax().X - 130));
        ImGui.SetNextItemWidth(120);
        ImGui.SliderFloat("##zoom", ref _tamMiniatura, 48, 140, "");
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Tamanho das miniaturas");

        if (ImGui.BeginPopup("novapasta"))
        {
            ImGui.InputTextWithHint("##nome", "Nome da pasta", ref _novaPasta, 48);
            if (ImGui.Button("Criar") && _novaPasta.Trim() != "" && _novaPasta.IndexOfAny(Path.GetInvalidFileNameChars()) < 0)
            {
                Directory.CreateDirectory(Path.Combine(_pastaAtual, _novaPasta.Trim()));
                _novaPasta = ""; _ultimaLeitura = -10; ImGui.CloseCurrentPopup();
            }
            ImGui.EndPopup();
        }

        double agora = ImGui.GetTime();
        if (agora - _ultimaLeitura > 0.75) { LerPasta(); _ultimaLeitura = agora; }

        ImGui.BeginChild("##pastas", new Vector2(190, 0), ImGuiChildFlags.Border);
        NoPasta(Projeto.Assets, "Assets");
        ImGui.EndChild();
        ImGui.SameLine();
        ImGui.BeginChild("##arquivos", Vector2.Zero, ImGuiChildFlags.None);
        Grade();
        ImGui.EndChild();
    }

    void LerPasta()
    {
        _subpastas.Clear(); _arquivos.Clear();
        try
        {
            _subpastas.AddRange(Directory.GetDirectories(_pastaAtual).OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
            _arquivos.AddRange(Directory.GetFiles(_pastaAtual).Where(f => !f.EndsWith(".meta")).OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
        }
        catch (Exception e) { Log.Erro("Projeto: " + e.Message); }
    }

    void NoPasta(string dir, string nome)
    {
        string[] sub;
        try { sub = Directory.GetDirectories(dir).OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToArray(); }
        catch { sub = Array.Empty<string>(); }
        var flags = ImGuiTreeNodeFlags.OpenOnArrow | ImGuiTreeNodeFlags.SpanAvailWidth | ImGuiTreeNodeFlags.DefaultOpen;
        if (sub.Length == 0) flags |= ImGuiTreeNodeFlags.Leaf;
        if (dir == _pastaAtual) flags |= ImGuiTreeNodeFlags.Selected;
        ImGui.PushID(dir);
        bool aberto = ImGui.TreeNodeEx(nome, flags);
        if (ImGui.IsItemClicked() && !ImGui.IsItemToggledOpen()) { _pastaAtual = dir; _ultimaLeitura = -10; }
        if (aberto) { foreach (var s in sub) NoPasta(s, Path.GetFileName(s)); ImGui.TreePop(); }
        ImGui.PopID();
    }

    void Grade()
    {
        float tam = _tamMiniatura;
        int colunas = Math.Max(1, (int)(ImGui.GetContentRegionAvail().X / (tam + 10)));
        int i = 0;
        foreach (var d in _subpastas) Tile(d, TipoAsset.Pasta, i++, colunas, tam);
        foreach (var a in _arquivos) Tile(a, TipoDe(a), i++, colunas, tam);
        if (i == 0) ImGui.TextDisabled("Pasta vazia. Arraste arquivos do Explorer para esta janela para importar.");
    }

    void Tile(string caminho, TipoAsset tipo, int indice, int colunas, float tam)
    {
        if (indice % colunas != 0) ImGui.SameLine();
        const float AltTexto = 20;
        ImGui.PushID(caminho);
        var p = ImGui.GetCursorScreenPos();
        bool clicou = ImGui.Selectable("##t", _assetSel == caminho, ImGuiSelectableFlags.AllowDoubleClick, new Vector2(tam, tam + AltTexto));
        bool duplo = ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);

        if (tipo != TipoAsset.Pasta && ImGui.BeginDragDropSource())
        {
            _dragAsset = Projeto.Relativo(caminho);
            ImGui.SetDragDropPayload("ASSET", IntPtr.Zero, 0);
            ImGui.Text(Path.GetFileName(caminho));
            ImGui.EndDragDropSource();
        }
        if (ImGui.BeginPopupContextItem())
        {
            if (tipo == TipoAsset.Cena && ImGui.MenuItem("Abrir cena")) Abrir(caminho);
            if (ImGui.MenuItem("Mostrar no Explorer")) AbrirNoExplorer(tipo == TipoAsset.Pasta ? caminho : Path.GetDirectoryName(caminho)!, tipo == TipoAsset.Pasta ? null : caminho);
            ImGui.EndPopup();
        }

        // miniatura
        var dl = ImGui.GetWindowDrawList();
        var a = p + new Vector2(4, 4); var b = p + new Vector2(tam - 4, tam - 4);
        if (tipo == TipoAsset.Imagem)
        {
            var (tex, w, h) = _render.InfoDaTextura(Projeto.Relativo(caminho));
            dl.AddRectFilled(a, b, Cor(0x1a1d24), 6);
            float k = MathF.Min((b.X - a.X) / Math.Max(w, 1), (b.Y - a.Y) / Math.Max(h, 1));
            var meio = (a + b) / 2; var meioTam = new Vector2(w * k, h * k) / 2;
            dl.AddImage((IntPtr)tex, meio - meioTam, meio + meioTam, new Vector2(0, 1), new Vector2(1, 0));
        }
        else
        {
            var (rotulo, cor) = tipo switch
            {
                TipoAsset.Pasta => ("PASTA", 0x6b7385), TipoAsset.Cena => ("CENA", 0xff7a2f), TipoAsset.Script => ("C#", 0x5b8def),
                TipoAsset.Som => ("SOM", 0x4fb477), _ => ("ARQ", 0x4a505e),
            };
            dl.AddRectFilled(a, b, Cor(cor, 70), 6);
            dl.AddRect(a, b, Cor(cor), 6, ImDrawFlags.None, 1.5f);
            var ts = ImGui.CalcTextSize(rotulo);
            dl.AddText((a + b) / 2 - ts / 2, Cor(cor), rotulo);
        }

        dl.PushClipRect(p + new Vector2(0, tam), p + new Vector2(tam, tam + AltTexto), true);
        dl.AddText(p + new Vector2(4, tam + 2), Cor(0xd7dae2), Path.GetFileName(caminho));
        dl.PopClipRect();

        if (clicou) _assetSel = caminho;
        if (duplo)
        {
            if (tipo == TipoAsset.Pasta) { _pastaAtual = caminho; _ultimaLeitura = -10; }
            else if (tipo == TipoAsset.Cena) Abrir(caminho);
        }
        ImGui.PopID();
    }

    // ---------------- ações ----------------
    static void AbrirNoExplorer(string pasta, string? selecionar = null)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", selecionar != null ? $"/select,\"{selecionar}\"" : $"\"{pasta}\"") { UseShellExecute = true });
        }
        catch (Exception e) { Log.Erro("Explorer: " + e.Message); }
    }

    /// <summary>Copia arquivos soltos na janela (do Explorer) para a pasta aberta no painel Projeto.</summary>
    public void Importar(IEnumerable<string> arquivos)
    {
        if (_pastaAtual == "") _pastaAtual = Projeto.Assets;
        foreach (var origem in arquivos)
        {
            try
            {
                if (!File.Exists(origem)) continue;
                var nome = Path.GetFileNameWithoutExtension(origem); var ext = Path.GetExtension(origem);
                var destino = Path.Combine(_pastaAtual, nome + ext);
                for (int n = 2; File.Exists(destino); n++) destino = Path.Combine(_pastaAtual, $"{nome} ({n}){ext}");
                File.Copy(origem, destino);
                Log.Info("Importado: " + Projeto.Relativo(destino));
            }
            catch (Exception e) { Log.Erro($"Importar '{origem}': {e.Message}"); }
        }
        _ultimaLeitura = -10;
    }

    /// <summary>Soltar um asset no viewport: imagem vira Sprite no ponto do mouse; cena é aberta.</summary>
    void SoltarAssetNoViewport(string relativo, Vector2 mouse)
    {
        var caminho = Projeto.Resolver(relativo);
        var tipo = TipoDe(caminho);
        if (tipo == TipoAsset.Cena) { Abrir(caminho); return; }
        if (tipo != TipoAsset.Imagem) return;

        var vp = _camAtual.View * _camAtual.Proj;
        var (o, d) = Mat.Raio(vp, mouse.X, mouse.Y, _tamViewport.X, _tamViewport.Y);
        Vector3 pos;
        if (_cam2D && MathF.Abs(d.Z) > 1e-5f) pos = o + d * (-o.Z / d.Z);
        else if (!_cam2D && d.Y < -1e-5f) pos = o + d * (-o.Y / d.Y);
        else pos = _cam.Alvo;
        pos = new Vector3(MathF.Round(pos.X * 2) / 2, MathF.Round(pos.Y * 2) / 2, MathF.Round(pos.Z * 2) / 2);

        var (_, w, h) = _render.InfoDaTextura(relativo);
        var e = Fabrica.Criar("Sprite");
        e.Nome = Path.GetFileNameWithoutExtension(relativo);
        e.Posicao = _cam2D ? new Vector3(pos.X, pos.Y, 0) : new Vector3(pos.X, MathF.Max(h / 128f, 0.01f), pos.Z);
        var sp = e.Get<SpriteRenderer>()!;
        sp.Textura = relativo; sp.Tamanho = new Vector2(w / 64f, h / 64f);   // 64 pixels = 1 unidade
        Cena.Adicionar(e); Selecionar(e); Commit();
        Log.Info($"Sprite criado: {e.Nome} ({w}x{h}px)");
    }
}
