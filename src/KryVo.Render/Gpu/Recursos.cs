using System.Numerics;
using Silk.NET.OpenGL;
using StbImageSharp;

namespace KryVo.Render;

public sealed unsafe class Shader : IDisposable
{
    readonly GL _gl;
    public readonly uint Id;
    readonly Dictionary<string, int> _locs = new();

    public Shader(GL gl, string vs, string fs)
    {
        _gl = gl;
        uint Compilar(ShaderType tipo, string src)
        {
            uint s = gl.CreateShader(tipo);
            gl.ShaderSource(s, src);
            gl.CompileShader(s);
            gl.GetShader(s, ShaderParameterName.CompileStatus, out int ok);
            if (ok == 0) throw new Exception($"Shader {tipo}: {gl.GetShaderInfoLog(s)}");
            return s;
        }
        uint v = Compilar(ShaderType.VertexShader, vs), f = Compilar(ShaderType.FragmentShader, fs);
        Id = gl.CreateProgram();
        gl.AttachShader(Id, v); gl.AttachShader(Id, f);
        gl.LinkProgram(Id);
        gl.GetProgram(Id, ProgramPropertyARB.LinkStatus, out int linked);
        if (linked == 0) throw new Exception("Link: " + gl.GetProgramInfoLog(Id));
        gl.DeleteShader(v); gl.DeleteShader(f);
    }

    public void Usar() => _gl.UseProgram(Id);
    int Loc(string n) { if (!_locs.TryGetValue(n, out var l)) _locs[n] = l = _gl.GetUniformLocation(Id, n); return l; }

    public void Mat4(string n, in Matrix4x4 m) { fixed (float* p = &m.M11) _gl.UniformMatrix4(Loc(n), 1, false, p); }
    public void Vec2(string n, Vector2 v) => _gl.Uniform2(Loc(n), v.X, v.Y);
    public void Vec3(string n, Vector3 v) => _gl.Uniform3(Loc(n), v.X, v.Y, v.Z);
    public void Vec4(string n, Vector4 v) => _gl.Uniform4(Loc(n), v.X, v.Y, v.Z, v.W);
    public void Float(string n, float v) => _gl.Uniform1(Loc(n), v);
    public void Int(string n, int v) => _gl.Uniform1(Loc(n), v);
    public void Vec3Array(string n, float[] v) { fixed (float* p = v) _gl.Uniform3(Loc(n), (uint)(v.Length / 3), p); }
    public void FloatArray(string n, float[] v) { fixed (float* p = v) _gl.Uniform1(Loc(n), (uint)v.Length, p); }

    public void Dispose() => _gl.DeleteProgram(Id);
}

public sealed unsafe class GpuMesh
{
    public uint Vao, Contagem;

    public GpuMesh(GL gl, float[] pos, float[] nrm, float[]? uv, ushort[] idx)
    {
        Vao = gl.GenVertexArray();
        gl.BindVertexArray(Vao);
        void Buf(uint loc, float[] dados, int comp)
        {
            uint b = gl.GenBuffer();
            gl.BindBuffer(BufferTargetARB.ArrayBuffer, b);
            fixed (float* p = dados) gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(dados.Length * 4), p, BufferUsageARB.StaticDraw);
            gl.EnableVertexAttribArray(loc);
            gl.VertexAttribPointer(loc, comp, VertexAttribPointerType.Float, false, 0, (void*)0);
        }
        Buf(0, pos, 3); Buf(1, nrm, 3);
        if (uv != null) Buf(2, uv, 2);
        uint ib = gl.GenBuffer();
        gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, ib);
        fixed (ushort* p = idx) gl.BufferData(BufferTargetARB.ElementArrayBuffer, (nuint)(idx.Length * 2), p, BufferUsageARB.StaticDraw);
        Contagem = (uint)idx.Length;
        gl.BindVertexArray(0);
    }
}

/// <summary>Geração procedural das primitivas (unitárias, centradas na origem).</summary>
public static class Primitivas
{
    public static (float[] pos, float[] nrm, float[] uv, ushort[] idx) Gerar(Malha m) => m switch
    {
        Malha.Cubo => Cubo(), Malha.Plano => Plano(), Malha.Esfera => Esfera(), _ => Cilindro(),
    };

    public static (float[], float[], float[], ushort[]) Quad() => Plano2D();

    static (float[], float[], float[], ushort[]) Plano2D() => (
        new float[] { -.5f, -.5f, 0, .5f, -.5f, 0, .5f, .5f, 0, -.5f, .5f, 0 },
        new float[] { 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1 },
        new float[] { 0, 0, 1, 0, 1, 1, 0, 1 },
        new ushort[] { 0, 1, 2, 0, 2, 3 });

    static (float[], float[], float[], ushort[]) Plano() => (
        new float[] { -.5f, 0, -.5f, .5f, 0, -.5f, .5f, 0, .5f, -.5f, 0, .5f },
        new float[] { 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0 },
        new float[] { 0, 0, 1, 0, 1, 1, 0, 1 },
        new ushort[] { 0, 2, 1, 0, 3, 2 });

