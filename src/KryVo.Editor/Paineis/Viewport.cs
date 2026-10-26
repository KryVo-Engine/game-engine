using System.Numerics;
using ImGuiNET;
using KryVo.Render;

namespace KryVo.Editor;

public sealed unsafe partial class App
{
    struct CamEditor { public Vector3 Alvo; public float Yaw, Pitch, Dist, TamOrto; }

    CamEditor _cam = new() { Alvo = new(0, 1, 0), Yaw = 0.6f, Pitch = 0.4f, Dist = 14, TamOrto = 6 };
    bool _cam2D;
    bool _arrastandoCamera, _panCamera;
    Vector2 _mouse;           // relativo ao viewport (px)
    Vector2 _tamViewport;
    Vector2? _mouseNoViewport;
    DadosCamera _camAtual;

    // gizmo
    record struct Eixo(int I, Vector3 P, Vector3 Fim, float K, Vector2 P0, Vector2 P1);
    record struct Arrasto(int Eixo, Vector2 Ini, Vector2 Dir, float PxPorUnid, Vector3 PosMundo, Vector3 Rot, Vector3 Esc);
    readonly List<Eixo> _eixos = new();
    int _hover = -1;
    Arrasto? _arrasto;
    static readonly Vector3[] Dirs = { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ };
    static readonly Vector3[] CoresEixo = { new(1, .3f, .3f), new(.3f, 1, .42f), new(.3f, .55f, 1) };

    void Focar()
    {
        if (Sel is { } e) { _cam.Alvo = e.PosicaoMundo; _cam.Dist = Math.Clamp(_cam.Dist, 3, 10); }
    }

    // ---------------- câmeras ----------------
    DadosCamera CameraEditor(float aspecto)
    {
        if (_cam2D)
        {
            var a = new Vector3(_cam.Alvo.X, _cam.Alvo.Y, 0);
            float s = _cam.TamOrto;
            return new DadosCamera
            {
                View = Matrix4x4.CreateLookAt(a + new Vector3(0, 0, 50), a, Vector3.UnitY),
                Proj = Mat.Ortografica(-s * aspecto, s * aspecto, -s, s, 0.1f, 200),
                Pos = a + new Vector3(0, 0, 50),
            };
        }
        float cp = MathF.Cos(_cam.Pitch);
        var pos = _cam.Alvo + _cam.Dist * new Vector3(cp * MathF.Sin(_cam.Yaw), MathF.Sin(_cam.Pitch), cp * MathF.Cos(_cam.Yaw));
        return new DadosCamera { View = Matrix4x4.CreateLookAt(pos, _cam.Alvo, Vector3.UnitY), Proj = Mat.Perspectiva(55, aspecto, 0.1f, 500), Pos = pos };
    }

    DadosCamera? CameraDoJogo(float aspecto)
    {
        foreach (var e in Cena.Todas())
        {
            if (e.Get<Camera>() is not { Ativo: true } c || !e.AtivaNaHierarquia) continue;
            var w = e.MatrizMundo;
            // remove escala (normaliza os eixos)
            w.M11 = w.M12 = w.M13 = 0; w.M21 = w.M22 = w.M23 = 0; w.M31 = w.M32 = w.M33 = 0;
            var m = Mat.Trs(e.PosicaoMundo, e.Rotacao, Vector3.One);
            var proj = c.Projecao == Projecao.Ortografica
                ? Mat.Ortografica(-c.TamanhoOrto * aspecto, c.TamanhoOrto * aspecto, -c.TamanhoOrto, c.TamanhoOrto, c.Near, c.Far)
                : Mat.Perspectiva(c.FOV, aspecto, c.Near, c.Far);
            return new DadosCamera { View = Mat.Inversa(m), Proj = proj, Pos = e.PosicaoMundo };
        }
        return null;
    }

    // ---------------- picking ----------------
    static float? RaioCaixa(Vector3 o, Vector3 d, Vector3 h)
    {
        float tmin = float.NegativeInfinity, tmax = float.PositiveInfinity;
        for (int i = 0; i < 3; i++)
        {
            float oi = i == 0 ? o.X : i == 1 ? o.Y : o.Z, di = i == 0 ? d.X : i == 1 ? d.Y : d.Z, hi = i == 0 ? h.X : i == 1 ? h.Y : h.Z;
            if (MathF.Abs(di) < 1e-9f) { if (oi < -hi || oi > hi) return null; continue; }
            float t1 = (-hi - oi) / di, t2 = (hi - oi) / di;
            if (t1 > t2) (t1, t2) = (t2, t1);
            tmin = MathF.Max(tmin, t1); tmax = MathF.Min(tmax, t2);
        }
        if (tmax < MathF.Max(tmin, 0)) return null;
        return tmin > 0 ? tmin : tmax;
    }

