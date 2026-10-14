using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Servicos;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace DockIn.Application.UnitTests;

public class UtilizadorServicoTestes
{
    private readonly Mock<IUtilizadorRepository> repo = new();
    private readonly Mock<IPasswordHasher<Utilizador>> hasher = new();
    private UtilizadorServico Sut() => new(repo.Object, hasher.Object);

    private static CriarUtilizadorDTO Dados() => new()
        { Nome = " Ana ", Email = " ANA@DockIn.Local ", PalavraPasse = " Segredo!123 ", Perfil = Perfil.Operador };

    [Fact]
    public async Task Criar_Valido_NormalizaEmailEGeraHashAntesDeGuardar()
    {
        var dto = Dados();
        var sequence = new MockSequence();
        hasher.InSequence(sequence).Setup(h => h.HashPassword(It.IsAny<Utilizador>(), dto.PalavraPasse))
            .Returns("hash-protegido");
        Utilizador? guardado = null;
        repo.Setup(r => r.CriarUser(It.IsAny<Utilizador>()))
            .Callback<Utilizador>(u =>
            {
                // Assertion no momento da gravação, não depois de o objeto ser alterado.
                Assert.Equal("hash-protegido", u.PasswordHash);
                Assert.Equal("Ana", u.Nome);
                Assert.Equal("ana@dockin.local", u.EmailNormalizado);
                Assert.True(u.Ativo);
                Assert.Equal(Perfil.Operador, u.Perfil);
                guardado = u;
            }).Returns(Task.CompletedTask);

        await Sut().CriarUtilizador(dto);

        Assert.NotNull(guardado);
        repo.Verify(r => r.ObterUserEmail("ana@dockin.local"), Times.Once);
        hasher.Verify(h => h.HashPassword(It.IsAny<Utilizador>(), " Segredo!123 "), Times.Once);
        repo.Verify(r => r.CriarUser(It.IsAny<Utilizador>()), Times.Once);
        repo.Verify(r => r.GuardarAlteracoes(), Times.Once);
    }

    [Fact]
    public async Task Criar_EmailDuplicado_LancaExcecaoSemHashNemGravacao()
    {
        repo.Setup(r => r.ObterUserEmail("ana@dockin.local"))
            .ReturnsAsync(Utilizador.Criar("Ana", "ana@dockin.local", "hash", Perfil.Operador));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => Sut().CriarUtilizador(Dados()));

        Assert.False(string.IsNullOrWhiteSpace(ex.Message));
        hasher.Verify(h => h.HashPassword(It.IsAny<Utilizador>(), It.IsAny<string>()), Times.Never);
        SemGravacao();
    }

    [Theory]
    [InlineData("nome")]
    [InlineData("email")]
    [InlineData("password")]
    [InlineData("perfil-ausente")]
    [InlineData("perfil-invalido")]
    public async Task Criar_DadosInvalidos_LancaExcecaoSemEfeitos(string campo)
    {
        var dto = Dados();
        switch (campo)
        {
            case "nome": dto.Nome = "   "; break;
            case "email": dto.Email = "invalido"; break;
            case "password": dto.PalavraPasse = ""; break;
            case "perfil-ausente": dto.Perfil = null; break;
            default: dto.Perfil = (Perfil)999; break;
        }

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => Sut().CriarUtilizador(dto));

        Assert.False(string.IsNullOrWhiteSpace(ex.Message));
        hasher.Verify(h => h.HashPassword(It.IsAny<Utilizador>(), It.IsAny<string>()), Times.Never);
        SemGravacao();
    }

    [Fact]
    public async Task Criar_FalhaDePersistencia_NaoReportaSucesso()
    {
        hasher.Setup(h => h.HashPassword(It.IsAny<Utilizador>(), It.IsAny<string>())).Returns("hash-protegido");
        var falha = new InvalidOperationException("Falha simulada do repositório de teste.");
        repo.Setup(r => r.GuardarAlteracoes()).ThrowsAsync(falha);
        var recebida = await Assert.ThrowsAsync<InvalidOperationException>(() => Sut().CriarUtilizador(Dados()));
        Assert.Same(falha, recebida);
    }

    private void SemGravacao()
    {
        repo.Verify(r => r.CriarUser(It.IsAny<Utilizador>()), Times.Never);
        repo.Verify(r => r.GuardarAlteracoes(), Times.Never);
    }
}