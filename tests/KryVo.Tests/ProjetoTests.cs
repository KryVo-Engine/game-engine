namespace KryVo.Tests;

public class ProjetoTests
{
    [Fact]
    public void Abrir_cria_as_pastas_padrao_e_resolve_caminhos_relativos()
    {
        var raiz = Path.Combine(Path.GetTempPath(), "kryvo-teste-" + Guid.NewGuid().ToString("N"));
        try
        {
            Projeto.Abrir(raiz);
            foreach (var p in Projeto.PastasPadrao) Assert.True(Directory.Exists(Path.Combine(raiz, "Assets", p)));

            var abs = Projeto.Resolver("Sprites/heroi.png");
            Assert.Equal(Path.Combine(raiz, "Assets", "Sprites", "heroi.png"), abs);
            Assert.Equal("Sprites/heroi.png", Projeto.Relativo(abs));
            Assert.Equal(abs, Projeto.Resolver(abs));            // caminho absoluto passa sem mudar
        }
        finally { Directory.Delete(raiz, true); }
    }

    [Fact]
    public void Localizar_respeita_argumento_explicito()
    {
        Assert.Equal(@"C:\meu\jogo", Projeto.Localizar(@"C:\meu\jogo"));
    }
}