    static float? RaioEsfera(Vector3 o, Vector3 d, Vector3 c, float r)
    {
        var oc = o - c; float b = Vector3.Dot(oc, d), cc = Vector3.Dot(oc, oc) - r * r, disc = b * b - cc;
        if (disc < 0) return null;
        float t = -b - MathF.Sqrt(disc);
        return t > 0 ? t : null;
    }

    Entidade? Escolher(Vector2 m)
    {
        var vp = _camAtual.View * _camAtual.Proj;
        var (o, d) = Mat.Raio(vp, m.X, m.Y, _tamViewport.X, _tamViewport.Y);
        Entidade? melhor = null; float melhorT = float.MaxValue; int melhorCamada = int.MinValue;
        foreach (var e in Cena.Todas())
        {
            if (!e.AtivaNaHierarquia) continue;
            var w = e.MatrizMundo; float? t = null; int camada = 0;
            if (e.Get<MeshRenderer>() is { } mr)
            {
                var inv = Mat.Inversa(w);
                t = RaioCaixa(Mat.Ponto(inv, o), Mat.Direcao(inv, d), Primitivas.Limites(mr.Malha));
            }
            else if (e.Get<SpriteRenderer>() is { } sp)
            {
                var inv = Mat.Inversa(Matrix4x4.CreateScale(sp.Tamanho.X, sp.Tamanho.Y, 1) * w);
                t = RaioCaixa(Mat.Ponto(inv, o), Mat.Direcao(inv, d), new Vector3(.5f, .5f, .02f));
                camada = sp.Camada;
            }
            else t = RaioEsfera(o, d, new Vector3(w.M41, w.M42, w.M43), _cam2D ? _cam.TamOrto * 0.05f : 0.4f);
            if (t == null) continue;
            bool melhor2 = _cam2D ? (camada > melhorCamada || (camada == melhorCamada && t < melhorT)) : t < melhorT;
            if (melhor == null || melhor2) { melhor = e; melhorT = t.Value; melhorCamada = camada; }
        }
        return melhor;
    }

