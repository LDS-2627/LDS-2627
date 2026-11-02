using DockIn.Domain.Enums;
using System.Text.Json.Serialization;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;

namespace DockIn.Api.IntegrationTests.Controllers;

[Trait("Issue", "I037")]
[Trait("Area", "LIC")]
public sealed class LicitacoesControllerTests : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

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
            42,
            5,
            "Farinha",
            UnidadeMedida.Quilograma,
            12.5m,
            1,
            DateTimeOffset.Parse("2026-10-20T12:00:00Z", CultureInfo.InvariantCulture),
            DateTimeOffset.Parse("2027-01-01T12:00:00Z", CultureInfo.InvariantCulture),
            EstadoLicitacao.Aberto);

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
            .ReadFromJsonAsync<LicitacaoDto>(Json);

        Assert.NotNull(resultado);
        Assert.Equal(esperado, resultado);

        _service.Verify(service => service.CriarAsync(
            It.Is<CriarLicitacaoDto>(pedido =>
                pedido.ArtigoId == 5 &&
                pedido.QuantidadePretendida == 12.500m &&
                pedido.PrazoSubmissao == DateTimeOffset.Parse("2027-01-01T12:00:00Z", CultureInfo.InvariantCulture)),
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
    [InlineData("{\"quantidadePretendida\":\"1\",\"prazoSubmissao\":\"2027-01-01T12:00:00Z\"}")]
    [InlineData("{\"artigoId\":\"5\",\"quantidadePretendida\":\"1\",\"prazoSubmissao\":\"2027-01-01T12:00:00+01:00\"}")]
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

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3701")]
    public async Task Encerrar_ComGestorWeb_Devolve200EEncerraComSucesso()
    {
        // Arrange
        var esperado = LicitacaoEncerrada();

        _service
            .Setup(service => service.EncerrarAsync(
                42L,
                It.IsAny<EncerrarLicitacaoDto>()))
            .ReturnsAsync(esperado);

        using var client = await CriarClienteAsync(
            "gestor-web",
            "Web");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/licitacoes/42/encerramento",
            new EncerrarLicitacaoDto("Adjudicado com sucesso.", 101L));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var resultado = await response.Content
            .ReadFromJsonAsync<LicitacaoDto>(Json);

        Assert.NotNull(resultado);
        Assert.Equal(esperado, resultado);

        _service.Verify(service => service.EncerrarAsync(
            42L,
            It.Is<EncerrarLicitacaoDto>(pedido =>
                pedido.Justificacao == "Adjudicado com sucesso." &&
                pedido.PropostaSelecionadaId == 101L)),
            Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3702")]
    public async Task Encerrar_SemAutenticacao_Devolve401()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        using var response = await client.PostAsJsonAsync(
            "/licitacoes/42/encerramento",
            new EncerrarLicitacaoDto("Justificacao"));

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        await VerificarCodigoAsync(response, "NAO_AUTENTICADO");
    }

    [Theory]
    [InlineData("gestor-mobile", "Mobile")]
    [InlineData("administrador-web", "Web")]
    [InlineData("operador-mobile", "Mobile")]
    [InlineData("licitador-web", "Web")]
    [Trait("TestCase", "TC-IT-LIC-3703")]
    public async Task Encerrar_SemPermissao_Devolve403(
        string utilizador,
        string plataforma)
    {
        // Arrange
        using var client = await CriarClienteAsync(
            utilizador,
            plataforma);

        // Act
        using var response = await client.PostAsJsonAsync(
            "/licitacoes/42/encerramento",
            new EncerrarLicitacaoDto("Justificacao"));

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        await VerificarCodigoAsync(response, "ACESSO_NEGADO");
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3704")]
    public async Task Encerrar_ComSessaoRevogada_Devolve401()
    {
        // Arrange
        using var client = await CriarClienteAsync(
            "gestor-web",
            "Web");

        using var logout = await client.DeleteAsync("/auth/sessao");
        logout.EnsureSuccessStatusCode();

        // Act
        using var response = await client.PostAsJsonAsync(
            "/licitacoes/42/encerramento",
            new EncerrarLicitacaoDto("Justificacao"));

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        await VerificarCodigoAsync(response, "NAO_AUTENTICADO");
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3705")]
    public async Task Encerrar_ComIdNaoNumerico_Devolve400()
    {
        // Arrange
        using var client = await CriarClienteAsync(
            "gestor-web",
            "Web");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/licitacoes/abc/encerramento",
            new EncerrarLicitacaoDto("Justificacao"));

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        await VerificarCodigoAsync(response, "PEDIDO_INVALIDO");
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3706")]
    public async Task Encerrar_LicitacaoJaEncerrada_Devolve409()
    {
        // Arrange
        _service
            .Setup(s => s.EncerrarAsync(42L, It.IsAny<EncerrarLicitacaoDto>()))
            .ThrowsAsync(new LicitacaoEncerradaException());

        using var client = await CriarClienteAsync(
            "gestor-web",
            "Web");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/licitacoes/42/encerramento",
            new EncerrarLicitacaoDto("Justificacao"));

        // Assert
        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        await VerificarCodigoAsync(response, "LICITACAO_ENCERRADA");
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3707")]
    public async Task Encerrar_LicitacaoInexistente_Devolve404()
    {
        // Arrange
        _service
            .Setup(s => s.EncerrarAsync(999L, It.IsAny<EncerrarLicitacaoDto>()))
            .ThrowsAsync(new NotFoundException("A licitação indicada não existe."));

        using var client = await CriarClienteAsync(
            "gestor-web",
            "Web");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/licitacoes/999/encerramento",
            new EncerrarLicitacaoDto("Justificacao"));

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);

        await VerificarCodigoAsync(response, "NAO_ENCONTRADO");
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3708")]
    public async Task Encerrar_ComJustificacaoInvalida_Devolve422()
    {
        // Arrange
        _service
            .Setup(s => s.EncerrarAsync(42L, It.IsAny<EncerrarLicitacaoDto>()))
            .ThrowsAsync(new PedidoInvalidoException("A justificação de encerramento é obrigatória."));

        using var client = await CriarClienteAsync(
            "gestor-web",
            "Web");

        // Act
        using var response = await client.PostAsJsonAsync(
            "/licitacoes/42/encerramento",
            new EncerrarLicitacaoDto(""));

        // Assert
        Assert.Equal(
            HttpStatusCode.UnprocessableEntity,
            response.StatusCode);

        await VerificarCodigoAsync(response, "ENTIDADE_IMPROCESSAVEL");
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3718")]
    public async Task Obter_ComGestorWeb_Devolve200EResultadoDoEncerramento()
    {
        // Arrange
        var esperado = LicitacaoEncerrada();
        _service.Setup(s => s.ObterAsync(42L)).ReturnsAsync(esperado);

        using var client = await CriarClienteAsync(
            "gestor-web",
            "Web");

        // Act
        using var response = await client.GetAsync("/licitacoes/42");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(esperado, await response.Content.ReadFromJsonAsync<LicitacaoDto>(Json));
    }

    private static LicitacaoDto LicitacaoEncerrada() => new(
        42,
        5,
        "Farinha",
        UnidadeMedida.Quilograma,
        12.5m,
        1,
        DateTimeOffset.Parse("2026-10-20T12:00:00Z", CultureInfo.InvariantCulture),
        DateTimeOffset.Parse("2027-01-01T12:00:00Z", CultureInfo.InvariantCulture),
        EstadoLicitacao.Encerrado,
        1,
        DateTimeOffset.Parse("2026-10-30T12:00:00Z", CultureInfo.InvariantCulture),
        "Adjudicado com sucesso.",
        101);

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

    private static object PedidoValido() => new
    {
        artigoId = "5",
        quantidadePretendida = "12.500",
        prazoSubmissao = "2027-01-01T12:00:00Z"
    };

    public void Dispose()
    {
        _factory.Dispose();
        _baseFactory.Dispose();
    }
}
