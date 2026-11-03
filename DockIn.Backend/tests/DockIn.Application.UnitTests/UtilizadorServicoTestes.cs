using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Servicos;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using Moq;
using FluentAssertions;

namespace DockIn.Application.UnitTests;

public class UtilizadorServicoTestes
{
    private readonly Mock<IUtilizadorRepository> _repo = new();
    private readonly Mock<IPalavraPasseService> _hasher = new();
    private readonly Mock<IAutorizacao> _autorizacao = new();

    private UtilizadorServico Sut()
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
            Perfil = Perfil.Operador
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
    public async Task CriarUtilizador_ComDadosValidos_GeraHashAntesDeGuardarEDevolveDto()
    {
        _hasher.Setup(h => h.GerarHash(It.IsAny<Utilizador>(), " segredo ")).Returns("hash-segura");
        _repo.Setup(r => r.CriarUser(It.IsAny<Utilizador>())).Callback<Utilizador>(u =>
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
        _repo.Verify(r => r.GuardarAlteracoes(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ACC-46030")]
    [Fact]
    public async Task CriarUtilizador_EmailDuplicado_RecusaAntesDeHashEGravacao()
    {
        _repo.Setup(r => r.ObterUserEmail("ana@dockin.local")).ReturnsAsync(Conta());

        await FluentActions.Awaiting(() => Sut().CriarUtilizador(Dados())).Should().ThrowExactlyAsync<ConflitoException>();

        _hasher.Verify(h => h.GerarHash(It.IsAny<Utilizador>(), It.IsAny<string>()), Times.Never);
        _repo.Verify(r => r.GuardarAlteracoes(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46029")]
    [Fact]
    public async Task CriarUtilizador_PerfilAusente_RecusaSemGravar()
    {
        var dto = Dados();

        dto.Perfil = null;

        await FluentActions.Awaiting(() => Sut().CriarUtilizador(dto)).Should().ThrowExactlyAsync<PedidoInvalidoException>();
        _repo.Verify(r => r.CriarUser(It.IsAny<Utilizador>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46028")]
    [Fact]
    public async Task CriarUtilizador_FalhaPersistencia_NaoDevolveSucesso()
    {
        _hasher.Setup(h => h.GerarHash(It.IsAny<Utilizador>(), It.IsAny<string>())).Returns("hash");
        _repo.Setup(r => r.GuardarAlteracoes()).ThrowsAsync(new InvalidOperationException("BD indisponível"));

        await FluentActions.Awaiting(() => Sut().CriarUtilizador(Dados())).Should().ThrowExactlyAsync<InvalidOperationException>();
    }

    [Trait("TestCase", "TC-UT-ACC-46027")]
    [Fact]
    public async Task EditarUtilizador_ComDadosValidos_PreservaHashPerfilEEstado()
    {
        var user = Conta();

        user.Desativar();

        _repo.Setup(r => r.ObterUserId(1)).ReturnsAsync(user);

        var dto = await Sut().EditarUtilizador(1, new() { Nome = " Maria ", Email = " MARIA@dockin.local " });

        dto.Nome.Should().Be("Maria");
        dto.Email.Should().Be("maria@dockin.local");
        user.PasswordHash.Should().Be("hash");
        dto.Ativo.Should().BeFalse();
        dto.Perfil.Should().Be(Perfil.Operador);

        _repo.Verify(r => r.GuardarAlteracoes(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ACC-46026")]
    [Fact]
    public async Task EditarUtilizador_EmailDeOutraConta_PreservaDados()
    {
        var user = Conta();

        _repo.Setup(r => r.ObterUserId(1)).ReturnsAsync(user);
        _repo.Setup(r => r.ObterUserEmail("outra@dockin.local")).ReturnsAsync(Conta(2, "outra@dockin.local"));

        await FluentActions.Awaiting(() =>
            Sut().EditarUtilizador(1, new() { Nome = "Mudado", Email = "outra@dockin.local" })).Should().ThrowExactlyAsync<ConflitoException>();

        user.Nome.Should().Be("Ana");

        _repo.Verify(r => r.GuardarAlteracoes(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46025")]
    [Fact]
    public async Task AlterarPerfil_ComPerfilValido_GravaPerfilENaoAlteraEstado()
    {
        var user = Conta();

        _repo.Setup(r => r.ObterUserId(1)).ReturnsAsync(user);

        var dto = await Sut().AlterarPerfil(1, Perfil.GestorStock);

        dto.Perfil.Should().Be(Perfil.GestorStock);
        dto.Ativo.Should().BeTrue();

        _repo.Verify(r => r.GuardarAlteracoes(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ACC-46024")]
    [Fact]
    public async Task AlterarEstado_ComDesativacaoRepetidaEReativacao_AplicaEstadoEPreservaHash()
    {
        var user = Conta();

        _repo.Setup(r => r.ObterUserId(1)).ReturnsAsync(user);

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
        _repo.Setup(r => r.ContarUsers("Ana", true)).ReturnsAsync(31L);
        _repo.Setup(r => r.ObterUsersPaginados(2, 30, "Ana", true)).ReturnsAsync(new[] { Conta() });

        var dto = await Sut().ListarUtilizadores(2, 30, " Ana ", true);

        dto.Total.Should().Be("31");
        dto.NumeroPagina.Should().Be(2);
        dto.TamanhoPagina.Should().Be(30);
        dto.Itens.Should().ContainSingle().Which.Id.Should().Be("1");
    }

    [Trait("TestCase", "TC-UT-ACC-46021")]
    [Fact]
    public async Task ListarUtilizadores_PaginacaoInvalida_NaoConsultaRepositorio()
    {
        await FluentActions.Awaiting(() => Sut().ListarUtilizadores(1, 101)).Should().ThrowExactlyAsync<ArgumentException>();
        _repo.Verify(r => r.ContarUsers(It.IsAny<string?>(), It.IsAny<bool?>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-ACC-46020")]
    [Fact]
    public async Task CriarUtilizador_SemAutorizacao_NaoConsultaRepositorio()
    {
        _autorizacao.Setup(a => a.ExigirGestaoUtilizadores()).Throws(new AcessoNegadoException("Sem permissão"));

        await FluentActions.Awaiting(() => Sut().CriarUtilizador(Dados())).Should().ThrowExactlyAsync<AcessoNegadoException>();

        _repo.Verify(r => r.ObterUserEmail(It.IsAny<string>()), Times.Never);
    }
}