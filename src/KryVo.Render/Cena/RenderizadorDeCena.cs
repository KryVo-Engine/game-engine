using System.Numerics;
using Silk.NET.OpenGL;

namespace KryVo.Render;

public struct DadosCamera
{
    public Matrix4x4 View, Proj;
    public Vector3 Pos;
}

public sealed class OpcoesRender
{
    public Linhas? LinhasComProfundidade, LinhasSobrepostas;
    public Vector3 CentroSombra;
}

/// <summary>
/// Renderizador único para 3D e 2D: forward Blinn-Phong com shadow map direcional (PCF 3x3),
/// até 8 luzes pontuais, sprites com blending ordenados por camada, e passes de linhas (grid/gizmos).
/// </summary>
public sealed unsafe class RenderizadorDeCena : IDisposable
{
    const int TamSombra = 2048;

    readonly GL _gl;
    readonly Shader _main, _depth, _line, _sprite;
    readonly Dictionary<Malha, GpuMesh> _malhas = new();
    readonly Dictionary<string, Textura2D?> _texturas = new();
    readonly GpuMesh _quad;
    readonly Textura2D _branca;
    readonly uint _sombraTex, _sombraFbo, _lineVao, _lineBuf;
    readonly AlvoDeRender _hdr;          // a cena é desenhada aqui (luz linear, 16 bits) antes do pós-processo
    readonly PosProcessador _pos;

    public int Draws, Triangulos;

