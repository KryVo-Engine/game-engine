using System.Numerics;
using ImGuiNET;
using PrimeiroJogo;
using KryVo.Render;
using Silk.NET.OpenGL;

namespace KryVo.Editor;

/// <summary>
/// Estado do editor: cena aberta, seleção, histórico (undo), modo Play e layout dos painéis.
/// Cada painel mora em Paineis/ (Menu, Hierarquia, Inspetor, Vistas, Viewport, Inferior, Paleta, PainelProjeto).
/// </summary>
public sealed unsafe partial class App
{
    readonly GL _gl;
    readonly RenderizadorDeCena _render;
    readonly AlvoDeRender _alvo, _alvoJogo;

    public Cena Cena = Exemplos.Cena3D();
    int _selId = -1;
    bool _jogando, _pausado; string? _snapshot;
    string _arquivoAtual = "";
    bool _sujo;                                   // cena mudou desde o último salvar/abrir

    readonly List<string> _hist = new(); int _hi;

    // layout (px)
    float _larEsq = 270, _larDir = 350, _altBaixo = 290;
    const float AltBarra = 44, AltStatus = 26, AltCabVistas = 34;

    static string PastaCenas => Projeto.PastaCenas;
    string _nomeSalvar = "minha-cena";
    int _logVisto;

    public App(GL gl)
    {
        _gl = gl;
        _render = new RenderizadorDeCena(gl);
        _alvo = new AlvoDeRender(gl);
        _alvoJogo = new AlvoDeRender(gl);
        Directory.CreateDirectory(PastaCenas);
        _hist.Add(Serializacao.Salvar(Cena));
        Log.Info("KryVo pronta. Ctrl+P: paleta de comandos · F1: atalhos · Botão direito na Cena: orbitar/pan · Roda: zoom");
    }

    /// <summary>Atalhos usados pelo modo de captura automática (--screenshot).</summary>
    public void PrepararTeste(string[] args)
    {
        if (args.Contains("--2d")) { NovaCena(Exemplos.Cena2D()); _cam2D = true; }
        if (args.Contains("--iso")) { NovaCena(Exemplos.CenaIso()); _cam2D = true; }
        if (args.Contains("--sel")) Selecionar(Cena.Todas().Skip(1).FirstOrDefault());
        if (args.Contains("--sprites")) _pastaAtual = Path.Combine(Projeto.Assets, "Sprites");
        if (args.Contains("--jogo")) _vista = Vista.Jogo;
        if (args.Contains("--dividido")) _vista = Vista.Dividido;
        if (args.Contains("--paleta")) _abrirPaleta = true;
        if (args.Contains("--play")) AlternarPlay();
    }

    public Entidade? Sel => _selId >= 0 ? Cena.Achar(_selId) : null;
    void Selecionar(Entidade? e) => _selId = e?.Id ?? -1;

    // ---------------- histórico ----------------
    void Commit()
    {
        if (_jogando) return;
        var s = Serializacao.Salvar(Cena);
        if (s == _hist[_hi]) return;
        _hist.RemoveRange(_hi + 1, _hist.Count - _hi - 1);
        _hist.Add(s);
        if (_hist.Count > 100) _hist.RemoveAt(0);
        _hi = _hist.Count - 1;
        _sujo = true;
    }
    void Restaurar(string json) { Cena = Serializacao.Carregar(json); if (Sel == null) _selId = -1; _sujo = true; }
    void Desfazer() { if (!_jogando && _hi > 0) Restaurar(_hist[--_hi]); }
    void Refazer() { if (!_jogando && _hi < _hist.Count - 1) Restaurar(_hist[++_hi]); }

    void NovaCena(Cena c, string nome = "")
    {
        if (_jogando) return;
        Cena = c; _selId = -1; _arquivoAtual = nome; _sujo = false;
        _hist.Clear(); _hist.Add(Serializacao.Salvar(Cena)); _hi = 0;
    }

