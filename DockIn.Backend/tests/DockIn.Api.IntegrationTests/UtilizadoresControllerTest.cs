using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace DockIn.Api.IntegrationTests;

public class UtilizadoresControllerTests
{
    [Fact]
    public async Task Administrador_GereCicloDeVidaDaConta()
    {
        using var factory = new DockInApiFactory();
        using var client = factory.CreateClient();
        Pedidos.Bearer(client, await Pedidos.Login(client));
        var criado = await client.PostAsJsonAsync("/utilizadores",
            new { nome = "Nova", email = "NOVA@dockin.local", palavraPasse = "Segredo!2026", perfil = "Operador" });
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        var user = await criado.Content.ReadFromJsonAsync<JsonElement>();
        var id = user.GetProperty("id").GetString();
        Assert.EndsWith("/utilizadores/" + id, criado.Headers.Location!.ToString());
        Assert.Equal("nova@dockin.local", user.GetProperty("email").GetString());
        Assert.Equal("Operador", user.GetProperty("perfil").GetString());
        var url = "/utilizadores/" + id;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync(url, new { nome = "Editada", email = "nova@dockin.local" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync(url + "/perfil", new { perfil = "GestorStock" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync(url + "/estado", new { ativo = false })).StatusCode);
        var pagina = await client.GetFromJsonAsync<JsonElement>("/utilizadores?pesquisa=EDITADA&ativo=false");
        Assert.Equal("1", pagina.GetProperty("total").GetString());
        Assert.Equal(30, pagina.GetProperty("tamanhoPagina").GetInt32());
        var resultado = Assert.Single(pagina.GetProperty("itens").EnumerateArray());
        Assert.False(resultado.GetProperty("ativo").GetBoolean());
        Assert.Equal("GestorStock", resultado.GetProperty("perfil").GetString());
        Assert.Equal(HttpStatusCode.OK,
            (await client.PutAsJsonAsync(url + "/estado", new { ativo = true })).StatusCode);
    }

    [Fact]
    public async Task Gestao_RecusaPedidosSemAcessoDuplicadosEDadosInvalidos()
    {
        using var factory = new DockInApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/utilizadores")).StatusCode);
        Pedidos.Bearer(client, await Pedidos.Login(client));
        var duplicado = await client.PostAsJsonAsync("/utilizadores",
            new
            {
                nome = "Outra", email = "administrador@dockin.local", palavraPasse = "Segredo!2026", perfil = "Operador"
            });
        Assert.Equal(HttpStatusCode.Conflict, duplicado.StatusCode);
        await Pedidos.Erro(duplicado, "CONFLITO");
        var inexistente = await client.GetAsync("/utilizadores/9999");
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
        await Pedidos.Erro(inexistente, "NAO_ENCONTRADO");
        var proibido = await client.PutAsJsonAsync("/utilizadores/1",
            new { nome = "Intruso", email = "a@b.pt", ativo = false });
        Assert.Equal(HttpStatusCode.BadRequest, proibido.StatusCode);
        await Pedidos.Erro(proibido, "PEDIDO_INVALIDO");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PutAsJsonAsync("/utilizadores/1/estado", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/utilizadores?tamanhoPagina=101")).StatusCode);
        var original = await client.GetFromJsonAsync<JsonElement>("/utilizadores/1");
        Assert.True(original.GetProperty("ativo").GetBoolean());
    }
}