    static (float[], float[], float[], ushort[]) Cubo()
    {
        Vector3[][] faces =
        {
            new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ }, new[] { -Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY },
            new[] { Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX }, new[] { -Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ },
            new[] { Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY }, new[] { -Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX },
        };
        var pos = new List<float>(); var nrm = new List<float>(); var uv = new List<float>(); var idx = new List<ushort>();
        foreach (var f in faces)
        {
            ushort b = (ushort)(pos.Count / 3);
            foreach (var (a, c) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
            {
                var p = f[0] * .5f + f[1] * a * .5f + f[2] * c * .5f;
                pos.AddRange(new[] { p.X, p.Y, p.Z }); nrm.AddRange(new[] { f[0].X, f[0].Y, f[0].Z });
                uv.AddRange(new[] { (a + 1) / 2f, (c + 1) / 2f });
            }
            idx.AddRange(new ushort[] { b, (ushort)(b + 1), (ushort)(b + 2), b, (ushort)(b + 2), (ushort)(b + 3) });
        }
        return (pos.ToArray(), nrm.ToArray(), uv.ToArray(), idx.ToArray());
    }

    static (float[], float[], float[], ushort[]) Esfera(int seg = 32, int rings = 16)
    {
        var pos = new List<float>(); var nrm = new List<float>(); var uv = new List<float>(); var idx = new List<ushort>();
        for (int y = 0; y <= rings; y++)
        {
            float phi = (float)y / rings * MathF.PI;
            for (int x = 0; x <= seg; x++)
            {
                float th = (float)x / seg * MathF.PI * 2;
                var n = new Vector3(MathF.Sin(phi) * MathF.Cos(th), MathF.Cos(phi), MathF.Sin(phi) * MathF.Sin(th));
                pos.AddRange(new[] { n.X * .5f, n.Y * .5f, n.Z * .5f }); nrm.AddRange(new[] { n.X, n.Y, n.Z });
                uv.AddRange(new[] { (float)x / seg, 1f - (float)y / rings });
            }
        }
        for (int y = 0; y < rings; y++) for (int x = 0; x < seg; x++)
        {
            ushort a = (ushort)(y * (seg + 1) + x), b = (ushort)(a + seg + 1);
            idx.AddRange(new ushort[] { a, (ushort)(a + 1), b, (ushort)(a + 1), (ushort)(b + 1), b });
        }
        return (pos.ToArray(), nrm.ToArray(), uv.ToArray(), idx.ToArray());
    }

    static (float[], float[], float[], ushort[]) Cilindro(int seg = 32)
    {
        var pos = new List<float>(); var nrm = new List<float>(); var uv = new List<float>(); var idx = new List<ushort>();
        for (int i = 0; i <= seg; i++)
        {
            float th = (float)i / seg * MathF.PI * 2, c = MathF.Cos(th), s = MathF.Sin(th);
            pos.AddRange(new[] { c * .5f, -.5f, s * .5f, c * .5f, .5f, s * .5f }); nrm.AddRange(new[] { c, 0, s, c, 0, s });
            uv.AddRange(new[] { (float)i / seg, 0, (float)i / seg, 1 });
        }
        for (int i = 0; i < seg; i++) { ushort a = (ushort)(i * 2); idx.AddRange(new ushort[] { a, (ushort)(a + 1), (ushort)(a + 2), (ushort)(a + 1), (ushort)(a + 3), (ushort)(a + 2) }); }
        foreach (var (y, ny) in new[] { (.5f, 1f), (-.5f, -1f) })
        {
            ushort centro = (ushort)(pos.Count / 3);
            pos.AddRange(new[] { 0, y, 0 }); nrm.AddRange(new[] { 0, ny, 0 }); uv.AddRange(new[] { .5f, .5f });
            for (int i = 0; i <= seg; i++)
            {
                float th = (float)i / seg * MathF.PI * 2;
                pos.AddRange(new[] { MathF.Cos(th) * .5f, y, MathF.Sin(th) * .5f }); nrm.AddRange(new[] { 0, ny, 0 });
                uv.AddRange(new[] { MathF.Cos(th) * .5f + .5f, MathF.Sin(th) * .5f + .5f });
            }
            for (int i = 0; i < seg; i++)
                idx.AddRange(ny > 0
                    ? new ushort[] { centro, (ushort)(centro + 2 + i), (ushort)(centro + 1 + i) }
                    : new ushort[] { centro, (ushort)(centro + 1 + i), (ushort)(centro + 2 + i) });
        }
        return (pos.ToArray(), nrm.ToArray(), uv.ToArray(), idx.ToArray());
    }

    /// <summary>Meia-extensão local usada em seleção/picking.</summary>
    public static Vector3 Limites(Malha m) => m == Malha.Plano ? new(.5f, .005f, .5f) : new(.5f, .5f, .5f);
}

public sealed unsafe class Textura2D : IDisposable
{
    readonly GL _gl;
    public uint Id; public int Largura, Altura;

