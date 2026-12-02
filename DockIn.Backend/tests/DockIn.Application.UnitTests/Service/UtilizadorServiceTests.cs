using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Service;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Service;

public class UtilizadorServiceTests
{
    private readonly Mock<IUtilizadorRepository> _repo = new();
    private readonly Mock<IPalavraPasseService> _hasher = new();
    private readonly Mock<IAutorizacao> _autorizacao = new();

    private UtilizadorService Sut()
    {
        return new(_repo.Object, _hasher.Object, _autorizacao.Object);
    }

    private static CriarUtilizadorDTO Dados()
    {
        return new()
        {
            Nome = " Ana ",
            Email = " ANA@dockin.local ",
            PalavraPasse = " segredo ",
            Perfil = "Operador"
        };
    }

    private static Utilizador Conta(long id = 1, string email = "ana@dockin.local")
    {
        var user = Utilizador.Criar("Ana", email, "hash", Perfil.Operador);

        typeof(Utilizador).GetProperty(nameof(Utilizador.Id))!.SetValue(user, id);

        return user;
    }

    [Trait("TestCase", "TC-UT-ACC-46031")]
    [Fact]
    public async Task CriarUtilizador_ComDadosValidos_GeraHashAntesDeGuardarEDevolveDTO()
    {
        _hasher.Setup(h => h.GerarHash(It.IsAny<Utilizador>(), " segredo ")).Returns("hash-segura");
        _repo.Setup(r => r.AdicionarAsync(It.IsAny<Utilizador>())).Callback<Utilizador>(u =>
        {
            u.PasswordHash.Should().Be("hash-segura");
            u.Nome.Should().Be("Ana");
            u.EmailNormalizado.Should().Be("ana@dockin.local");
            u.Ativo.Should().BeTrue();
            typeof(Utilizador).GetProperty(nameof(Utilizador.Id))!.SetValue(u, 7L);
        }).Returns(Task.CompletedTask);

        var dto = await Sut().CriarUtilizador(Dados());

        dto.Id.Should().Be("7");
        dto.Perfil.Should().Be(Perfil.Operador);
        _repo.Verify(r => r.GuardarAsync(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ACC-46030")]
    [Fact]
    public async Task CriarUtilizador_EmailDuplicado_RecusaAntesDeHashEGravacao()
    {
        _repo.Setup(r => r.ObterPorEmailAsync("ana@dockin.local")).ReturnsAsync(Conta());

        await FluentActions.Awaiting(() => Sut().CriarUtilizador(Dados())).Should().ThrowExactlyAsync<ConflitoException>();

        _hasher.Verify(h => h.GerarHash(It.IsAny<Utilizador>(), It.IsAny<string>()), Times.Never);
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46029")]
    [Fact]
    public async Task CriarUtilizador_PerfilAusente_RecusaSemGravar()
    {
        var dto = Dados();

        dto.Perfil = null;

        await FluentActions.Awaiting(() => Sut().CriarUtilizador(dto)).Should().ThrowExactlyAsync<PedidoInvalidoException>();
        _repo.Verify(r => r.AdicionarAsync(It.IsAny<Utilizador>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46028")]
    [Fact]
    public async Task CriarUtilizador_FalhaPersistencia_NaoDevolveSucesso()
    {
        _hasher.Setup(h => h.GerarHash(It.IsAny<Utilizador>(), It.IsAny<string>())).Returns("hash");
        _repo.Setup(r => r.GuardarAsync()).ThrowsAsync(new InvalidOperationException("BD indisponível"));

        await FluentActions.Awaiting(() => Sut().CriarUtilizador(Dados())).Should().ThrowExactlyAsync<InvalidOperationException>();
    }

    [Trait("TestCase", "TC-UT-ACC-46027")]
    [Fact]
    public async Task EditarUtilizador_ComDadosValidos_PreservaHashPerfilEEstado()
    {
        var user = Conta();

        user.Desativar();

        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(user);

        var dto = await Sut().EditarUtilizador(1, new() { Nome = " Maria ", Email = " MARIA@dockin.local " });

        dto.Nome.Should().Be("Maria");
        dto.Email.Should().Be("maria@dockin.local");
        user.PasswordHash.Should().Be("hash");
        dto.Ativo.Should().BeFalse();
        dto.Perfil.Should().Be(Perfil.Operador);

        _repo.Verify(r => r.GuardarAsync(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ACC-46026")]
    [Fact]
    public async Task EditarUtilizador_EmailDeOutraConta_PreservaDados()
    {
        var user = Conta();

        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(user);
        _repo.Setup(r => r.ObterPorEmailAsync("outra@dockin.local")).ReturnsAsync(Conta(2, "outra@dockin.local"));

        await FluentActions.Awaiting(() =>
            Sut().EditarUtilizador(1, new() { Nome = "Mudado", Email = "outra@dockin.local" })).Should().ThrowExactlyAsync<ConflitoException>();

        user.Nome.Should().Be("Ana");

        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46025")]
    [Fact]
    public async Task AlterarPerfil_ComPerfilValido_GravaPerfilENaoAlteraEstado()
    {
        var user = Conta();

        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(user);

        var dto = await Sut().AlterarPerfil(1, "GestorStock");

        dto.Perfil.Should().Be(Perfil.GestorStock);
        dto.Ativo.Should().BeTrue();

        _repo.Verify(r => r.GuardarAsync(), Times.Once);
    }

    // I095 — critério 6: perfis numéricos recusados. Só o nome (sem distinguir maiúsculas) é aceite.
    [Theory]
    [Trait("TestCase", "TC-UT-ACC-9501"), Trait("Issue", "I095"), Trait("Area", "ACC")]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("3")]
    [InlineData("-1")]
    [InlineData("99")]
    [InlineData(" 1 ")]
    [InlineData("Gestor")]
    public async Task AlterarPerfil_ComPerfilNumericoOuDesconhecido_RecusaSemGravar(string perfil)
    {
        // Arrange
        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(Conta());

        // Act
        Func<Task> act = () => Sut().AlterarPerfil(1, perfil);

        // Assert
        await act.Should().ThrowExactlyAsync<PedidoInvalidoException>();
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Theory]
    [Trait("TestCase", "TC-UT-ACC-9502"), Trait("Issue", "I095"), Trait("Area", "ACC")]
    [InlineData("Administrador", Perfil.Administrador)]
    [InlineData("gestorstock", Perfil.GestorStock)]
    [InlineData(" LICITADOR ", Perfil.Licitador)]
    public async Task AlterarPerfil_ComNomeDoPerfil_AceitaSemDistinguirMaiusculas(string pedido, Perfil esperado)
    {
        // Arrange
        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(Conta());

        // Act
        var dto = await Sut().AlterarPerfil(1, pedido);

        // Assert
        dto.Perfil.Should().Be(esperado);
        _repo.Verify(r => r.GuardarAsync(), Times.Once);
    }

    // I095 — critério 6: o último Administrador ativo não pode ser desativado nem perder o perfil.
    // Limites do número de Administradores ativos: 1 (recusa) e 2 (aceita).
    [Fact]
    [Trait("TestCase", "TC-UT-ACC-9503"), Trait("Issue", "I095"), Trait("Area", "ACC")]
    public async Task DesativarConta_DoUltimoAdministradorAtivo_RecusaComConflitoSemGravar()
    {
        // Arrange
        var admin = ContaAdministrador();
        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(admin);
        _repo.Setup(r => r.ContarAdministradoresAtivosAsync()).ReturnsAsync(1L);

        // Act
        Func<Task> act = () => Sut().DesativarConta(1);

        // Assert
        (await act.Should().ThrowExactlyAsync<ConflitoException>()).Which.Codigo.Should().Be("ULTIMO_ADMINISTRADOR");
        admin.Ativo.Should().BeTrue();
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Theory]
    [Trait("TestCase", "TC-UT-ACC-9504"), Trait("Issue", "I095"), Trait("Area", "ACC")]
    [InlineData("GestorStock")]
    [InlineData("Operador")]
    [InlineData("Licitador")]
    public async Task AlterarPerfil_DoUltimoAdministradorAtivo_RecusaComConflitoSemGravar(string perfil)
    {
        // Arrange
        var admin = ContaAdministrador();
        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(admin);
        _repo.Setup(r => r.ContarAdministradoresAtivosAsync()).ReturnsAsync(1L);

        // Act
        Func<Task> act = () => Sut().AlterarPerfil(1, perfil);

        // Assert
        (await act.Should().ThrowExactlyAsync<ConflitoException>()).Which.Codigo.Should().Be("ULTIMO_ADMINISTRADOR");
        admin.Perfil.Should().Be(Perfil.Administrador);
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-ACC-9505"), Trait("Issue", "I095"), Trait("Area", "ACC")]
    public async Task DesativarConta_DeAdministradorComOutroAtivo_Desativa()
    {
        // Arrange
        var admin = ContaAdministrador();
        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(admin);
        _repo.Setup(r => r.ContarAdministradoresAtivosAsync()).ReturnsAsync(2L);

        // Act
        var dto = await Sut().DesativarConta(1);

        // Assert
        dto.Ativo.Should().BeFalse();
        _repo.Verify(r => r.GuardarAsync(), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-ACC-9506"), Trait("Issue", "I095"), Trait("Area", "ACC")]
    public async Task AlterarPerfil_DoUltimoAdministradorParaAdministrador_NaoContaNemRecusa()
    {
        // Arrange
        var admin = ContaAdministrador();
        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(admin);

        // Act
        var dto = await Sut().AlterarPerfil(1, "Administrador");

        // Assert
        dto.Perfil.Should().Be(Perfil.Administrador);
        _repo.Verify(r => r.ContarAdministradoresAtivosAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-ACC-9507"), Trait("Issue", "I095"), Trait("Area", "ACC")]
    public async Task DesativarConta_DeAdministradorJaInativo_NaoContaNemRecusa()
    {
        // Arrange
        var admin = ContaAdministrador();
        admin.Desativar();
        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(admin);

        // Act
        var dto = await Sut().DesativarConta(1);

        // Assert
        dto.Ativo.Should().BeFalse();
        _repo.Verify(r => r.ContarAdministradoresAtivosAsync(), Times.Never);
    }

    private static Utilizador ContaAdministrador()
    {
        var user = Utilizador.Criar("Admin", "admin@dockin.local", "hash", Perfil.Administrador);
        typeof(Utilizador).GetProperty(nameof(Utilizador.Id))!.SetValue(user, 1L);
        return user;
    }

    [Trait("TestCase", "TC-UT-ACC-46024")]
    [Fact]
    public async Task AlterarEstado_ComDesativacaoRepetidaEReativacao_AplicaEstadoEPreservaHash()
    {
        var user = Conta();

        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(user);

        var sut = Sut();

        (await sut.DesativarConta(1)).Ativo.Should().BeFalse();
        (await sut.DesativarConta(1)).Ativo.Should().BeFalse();
        (await sut.AtivarConta(1)).Ativo.Should().BeTrue();
        user.PasswordHash.Should().Be("hash");
    }

    [Trait("TestCase", "TC-UT-ACC-46023")]
    [Fact]
    public async Task ObterUtilizador_Inexistente_LancaNaoEncontrado()
    {
        await FluentActions.Awaiting(() => Sut().ObterUtilizador(999)).Should().ThrowExactlyAsync<KeyNotFoundException>();
    }

    [Trait("TestCase", "TC-UT-ACC-46022")]
    [Fact]
    public async Task ListarUtilizadores_ComFiltrosValidos_EncaminhaPaginaEMapeiaTotal()

    {
        _repo.Setup(r => r.ContarAsync("Ana", true)).ReturnsAsync(31L);
        _repo.Setup(r => r.ListarPaginadosAsync(2, 30, "Ana", true)).ReturnsAsync(new[] { Conta() });

        var dto = await Sut().ListarUtilizadores(new FiltroUtilizadoresDTO(2, 30, " Ana ", true));

        dto.Total.Should().Be("31");
        dto.NumeroPagina.Should().Be(2);
        dto.TamanhoPagina.Should().Be(30);
        dto.Itens.Should().ContainSingle().Which.Id.Should().Be("1");
    }

    [Trait("TestCase", "TC-UT-ACC-46021")]
    [Fact]
    public async Task ListarUtilizadores_PaginacaoInvalida_NaoConsultaRepositorio()
    {
        await FluentActions.Awaiting(() => Sut().ListarUtilizadores(new FiltroUtilizadoresDTO(1, 101))).Should().ThrowExactlyAsync<ArgumentException>();
        _repo.Verify(r => r.ContarAsync(It.IsAny<string?>(), It.IsAny<bool?>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46020")]
    [Fact]
    public async Task CriarUtilizador_SemAutorizacao_NaoConsultaRepositorio()
    {
        _autorizacao.Setup(a => a.ExigirGestaoUtilizadores()).Throws(new AcessoNegadoException("Sem permissão"));

        await FluentActions.Awaiting(() => Sut().CriarUtilizador(Dados())).Should().ThrowExactlyAsync<AcessoNegadoException>();

        _repo.Verify(r => r.ObterPorEmailAsync(It.IsAny<string>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46033")]
    [Trait("Area", "ACC")]
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ana.dockin.local")]
    [InlineData("@dockin.local")]
    [InlineData("ana@")]
    [InlineData("ana@@dockin.local")]
    public async Task CriarUtilizador_ChamadoDiretamenteComEmailInvalido_DeveFalharSemGravar(string email)
    {
        // Arrange
        var dto = Dados();
        dto.Email = email;

        // Act
        var acao = () => Sut().CriarUtilizador(dto);

        // Assert
        await acao.Should().ThrowExactlyAsync<PedidoInvalidoException>();
        _repo.Verify(r => r.AdicionarAsync(It.IsAny<Utilizador>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46034")]
    [Trait("Area", "ACC")]
    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(100)]
    public async Task CriarUtilizador_ChamadoDiretamenteComNomeDentroDoLimite_DeveGravar(int tamanhoNome)
    {
        // Arrange
        var dto = Dados();
        dto.Nome = new string('a', tamanhoNome);
        _hasher.Setup(h => h.GerarHash(It.IsAny<Utilizador>(), It.IsAny<string>())).Returns("hash");

        // Act
        await Sut().CriarUtilizador(dto);

        // Assert
        _repo.Verify(r => r.AdicionarAsync(It.IsAny<Utilizador>()), Times.Once);
        _repo.Verify(r => r.GuardarAsync(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ACC-46035")]
    [Trait("Area", "ACC")]
    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task CriarUtilizador_ChamadoDiretamenteComNomeForaDoLimite_DeveFalharSemGravar(int tamanhoNome)
    {
        // Arrange
        var dto = Dados();
        dto.Nome = new string('a', tamanhoNome);

        // Act
        var acao = () => Sut().CriarUtilizador(dto);

        // Assert
        await acao.Should().ThrowExactlyAsync<PedidoInvalidoException>();
        _repo.Verify(r => r.AdicionarAsync(It.IsAny<Utilizador>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46041")]
    [Trait("Area", "ACC")]
    [Theory]
    [InlineData("1")]
    [InlineData("Gestor")]
    [InlineData("Desconhecido")]
    public async Task CriarUtilizador_ChamadoDiretamenteComPerfilInexistenteOuNumerico_DeveFalharSemGravar(string perfil)
    {
        // Arrange
        var dto = Dados();
        dto.Perfil = perfil;

        // Act
        var acao = () => Sut().CriarUtilizador(dto);

        // Assert
        await acao.Should().ThrowExactlyAsync<PedidoInvalidoException>();
        _repo.Verify(r => r.AdicionarAsync(It.IsAny<Utilizador>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46036")]
    [Trait("Area", "ACC")]
    [Theory]
    [InlineData(11)]
    [InlineData(100)]
    public async Task EditarUtilizador_ChamadoDiretamenteComEmailAte100Caracteres_DeveGravar(int tamanhoEmail)
    {
        // Arrange
        var dto = new EditarUtilizadorDTO { Nome = "Ana", Email = EmailComTamanho(tamanhoEmail) };
        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(Conta());

        // Act
        await Sut().EditarUtilizador(1, dto);

        // Assert
        _repo.Verify(r => r.GuardarAsync(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ACC-46037")]
    [Trait("Area", "ACC")]
    [Fact]
    public async Task EditarUtilizador_ChamadoDiretamenteComEmailDe101Caracteres_DeveFalharSemGravar()
    {
        // Arrange
        var dto = new EditarUtilizadorDTO { Nome = "Ana", Email = EmailComTamanho(101) };
        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(Conta());

        // Act
        var acao = () => Sut().EditarUtilizador(1, dto);

        // Assert
        await acao.Should().ThrowExactlyAsync<PedidoInvalidoException>();
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    private static string EmailComTamanho(int tamanho)
    {
        const string dominio = "@dockin.pt";
        return new string('a', tamanho - dominio.Length) + dominio;
    }
}