    // ---------------- gizmo ----------------
    static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a; float l2 = ab.LengthSquared();
        float t = l2 > 0 ? Math.Clamp(Vector2.Dot(p - a, ab) / l2, 0, 1) : 0;
        return Vector2.Distance(p, a + ab * t);
    }

    void CalcularGizmo(in Matrix4x4 vp)
    {
        _eixos.Clear(); _hover = -1;
        if (Sel is not { } e || _jogando) return;
        var P = e.PosicaoMundo;
        float k = _cam2D ? _cam.TamOrto * 0.3f : Vector3.Distance(_camAtual.Pos, P) * 0.18f;
        if (!Mat.Projetar(vp, P, _tamViewport.X, _tamViewport.Y, out var p0)) return;
        int n = _cam2D ? 2 : 3;
        for (int i = 0; i < n; i++)
        {
            var fim = P + Dirs[i] * k;
            if (Mat.Projetar(vp, fim, _tamViewport.X, _tamViewport.Y, out var p1)) _eixos.Add(new Eixo(i, P, fim, k, p0, p1));
        }
        if (_arrasto is { } a) { _hover = a.Eixo; return; }
        if (_mouseNoViewport is { } m) Hover(m);
    }

    void Hover(Vector2 m)
    {
        _hover = -1; float melhor = 9;
        foreach (var a in _eixos) { float d = DistSeg(m, a.P0, a.P1); if (d < melhor) { melhor = d; _hover = a.I; } }
    }

    void IniciarArrasto(Vector2 m)
    {
        if (Sel is not { } e) return;
        foreach (var a in _eixos)
        {
            if (a.I != _hover) continue;
            var dir = a.P1 - a.P0; float len = dir.Length();
            if (len < 1) return;
            _arrasto = new Arrasto(a.I, m, dir / len, len / a.K, e.PosicaoMundo, e.Rotacao, e.Escala);
            return;
        }
    }

    void AtualizarArrasto(Vector2 m)
    {
        if (_arrasto is not { } d || Sel is not { } e) return;
        float px = Vector2.Dot(m - d.Ini, d.Dir), unid = px / d.PxPorUnid;
        switch (_ferramenta)
        {
            case Ferramenta.Mover: e.PosicaoMundo = d.PosMundo + Dirs[d.Eixo] * unid; break;
            case Ferramenta.Girar:
                var r = d.Rot; float v = (d.Eixo == 0 ? r.X : d.Eixo == 1 ? r.Y : r.Z) + px * 0.6f;
                if (_cam2D) r.Z = d.Rot.Z + px * 0.6f; else if (d.Eixo == 0) r.X = v; else if (d.Eixo == 1) r.Y = v; else r.Z = v;
                e.Rotacao = r; break;
            case Ferramenta.Escalar:
                var s = d.Esc; float nv = MathF.Max(0.01f, (d.Eixo == 0 ? s.X : d.Eixo == 1 ? s.Y : s.Z) + unid);
                if (d.Eixo == 0) s.X = nv; else if (d.Eixo == 1) s.Y = nv; else s.Z = nv;
                e.Escala = s; break;
        }
    }

    void DesenharGizmo(Linhas ov)
    {
        if (Sel == null || _jogando) return;
        foreach (var a in _eixos)
        {
            var cor = _hover == a.I ? new Vector3(1, .95f, .3f) : CoresEixo[a.I];
            if (_ferramenta == Ferramenta.Girar && !_cam2D) ov.Circulo(a.P, Dirs[(a.I + 1) % 3], Dirs[(a.I + 2) % 3], a.K * 0.9f, cor);
            ov.Add(a.P, a.Fim, cor);
            float s = a.K * 0.08f; var o = Dirs[(a.I + 1) % 3]; var q = Dirs[(a.I + 2) % 3];
            ov.Add(a.Fim + (o + q) * s, a.Fim - (o + q) * s, cor);
            ov.Add(a.Fim + (o - q) * s, a.Fim - (o - q) * s, cor);
        }
    }

    // ---------------- linhas de cena ----------------
    void LinhasDeCena(Linhas prof, Linhas ov, bool ajudas)
    {
        if (ajudas && _mostrarGrade)
        {
            var cinza =new Vector3(.22f, .23f, .27f);
            int n = _cam2D ? (int)MathF.Ceiling(_cam.TamOrto * 3) : 20;
            float ox = _cam2D ? MathF.Round(_cam.Alvo.X) : 0, oy = _cam2D ? MathF.Round(_cam.Alvo.Y) : 0;
            for (int i = -n; i <= n; i++)
            {
                if (_cam2D)
                {
                    prof.Add(new(ox + i, oy - n, 0), new(ox + i, oy + n, 0), ox + i == 0 ? new(.3f, .7f, .35f) : cinza);
                    prof.Add(new(ox - n, oy + i, 0), new(ox + n, oy + i, 0), oy + i == 0 ? new(.7f, .28f, .28f) : cinza);
                }
                else
                {
                    const float y = 0.012f; // levemente acima do chão para evitar z-fighting
                    prof.Add(new(i, y, -n), new(i, y, n), i == 0 ? new(.25f, .3f, .7f) : cinza);
                    prof.Add(new(-n, y, i), new(n, y, i), i == 0 ? new(.7f, .28f, .28f) : cinza);
                }
            }
        }
        var sel = Sel;
        foreach (var e in Cena.Todas())
        {
            if (!e.AtivaNaHierarquia) continue;
            var w = e.MatrizMundo; var P = new Vector3(w.M41, w.M42, w.M43); bool eSel = e == sel;
            var luz = e.Get<Luz>(); var cam = e.Get<Camera>();
            if (ajudas && _mostrarGizmos && luz != null)
            {
                var cor = new Vector3(1, .85f, .35f); const float s = .3f;
                ov.Add(P - Vector3.UnitX * s, P + Vector3.UnitX * s, cor); ov.Add(P - Vector3.UnitY * s, P + Vector3.UnitY * s, cor); ov.Add(P - Vector3.UnitZ * s, P + Vector3.UnitZ * s, cor);
                if (luz.Tipo == TipoLuz.Direcional) ov.Add(P, P + Vector3.Normalize(Mat.Direcao(w, -Vector3.UnitZ)) * 2, cor);
                else if (eSel) { var c2 = new Vector3(.6f, .5f, .2f); ov.Circulo(P, Vector3.UnitX, Vector3.UnitY, luz.Alcance, c2, 48); ov.Circulo(P, Vector3.UnitX, Vector3.UnitZ, luz.Alcance, c2, 48); ov.Circulo(P, Vector3.UnitY, Vector3.UnitZ, luz.Alcance, c2, 48); }
            }
            if (ajudas && _mostrarGizmos && cam != null)
            {
                var cor = new Vector3(.8f, .8f, .9f);
                float hh = cam.Projecao == Projecao.Ortografica ? cam.TamanhoOrto : MathF.Tan(cam.FOV * Mat.Deg2Rad / 2) * 1.4f, ww = hh * 16 / 9f;
                float z = cam.Projecao == Projecao.Ortografica ? -1f : -1.4f;
                var c = new[] { (-ww, -hh), (ww, -hh), (ww, hh), (-ww, hh) }.Select(t => Mat.Ponto(w, new Vector3(t.Item1, t.Item2, z))).ToArray();
                for (int i = 0; i < 4; i++) { if (cam.Projecao == Projecao.Perspectiva) ov.Add(P, c[i], cor); ov.Add(c[i], c[(i + 1) % 4], cor); }
            }
            if (eSel)
            {
                var laranja = new Vector3(1, .62f, .2f);
                if (e.Get<MeshRenderer>() is { } mr) ov.Caixa(w, Primitivas.Limites(mr.Malha), laranja);
                else if (e.Get<SpriteRenderer>() is { } sp) ov.Caixa(Matrix4x4.CreateScale(sp.Tamanho.X, sp.Tamanho.Y, 1) * w, new Vector3(.5f, .5f, 0), laranja);
                else if (luz == null && cam == null) { const float s = .3f; ov.Add(P - Vector3.UnitX * s, P + Vector3.UnitX * s, laranja); ov.Add(P - Vector3.UnitY * s, P + Vector3.UnitY * s, laranja); }
            }
        }
    }

    // ---------------- painel ----------------
    bool _mostrarGrade = true, _mostrarGizmos = true;

    /// <summary>Mini-bússola no canto: mostra para onde apontam X, Y e Z na câmera atual.</summary>
    void DesenharEixosDaVista(ImDrawListPtr dl, Vector2 centro)
    {
        string[] nomes = { "X", "Y", "Z" };
        var itens = Enumerable.Range(0, 3).Select(i => (i, d: Mat.Direcao(_camAtual.View, Dirs[i]))).OrderByDescending(a => a.d.Z); // mais longe primeiro
        dl.AddCircleFilled(centro, 34, 0x66000000, 32);
        foreach (var (i, d) in itens)
        {
            var c = CoresEixo[i];
            uint cor = ImGui.ColorConvertFloat4ToU32(new Vector4(c.X, c.Y, c.Z, 1));
            var fim = centro + new Vector2(d.X, -d.Y) * 24;
            dl.AddLine(centro, fim, cor, 2.5f);
            dl.AddText(fim + new Vector2(-4, -8), cor, nomes[i]);
        }
    }

    void DesenharVistaCena(Vector2 pos, Vector2 tam)
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        if (Painel("Cena", pos, tam, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            var avail = ImGui.GetContentRegionAvail();
            int w = Math.Max(1, (int)avail.X), h = Math.Max(1, (int)avail.Y);
            _alvo.Redimensionar(w, h);
            _tamViewport = new Vector2(w, h);
            var origem = ImGui.GetCursorScreenPos();
            ImGui.Image((IntPtr)_alvo.Cor, new Vector2(w, h), new Vector2(0, 1), new Vector2(1, 0));
            bool hov = ImGui.IsItemHovered();
            if (ImGui.BeginDragDropTarget())   // soltar asset do painel Projeto aqui
            {
                if (ImGui.AcceptDragDropPayload("ASSET").NativePtr != null && _dragAsset != null && !_jogando)
                    SoltarAssetNoViewport(_dragAsset, ImGui.GetIO().MousePos - origem);
                ImGui.EndDragDropTarget();
            }
            var io = ImGui.GetIO();
            _mouse = io.MousePos - origem;
            _mouseNoViewport = hov || _arrasto != null ? _mouse : null;

            float aspecto = w / (float)h;
            _camAtual = CameraEditor(aspecto);                 // a vista de Cena SEMPRE usa a câmera do editor
            var vpMat = _camAtual.View * _camAtual.Proj;

            EntradaViewport(hov, io, vpMat);

            var prof = new Linhas(); var ov = new Linhas();
            LinhasDeCena(prof, ov, true);
            if (_mostrarGizmos) { CalcularGizmo(vpMat); DesenharGizmo(ov); } else _eixos.Clear();

            _render.Renderizar(Cena, _camAtual, _alvo, new OpcoesRender
            {
                LinhasComProfundidade = prof, LinhasSobrepostas = ov,
                CentroSombra = new Vector3(_cam.Alvo.X, 0, _cam.Alvo.Z),
            });

            // sobreposições da vista
            var dl = ImGui.GetWindowDrawList();
            string modo = _cam2D ? "CENA 2D" : "CENA 3D";
            string txt = $"{modo}   {_render.Draws} draws · {_render.Triangulos} tris";
            var tsz = ImGui.CalcTextSize(txt);
            dl.AddRectFilled(origem + new Vector2(8, 8), origem + new Vector2(20, 12) + tsz, 0xAA000000, 4);
            dl.AddText(origem + new Vector2(14, 10), 0xFFE5E7EB, txt);
            if (!_cam2D) DesenharEixosDaVista(dl, origem + new Vector2(46, h - 46));
            if (_arrasto == null && hov && !_arrastandoCamera)
                dl.AddText(origem + new Vector2(14, h - 24), 0x99D7DAE2, "Botão direito: orbitar · Shift+direito: pan · Roda: zoom · F: focar");
        }
        ImGui.End();
        ImGui.PopStyleVar();
    }

    void EntradaViewport(bool hov, ImGuiIOPtr io, in Matrix4x4 vp)
    {
        // câmera: botão direito/meio
        if (hov && (ImGui.IsMouseClicked(ImGuiMouseButton.Right) || ImGui.IsMouseClicked(ImGuiMouseButton.Middle)))
        { _arrastandoCamera = true; _panCamera = io.KeyShift || ImGui.IsMouseClicked(ImGuiMouseButton.Middle) || _cam2D; }
        if (_arrastandoCamera && !ImGui.IsMouseDown(ImGuiMouseButton.Right) && !ImGui.IsMouseDown(ImGuiMouseButton.Middle)) _arrastandoCamera = false;
        if (_arrastandoCamera)
        {
            var d = io.MouseDelta;
            if (_panCamera)
            {
                if (_cam2D) { float k = _cam.TamOrto * 2 / _tamViewport.Y; _cam.Alvo += new Vector3(-d.X * k, d.Y * k, 0); }
                else
                {
                    float k = _cam.Dist * 0.0016f;
                    var dir = Vector3.Normalize(_cam.Alvo - _camAtual.Pos);
                    var dir_ = Vector3.Normalize(Vector3.Cross(dir, Vector3.UnitY)); var cima = Vector3.Cross(dir_, dir);
                    _cam.Alvo += dir_ * (-d.X * k) + cima * (d.Y * k);
                }
            }
            else { _cam.Yaw -= d.X * 0.006f; _cam.Pitch = Math.Clamp(_cam.Pitch + d.Y * 0.006f, -1.5f, 1.5f); }
        }
        if (hov && io.MouseWheel != 0)
        {
            if (_cam2D) _cam.TamOrto = Math.Clamp(_cam.TamOrto * MathF.Exp(-io.MouseWheel * 0.1f), 0.5f, 200);
            else _cam.Dist = Math.Clamp(_cam.Dist * MathF.Exp(-io.MouseWheel * 0.1f), 0.5f, 300);
        }

        // seleção / gizmo: botão esquerdo
        if (hov && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            Hover(_mouse);
            if (!_jogando && _hover >= 0) IniciarArrasto(_mouse);
            else Selecionar(Escolher(_mouse));
        }
        if (_arrasto != null)
        {
            if (ImGui.IsMouseDown(ImGuiMouseButton.Left)) AtualizarArrasto(_mouse);
            else { _arrasto = null; Commit(); }
        }
    }
}
