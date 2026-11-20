using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Application.Service;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Service;

public class AuthServiceTests
{
    private readonly Mock<IUtilizadorRepository> _repo = new();
    private readonly Mock<IPalavraPasseService> _hasher = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly Mock<ISessoesStore> _sessoes = new();

    private AuthService Sut()
    {
        return new(_repo.Object, _hasher.Object, _tokens.Object, _sessoes.Object);
    }

    private static LoginDTO Login(string plataforma = "Web")
    {
        return new()
        {
            Email = " ANA@dockin.local ",
            PalavraPasse = " segredo ",
            Plataforma = plataforma
        };
    }

    private Utilizador Preparar(Perfil perfil = Perfil.Administrador)
    {
        var user = Utilizador.Criar("Ana", "ana@dockin.local", "hash", perfil);

        typeof(Utilizador).GetProperty(nameof(Utilizador.Id))!.SetValue(user, 1L);
        _repo.Setup(r => r.ObterPorEmailAsync("ana@dockin.local")).ReturnsAsync(user);
        _repo.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(user);
        _hasher.Setup(h => h.VerificarHash(user, "hash", " segredo ")).Returns(ResultadoVerificacaoPalavraPasse.Valida);
        _tokens.Setup(t => t.Criar(user)).Returns(new TokenGerado
        { Id = "jti", Valor = "token", ExpiraEm = DateTimeOffset.UtcNow.AddMinutes(30) });

        return user;
    }

