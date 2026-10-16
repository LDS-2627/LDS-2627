using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Servicos;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using Moq;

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
            Nome = " Ana ", Email = " ANA@dockin.local ", PalavraPasse = " segredo ", Perfil = Perfil.Operador
        };
    }

    private static Utilizador Conta(long id = 1, string email = "ana@dockin.local")
    {
        var user = Utilizador.Criar("Ana", email, "hash", Perfil.Operador);

        typeof(Utilizador).GetProperty(nameof(Utilizador.Id))!.SetValue(user, id);

        return user;
    }

    [Fact]
    public async Task Criar_GeraHashAntesDeGuardarEDevolveDto()
    {
        _hasher.Setup(h => h.GerarHash(It.IsAny<Utilizador>(), " segredo ")).Returns("hash-segura");
        _repo.Setup(r => r.CriarUser(It.IsAny<Utilizador>())).Callback<Utilizador>(u =>
        {
            Assert.Equal("hash-segura", u.PasswordHash);
            Assert.Equal("Ana", u.Nome);
            Assert.Equal("ana@dockin.local", u.EmailNormalizado);
            Assert.True(u.Ativo);
            typeof(Utilizador).GetProperty(nameof(Utilizador.Id))!.SetValue(u, 7L);
        }).Returns(Task.CompletedTask);

        var dto = await Sut().CriarUtilizador(Dados());

        Assert.Equal("7", dto.Id);
        Assert.Equal(Perfil.Operador, dto.Perfil);
        _repo.Verify(r => r.GuardarAlteracoes(), Times.Once);
    }

    [Fact]
    public async Task Criar_EmailDuplicado_RecusaAntesDeHashEGravacao()
    {
        _repo.Setup(r => r.ObterUserEmail("ana@dockin.local")).ReturnsAsync(Conta());

        await Assert.ThrowsAsync<ConflitoException>(() => Sut().CriarUtilizador(Dados()));

        _hasher.Verify(h => h.GerarHash(It.IsAny<Utilizador>(), It.IsAny<string>()), Times.Never);
        _repo.Verify(r => r.GuardarAlteracoes(), Times.Never);
    }

    [Fact]
    public async Task Criar_PerfilAusente_RecusaSemGravar()
    {
        var dto = Dados();

        dto.Perfil = null;

        await Assert.ThrowsAsync<PedidoInvalidoException>(() => Sut().CriarUtilizador(dto));
        _repo.Verify(r => r.CriarUser(It.IsAny<Utilizador>()), Times.Never);
    }

    [Fact]
    public async Task Criar_FalhaPersistencia_NaoDevolveSucesso()
    {
        _hasher.Setup(h => h.GerarHash(It.IsAny<Utilizador>(), It.IsAny<string>())).Returns("hash");
        _repo.Setup(r => r.GuardarAlteracoes()).ThrowsAsync(new InvalidOperationException("BD indisponível"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Sut().CriarUtilizador(Dados()));
    }

    [Fact]
    public async Task Editar_PreservaHashPerfilEEstado()
    {
        var user = Conta();

        user.Desativar();

        _repo.Setup(r => r.ObterUserId(1)).ReturnsAsync(user);

        var dto = await Sut().EditarUtilizador(1, new() { Nome = " Maria ", Email = " MARIA@dockin.local " });

        Assert.Equal("Maria", dto.Nome);
        Assert.Equal("maria@dockin.local", dto.Email);
        Assert.Equal("hash", user.PasswordHash);
        Assert.False(dto.Ativo);
        Assert.Equal(Perfil.Operador, dto.Perfil);

        _repo.Verify(r => r.GuardarAlteracoes(), Times.Once);
    }

    [Fact]
    public async Task Editar_EmailDeOutraConta_PreservaDados()
    {
        var user = Conta();

        _repo.Setup(r => r.ObterUserId(1)).ReturnsAsync(user);
        _repo.Setup(r => r.ObterUserEmail("outra@dockin.local")).ReturnsAsync(Conta(2, "outra@dockin.local"));

        await Assert.ThrowsAsync<ConflitoException>(() =>
            Sut().EditarUtilizador(1, new() { Nome = "Mudado", Email = "outra@dockin.local" }));

        Assert.Equal("Ana", user.Nome);

        _repo.Verify(r => r.GuardarAlteracoes(), Times.Never);
    }

    [Fact]
    public async Task AlterarPerfil_GravaPerfilENaoAlteraEstado()
    {
        var user = Conta();
        
        _repo.Setup(r => r.ObterUserId(1)).ReturnsAsync(user);
        
        var dto = await Sut().AlterarPerfil(1, Perfil.GestorStock);
        
        Assert.Equal(Perfil.GestorStock, dto.Perfil);
        Assert.True(dto.Ativo);
        
        _repo.Verify(r => r.GuardarAlteracoes(), Times.Once);
    }

    [Fact]
    public async Task Estado_DesativacaoIdempotenteEReativacao()
    {
        var user = Conta();
        
        _repo.Setup(r => r.ObterUserId(1)).ReturnsAsync(user);
        
        var sut = Sut();
        
        Assert.False((await sut.DesativarConta(1)).Ativo);
        Assert.False((await sut.DesativarConta(1)).Ativo);
        Assert.True((await sut.AtivarConta(1)).Ativo);
        Assert.Equal("hash", user.PasswordHash);
    }

    [Fact]
    public async Task Obter_Inexistente_LancaNaoEncontrado()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Sut().ObterUtilizador(999));
    }

    [Fact]
    public async Task Listar_EncaminhaFiltrosEPaginaEMapeiaTotal()

    {
        _repo.Setup(r => r.ContarUsers("Ana", true)).ReturnsAsync(31L);
        _repo.Setup(r => r.ObterUsersPaginados(2, 30, "Ana", true)).ReturnsAsync(new[] { Conta() });
        
        var dto = await Sut().ListarUtilizadores(2, 30, " Ana ", true);
        
        Assert.Equal("31", dto.Total);
        Assert.Equal(2, dto.NumeroPagina);
        Assert.Equal(30, dto.TamanhoPagina);
        Assert.Equal("1", Assert.Single(dto.Itens).Id);
    }

    [Fact]
    public async Task Listar_PaginacaoInvalida_NaoConsultaRepositorio()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Sut().ListarUtilizadores(1, 101));
        _repo.Verify(r => r.ContarUsers(It.IsAny<string?>(), It.IsAny<bool?>()), Times.Never);
    }

    [Fact]
    public async Task Gestao_SemAutorizacao_NaoConsultaRepositorio()
    {
        _autorizacao.Setup(a => a.ExigirGestaoUtilizadores()).Throws(new AcessoNegadoException("Sem permissão"));
        
        await Assert.ThrowsAsync<AcessoNegadoException>(() => Sut().CriarUtilizador(Dados()));
        
        _repo.Verify(r => r.ObterUserEmail(It.IsAny<string>()), Times.Never);
    }
}