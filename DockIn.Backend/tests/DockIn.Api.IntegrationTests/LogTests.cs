using System.Text.Json;
using DockIn.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace DockIn.Api.IntegrationTests;

public class LogTests
{
    [Fact]
    public async Task FalhaInesperada_Devolve500GenericoETraceIdDoLog()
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

        Assert.Equal(500, contexto.Response.StatusCode);
        Assert.Equal("ERRO_INTERNO", resposta.GetProperty("codigo").GetString());
        Assert.Equal("Ocorreu um erro interno.", resposta.GetProperty("mensagem").GetString());

        var corpo = resposta.GetRawText();

        Assert.DoesNotContain("Detalhe técnico", corpo);
        Assert.DoesNotContain("InvalidOperationException", corpo);

        var registo = Assert.Single(logger.Registos);

        Assert.Equal(LogLevel.Error, registo.Nivel);
        Assert.Equal(resposta.GetProperty("traceId").GetString(),
            Assert.IsType<string>(registo.Propriedades["TraceId"]));
    }

    [Fact]
    public async Task PedidoValido_RegistaContextoEDuracaoSemCredenciais()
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

        var registo = Assert.Single(logger.Registos);

        Assert.Equal(LogLevel.Information, registo.Nivel);
        Assert.Equal("POST", registo.Propriedades["Metodo"]);
        Assert.Equal("/teste-i041", Assert.IsType<PathString>(registo.Propriedades["Caminho"]).Value);

        Assert.Equal(StatusCodes.Status204NoContent, Assert.IsType<int>(registo.Propriedades["StatusCode"]));

        Assert.True(Assert.IsType<double>(registo.Propriedades["DuracaoMs"]) >= 0);
        Assert.Equal(contexto.TraceIdentifier, registo.Propriedades["TraceId"]);

        var conteudo = string.Join(" ", registo.Propriedades.Select(item => $"{item.Key}={item.Value}"));

        Assert.DoesNotContain("TOKEN_PRIVADO_TESTE", conteudo);
        Assert.DoesNotContain("SEGREDO_PRIVADO_TESTE", conteudo);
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