    public RenderizadorDeCena(GL gl)
    {
        _gl = gl;
        _main = new Shader(gl, Fontes.MainVS, Fontes.MainFS);
        _depth = new Shader(gl, Fontes.DepthVS, Fontes.DepthFS);
        _line = new Shader(gl, Fontes.LineVS, Fontes.LineFS);
        _sprite = new Shader(gl, Fontes.SpriteVS, Fontes.SpriteFS);
        var q = Primitivas.Quad();
        _quad = new GpuMesh(gl, q.Item1, q.Item2, q.Item3, q.Item4);
        _branca = Textura2D.Cor(gl, 255, 255, 255, 255);
        _hdr = new AlvoDeRender(gl, hdr: true);
        _pos = new PosProcessador(gl);

        _sombraTex = gl.GenTexture();
        gl.BindTexture(TextureTarget.Texture2D, _sombraTex);
        gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.DepthComponent24, TamSombra, TamSombra, 0, PixelFormat.DepthComponent, PixelType.UnsignedInt, (void*)0);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
        _sombraFbo = gl.GenFramebuffer();
        gl.BindFramebuffer(FramebufferTarget.Framebuffer, _sombraFbo);
        gl.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, TextureTarget.Texture2D, _sombraTex, 0);
        gl.DrawBuffer(DrawBufferMode.None); gl.ReadBuffer(ReadBufferMode.None);
        gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);

        _lineVao = gl.GenVertexArray(); _lineBuf = gl.GenBuffer();
        gl.BindVertexArray(_lineVao);
        gl.BindBuffer(BufferTargetARB.ArrayBuffer, _lineBuf);
        gl.EnableVertexAttribArray(0); gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 24, (void*)0);
        gl.EnableVertexAttribArray(1); gl.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, 24, (void*)12);
        gl.BindVertexArray(0);
    }

    GpuMesh Malha(Malha m)
    {
        if (_malhas.TryGetValue(m, out var g)) return g;
        var d = Primitivas.Gerar(m);
        return _malhas[m] = new GpuMesh(_gl, d.pos, d.nrm, d.uv, d.idx);
    }

    Textura2D Textura(string caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho)) return _branca;
        if (!_texturas.TryGetValue(caminho, out var t)) _texturas[caminho] = t = Textura2D.Arquivo(_gl, Projeto.Resolver(caminho));
        return t ?? _branca;
    }

    /// <summary>Textura de um asset (caminho relativo a Assets/) para mostrar em miniaturas do editor.</summary>
    public (uint id, int largura, int altura) InfoDaTextura(string caminho)
    {
        var t = Textura(caminho);
        return (t.Id, t.Largura, t.Altura);
    }

    void DesenharLinhas(Linhas? l, in DadosCamera cam, bool profundidade)
    {
        if (l == null || l.Dados.Count == 0) return;
        _line.Usar();
        _line.Mat4("u_view", cam.View); _line.Mat4("u_proj", cam.Proj);
        _gl.BindVertexArray(_lineVao);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _lineBuf);
        var arr = l.Dados.ToArray();
        fixed (float* p = arr) _gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(arr.Length * 4), p, BufferUsageARB.DynamicDraw);
        if (profundidade) _gl.Enable(EnableCap.DepthTest); else _gl.Disable(EnableCap.DepthTest);
        _gl.DrawArrays(PrimitiveType.Lines, 0, (uint)(arr.Length / 6));
        _gl.BindVertexArray(0);
    }

    public void Renderizar(Cena cena, in DadosCamera cam, AlvoDeRender alvo, OpcoesRender? op = null)
    {
        op ??= new OpcoesRender();
        var gl = _gl;
        var malhas = new List<(Matrix4x4 modelo, MeshRenderer mr)>();
        var sprites = new List<(Matrix4x4 modelo, SpriteRenderer sp, float dist)>();
        bool ortografica = cam.Proj.M44 > 0.5f;   // câmera ortográfica: ordena por altura (Y) — "quem está atrás" desenha primeiro
        var pontuais = new List<(Vector3 pos, Vector3 cor, float alc)>();
        (Vector3 paraLuz, Vector3 cor)? dir = null;

        foreach (var e in cena.Todas())
        {
            if (!e.AtivaNaHierarquia) continue;
            var w = e.MatrizMundo;
            if (e.Get<MeshRenderer>() is { Ativo: true } mr) malhas.Add((w, mr));
            if (e.Get<SpriteRenderer>() is { Ativo: true } sp)
            {
                var pos = new Vector3(w.M41, w.M42, w.M43);
                sprites.Add((Matrix4x4.CreateScale(sp.Tamanho.X, sp.Tamanho.Y, 1) * w, sp, ortografica ? pos.Y : Vector3.Distance(pos, cam.Pos)));
            }
            if (e.Get<Luz>() is { Ativo: true } l)
            {
                var cor = new Vector3(l.Cor.X, l.Cor.Y, l.Cor.Z) * l.Intensidade;
                if (l.Tipo == TipoLuz.Direcional) { dir ??= (Vector3.Normalize(-Mat.Direcao(w, -Vector3.UnitZ)), cor); }
                else if (pontuais.Count < Fontes.MaxPontuais) pontuais.Add((new Vector3(w.M41, w.M42, w.M43), cor, l.Alcance));
            }
        }

        // --- passe de sombra ---
        var lightVP = Matrix4x4.Identity;
        bool temSombra = dir.HasValue && cena.Sombras && malhas.Count > 0;
        if (temSombra)
        {
            const float R = 22;
            var paraLuz = dir!.Value.paraLuz;
            var up = MathF.Abs(paraLuz.Y) > 0.99f ? Vector3.UnitZ : Vector3.UnitY;
            lightVP = Matrix4x4.CreateLookAt(op.CentroSombra + paraLuz * 60, op.CentroSombra, up) * Mat.Ortografica(-R, R, -R, R, 1, 120);
            gl.BindFramebuffer(FramebufferTarget.Framebuffer, _sombraFbo);
            gl.Viewport(0, 0, TamSombra, TamSombra);
            gl.Clear(ClearBufferMask.DepthBufferBit);
            gl.Enable(EnableCap.DepthTest); gl.Enable(EnableCap.PolygonOffsetFill); gl.PolygonOffset(2, 4);
            gl.Disable(EnableCap.Blend);
            _depth.Usar(); _depth.Mat4("u_lightVP", lightVP);
            foreach (var (modelo, mr) in malhas)
            {
                if (!mr.ProjetaSombra || mr.SemLuz) continue;
                var g = Malha(mr.Malha);
                _depth.Mat4("u_model", modelo);
                gl.BindVertexArray(g.Vao); gl.DrawElements(PrimitiveType.Triangles, g.Contagem, DrawElementsType.UnsignedShort, (void*)0);
            }
            gl.Disable(EnableCap.PolygonOffsetFill);
        }

        // --- passe principal (em HDR; o pós-processo converte para a tela) ---
        _hdr.Redimensionar(alvo.Largura, alvo.Altura);
        gl.BindFramebuffer(FramebufferTarget.Framebuffer, _hdr.Fbo);
        gl.Viewport(0, 0, (uint)_hdr.Largura, (uint)_hdr.Altura);
        gl.ClearColor(MathF.Pow(cena.CorCeu.X, 2.2f), MathF.Pow(cena.CorCeu.Y, 2.2f), MathF.Pow(cena.CorCeu.Z, 2.2f), 1);
        gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        gl.Enable(EnableCap.DepthTest); gl.DepthMask(true);
        gl.Disable(EnableCap.CullFace);

        _main.Usar();
        _main.Mat4("u_view", cam.View); _main.Mat4("u_proj", cam.Proj); _main.Mat4("u_lightVP", lightVP);
        _main.Vec3("u_cam", cam.Pos); _main.Vec3("u_ambient", cena.CorAmbiente);
        _main.Float("u_fogDensity", cena.NeblinaDensidade); _main.Vec3("u_fogColor", cena.CorNeblina);
        _main.Int("u_hasDir", dir.HasValue ? 1 : 0); _main.Int("u_hasShadow", temSombra ? 1 : 0);
        if (dir.HasValue) { _main.Vec3("u_dirToLight", dir.Value.paraLuz); _main.Vec3("u_dirCol", dir.Value.cor); }
        _main.Int("u_nPoint", pontuais.Count);
        if (pontuais.Count > 0)
        {
            _main.Vec3Array("u_pPos[0]", pontuais.SelectMany(p => new[] { p.pos.X, p.pos.Y, p.pos.Z }).ToArray());
            _main.Vec3Array("u_pCol[0]", pontuais.SelectMany(p => new[] { p.cor.X, p.cor.Y, p.cor.Z }).ToArray());
            _main.FloatArray("u_pRange[0]", pontuais.Select(p => p.alc).ToArray());
        }
        gl.ActiveTexture(TextureUnit.Texture0); gl.BindTexture(TextureTarget.Texture2D, _sombraTex);
        _main.Int("u_shadow", 0);

        Draws = 0; Triangulos = 0;
        foreach (var (modelo, mr) in malhas)
        {
            var g = Malha(mr.Malha);
            _main.Mat4("u_model", modelo); _main.Vec4("u_color", mr.Cor);
            _main.Float("u_shine", mr.Brilho); _main.Int("u_unlit", mr.SemLuz ? 1 : 0); _main.Float("u_emit", mr.Emissao);
            gl.BindVertexArray(g.Vao); gl.DrawElements(PrimitiveType.Triangles, g.Contagem, DrawElementsType.UnsignedShort, (void*)0);
            Draws++; Triangulos += (int)g.Contagem / 3;
        }

        // --- sprites (ordenados: camada, depois mais distante primeiro) ---
        if (sprites.Count > 0)
        {
            gl.Enable(EnableCap.Blend); gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            gl.DepthFunc(DepthFunction.Lequal); // sprites no mesmo Z (2D) não podem se rejeitar
            _sprite.Usar(); _sprite.Mat4("u_view", cam.View); _sprite.Mat4("u_proj", cam.Proj); _sprite.Int("u_tex", 0);
            _sprite.Vec3("u_ambient", cena.CorAmbiente);
            _sprite.Int("u_hasDir", dir.HasValue ? 1 : 0);
            if (dir.HasValue) { _sprite.Vec3("u_dirToLight", dir.Value.paraLuz); _sprite.Vec3("u_dirCol", dir.Value.cor); }
            _sprite.Int("u_nPoint", pontuais.Count);
            if (pontuais.Count > 0)
            {
                _sprite.Vec3Array("u_pPos[0]", pontuais.SelectMany(p => new[] { p.pos.X, p.pos.Y, p.pos.Z }).ToArray());
                _sprite.Vec3Array("u_pCol[0]", pontuais.SelectMany(p => new[] { p.cor.X, p.cor.Y, p.cor.Z }).ToArray());
                _sprite.FloatArray("u_pRange[0]", pontuais.Select(p => p.alc).ToArray());
            }
            gl.ActiveTexture(TextureUnit.Texture0);
            gl.BindVertexArray(_quad.Vao);
            foreach (var (modelo, sp, _) in sprites.OrderBy(s => s.sp.Camada).ThenByDescending(s => s.dist))
            {
                gl.BindTexture(TextureTarget.Texture2D, Textura(sp.Textura).Id);
                _sprite.Mat4("u_model", modelo); _sprite.Vec4("u_color", sp.Cor);
                _sprite.Int("u_lit", sp.Iluminado ? 1 : 0); _sprite.Float("u_emit", sp.Emissao);
                gl.DrawElements(PrimitiveType.Triangles, _quad.Contagem, DrawElementsType.UnsignedShort, (void*)0);
                Draws++; Triangulos += 2;
            }
            gl.DepthFunc(DepthFunction.Less); gl.Disable(EnableCap.Blend);
        }
        gl.BindVertexArray(0);

        // --- pós-processo: HDR → bloom/tonemap/vinheta → alvo (sRGB) ---
        _pos.Aplicar(_hdr.Cor, _hdr.Largura, _hdr.Altura, cena.Pos, alvo);

        // grade e gizmos vão por cima, já sem pós-processo; reaproveitam a profundidade da cena
        if (op.LinhasComProfundidade != null || op.LinhasSobrepostas != null)
        {
            gl.BindFramebuffer(FramebufferTarget.ReadFramebuffer, _hdr.Fbo);
            gl.BindFramebuffer(FramebufferTarget.DrawFramebuffer, alvo.Fbo);
            gl.BlitFramebuffer(0, 0, _hdr.Largura, _hdr.Altura, 0, 0, alvo.Largura, alvo.Altura, (uint)ClearBufferMask.DepthBufferBit, BlitFramebufferFilter.Nearest);
            gl.BindFramebuffer(FramebufferTarget.Framebuffer, alvo.Fbo);
            gl.Viewport(0, 0, (uint)alvo.Largura, (uint)alvo.Altura);
            gl.DepthMask(true);
            DesenharLinhas(op.LinhasComProfundidade, cam, true);
            DesenharLinhas(op.LinhasSobrepostas, cam, false);
        }
        gl.Enable(EnableCap.DepthTest);
        gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }

    public void Dispose() { _main.Dispose(); _depth.Dispose(); _line.Dispose(); _sprite.Dispose(); _pos.Dispose(); _hdr.Dispose(); }
}
