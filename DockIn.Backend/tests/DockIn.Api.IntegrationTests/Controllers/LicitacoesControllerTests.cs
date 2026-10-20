using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Exceptions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;

namespace DockIn.Api.IntegrationTests.Controllers;

public sealed class LicitacoesControllerTests : IDisposable
{
    private readonly DockInApiFactory _baseFactory;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly Mock<ILicitacaoService> _service = new();

    public LicitacoesControllerTests()
    {
        _baseFactory = new DockInApiFactory();

        _factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILicitacaoService>();
                services.AddScoped<ILicitacaoService>(
                    _ => _service.Object);
            });
        });
    }

    [Fact]
    public async Task Criar_ComGestorWeb_Devolve201EAutorDaSessao()
    {
        var esperado = new LicitacaoDto(
            "42",
            "5",
            "12.5",
            "1",
            "2026-10-20T12:00:00.0000000Z",
            "2027-01-01T12:00:00.0000000Z",
            "Aberto");

        _service
            .Setup(service => service.CriarAsync(
                It.IsAny<CriarLicitacaoDto>(),
                1))
            .ReturnsAsync(esperado);

        using var client = await CriarClienteAsync(
            "gestor-web",
            "Web");

        using var response = await client.PostAsJsonAsync(
            "/licitacoes",
            PedidoValido());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var resultado = await response.Content
            .ReadFromJsonAsync<LicitacaoDto>();

        Assert.NotNull(resultado);
        Assert.Equal(esperado, resultado);

        _service.Verify(service => service.CriarAsync(
            It.Is<CriarLicitacaoDto>(pedido =>
                pedido.ArtigoId == "5" &&
                pedido.QuantidadePretendida == "12.500" &&
                pedido.PrazoSubmissao == "2027-01-01T12:00:00Z"),
            1),
            Times.Once);
    }

    [Fact]
    public async Task Criar_SemAutenticacao_Devolve401()
    {
        using var client = _factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/licitacoes",
            PedidoValido());

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        await VerificarCodigoAsync(response, "NAO_AUTENTICADO");
        VerificarServicoNaoChamado();
    }

    [Theory]
    [InlineData("gestor-mobile", "Mobile")]
    [InlineData("administrador-web", "Web")]
    [InlineData("operador-mobile", "Mobile")]
    [InlineData("licitador-web", "Web")]
    public async Task Criar_SemPermissao_Devolve403(
        string utilizador,
        string plataforma)
    {
        using var client = await CriarClienteAsync(
            utilizador,
            plataforma);

        using var response = await client.PostAsJsonAsync(
            "/licitacoes",
            PedidoValido());

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        await VerificarCodigoAsync(response, "ACESSO_NEGADO");
        VerificarServicoNaoChamado();
    }

    [Fact]
    public async Task Criar_ComSessaoRevogada_Devolve401()
    {
        using var client = await CriarClienteAsync(
            "gestor-web",
            "Web");

        using var logout = await client.DeleteAsync("/auth/sessao");
        logout.EnsureSuccessStatusCode();

        using var response = await client.PostAsJsonAsync(
            "/licitacoes",
            PedidoValido());

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        await VerificarCodigoAsync(response, "NAO_AUTENTICADO");
        VerificarServicoNaoChamado();
    }

    [Theory]
    [InlineData(400, "PEDIDO_INVALIDO")]
    [InlineData(404, "NAO_ENCONTRADO")]
    [InlineData(422, "ENTIDADE_IMPROCESSAVEL")]
    public async Task Criar_ComErroDoServico_DevolveErroHttp(
        int estado,
        string codigo)
    {
        Exception erro = estado switch
        {
            400 => new ArgumentException(
                "Identificador inválido."),
            404 => new KeyNotFoundException(
                "O artigo indicado não existe."),
            422 => new PedidoInvalidoException(
                "A quantidade pretendida deve ser superior a zero."),
            _ => throw new InvalidOperationException(
                "Cenário de teste não suportado.")
        };

        _service
            .Setup(service => service.CriarAsync(
                It.IsAny<CriarLicitacaoDto>(),
                It.IsAny<long>()))
            .ThrowsAsync(erro);

        using var client = await CriarClienteAsync(
            "gestor-web",
            "Web");

        using var response = await client.PostAsJsonAsync(
            "/licitacoes",
            PedidoValido());

        Assert.Equal((HttpStatusCode)estado, response.StatusCode);

        await VerificarCodigoAsync(response, codigo);
    }

    [Theory]
    [InlineData(
        "{\"artigoId\":\"5\",\"quantidadePretendida\":\"1\"," +
        "\"prazoSubmissao\":\"2027-01-01T12:00:00Z\"," +
        "\"criadaPorId\":\"999\"}")]
    [InlineData(
        "{\"artigoId\":5,\"quantidadePretendida\":\"1\"," +
        "\"prazoSubmissao\":\"2027-01-01T12:00:00Z\"}")]
    [InlineData("{")]
    public async Task Criar_ComJsonInvalido_Devolve400SemChamarServico(
        string json)
    {
        using var client = await CriarClienteAsync(
            "gestor-web",
            "Web");

        using var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        using var response = await client.PostAsync(
            "/licitacoes",
            content);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        VerificarServicoNaoChamado();
    }

    private async Task<HttpClient> CriarClienteAsync(
        string utilizador,
        string plataforma)
    {
        var client = _factory.CreateClient();

        try
        {
            using var resposta = await client.PostAsJsonAsync(
                "/auth/sessoes",
                new
                {
                    email = $"{utilizador}@dockin.test",
                    palavraPasse = "SegredoTeste!2026",
                    plataforma
                });

            resposta.EnsureSuccessStatusCode();

            using var json = JsonDocument.Parse(
                await resposta.Content.ReadAsStringAsync());

            string token = json.RootElement
                .GetProperty("accessToken")
                .GetString()
                ?? throw new InvalidOperationException(
                    "O login de teste não devolveu um token.");

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    private void VerificarServicoNaoChamado()
    {
        _service.Verify(service => service.CriarAsync(
            It.IsAny<CriarLicitacaoDto>(),
            It.IsAny<long>()),
            Times.Never);
    }

    private static async Task VerificarCodigoAsync(
        HttpResponseMessage response,
        string esperado)
    {
        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(
            esperado,
            json.RootElement.GetProperty("codigo").GetString());
    }

    private static CriarLicitacaoDto PedidoValido()
    {
        return new CriarLicitacaoDto(
            "5",
            "12.500",
            "2027-01-01T12:00:00Z");
    }

    public void Dispose()
    {
        _factory.Dispose();
        _baseFactory.Dispose();
    }
}