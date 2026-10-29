using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace DockIn.Api.IntegrationTests.Controllers;

// Testes HTTP de encaminhamento/autorizacao; nao validam persistencia PostgreSQL.
[Trait("Issue", "I036"), Trait("Area", "LIC")]
public sealed class PropostasControllerTests : IDisposable
{
    private readonly DockInApiFactory _factory = new();

    [Fact, Trait("TestCase", "TC-IT-LIC-3601")]
    public async Task Submeter_SemSessao_Devolve401()
    {
        // Arrange
        using var client = _factory.CreateClient();
        // Act
        using var resposta = await client.PostAsJsonAsync("/licitacoes/42/propostas",
            new { valorTotal = "4850.00", prazoEntregaDias = 15 });
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory, InlineData("gestor-web"), InlineData("administrador-web"), InlineData("operador-mobile")]
    [Trait("TestCase", "TC-IT-LIC-3602")]
    public async Task Submeter_ComPerfilNaoAutorizado_Devolve403(string utilizador)
    {
        // Arrange
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", await _factory.CriarTokenAsync(utilizador));
        // Act
        using var resposta = await client.PostAsJsonAsync("/licitacoes/42/propostas",
            new { valorTotal = "4850.00", prazoEntregaDias = 15 });
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact, Trait("TestCase", "TC-IT-LIC-3603")]
    public async Task ConsultarRecebidas_ComLicitador_Devolve403()
    {
        // Arrange
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", await _factory.CriarTokenAsync("licitador-web"));
        // Act
        using var resposta = await client.GetAsync("/licitacoes/42/propostas");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact, Trait("TestCase", "TC-IT-LIC-3604")]
    public async Task ConsultarProprias_SemSessao_Devolve401()
    {
        // Arrange
        using var client = _factory.CreateClient();
        // Act
        using var resposta = await client.GetAsync("/minhas-propostas");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    public void Dispose() => _factory.Dispose();
}
