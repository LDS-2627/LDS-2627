using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Interfaces;
using DockIn.Application.Models;
using DockIn.Application.Models.Consultas;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace DockIn.Api.IntegrationTests;

public sealed class ValidadesHttpTests : IDisposable
{
    private readonly Mock<IConsultaInventario> repo = new(MockBehavior.Strict);
    private readonly DockInApiFactory factory = new();
    private readonly WebApplicationFactory<Program> app;
    private readonly HttpClient client;

    public ValidadesHttpTests()
    {
        repo.Setup(x => x.ConsultarValidadesAsync(
                It.IsAny<PoliticaValidade>(),
                It.IsAny<FiltroInventario>()))
            .ReturnsAsync((PoliticaValidade politica, FiltroInventario filtro) =>
                CriarResposta(politica, filtro));

        app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IConsultaInventario>();
            services.AddSingleton(repo.Object);
        }));
        client = app.CreateClient();
    }

    [Theory]
    [InlineData("gestor-web")]
    [InlineData("gestor-mobile")]
    public async Task GestorPodeConsultarValidades(string perfil)
    {
        await IniciarSessaoAsync(perfil);

        using var response = await client.GetAsync("/alertas/validade");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        Assert.Equal(30, root.GetProperty("antecedenciaDias")
            .GetInt32());
        Assert.True(root.GetProperty("incluirExpirados")
            .GetBoolean());
        Assert.False(root.GetProperty("incluirQuantidadeZero")
            .GetBoolean());
        Assert.Equal("1", root.GetProperty("total")
            .GetString());
        var item = root.GetProperty("itens")[0];
        Assert.Equal("9007199254740993", item.GetProperty("loteId")
            .GetString());
        Assert.Equal("1.250", item.GetProperty("quantidade")
            .GetString());
        Assert.Equal("101", item.GetProperty("localizacaoId")
            .GetString());
        Assert.Equal("10", item.GetProperty("armazemId")
            .GetString());
        Assert.Equal("100", item.GetProperty("artigoId")
            .GetString());
        Assert.Equal("Farinha", item.GetProperty("nomeArtigo")
            .GetString());
        Assert.Equal("L1", item.GetProperty("referenciaLote")
            .GetString());
        Assert.Equal("Quilograma", item.GetProperty("unidade")
            .GetString());
        Assert.Equal("Expirado", item.GetProperty("classificacao")
            .GetString());
        Assert.Equal("LOC-101", item.GetProperty("codigoLocalizacao")
            .GetString());
        Assert.False(item.TryGetProperty("expirado", out _));
        repo.VerifyAll();
    }

    [Theory]
    [InlineData("operador-mobile")]
    [InlineData("administrador-web")]
    [InlineData("licitador-web")]
    public async Task OutrosPerfisNaoPodemConsultar(string perfil)
    {
        await IniciarSessaoAsync(perfil);

        using var response = await client.GetAsync("/alertas/validade");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        repo.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("expirado")]
    [InlineData("revogado")]
    public async Task SemSessaoValidaDevolve401(string? perfil)
    {
        await IniciarSessaoAsync(perfil);

        using var response = await client.GetAsync("/alertas/validade");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        repo.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("numeroPagina=0")]
    [InlineData("tamanhoPagina=101")]
    [InlineData("artigoId=-1")]
    public async Task FiltroInvalidoDevolve400(string filtro)
    {
        await IniciarSessaoAsync("gestor-web");

        using var response = await client.GetAsync("/alertas/validade?" + filtro);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        repo.VerifyNoOtherCalls();
    }

    private static PaginaValidades CriarResposta(
        PoliticaValidade politica,
        FiltroInventario filtro)
    {
        var lote = new ValidadeResultado(
            9007199254740993, 100, "Farinha", "L1",
            politica.DataReferencia.AddDays(-1),
            10, 101, "LOC-101", DockIn.Domain.Enums.UnidadeMedida.Quilograma, 1.250m, true);

        return new PaginaValidades(
            [lote], filtro.NumeroPagina, filtro.TamanhoPagina,
            1, politica.DataReferencia, politica.AntecedenciaDias,
            politica.IncluirExpirados, politica.IncluirQuantidadeZero);
    }

    private async Task IniciarSessaoAsync(string? perfil)
    {
        // Token criado no mesmo host que valida a sessão, através da I020 real.
        if (perfil is not null)
        {
            using var login = await client.PostAsJsonAsync("/auth/sessoes", new DockIn.Application.DTOs.LoginDTO
            {
                Email = (perfil is "expirado" or "revogado" ? "gestor-web" : perfil) + "@dockin.test",
                PalavraPasse = "SegredoTeste!2026",
                Plataforma = perfil.EndsWith("mobile", StringComparison.Ordinal) ? "Mobile" : "Web"
            });
            login.EnsureSuccessStatusCode();
            var sessao = (await login.Content.ReadFromJsonAsync<DockIn.Application.DTOs.SessaoRespostaDTO>())!;
            client.DefaultRequestHeaders.Authorization = new("Bearer", sessao.AccessToken);
            if (perfil == "revogado")
            {
                using var logout = await client.DeleteAsync("/auth/sessao");
                logout.EnsureSuccessStatusCode();
            }
            else if (perfil == "expirado")
            {
                client.DefaultRequestHeaders.Authorization = new("Bearer", await factory.CriarTokenAsync("expirado"));
            }
        }
    }

    public void Dispose()
    {
        client.Dispose();
        app.Dispose();
        factory.Dispose();
    }
}