    Textura2D(GL gl) { _gl = gl; }

    public static Textura2D Cor(GL gl, byte r, byte g, byte b, byte a) => De(gl, new[] { r, g, b, a }, 1, 1);

    public static Textura2D? Arquivo(GL gl, string caminho)
    {
        try
        {
            StbImage.stbi_set_flip_vertically_on_load(1);
            using var fs = File.OpenRead(caminho);
            var img = ImageResult.FromStream(fs, ColorComponents.RedGreenBlueAlpha);
            return De(gl, img.Data, img.Width, img.Height);
        }
        catch (Exception e) { Log.Erro($"Textura '{caminho}': {e.Message}"); return null; }
    }

    static Textura2D De(GL gl, byte[] dados, int w, int h)
    {
        var t = new Textura2D(gl) { Largura = w, Altura = h, Id = gl.GenTexture() };
        gl.BindTexture(TextureTarget.Texture2D, t.Id);
        fixed (byte* p = dados) gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba8, (uint)w, (uint)h, 0, PixelFormat.Rgba, PixelType.UnsignedByte, p);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)(w > 1 ? TextureMinFilter.LinearMipmapLinear : TextureMinFilter.Nearest));
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)(w > 1 ? TextureMagFilter.Linear : TextureMagFilter.Nearest));
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
        if (w > 1) gl.GenerateMipmap(TextureTarget.Texture2D);
        return t;
    }

    public void Dispose() => _gl.DeleteTexture(Id);
}

/// <summary>Framebuffer offscreen (cor + profundidade) — o viewport do editor é desenhado aqui.</summary>
public sealed unsafe class AlvoDeRender : IDisposable
{
    readonly GL _gl;
    readonly bool _hdr;
    public uint Fbo, Cor, Prof; public int Largura, Altura;

    /// <param name="hdr">true = cor em ponto flutuante (16 bits por canal), para luz acima de 1.0 antes do tonemap.</param>
    public AlvoDeRender(GL gl, bool hdr = false) { _gl = gl; _hdr = hdr; }

    public void Redimensionar(int w, int h)
    {
        w = Math.Max(w, 1); h = Math.Max(h, 1);
        if (w == Largura && h == Altura && Fbo != 0) return;
        Dispose();
        Largura = w; Altura = h;
        Fbo = _gl.GenFramebuffer();
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, Fbo);
        Cor = _gl.GenTexture();
        _gl.BindTexture(TextureTarget.Texture2D, Cor);
        _gl.TexImage2D(TextureTarget.Texture2D, 0, _hdr ? InternalFormat.Rgba16f : InternalFormat.Rgba8, (uint)w, (uint)h, 0, PixelFormat.Rgba,
            _hdr ? PixelType.HalfFloat : PixelType.UnsignedByte, (void*)0);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
        _gl.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0, TextureTarget.Texture2D, Cor, 0);
        Prof = _gl.GenRenderbuffer();
        _gl.BindRenderbuffer(RenderbufferTarget.Renderbuffer, Prof);
        _gl.RenderbufferStorage(RenderbufferTarget.Renderbuffer, InternalFormat.DepthComponent24, (uint)w, (uint)h);
        _gl.FramebufferRenderbuffer(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, RenderbufferTarget.Renderbuffer, Prof);
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }

    public void Dispose()
    {
        if (Fbo == 0) return;
        _gl.DeleteFramebuffer(Fbo); _gl.DeleteTexture(Cor); _gl.DeleteRenderbuffer(Prof);
        Fbo = Cor = Prof = 0;
    }
}

/// <summary>Acumulador de segmentos coloridos (grid, gizmos, contornos).</summary>
public sealed class Linhas
{
    public readonly List<float> Dados = new();

    public void Add(Vector3 a, Vector3 b, Vector3 c)
    {
        Dados.AddRange(new[] { a.X, a.Y, a.Z, c.X, c.Y, c.Z, b.X, b.Y, b.Z, c.X, c.Y, c.Z });
    }

    public void Circulo(Vector3 centro, Vector3 u, Vector3 v, float r, Vector3 cor, int n = 40)
    {
        Vector3? ant = null;
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n * MathF.PI * 2;
            var p = centro + u * (MathF.Cos(t) * r) + v * (MathF.Sin(t) * r);
            if (ant.HasValue) Add(ant.Value, p, cor);
            ant = p;
        }
    }

    public void Caixa(in Matrix4x4 mundo, Vector3 meio, Vector3 cor)
    {
        var P = new Vector3[8]; int k = 0;
        foreach (var x in new[] { -1, 1 }) foreach (var y in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 })
            P[k++] = Mat.Ponto(mundo, new Vector3(x * meio.X, y * meio.Y, z * meio.Z));
        foreach (var (a, b) in new[] { (0, 1), (2, 3), (4, 5), (6, 7), (0, 2), (1, 3), (4, 6), (5, 7), (0, 4), (1, 5), (2, 6), (3, 7) }) Add(P[a], P[b], cor);
    }
}
