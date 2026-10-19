using System.Net;
using System.Net.Http.Headers;

namespace DockIn.Api.IntegrationTests;

public sealed class SessaoInvalidaTests
{
    [Theory]
    [InlineData("stock")]
    [InlineData("adjacentes/stock")]
    public async Task AplicacaoRealNaoAceitaTokensDoFornecedorDeTestes(string rota)
    {
        await using var factory = new DockInApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "gestor-web");

        using var response = await client.GetAsync($"/localizacoes/101/{rota}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
