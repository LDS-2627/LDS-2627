using System.Diagnostics;

namespace DockIn.Api.Middleware;

public sealed class LoggingPedidosMiddleware(
    RequestDelegate next,
    ILogger<LoggingPedidosMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var inicio = Stopwatch.GetTimestamp();
        var falhou = false;

        using var scope = logger.BeginScope(
            new Dictionary<string, object?>
            {
                ["TraceId"] = context.TraceIdentifier
            });

        try
        {
            await next(context);
        }
        catch
        {
            falhou = true;
            throw;
        }
        finally
        {
            var duracao = Stopwatch.GetElapsedTime(inicio);

            if (context.RequestAborted.IsCancellationRequested)
            {
                logger.LogInformation(
                    "Pedido cancelado: {Metodo} {Caminho}. " +
                    "DuracaoMs: {DuracaoMs}",
                    context.Request.Method,
                    context.Request.Path,
                    duracao.TotalMilliseconds);
            }
            else if (falhou)
            {
                logger.LogWarning(
                    "Pedido interrompido por uma exceção não tratada: " +
                    "{Metodo} {Caminho}. DuracaoMs: {DuracaoMs}",
                    context.Request.Method,
                    context.Request.Path,
                    duracao.TotalMilliseconds);
            }
            else
            {
                logger.LogInformation(
                    "Pedido terminado: {Metodo} {Caminho}. " +
                    "StatusCode: {StatusCode}. DuracaoMs: {DuracaoMs}",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    duracao.TotalMilliseconds);
            }
        }
    }
}