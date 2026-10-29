using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DockIn.Application.Interfaces;
using DockIn.Application.Mappers;
using DockIn.Application.Models;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;

namespace DockIn.Api.IntegrationTests.Controllers;

// HTTP, autenticação, autorização, Application e mappers reais.
// Os testes positivos substituem a persistência por mocks.
[Trait("Issue", "I036")]
[Trait("Area", "LIC")]
public sealed class PropostasControllerTests : IDisposable
{
    private readonly DockInApiFactory _factory = new();
    private static readonly DateTimeOffset Agora = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3601")]
    public async Task Submeter_SemSessao_Devolve401()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        using var resposta = await client.PostAsJsonAsync(
            "/licitacoes/42/propostas",
            new
            {
                valorTotal = "4850.00",
                prazoEntregaDias = 15
            });

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("gestor-web")]
    [InlineData("administrador-web")]
    [InlineData("operador-mobile")]
    [Trait("TestCase", "TC-IT-LIC-3602")]
    public async Task Submeter_ComPerfilNaoAutorizado_Devolve403(
        string utilizador)
    {
        // Arrange
        using var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            await _factory.CriarTokenAsync(utilizador));

        // Act
        using var resposta = await client.PostAsJsonAsync(
            "/licitacoes/42/propostas",
            new
            {
                valorTotal = "4850.00",
                prazoEntregaDias = 15
            });

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3603")]
    public async Task ConsultarRecebidas_ComLicitador_Devolve403()
    {
        // Arrange
        using var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            await _factory.CriarTokenAsync("licitador-web"));

        // Act
        using var resposta = await client.GetAsync(
            "/licitacoes/42/propostas");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3604")]
    public async Task ConsultarProprias_SemSessao_Devolve401()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        using var resposta = await client.GetAsync("/minhas-propostas");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3605")]
    public async Task SubmeterEConsultar_ComDadosValidos_ConservaContratoEAutoriaComPaginacao()
    {
        // Arrange
        var transacao = new Mock<ITransacaoLicitacao>(
            MockBehavior.Strict);

        var repository = new Mock<ILicitacaoRepository>(
            MockBehavior.Strict);

        var consultas = new Mock<IConsultaPropostasRepository>(
            MockBehavior.Strict);

        var licitacao = CriarLicitacao();
        PropostaResultado? guardada = null;

        transacao
            .Setup(t => t.ObterLicitacaoComBloqueioAsync(42))
            .ReturnsAsync(licitacao);

        transacao
            .Setup(t => t.AdicionarPropostaAsync(It.IsAny<Proposta>()))
            .Returns((Proposta proposta) =>
            {
                typeof(Proposta)
                    .GetProperty(nameof(Proposta.Id))!
                    .SetValue(proposta, 101L);

                guardada = PropostaMapper.ParaResultado(proposta);

                return Task.CompletedTask;
            });

        transacao
            .Setup(t => t.ConfirmarAsync())
            .Returns(Task.CompletedTask);

        transacao
            .Setup(t => t.DisposeAsync())
            .Returns(ValueTask.CompletedTask);

        repository
            .Setup(r => r.IniciarAsync())
            .ReturnsAsync(transacao.Object);

        consultas
            .Setup(r => r.ObterDoLicitadorPorIdAsync(101, 5))
            .ReturnsAsync(() => guardada);

        consultas
            .Setup(r => r.ObterDoLicitadorPorIdAsync(202, 5))
            .ReturnsAsync((PropostaResultado?)null);

        consultas
            .Setup(r => r.ObterPaginaDoLicitadorAsync(5, 1, 1))
            .ReturnsAsync(() => new PaginaPropostas(
                new[] { guardada! }, 1, 1, 1));

        consultas
            .Setup(r => r.ObterPaginaRecebidasAsync(42, 1, 30))
            .ReturnsAsync(() => new PaginaPropostas(
                new[] { guardada! }, 1, 30, 1));

        using var host = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILicitacaoRepository>();
                services.AddSingleton(repository.Object);

                services.RemoveAll<IConsultaPropostasRepository>();
                services.AddSingleton(consultas.Object);
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(new RelogioFixo());
            });
        });

        using var client = host.CreateClient();

        // O login deve ocorrer neste host, que mantém a sua própria sessão.
        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            await TokenAsync(client, "licitador-web"));

        // Act — submeter
        using var post = await client.PostAsJsonAsync(
            "/licitacoes/42/propostas",
            new
            {
                valorTotal = "000999999999999999.99",
                prazoEntregaDias = int.MaxValue
            });

        // Assert — submissão
        post.StatusCode.Should().Be(HttpStatusCode.Created);

        post.Headers.Location?.OriginalString
            .Should().Be("/minhas-propostas/101");

        var propostaJson = await post.Content
            .ReadFromJsonAsync<JsonElement>();

        propostaJson.GetProperty("licitadorId")
            .GetString().Should().Be("5");

        propostaJson.GetProperty("valorTotal")
            .GetString().Should().Be("999999999999999.99");

        propostaJson.GetProperty("prazoEntregaDias")
            .GetInt32().Should().Be(int.MaxValue);

        propostaJson.GetProperty("dataSubmissao")
            .GetString().Should().EndWith("Z");
        propostaJson.GetProperty("dataSubmissao")
            .GetDateTimeOffset().Should().Be(Agora);

        // Act — consultar detalhe próprio
        using var detalhe = await client.GetAsync(
            post.Headers.Location);

        // Assert
        detalhe.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act — consultar detalhe alheio ou indisponível
        using var alheia = await client.GetAsync(
            "/minhas-propostas/202");

        // Assert
        alheia.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Act — consultar página própria
        using var lista = await client.GetAsync(
            "/minhas-propostas?numeroPagina=1&tamanhoPagina=1");

        // Assert
        lista.StatusCode.Should().Be(HttpStatusCode.OK);

        var pagina = await lista.Content
            .ReadFromJsonAsync<JsonElement>();

        pagina.GetProperty("total")
            .GetString().Should().Be("1");

        pagina.GetProperty("itens")
            .EnumerateArray().Should().ContainSingle();

        // Arrange — Gestor diferente do criador da licitação
        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            await TokenAsync(client, "gestor-web"));

        // Act — consultar propostas recebidas
        using var recebidas = await client.GetAsync(
            "/licitacoes/42/propostas");

        // Assert
        recebidas.StatusCode.Should().Be(HttpStatusCode.OK);

        consultas.VerifyAll();

        transacao.Verify(
            t => t.ConfirmarAsync(),
            Times.Once);
    }

    [Theory]
    [InlineData(false, "PRAZO_TERMINADO")]
    [InlineData(true, "LICITACAO_ENCERRADA")]
    [Trait("TestCase", "TC-IT-LIC-3606")]
    public async Task Submeter_ConflitoDeNegocio_Devolve409(
        bool encerrada,
        string codigo)
    {
        // Arrange
        var licitacao = CriarLicitacaoComConflito(encerrada);

        var transacao = new Mock<ITransacaoLicitacao>(
            MockBehavior.Strict);

        transacao
            .Setup(t => t.ObterLicitacaoComBloqueioAsync(42))
            .ReturnsAsync(licitacao);

        transacao
            .Setup(t => t.DisposeAsync())
            .Returns(ValueTask.CompletedTask);

        var repository = new Mock<ILicitacaoRepository>();

        repository
            .Setup(r => r.IniciarAsync())
            .ReturnsAsync(transacao.Object);

        using var host = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILicitacaoRepository>();
                services.AddSingleton(repository.Object);
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(new RelogioFixo());
            });
        });

        using var client = host.CreateClient();

        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            await TokenAsync(client, "licitador-web"));

        // Act
        using var resposta = await client.PostAsJsonAsync(
            "/licitacoes/42/propostas",
            new
            {
                valorTotal = "1.00",
                prazoEntregaDias = 1
            });

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var problema = await resposta.Content
            .ReadFromJsonAsync<JsonElement>();

        problema.GetProperty("codigo")
            .GetString().Should().Be(codigo);

        transacao.Verify(
            t => t.AdicionarPropostaAsync(It.IsAny<Proposta>()),
            Times.Never);
    }

    [Theory]
    [InlineData("{\"valorTotal\":1.00,\"prazoEntregaDias\":1}")]
    [InlineData("{\"valorTotal\":\"1.00\",\"prazoEntregaDias\":\"1\"}")]
    [InlineData("{\"valorTotal\":\"1.001\",\"prazoEntregaDias\":1}")]
    [InlineData("{\"valorTotal\":\"1e2\",\"prazoEntregaDias\":1}")]
    [InlineData("{\"valorTotal\":\"1.00\",\"prazoEntregaDias\":1,\"licitadorId\":\"9\"}")]
    [Trait("TestCase", "TC-IT-LIC-3607")]
    public async Task Submeter_FormatoInvalido_NaoAbreTransacao(
        string json)
    {
        // Arrange
        var repository = new Mock<ILicitacaoRepository>(
            MockBehavior.Strict);

        using var host = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILicitacaoRepository>();
                services.AddSingleton(repository.Object);
            });
        });

        using var client = host.CreateClient();

        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            await TokenAsync(client, "licitador-web"));

        using var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        // Act
        using var resposta = await client.PostAsync(
            "/licitacoes/42/propostas",
            content);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        repository.VerifyNoOtherCalls();
    }

    private static async Task<string> TokenAsync(
        HttpClient client,
        string nome)
    {
        using var login = await client.PostAsJsonAsync(
            "/auth/sessoes",
            new
            {
                email = nome + "@dockin.test",
                palavraPasse = "SegredoTeste!2026",
                plataforma = "Web"
            });

        login.EnsureSuccessStatusCode();

        var sessao = await login.Content
            .ReadFromJsonAsync<JsonElement>();

        return sessao.GetProperty("accessToken").GetString()!;
    }

    private static Licitacao CriarLicitacao()
    {
        var agora = Agora;

        var licitacao = Licitacao.Criar(
            1,
            UnidadeMedida.Unidade,
            1,
            99,
            agora,
            agora.AddDays(1));

        typeof(Licitacao)
            .GetProperty(nameof(Licitacao.Id))!
            .SetValue(licitacao, 42L);

        return licitacao;
    }

    private static Licitacao CriarLicitacaoComConflito(bool encerrada)
    {
        var licitacao = CriarLicitacao();

        if (encerrada)
        {
            typeof(Licitacao)
                .GetProperty(nameof(Licitacao.Estado))!
                .SetValue(licitacao, EstadoLicitacao.Encerrado);
        }
        else
        {
            typeof(Licitacao)
                .GetProperty(nameof(Licitacao.PrazoSubmissao))!
                .SetValue(licitacao, Agora.AddDays(-1));
        }

        return licitacao;
    }

    private sealed class RelogioFixo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Agora;
    }

    public void Dispose() => _factory.Dispose();
}