    [Trait("TestCase", "TC-UT-ACC-46019")]
    [Theory]
    [InlineData(Perfil.Administrador, "Web")]
    [InlineData(Perfil.GestorStock, "Web")]
    [InlineData(Perfil.GestorStock, "Mobile")]
    [InlineData(Perfil.Operador, "Mobile")]
    [InlineData(Perfil.Licitador, "Web")]
    public async Task LoginAsync_ComPerfilPermitidoNaPlataforma_CriaSessao(Perfil perfil, string plataforma)
    {
        Preparar(perfil);

        var dto = await Sut().LoginAsync(Login(plataforma));

        dto.AccessToken.Should().Be("token");
        dto.Utilizador.Id.Should().Be("1");
        dto.Utilizador.Perfil.Should().Be(perfil.ToString());
        dto.ExpiraEm.Kind.Should().Be(DateTimeKind.Utc);
        _sessoes.Verify(
            s => s.Criar("jti", It.Is<SessaoAutenticada>(v => v.UtilizadorId == 1 && v.Plataforma == plataforma),
                It.IsAny<DateTimeOffset>()), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ACC-46018")]
    [Theory]
    [InlineData(Perfil.Administrador, "Mobile")]
    [InlineData(Perfil.Operador, "Web")]
    [InlineData(Perfil.Licitador, "Mobile")]
    public async Task LoginAsync_ComPerfilRecusadoNaPlataforma_NaoCriaToken(Perfil perfil, string plataforma)
    {
        Preparar(perfil);
        await FluentActions.Awaiting(() => Sut().LoginAsync(Login(plataforma))).Should().ThrowExactlyAsync<AcessoNegadoException>();
        _tokens.Verify(t => t.Criar(It.IsAny<Utilizador>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46017")]
    [Fact]
    public async Task LoginAsync_UtilizadorInexistente_RecusaSemVerificarHash()
    {
        await FluentActions.Awaiting(() => Sut().LoginAsync(Login())).Should().ThrowExactlyAsync<UnauthorizedAccessException>();
        _hasher.Verify(h => h.VerificarHash(It.IsAny<Utilizador>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46016")]
    [Fact]
    public async Task LoginAsync_PasswordErrada_NaoCriaSessao()
    {
        var user = Preparar();

        _hasher.Setup(h => h.VerificarHash(user, "hash", " segredo "))
            .Returns(ResultadoVerificacaoPalavraPasse.Invalida);

        await FluentActions.Awaiting(() => Sut().LoginAsync(Login())).Should().ThrowExactlyAsync<UnauthorizedAccessException>();
        _tokens.Verify(t => t.Criar(It.IsAny<Utilizador>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46015")]
    [Fact]
    public async Task LoginAsync_ContaInativa_RecusaMesmoComPasswordValida()
    {
        Preparar().Desativar();

        await FluentActions.Awaiting(() => Sut().LoginAsync(Login())).Should().ThrowExactlyAsync<AcessoNegadoException>();
        _tokens.Verify(t => t.Criar(It.IsAny<Utilizador>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46014")]
    [Fact]
    public async Task LoginAsync_Rehash_AtualizaEPersisteAntesDeEmitirToken()
    {
        var user = Preparar();

        _hasher.Setup(h => h.VerificarHash(user, "hash", " segredo "))
            .Returns(ResultadoVerificacaoPalavraPasse.RequerAtualizacao);
        _hasher.Setup(h => h.GerarHash(user, " segredo ")).Returns("hash-nova");

        var guardado = false;

        _repo.Setup(r => r.GuardarAsync()).Callback(() => guardado = true).Returns(Task.CompletedTask);
        _tokens.Setup(t => t.Criar(user)).Callback(() =>
            {
                guardado.Should().BeTrue();
                user.PasswordHash.Should().Be("hash-nova");
            })
            .Returns(new TokenGerado { Id = "jti", Valor = "token", ExpiraEm = DateTimeOffset.UtcNow.AddMinutes(30) });

        await Sut().LoginAsync(Login());
        _repo.Verify(r => r.GuardarAsync(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ACC-46013")]
    [Fact]
    public async Task ValidarAsync_PerfilAlterado_RemoveSessaoAnterior()
    {
        var user = Preparar();

        _sessoes.Setup(s => s.Obter("jti")).Returns(new SessaoAutenticada
        { UtilizadorId = 1, Perfil = "Administrador", Plataforma = "Web" });
        user.AtribuirPerfil(Perfil.GestorStock);

        (await Sut().ValidarAsync("jti", 1)).Should().BeNull();
        _sessoes.Verify(s => s.Remover("jti"), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ACC-46012")]
    [Fact]
    public async Task ValidarAsync_ContaDesativada_RemoveSessaoERecusa()
    {
        var user = Preparar();

        _sessoes.Setup(s => s.Obter("jti")).Returns(new SessaoAutenticada
        { UtilizadorId = 1, Perfil = "Administrador", Plataforma = "Web" });

        user.Desativar();

        await FluentActions.Awaiting(() => Sut().ValidarAsync("jti", 1)).Should().ThrowExactlyAsync<AcessoNegadoException>();
        _sessoes.Verify(s => s.Remover("jti"), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ACC-46038")]
    [Trait("Area", "ACC")]
    [Theory]
    [InlineData("ana.dockin.local")]
    [InlineData("@dockin.local")]
    [InlineData("ana@")]
    [InlineData("ana@@dockin.local")]
    public async Task LoginAsync_ChamadoDiretamenteComEmailInvalido_DeveFalharSemConsultarRepositorio(string email)
    {
        // Arrange
        var dto = new LoginDTO { Email = email, PalavraPasse = "segredo", Plataforma = "Web" };

        // Act
        var acao = () => Sut().LoginAsync(dto);

        // Assert
        await acao.Should().ThrowExactlyAsync<ArgumentException>();
        _repo.Verify(r => r.ObterPorEmailAsync(It.IsAny<string>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46039")]
    [Trait("Area", "ACC")]
    [Theory]
    [InlineData("")]
    [InlineData("web")]
    [InlineData("Desktop")]
    public async Task LoginAsync_ChamadoDiretamenteComPlataformaInvalida_DeveFalharSemConsultarRepositorio(
        string plataforma)
    {
        // Arrange
        var dto = new LoginDTO { Email = "ana@dockin.local", PalavraPasse = "segredo", Plataforma = plataforma };

        // Act
        var acao = () => Sut().LoginAsync(dto);

        // Assert
        await acao.Should().ThrowExactlyAsync<ArgumentException>();
        _repo.Verify(r => r.ObterPorEmailAsync(It.IsAny<string>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46042")]
    [Trait("Area", "ACC")]
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    public async Task LoginAsync_ChamadoDiretamenteComPalavraPasseVaziaOuSoEspacos_DeveFalharSemConsultarRepositorio(
        string palavraPasse)
    {
        // Arrange
        var dto = new LoginDTO { Email = "ana@dockin.local", PalavraPasse = palavraPasse, Plataforma = "Web" };

        // Act
        var acao = () => Sut().LoginAsync(dto);

        // Assert
        await acao.Should().ThrowExactlyAsync<ArgumentException>();
        _repo.Verify(r => r.ObterPorEmailAsync(It.IsAny<string>()), Times.Never);
    }
}