    // ---------------- ações ----------------
    void Adicionar(string tipo)
    {
        if (_jogando) return;
        var e = Fabrica.Criar(tipo);
        if (tipo is not ("Luz Direcional" or "Camera 3D" or "Camera 2D"))
            e.Posicao = _cam2D ? new Vector3(MathF.Round(_cam.Alvo.X), MathF.Round(_cam.Alvo.Y), 0)
                               : new Vector3(MathF.Round(_cam.Alvo.X), MathF.Max(0.5f, MathF.Round(_cam.Alvo.Y)), MathF.Round(_cam.Alvo.Z));
        Cena.Adicionar(e);
        Selecionar(e); Commit();
    }
    void Excluir() { var e = Sel; if (e == null || _jogando) return; Cena.Remover(e); _selId = -1; Commit(); }
    void Duplicar() { var e = Sel; if (e == null || _jogando) return; Selecionar(Cena.Duplicar(e)); Commit(); }

    void Salvar(string nome)
    {
        var caminho = Path.Combine(PastaCenas, nome.Replace(".kryvo.json", "") + ".kryvo.json");
        File.WriteAllText(caminho, Serializacao.Salvar(Cena));
        _arquivoAtual = caminho; _sujo = false; Log.Info("Cena salva: " + caminho);
    }
    void SalvarRapido()
    {
        if (_arquivoAtual != "") Salvar(Path.GetFileName(_arquivoAtual));
        else _abrirSalvar = true;
    }
    void Abrir(string caminho)
    {
        try { NovaCena(Serializacao.Carregar(File.ReadAllText(caminho)), caminho); Log.Info("Cena aberta: " + caminho); }
        catch (Exception e) { Log.Erro("Falha ao abrir: " + e.Message); }
    }

    // ---------------- play ----------------
    void AlternarPlay()
    {
        if (!_jogando)
        {
            _snapshot = Serializacao.Salvar(Cena);
            _jogando = true; _pausado = false; Tempo.Total = 0;
            foreach (var e in Cena.Todas().Where(e => e.AtivaNaHierarquia))
                foreach (var c in e.Componentes.OfType<Script>().Where(s => s.Ativo)) Seguro(e, c, () => c.Start());
            if (_vista == Vista.Cena) _vista = Vista.Dividido;   // ao jogar, mostra Cena + Jogo lado a lado
            Log.Info("Play");
        }
        else
        {
            _jogando = false; _pausado = false;
            Cena = Serializacao.Carregar(_snapshot!);
            if (Sel == null) _selId = -1;
            Log.Info("Parado — cena restaurada");
        }
    }

    static void Seguro(Entidade e, Componente c, Action a)
    {
        try { a(); }
        catch (Exception ex) { c.Ativo = false; Log.Erro($"Script {c.GetType().Name} em '{e.Nome}': {ex.Message}"); }
    }

    void AtualizarJogo(float dt)
    {
        Tempo.Delta = dt; Tempo.Total += dt;
        foreach (var e in Cena.Todas().Where(e => e.AtivaNaHierarquia))
            foreach (var c in e.Componentes.OfType<Script>().Where(s => s.Ativo)) Seguro(e, c, () => c.Update(dt));
    }

    // ---------------- frame ----------------
    public void Frame(float dt)
    {
        if (_jogando && !_pausado) AtualizarJogo(dt);
        _fps = _fps * 0.92f + (1f / Math.Max(dt, 1e-4f)) * 0.08f;

        var tela = ImGui.GetMainViewport().Size;
        float topo = DesenharMenu();
        DesenharBarra(new Vector2(0, topo), new Vector2(tela.X, AltBarra));
        float yPainel = topo + AltBarra, yFim = tela.Y - AltStatus;

        float xEsq = _larEsq, xDir = tela.X - _larDir, yBaixo = yFim - _altBaixo;
        Divisores(tela, yPainel, yFim, xEsq, xDir, yBaixo);

        DesenharHierarquia(new Vector2(0, yPainel), new Vector2(xEsq, yFim - yPainel));
        DesenharInspetor(new Vector2(xDir, yPainel), new Vector2(_larDir, yFim - yPainel));
        DesenharInferior(new Vector2(xEsq, yBaixo), new Vector2(xDir - xEsq, _altBaixo));
        DesenharVistas(new Vector2(xEsq, yPainel), new Vector2(xDir - xEsq, yBaixo - yPainel));
        DesenharStatus(new Vector2(0, yFim), new Vector2(tela.X, AltStatus));

        DesenharModais();
        DesenharPaleta();
        Atalhos();
    }

