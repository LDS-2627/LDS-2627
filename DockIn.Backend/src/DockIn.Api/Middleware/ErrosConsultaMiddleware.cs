using DockIn.Application.Exceptions;
using DockIn.Domain.Exceptions;

namespace DockIn.Api.Middleware;

public sealed class ErrosConsultaMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception) when (exception is ConsultaExistenciasInvalidaException or
            LocalizacaoConsultaNaoEncontradaException or DadosConsultaInconsistentesException)
        {
            var (status, codigo) = exception switch
            {
                ConsultaExistenciasInvalidaException => (400, "PEDIDO_INVALIDO"),
                LocalizacaoConsultaNaoEncontradaException => (404, "NAO_ENCONTRADO"),
                _ => (409, "CONFLITO")
            };
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new { codigo, mensagem = exception.Message, traceId = context.TraceIdentifier });
        }
    }
}
