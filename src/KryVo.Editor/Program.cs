using ImGuiNET;
using KryVo;
using KryVo.Editor;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.OpenGL.Extensions.ImGui;
using Silk.NET.Windowing;

var opcoes = WindowOptions.Default with
{
    Size = new Vector2D<int>(1600, 900),
    Title = "KryVo Engine",
    VSync = true,
    API = new GraphicsAPI(ContextAPI.OpenGL, ContextProfile.Core, ContextFlags.ForwardCompatible, new APIVersion(3, 3)),
};

using var janela = Window.Create(opcoes);
GL gl = null!;
IInputContext entrada = null!;
ImGuiController imgui = null!;
App app = null!;
string? capturaPath = args.FirstOrDefault(a => a.StartsWith("--screenshot="))?["--screenshot=".Length..];
int quadros = 0;

janela.Load += () =>
{
    gl = GL.GetApi(janela);
    entrada = janela.CreateInput();

    var fonte = @"C:\Windows\Fonts\segoeui.ttf";
    imgui = File.Exists(fonte)
        ? new ImGuiController(gl, janela, entrada, new ImGuiFontConfig(fonte, 18))
        : new ImGuiController(gl, janela, entrada);
    Tema.Aplicar();

    foreach (var kb in entrada.Keyboards)
    {
        kb.KeyDown += (_, k, _) => { if (!ImGui.GetIO().WantTextInput && Input.Teclas.Add(k.ToString())) Input.Pressionadas.Add(k.ToString()); };
        kb.KeyUp += (_, k, _) => Input.Teclas.Remove(k.ToString());
    }
    Projeto.Abrir(Projeto.Localizar(args.FirstOrDefault(a => a.StartsWith("--projeto="))?["--projeto=".Length..]));
    AssetsDeExemplo.Garantir();
    app = new App(gl);
    janela.FileDrop += caminhos => app.Importar(caminhos);   // soltar arquivos do Explorer = importar para Assets
    if (capturaPath != null) app.PrepararTeste(args);
    Log.Info("Projeto: " + Projeto.Raiz);
    Log.Info($"OpenGL: {gl.GetStringS(StringName.Renderer)} · {gl.GetStringS(StringName.Version)}");
};

janela.Render += dt =>
{
    imgui.Update((float)dt);
    app.Frame((float)dt);

    gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    gl.Viewport(janela.FramebufferSize);
    gl.ClearColor(0.08f, 0.09f, 0.11f, 1);
    gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
    imgui.Render();
    Input.Pressionadas.Clear();

    if (capturaPath != null && ++quadros == 40)
    {
        var s = janela.FramebufferSize; var px = new byte[s.X * s.Y * 4];
        unsafe { fixed (byte* p = px) gl.ReadPixels(0, 0, (uint)s.X, (uint)s.Y, PixelFormat.Rgba, PixelType.UnsignedByte, p); }
        var flip = new byte[px.Length];
        for (int y = 0; y < s.Y; y++) Array.Copy(px, y * s.X * 4, flip, (s.Y - 1 - y) * s.X * 4, s.X * 4);
        for (int i = 3; i < flip.Length; i += 4) flip[i] = 255;
        using (var fs = File.Create(capturaPath))
            new StbImageWriteSharp.ImageWriter().WritePng(flip, s.X, s.Y, StbImageWriteSharp.ColorComponents.RedGreenBlueAlpha, fs);
        Log.Info("Captura salva em " + capturaPath);
        janela.Close();
    }
};

janela.FramebufferResize += s => gl.Viewport(s);
janela.Closing += () => { imgui?.Dispose(); entrada?.Dispose(); gl?.Dispose(); };

janela.Run();