    void Atalhos()
    {
        var io = ImGui.GetIO();
        if (io.WantTextInput) return;
        bool ctrl = io.KeyCtrl;
        if (ctrl && ImGui.IsKeyPressed(ImGuiKey.P)) _abrirPaleta = true;
        else if (ImGui.IsKeyPressed(ImGuiKey.F1)) _abrirAtalhos = true;
        else if (ctrl && ImGui.IsKeyPressed(ImGuiKey.Z)) { if (io.KeyShift) Refazer(); else Desfazer(); }
        else if (ctrl && ImGui.IsKeyPressed(ImGuiKey.Y)) Refazer();
        else if (ctrl && ImGui.IsKeyPressed(ImGuiKey.D)) Duplicar();
        else if (ctrl && ImGui.IsKeyPressed(ImGuiKey.S)) SalvarRapido();
        else if (ImGui.IsKeyPressed(ImGuiKey.Delete)) Excluir();
        else if (ImGui.IsKeyPressed(ImGuiKey.F2) && Sel != null) IniciarRenomear(Sel);
        else if (!ctrl && ImGui.IsKeyPressed(ImGuiKey.W)) _ferramenta = Ferramenta.Mover;
        else if (!ctrl && ImGui.IsKeyPressed(ImGuiKey.E)) _ferramenta = Ferramenta.Girar;
        else if (!ctrl && ImGui.IsKeyPressed(ImGuiKey.R)) _ferramenta = Ferramenta.Escalar;
        else if (!ctrl && ImGui.IsKeyPressed(ImGuiKey.F) && !_jogando) Focar();
        else if (!ctrl && ImGui.IsKeyPressed(ImGuiKey._1)) _vista = Vista.Cena;
        else if (!ctrl && ImGui.IsKeyPressed(ImGuiKey._2)) _vista = Vista.Jogo;
        else if (!ctrl && ImGui.IsKeyPressed(ImGuiKey._3)) _vista = Vista.Dividido;
    }

    // ---------------- janela base ----------------
    const ImGuiWindowFlags Fixa = ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse
        | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoTitleBar;

    static bool Painel(string nome, Vector2 pos, Vector2 tam, ImGuiWindowFlags extra = 0)
    {
        ImGui.SetNextWindowPos(pos); ImGui.SetNextWindowSize(tam);
        return ImGui.Begin(nome, Fixa | extra);
    }

    static void Titulo(string t)
    {
        ImGui.TextColored(Tema.Suave, t.ToUpperInvariant());
        ImGui.Separator();
    }

    void Divisores(Vector2 tela, float yPainel, float yFim, float xEsq, float xDir, float yBaixo)
    {
        const ImGuiWindowFlags f = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove
            | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        void Um(string id, Vector2 pos, Vector2 tam, bool horizontal, Action<float> aplicar)
        {
            ImGui.SetNextWindowPos(pos); ImGui.SetNextWindowSize(tam);
            if (ImGui.Begin(id, f))
            {
                ImGui.InvisibleButton("##d", tam);
                if (ImGui.IsItemHovered() || ImGui.IsItemActive()) ImGui.SetMouseCursor(horizontal ? ImGuiMouseCursor.ResizeEW : ImGuiMouseCursor.ResizeNS);
                if (ImGui.IsItemActive()) aplicar(horizontal ? ImGui.GetIO().MouseDelta.X : ImGui.GetIO().MouseDelta.Y);
            }
            ImGui.End();
        }
        Um("##sepL", new(xEsq - 3, yPainel), new(6, yFim - yPainel), true, d => _larEsq = Math.Clamp(_larEsq + d, 180, tela.X * 0.4f));
        Um("##sepR", new(xDir - 3, yPainel), new(6, yFim - yPainel), true, d => _larDir = Math.Clamp(_larDir - d, 260, tela.X * 0.5f));
        Um("##sepB", new(xEsq, yBaixo - 3), new(xDir - xEsq, 6), false, d => _altBaixo = Math.Clamp(_altBaixo - d, 90, tela.Y * 0.6f));
        ImGui.PopStyleVar();
    }
}
