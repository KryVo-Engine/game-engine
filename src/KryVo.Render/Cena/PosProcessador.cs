using System.Numerics;
using Silk.NET.OpenGL;

namespace KryVo.Render;

/// <summary>
/// Passe final: bloom (brilho → desfoque gaussiano em meia resolução) + tonemap ACES + vinheta + saturação/contraste.
/// Lê a cena HDR e escreve o resultado (sRGB) no alvo.
/// </summary>
public sealed unsafe class PosProcessador : IDisposable
{
    readonly GL _gl;
    readonly Shader _brilho, _blur, _composto;
    readonly AlvoDeRender _a, _b;       // meia resolução (ping-pong do desfoque)
    readonly uint _vao;                 // VAO vazio: o triângulo de tela cheia sai de gl_VertexID

    public PosProcessador(GL gl)
    {
        _gl = gl;
        _brilho = new Shader(gl, Fontes.TelaCheiaVS, Fontes.BrilhoFS);
        _blur = new Shader(gl, Fontes.TelaCheiaVS, Fontes.BlurFS);
        _composto = new Shader(gl, Fontes.TelaCheiaVS, Fontes.CompostoFS);
        _a = new AlvoDeRender(gl, hdr: true);
        _b = new AlvoDeRender(gl, hdr: true);
        _vao = gl.GenVertexArray();
    }

    void Triangulo() { _gl.BindVertexArray(_vao); _gl.DrawArrays(PrimitiveType.Triangles, 0, 3); _gl.BindVertexArray(0); }

    void Destino(AlvoDeRender t) { _gl.BindFramebuffer(FramebufferTarget.Framebuffer, t.Fbo); _gl.Viewport(0, 0, (uint)t.Largura, (uint)t.Altura); }

    void Textura(int unidade, uint tex)
    {
        _gl.ActiveTexture(TextureUnit.Texture0 + unidade);
        _gl.BindTexture(TextureTarget.Texture2D, tex);
    }

    public void Aplicar(uint texCena, int w, int h, ConfigPosProcesso c, AlvoDeRender destino)
    {
        _gl.Disable(EnableCap.DepthTest); _gl.Disable(EnableCap.Blend); _gl.Disable(EnableCap.CullFace);

        bool bloom = c.Ativo && c.Bloom && c.BloomIntensidade > 0;
        uint texBloom = texCena;
        if (bloom)
        {
            int bw = Math.Max(w / 2, 1), bh = Math.Max(h / 2, 1);
            _a.Redimensionar(bw, bh); _b.Redimensionar(bw, bh);

            Destino(_a); _brilho.Usar(); Textura(0, texCena);
            _brilho.Int("u_tex", 0); _brilho.Float("u_limiar", c.BloomLimiar);
            Triangulo();

            _blur.Usar(); _blur.Int("u_tex", 0);
            for (int i = 0; i < 3; i++)                    // 3 passadas H+V = desfoque largo e suave
            {
                Destino(_b); Textura(0, _a.Cor); _blur.Vec2("u_dir", new Vector2(1f / bw, 0)); Triangulo();
                Destino(_a); Textura(0, _b.Cor); _blur.Vec2("u_dir", new Vector2(0, 1f / bh)); Triangulo();
            }
            texBloom = _a.Cor;
        }

        Destino(destino);
        _composto.Usar();
        Textura(0, texCena); Textura(1, texBloom);
        _composto.Int("u_cena", 0); _composto.Int("u_bloom", 1);
        _composto.Int("u_pos", c.Ativo ? 1 : 0); _composto.Int("u_tonemap", c.Tonemap ? 1 : 0);
        _composto.Float("u_exposicao", c.Exposicao); _composto.Float("u_bloomInt", bloom ? c.BloomIntensidade : 0);
        _composto.Float("u_vinheta", c.Vinheta); _composto.Float("u_sat", c.Saturacao); _composto.Float("u_contraste", c.Contraste);
        Triangulo();
        _gl.ActiveTexture(TextureUnit.Texture0);
    }

    public void Dispose() { _brilho.Dispose(); _blur.Dispose(); _composto.Dispose(); _a.Dispose(); _b.Dispose(); }
}
