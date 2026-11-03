using System.Text.Json;
using DockIn.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using FluentAssertions;

namespace DockIn.Api.IntegrationTests;

public class LogTests
{
    [Trait("TestCase", "TC-IT-API-47029")]
    [Fact]
    public async Task InvokeAsync_ComFalhaInesperada_Devolve500GenericoETraceIdDoLog()
    {
        var contexto = CriarContexto();
        var logger = new LoggerCaptura<ExcecoesMiddleware>();

        var middleware =
            new ExcecoesMiddleware(_ => throw new InvalidOperationException("Detalhe técnico de persistência."),
                logger);

        await middleware.InvokeAsync(contexto);

        contexto.Response.Body.Position = 0;
        using var json = await JsonDocument.ParseAsync(contexto.Response.Body);

        var resposta = json.RootElement;

        contexto.Response.StatusCode.Should().Be(500);
        resposta.GetProperty("codigo").GetString().Should().Be("ERRO_INTERNO");
        resposta.GetProperty("mensagem").GetString().Should().Be("Ocorreu um erro interno.");

        var corpo = resposta.GetRawText();

        corpo.Should().NotContain("Detalhe técnico");
        corpo.Should().NotContain("InvalidOperationException");

        var registo = logger.Registos.Should().ContainSingle().Which;

        registo.Nivel.Should().Be(LogLevel.Error);
        registo.Propriedades["TraceId"].Should().BeOfType<string>().Which.Should().Be(resposta.GetProperty("traceId").GetString());
    }

    [Trait("TestCase", "TC-IT-API-47028")]
    [Fact]
    public async Task InvokeAsync_ComPedidoValido_RegistaContextoEDuracaoSemCredenciais()
    {
        var contexto = CriarContexto();

        contexto.Request.Headers["Authorization"] = "Bearer TOKEN_PRIVADO_TESTE";

        contexto.Request.QueryString = new QueryString("?segredo=SEGREDO_PRIVADO_TESTE");

        var logger = new LoggerCaptura<LoggingPedidosMiddleware>();

        var middleware = new LoggingPedidosMiddleware(
            ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status204NoContent;
                return Task.CompletedTask;
            },
            logger);

        await middleware.InvokeAsync(contexto);

        var registo = logger.Registos.Should().ContainSingle().Which;

        registo.Nivel.Should().Be(LogLevel.Information);
        registo.Propriedades["Metodo"].Should().Be("POST");
        registo.Propriedades["Caminho"].Should().BeOfType<PathString>().Which.Value.Should().Be("/teste-i041");

        registo.Propriedades["StatusCode"].Should().BeOfType<int>().Which.Should().Be(StatusCodes.Status204NoContent);

        registo.Propriedades["DuracaoMs"].Should().BeOfType<double>().Which.Should().BeGreaterOrEqualTo(0);
        registo.Propriedades["TraceId"].Should().Be(contexto.TraceIdentifier);

        var conteudo = string.Join(" ", registo.Propriedades.Select(item => $"{item.Key}={item.Value}"));

        conteudo.Should().NotContain("TOKEN_PRIVADO_TESTE");
        conteudo.Should().NotContain("SEGREDO_PRIVADO_TESTE");
    }

    private static DefaultHttpContext CriarContexto()
    {
        var contexto = new DefaultHttpContext
        {
            TraceIdentifier = "trace-teste-i041"
        };

        contexto.Request.Method = "POST";
        contexto.Request.Path = "/teste-i041";
        contexto.Response.Body = new MemoryStream();

        return contexto;
    }

    private sealed record Registo(
        LogLevel Nivel,
        Dictionary<string, object?> Propriedades);

    private sealed class LoggerCaptura<T> : ILogger<T>
    {
        private readonly LoggerExternalScopeProvider scopes = new();

        public List<Registo> Registos { get; } = [];

        public bool IsEnabled(LogLevel logLevel) => true;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return scopes.Push(state);
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var propriedades = new Dictionary<string, object?>();

            scopes.ForEachScope((scope, destino) =>
            {
                if (scope is IEnumerable<KeyValuePair<string, object?>> valores)
                {
                    foreach (var item in valores)
                        destino[item.Key] = item.Value;
                }
            }, propriedades);

            if (state is IEnumerable<KeyValuePair<string, object?>> campos)
            {
                foreach (var item in campos)
                    propriedades[item.Key] = item.Value;
            }

            Registos.Add(new Registo(logLevel, propriedades));
        }
    }
}
