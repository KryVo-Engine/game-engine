using System.Numerics;
using PrimeiroJogo;

namespace KryVo.Tests;

public class MatematicaTests
{
    [Fact]
    public void Inversa_vezes_original_e_identidade()
    {
        var m = Mat.Trs(new(1, 2, 3), new(30, 45, 60), new(2, 1, 0.5f));
        var r = m * Mat.Inversa(m);
        Assert.True(Matrix4x4.Identity.Equals(r) || MaxDiff(r, Matrix4x4.Identity) < 1e-4f);
    }

    [Fact]
    public void Projetar_e_Raio_sao_inversos()
    {
        var vp = Matrix4x4.CreateLookAt(new(0, 3, 8), Vector3.Zero, Vector3.UnitY) * Mat.Perspectiva(60, 1.5f, 0.1f, 100);
        var alvo = new Vector3(1, 0.5f, -1);
        Assert.True(Mat.Projetar(vp, alvo, 900, 600, out var tela));
        var (o, d) = Mat.Raio(vp, tela.X, tela.Y, 900, 600);
        var q = o + d * Vector3.Distance(o, alvo);
        Assert.True(Vector3.Distance(q, alvo) < 0.02f);
    }

    static float MaxDiff(Matrix4x4 a, Matrix4x4 b) => new[]
    {
        a.M11 - b.M11, a.M12 - b.M12, a.M13 - b.M13, a.M14 - b.M14, a.M21 - b.M21, a.M22 - b.M22, a.M23 - b.M23, a.M24 - b.M24,
        a.M31 - b.M31, a.M32 - b.M32, a.M33 - b.M33, a.M34 - b.M34, a.M41 - b.M41, a.M42 - b.M42, a.M43 - b.M43, a.M44 - b.M44,
    }.Max(MathF.Abs);
}

public class CenaTests
{
    [Fact]
    public void Reparentar_recusa_ciclo()
    {
        var s = new Cena();
        var a = s.Adicionar(new Entidade("a"));
        var b = s.Adicionar(new Entidade("b"), a);
        Assert.False(s.Reparentar(a, b));
    }

    [Fact]
    public void Reparentar_preserva_posicao_no_mundo()
    {
        var s = new Cena();
        var a = s.Adicionar(new Entidade("a") { Posicao = new(5, 0, 0) });
        var b = s.Adicionar(new Entidade("b") { Posicao = new(1, 0, 0) }, a);
        var antes = b.PosicaoMundo;
        s.Reparentar(b, null);
        Assert.True(Vector3.Distance(antes, b.PosicaoMundo) < 1e-4f);
    }

    [Fact]
    public void Duplicar_copia_componentes_e_campos()
    {
        var s = new Cena();
        var e = Fabrica.Criar("Cubo");
        e.Get<MeshRenderer>()!.Brilho = 99;
        s.Adicionar(e);
        var c = s.Duplicar(e);
        Assert.NotSame(e, c);
        Assert.Equal(99, c.Get<MeshRenderer>()!.Brilho);
    }
}

public class SerializacaoTests
{
    [Fact]
    public void Cena_de_exemplo_sobrevive_ida_e_volta()
    {
        foreach (var cena in new[] { Exemplos.Cena3D(), Exemplos.Cena2D() })
        {
            var json = Serializacao.Salvar(cena);
            var volta = Serializacao.Carregar(json);
            Assert.Equal(json, Serializacao.Salvar(volta));
            Assert.Equal(cena.Todas().Count(), volta.Todas().Count());
        }
    }

    [Fact]
    public void Exemplo_isometrico_sobrevive_ida_e_volta_com_texturas_e_luzes()
    {
        var cena = Exemplos.CenaIso();
        var volta = Serializacao.Carregar(Serializacao.Salvar(cena));
        Assert.Equal(cena.Todas().Count(), volta.Todas().Count());
        var heroi = volta.Todas().First(e => e.Nome == "Herói").Get<SpriteRenderer>()!;
        Assert.Equal("Sprites/heroi.png", heroi.Textura);
        Assert.True(heroi.Iluminado);
        Assert.Contains(volta.Todas(), e => e.Get<Luz>()?.Tipo == TipoLuz.Pontual);
        // o grupo "Piso" mantém os filhos
        Assert.True(volta.Todas().First(e => e.Nome == "Piso").Filhos.Count >= 64);
    }

    [Fact]
    public void Pos_processo_neblina_e_emissao_sao_salvos_na_cena()
    {
        var s = new Cena { NeblinaDensidade = 0.03f };
        s.Pos.Exposicao = 1.7f; s.Pos.Bloom = false; s.Pos.Vinheta = 0.6f; s.Pos.Tonemap = false;
        var e = s.Adicionar(Fabrica.Criar("Esfera"));
        e.Get<MeshRenderer>()!.Emissao = 4.5f;

        var volta = Serializacao.Carregar(Serializacao.Salvar(s));
        Assert.Equal(0.03f, volta.NeblinaDensidade);
        Assert.Equal(1.7f, volta.Pos.Exposicao);
        Assert.False(volta.Pos.Bloom);
        Assert.False(volta.Pos.Tonemap);
        Assert.Equal(0.6f, volta.Pos.Vinheta);
        Assert.Equal(4.5f, volta.Todas().First().Get<MeshRenderer>()!.Emissao);
    }

    [Fact]
    public void Cena_sem_config_de_pos_processo_usa_padrao()
    {
        // cenas salvas antes do pós-processo existir continuam abrindo
        var json = """{"formato":"kryvo-cena","versao":1,"config":{"sombras":false},"entidades":[]}""";
        var cena = Serializacao.Carregar(json);
        Assert.False(cena.Sombras);
        Assert.True(cena.Pos.Ativo);
        Assert.Equal(0f, cena.NeblinaDensidade);
    }

    [Fact]
    public void Campos_dos_scripts_do_jogo_sao_salvos()
    {
        var s = new Cena();
        var e = s.Adicionar(new Entidade("g"));
        e.Add<Girar>().Velocidade = new(1, 2, 3);
        var volta = Serializacao.Carregar(Serializacao.Salvar(s));
        Assert.Equal(new Vector3(1, 2, 3), volta.Todas().First().Get<Girar>()!.Velocidade);
    }

    [Fact]
    public void Arquivo_que_nao_e_cena_da_erro_claro()
    {
        Assert.Throws<InvalidDataException>(() => Serializacao.Carregar("{\"formato\":\"outro\"}"));
    }
}
