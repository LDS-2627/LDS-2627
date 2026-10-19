using DockIn.Application.Exceptions;

namespace DockIn.Api.Erros;

public sealed class ExcecoesMiddleware(RequestDelegate next, ILogger<ExcecoesMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var (status, codigo) = ex switch
            {
                UnauthorizedAccessException => (401, "NAO_AUTENTICADO"),
                AcessoNegadoException => (403, "ACESSO_NEGADO"),
                ConflitoException => (409, "CONFLITO"),
                PedidoInvalidoException => (422, "ENTIDADE_IMPROCESSAVEL"),
                KeyNotFoundException => (404, "NAO_ENCONTRADO"),
                ConfiguracaoPendenteException => (503, "CONFIGURACAO_PENDENTE"),
                ArgumentException => (400, "PEDIDO_INVALIDO"),
                _ => (500, "ERRO_INTERNO")
            };
            if (status == 500) logger.LogError(ex, "Erro interno. TraceId: {TraceId}", context.TraceIdentifier);
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new Problema(codigo,
                status == 500 ? "Ocorreu um erro interno." : ex.Message, context.TraceIdentifier));
        }
    }
}
