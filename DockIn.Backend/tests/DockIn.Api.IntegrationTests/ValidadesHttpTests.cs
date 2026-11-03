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
using FluentAssertions;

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

    [Trait("TestCase", "TC-IT-API-47036")]
    [Theory]
    [InlineData("gestor-web")]
    [InlineData("gestor-mobile")]
    public async Task ConsultarValidades_ComPerfilGestor_Devolve200EContratoEsperado(string perfil)
    {
        await IniciarSessaoAsync(perfil);

        using var response = await client.GetAsync("/alertas/validade");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        (root.GetProperty("antecedenciaDias")
            .GetInt32()).Should().Be(30);
        (root.GetProperty("incluirExpirados")
            .GetBoolean()).Should().BeTrue();
        (root.GetProperty("incluirQuantidadeZero")
            .GetBoolean()).Should().BeFalse();
        (root.GetProperty("total")
            .GetString()).Should().Be("1");
        var item = root.GetProperty("itens")[0];
        (item.GetProperty("loteId")
            .GetString()).Should().Be("9007199254740993");
        (item.GetProperty("quantidade")
            .GetString()).Should().Be("1.250");
        (item.GetProperty("localizacaoId")
            .GetString()).Should().Be("101");
        (item.GetProperty("armazemId")
            .GetString()).Should().Be("10");
        (item.GetProperty("artigoId")
            .GetString()).Should().Be("100");
        (item.GetProperty("nomeArtigo")
            .GetString()).Should().Be("Farinha");
        (item.GetProperty("referenciaLote")
            .GetString()).Should().Be("L1");
        (item.GetProperty("unidade")
            .GetString()).Should().Be("Quilograma");
        item.GetProperty("expirado").GetBoolean().Should().BeTrue();
        (item.GetProperty("codigoLocalizacao")
            .GetString()).Should().Be("LOC-101");
        repo.VerifyAll();
    }

    [Trait("TestCase", "TC-IT-API-47035")]
    [Theory]
    [InlineData("operador-mobile")]
    [InlineData("administrador-web")]
    [InlineData("licitador-web")]
    public async Task ConsultarValidades_ComPerfilNaoAutorizado_Devolve403(string perfil)
    {
        await IniciarSessaoAsync(perfil);

        using var response = await client.GetAsync("/alertas/validade");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        repo.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-IT-API-47034")]
    [Theory]
    [InlineData(null)]
    [InlineData("expirado")]
    [InlineData("revogado")]
    public async Task ConsultarValidades_SemSessaoValida_Devolve401(string? perfil)
    {
        await IniciarSessaoAsync(perfil);

        using var response = await client.GetAsync("/alertas/validade");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        repo.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-IT-API-47033")]
    [Theory]
    [InlineData("numeroPagina=0")]
    [InlineData("tamanhoPagina=101")]
    [InlineData("artigoId=-1")]
    public async Task ConsultarValidades_ComFiltroInvalido_Devolve400(string filtro)
    {
        await IniciarSessaoAsync("gestor-web");

        using var response = await client.GetAsync("/alertas/validade?" + filtro);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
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
