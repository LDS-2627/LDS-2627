using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Existencias;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace DockIn.Api.IntegrationTests.Controllers;

/// <summary>
/// I087: os requests de movimentos e alocação mantêm o contrato HTTP anterior
/// (IDs e quantidades em string ou número, lote novo aninhado e campos desconhecidos recusados).
/// </summary>
[Trait("Categoria", "Integracao")]
[Trait("Area", "API")]
public sealed class ContratosMovimentosHttpTests
{
    private static readonly MovimentoStockDTO Movimento = new(9, 77, 3, TipoOperacaoStock.Entrada, 12.5m, null,
        new DateTimeOffset(2026, 11, 16, 10, 0, 0, TimeSpan.Zero));

    public static TheoryData<string, RegistarEntradaStockDTO> EntradasValidas => new()
    {
        {
            """{"localizacaoId":"10","quantidade":"12.500","loteId":"5"}""",
            new RegistarEntradaStockDTO(10, 12.500m, 5)
        },
        {
            """{"localizacaoId":10,"quantidade":3,"novoLote":{"artigoId":"4","referencia":"L-01","validade":"2026-12-31"}}""",
            new RegistarEntradaStockDTO(10, 3m, null, new NovoLoteEntradaDTO(4, "L-01", new DateOnly(2026, 12, 31)))
        },
        {
            """{"localizacaoId":"10","quantidade":"1","novoLote":{"artigoId":"4","referencia":"L-02"}}""",
            new RegistarEntradaStockDTO(10, 1m, null, new NovoLoteEntradaDTO(4, "L-02"))
        }
    };

    [Trait("TestCase", "TC-IT-API-47041")]
    [Theory]
    [MemberData(nameof(EntradasValidas))]
    public async Task RegistarEntrada_ComLoteExistenteOuLoteNovo_EntregaAoServicoOMesmoPedidoDeAntes(
        string json, RegistarEntradaStockDTO esperado)
    {
        // Arrange
        var servico = new Mock<IEntradaStockService>(MockBehavior.Strict);
        servico.Setup(s => s.RegistarAsync(esperado)).ReturnsAsync(Movimento);
        using var factory = new DockInApiFactory();
        using var app = Substituir(factory, servico.Object);
        using var cliente = await ClienteAsync(app, "operador-mobile", "Mobile");

        // Act
        using var resposta = await cliente.PostAsync("/movimentos/entradas", Json(json));

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Created);
        servico.Verify(s => s.RegistarAsync(esperado), Times.Once);
    }

    [Trait("TestCase", "TC-IT-API-47042")]
    [Theory]
    [InlineData("""{"localizacaoId":"10","quantidade":"1","loteId":"5","extra":true}""")]
    [InlineData("""{"localizacaoId":"10","quantidade":"1","novoLote":{"artigoId":"4","referencia":"L-01","cor":"azul"}}""")]
    [InlineData("""{"quantidade":"1","loteId":"5"}""")]
    public async Task RegistarEntrada_ComCampoDesconhecidoOuObrigatorioEmFalta_Devolve400SemChamarServico(string json)
    {
        // Arrange
        var servico = new Mock<IEntradaStockService>(MockBehavior.Strict);
        using var factory = new DockInApiFactory();
        using var app = Substituir(factory, servico.Object);
        using var cliente = await ClienteAsync(app, "operador-mobile", "Mobile");

        // Act
        using var resposta = await cliente.PostAsync("/movimentos/entradas", Json(json));

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        servico.VerifyNoOtherCalls();
    }

    public static TheoryData<string, RegistarAjusteDTO> Ajustes => new()
    {
        {
            """{"localizacaoId":"10","loteId":"5","quantidade":"7","justificacao":"Contagem","versaoObservada":"2"}""",
            new RegistarAjusteDTO(10, 5, 7m, "Contagem", 2)
        },
        {
            """{"localizacaoId":10,"loteId":5,"quantidade":0,"justificacao":null,"versaoObservada":0}""",
            new RegistarAjusteDTO(10, 5, 0m, null, 0)
        }
    };

    [Trait("TestCase", "TC-IT-API-47043")]
    [Theory]
    [MemberData(nameof(Ajustes))]
    public async Task RegistarAjuste_ComOuSemJustificacao_EntregaAoServicoQueDecideAValidacao(
        string json, RegistarAjusteDTO esperado)
    {
        // Arrange
        var servico = new Mock<IAjusteInventarioService>(MockBehavior.Strict);
        servico.Setup(s => s.RegistarAsync(esperado)).ReturnsAsync(Movimento with { Tipo = TipoOperacaoStock.Ajuste });
        using var factory = new DockInApiFactory();
        using var app = Substituir(factory, servico.Object);
        using var cliente = await ClienteAsync(app, "operador-mobile", "Mobile");

        // Act
        using var resposta = await cliente.PostAsync("/movimentos/ajustes", Json(json));

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Created);
        servico.Verify(s => s.RegistarAsync(esperado), Times.Once);
    }

    [Trait("TestCase", "TC-IT-API-47044")]
    [Fact]
    public async Task Alocar_ComIdsEQuantidadeEmString_EntregaAoServicoOMesmoPedidoDeAntes()
    {
        // Arrange
        var esperado = new AlocarStockDTO(5, 10, 11, 2.250m);
        var servico = new Mock<IAlocacaoStock>(MockBehavior.Strict);
        servico.Setup(s => s.AlocarAsync(esperado)).ReturnsAsync(new AlocacaoStockDTO(5,
            new ExistenciaAlocadaDTO(10, 7.750m, 3), new ExistenciaAlocadaDTO(11, 2.250m, 1)));
        using var factory = new DockInApiFactory();
        using var app = Substituir(factory, servico.Object);
        using var cliente = await ClienteAsync(app, "gestor-web", "Web");

        // Act
        using var resposta = await cliente.PostAsync("/inventario/alocacoes", Json(
            """{"loteId":"5","localizacaoOrigemId":"10","localizacaoDestinoId":"11","quantidade":"2.250"}"""));

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        servico.Verify(s => s.AlocarAsync(esperado), Times.Once);
    }

    private static StringContent Json(string corpo) => new(corpo, Encoding.UTF8, "application/json");

    private static WebApplicationFactory<Program> Substituir<TServico>(DockInApiFactory factory, TServico mock)
        where TServico : class
    {
        return factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TServico>();
            services.AddSingleton(mock);
        }));
    }

    // O login é feito na própria app substituída, porque as sessões ficam em memória em cada host.
    private static async Task<HttpClient> ClienteAsync(WebApplicationFactory<Program> app, string conta,
        string plataforma)
    {
        var cliente = app.CreateClient();
        using var login = await cliente.PostAsJsonAsync("/auth/sessoes", new LoginDTO
        {
            Email = conta + "@dockin.test",
            PalavraPasse = "SegredoTeste!2026",
            Plataforma = plataforma
        });
        login.EnsureSuccessStatusCode();
        var sessao = await login.Content.ReadFromJsonAsync<SessaoRespostaDTO>()
                     ?? throw new InvalidOperationException("Login de teste sem sessão.");
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sessao.AccessToken);
        return cliente;
    }
}
