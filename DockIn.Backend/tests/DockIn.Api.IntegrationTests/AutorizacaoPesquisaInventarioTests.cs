using System.Security.Claims;
using DockIn.Api.Authentication;
using DockIn.Application.Exceptions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;

namespace DockIn.Api.IntegrationTests;

[Trait("Issue", "I030")]
public sealed class AutorizacaoPesquisaInventarioTests
{
    [Theory]
    [InlineData("GestorStock", "Web")]
    [InlineData("Operador", "Mobile")]
    public void Pesquisa_PerfilEPlataformaPermitidos_Autoriza(string perfil, string plataforma)
    {
        var autorizacao = Criar(perfil, plataforma);
        var agir = () => autorizacao.ExigirPesquisaInventario();
        agir.Should().NotThrow();
    }

    [Fact]
    public void GestorMobile_PesquisaRecusada_ConsultaExistenciasMantida()
    {
        var autorizacao = Criar("GestorStock", "Mobile");
        var pesquisar = () => autorizacao.ExigirPesquisaInventario();
        var consultar = () => autorizacao.ExigirConsultaExistencias();
        pesquisar.Should().Throw<AcessoNegadoException>();
        consultar.Should().NotThrow();
    }

    private static AutorizacaoAtual Criar(string perfil, string plataforma)
    {
        var identidade = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Role, perfil),
            new Claim("plataforma", plataforma)
        }, "Teste");
        return new AutorizacaoAtual(new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identidade) }
        });
    }
}
