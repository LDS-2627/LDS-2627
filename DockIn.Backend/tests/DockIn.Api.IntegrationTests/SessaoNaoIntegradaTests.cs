using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DockIn.Api.IntegrationTests;

public sealed class SessaoNaoIntegradaTests
{
    [Theory]
    [InlineData("stock")]
    [InlineData("adjacentes/stock")]
    public async Task AplicacaoRealNaoAceitaTokensDoFornecedorDeTestes(string rota)
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "gestor-web");

        using var response = await client.GetAsync($"/localizacoes/101/{rota}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
