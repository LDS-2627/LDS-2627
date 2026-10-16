using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Servicos;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using Moq;

namespace DockIn.Application.UnitTests;

public class AuthServiceTestes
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
            Email = " ANA@dockin.local ", PalavraPasse = " segredo ", Plataforma = plataforma
        };
    }

    private Utilizador Preparar(Perfil perfil = Perfil.Administrador)
    {
        var user = Utilizador.Criar("Ana", "ana@dockin.local", "hash", perfil);
        
        typeof(Utilizador).GetProperty(nameof(Utilizador.Id))!.SetValue(user, 1L);
        _repo.Setup(r => r.ObterUserEmail("ana@dockin.local")).ReturnsAsync(user);
        _repo.Setup(r => r.ObterUserId(1)).ReturnsAsync(user);
        _hasher.Setup(h => h.VerificarHash(user, "hash", " segredo ")).Returns(ResultadoVerificacaoPalavraPasse.Valida);
        _tokens.Setup(t => t.Criar(user)).Returns(new TokenGerado
            { Id = "jti", Valor = "token", ExpiraEm = DateTimeOffset.UtcNow.AddMinutes(30) });
        
        return user;
    }

    [Theory]
    [InlineData(Perfil.Administrador, "Web", true)]
    [InlineData(Perfil.Administrador, "Mobile", false)]
    [InlineData(Perfil.GestorStock, "Web", true)]
    [InlineData(Perfil.GestorStock, "Mobile", true)]
    [InlineData(Perfil.Operador, "Web", false)]
    [InlineData(Perfil.Operador, "Mobile", true)]
    [InlineData(Perfil.Licitador, "Web", true)]
    [InlineData(Perfil.Licitador, "Mobile", false)]
    public async Task Login_RespeitaMatrizDePlataformas(Perfil perfil, string plataforma, bool permitido)
    {
        Preparar(perfil);
        if (!permitido)
        {
            await Assert.ThrowsAsync<AcessoNegadoException>(() => Sut().LoginAsync(Login(plataforma)));
            _tokens.Verify(t => t.Criar(It.IsAny<Utilizador>()), Times.Never);
            
            return;
        }

        var dto = await Sut().LoginAsync(Login(plataforma));
       
        Assert.Equal("token", dto.AccessToken);
        Assert.Equal("1", dto.Utilizador.Id);
        Assert.Equal(perfil.ToString(), dto.Utilizador.Perfil);
        Assert.Equal(DateTimeKind.Utc, dto.ExpiraEm.Kind);
        _sessoes.Verify(
            s => s.Criar("jti", It.Is<SessaoAutenticada>(v => v.UtilizadorId == 1 && v.Plataforma == plataforma),
                It.IsAny<DateTimeOffset>()), Times.Once);
    }

    [Fact]
    public async Task Login_UtilizadorInexistente_RecusaSemVerificarHash()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Sut().LoginAsync(Login()));
        _hasher.Verify(h => h.VerificarHash(It.IsAny<Utilizador>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Login_PasswordErrada_NaoCriaSessao()
    {
        var user = Preparar();
        
        _hasher.Setup(h => h.VerificarHash(user, "hash", " segredo "))
            .Returns(ResultadoVerificacaoPalavraPasse.Invalida);
        
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Sut().LoginAsync(Login()));
        _tokens.Verify(t => t.Criar(It.IsAny<Utilizador>()), Times.Never);
    }

    [Fact]
    public async Task Login_ContaInativa_RecusaMesmoComPasswordValida()
    {
        Preparar().Desativar();
       
        await Assert.ThrowsAsync<AcessoNegadoException>(() => Sut().LoginAsync(Login()));
        _tokens.Verify(t => t.Criar(It.IsAny<Utilizador>()), Times.Never);
    }

    [Fact]
    public async Task Login_Rehash_AtualizaEPersisteAntesDeEmitirToken()
    {
        var user = Preparar();
        
        _hasher.Setup(h => h.VerificarHash(user, "hash", " segredo "))
            .Returns(ResultadoVerificacaoPalavraPasse.RequerAtualizacao);
        _hasher.Setup(h => h.GerarHash(user, " segredo ")).Returns("hash-nova");
       
        var guardado = false;
        
        _repo.Setup(r => r.GuardarAlteracoes()).Callback(() => guardado = true).Returns(Task.CompletedTask);
        _tokens.Setup(t => t.Criar(user)).Callback(() =>
            {
                Assert.True(guardado);
                Assert.Equal("hash-nova", user.PasswordHash);
            })
            .Returns(new TokenGerado { Id = "jti", Valor = "token", ExpiraEm = DateTimeOffset.UtcNow.AddMinutes(30) });
       
        await Sut().LoginAsync(Login());
        _repo.Verify(r => r.GuardarAlteracoes(), Times.Once);
    }

    [Fact]
    public async Task Validar_PerfilAlterado_RemoveSessaoAnterior()
    {
        var user = Preparar();
       
        _sessoes.Setup(s => s.Obter("jti")).Returns(new SessaoAutenticada
            { UtilizadorId = 1, Perfil = "Administrador", Plataforma = "Web" });
        user.AtribuirPerfil(Perfil.GestorStock);
       
        Assert.Null(await Sut().ValidarAsync("jti", 1));
        _sessoes.Verify(s => s.Remover("jti"), Times.Once);
    }

    [Fact]
    public async Task Validar_ContaDesativada_RemoveSessaoERecusa()
    {
        var user = Preparar();
        
        _sessoes.Setup(s => s.Obter("jti")).Returns(new SessaoAutenticada
            { UtilizadorId = 1, Perfil = "Administrador", Plataforma = "Web" });
        
        user.Desativar();
        
        await Assert.ThrowsAsync<AcessoNegadoException>(() => Sut().ValidarAsync("jti", 1));
        _sessoes.Verify(s => s.Remover("jti"), Times.Once);
    }
}