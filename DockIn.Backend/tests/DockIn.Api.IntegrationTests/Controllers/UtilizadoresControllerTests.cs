using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace DockIn.Api.IntegrationTests.Controllers;

[Trait("Categoria", "Integracao")]
public class UtilizadoresControllerTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Trait("TestCase", "TC-IT-API-47022")]
    [Fact]
    public async Task Criar_ComDadosValidos_Devolve201ComDTOERotaParaConsultarUtilizador()
    {
        var dto = new CriarUtilizadorDTO
        { Nome = "Ana", Email = "ana@dockin.local", PalavraPasse = "segredo", Perfil = "Operador" };

        var resposta = new UtilizadorRespostaDTO
        { Id = "7", Nome = "Ana", Email = dto.Email, Perfil = Perfil.Operador, Ativo = true };

        var service = new Mock<IUtilizadorService>(MockBehavior.Strict);
        service.Setup(x => x.CriarUtilizador(It.Is<CriarUtilizadorDTO>(d =>
            d.Nome == dto.Nome && d.Email == dto.Email && d.PalavraPasse == dto.PalavraPasse && d.Perfil == dto.Perfil)))
            .ReturnsAsync(resposta);

        using var factory = new DockInApiFactory();
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IUtilizadorService>();
            services.AddSingleton(service.Object);
        }));
        using var client = await ClienteAdministradorAsync(app);

        using var response = await client.PostAsJsonAsync("/utilizadores", dto, Json);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().EndWith("/utilizadores/7");

        var resultado = await response.Content.ReadFromJsonAsync<UtilizadorRespostaDTO>(Json);

        resultado.Should().BeEquivalentTo(resposta);
        service.Verify(x => x.CriarUtilizador(It.Is<CriarUtilizadorDTO>(d =>
            d.Nome == dto.Nome && d.Email == dto.Email && d.PalavraPasse == dto.PalavraPasse && d.Perfil == dto.Perfil)), Times.Once);
        service.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-IT-API-47021")]
    [Fact]
    public async Task Listar_ComPaginacaoEFiltros_Devolve200EPaginaDoServico()
    {
        var pagina = new PaginaUtilizadorDTO
        { NumeroPagina = 2, TamanhoPagina = 5, Total = "6", Itens = [new() { Id = "8", Nome = "Ana" }] };
        var service = new Mock<IUtilizadorService>(MockBehavior.Strict);
        var filtro = new FiltroUtilizadoresDTO(2, 5, "Ana", false);
        service.Setup(x => x.ListarUtilizadores(filtro)).ReturnsAsync(pagina);
        using var factory = new DockInApiFactory();
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IUtilizadorService>();
            services.AddSingleton(service.Object);
        }));
        using var client = await ClienteAdministradorAsync(app);

        using var response = await client.GetAsync("/utilizadores?numeroPagina=2&tamanhoPagina=5&pesquisa=Ana&ativo=false");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var resultado = await response.Content.ReadFromJsonAsync<PaginaUtilizadorDTO>(Json);
        resultado.Should().BeEquivalentTo(pagina);
        service.Verify(x => x.ListarUtilizadores(filtro), Times.Once);
        service.VerifyNoOtherCalls();
    }

    private static async Task<HttpClient> ClienteAdministradorAsync(WebApplicationFactory<Program> app)
    {
        var client = app.CreateClient();
        using var login = await client.PostAsJsonAsync("/auth/sessoes", new LoginDTO
        {
            Email = "administrador-web@dockin.test",
            PalavraPasse = "SegredoTeste!2026",
            Plataforma = "Web"
        });
        login.EnsureSuccessStatusCode();
        var sessao = await login.Content.ReadFromJsonAsync<SessaoRespostaDTO>()
            ?? throw new InvalidOperationException("Login de teste sem sessão.");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sessao.AccessToken);
        return client;
    }
}
