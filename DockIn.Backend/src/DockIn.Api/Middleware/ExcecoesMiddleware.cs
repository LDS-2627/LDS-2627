using DockIn.Api.Erros;
using DockIn.Application.Exceptions;
using DockIn.Domain.Exceptions;

namespace DockIn.Api.Middleware;

public sealed class ExcecoesMiddleware(
    RequestDelegate next,
    ILogger<ExcecoesMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException)
            when (context.RequestAborted.IsCancellationRequested)
        {
            // O cliente cancelou o pedido; não tentar escrever uma resposta.
        }

        catch (Exception exception) when (!context.Response.HasStarted)
        {
            var (status, codigo) = MapearErro(exception);

            var mensagem = status switch
            {
                StatusCodes.Status500InternalServerError =>
                    "Ocorreu um erro interno.",

                StatusCodes.Status503ServiceUnavailable =>
                    "O serviço está temporariamente indisponível.",

                _ => exception.Message
            };

            var campo = exception switch
            {
                ErroAplicacaoException erro => erro.Campo,
                ErroArtigoException erro => erro.Campo,
                _ => null
            };

            object? erros = string.IsNullOrWhiteSpace(campo)
                ? null
                : new Dictionary<string, string[]>
                {
                    [campo] = [mensagem]
                };

            if (status >= StatusCodes.Status500InternalServerError)
            {
                logger.LogError(
                    exception,
                    "Falha no pedido {Metodo} {Caminho}. " +
                    "StatusCode: {StatusCode}. Codigo: {Codigo}. TraceId: {TraceId}",
                    context.Request.Method,
                    context.Request.Path,
                    status,
                    codigo,
                    context.TraceIdentifier);
            }
            else
            {
                logger.LogWarning(
                    "Pedido recusado: {Metodo} {Caminho}. " +
                    "StatusCode: {StatusCode}. Codigo: {Codigo}. TraceId: {TraceId}",
                    context.Request.Method,
                    context.Request.Path,
                    status,
                    codigo,
                    context.TraceIdentifier);
            }

            context.Response.Clear();
            context.Response.StatusCode = status;

            if (status == StatusCodes.Status401Unauthorized)
                context.Response.Headers["WWW-Authenticate"] = "Bearer";

            await context.Response.WriteAsJsonAsync(
                new Problema(
                    codigo,
                    mensagem,
                    context.TraceIdentifier,
                    erros),
                cancellationToken: context.RequestAborted);
        }
    }

    private static (int Status, string Codigo) MapearErro(Exception exception)
    {
        return exception switch
        {
            LicitacaoEncerradaException => (StatusCodes.Status409Conflict, "LICITACAO_ENCERRADA"),
            PrazoSubmissaoTerminadoException => (StatusCodes.Status409Conflict, "PRAZO_TERMINADO"),
            ConsultaExistenciasInvalidaException => (StatusCodes.Status400BadRequest, "PEDIDO_INVALIDO"),
            LocalizacaoConsultaNaoEncontradaException => (StatusCodes.Status404NotFound, "NAO_ENCONTRADO"),
            DadosConsultaInconsistentesException => (StatusCodes.Status409Conflict, "CONFLITO"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "NAO_AUTENTICADO"),
            AcessoNegadoException => (StatusCodes.Status403Forbidden, "ACESSO_NEGADO"),
            NotFoundException => (StatusCodes.Status404NotFound, "NAO_ENCONTRADO"),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "NAO_ENCONTRADO"),
            CodigoLocalizacaoDuplicadoException => (StatusCodes.Status409Conflict, "REFERENCIA_DUPLICADA"),
            LigacaoDuplicadaException => (StatusCodes.Status409Conflict, "REFERENCIA_DUPLICADA"),
            VersaoStockDivergenteException => (StatusCodes.Status409Conflict, "VERSAO_STOCK_DIVERGENTE"),
            ConflitoException => (StatusCodes.Status409Conflict, "CONFLITO"),

            ErroAplicacaoException erro => erro.Tipo switch
            {
                TipoErroAplicacao.PedidoInvalido => (StatusCodes.Status400BadRequest, "PEDIDO_INVALIDO"),
                TipoErroAplicacao.Validacao => (StatusCodes.Status422UnprocessableEntity, "ENTIDADE_IMPROCESSAVEL"),
                TipoErroAplicacao.NaoEncontrado => (StatusCodes.Status404NotFound, "NAO_ENCONTRADO"),
                _ => (StatusCodes.Status500InternalServerError, "ERRO_INTERNO")
            },

            ErroArtigoException erro => erro.Tipo switch
            {
                TipoErroArtigo.PedidoInvalido => (StatusCodes.Status400BadRequest, erro.Codigo),
                TipoErroArtigo.NaoEncontrado => (StatusCodes.Status404NotFound, erro.Codigo),
                TipoErroArtigo.Conflito => (StatusCodes.Status409Conflict, erro.Codigo),

                TipoErroArtigo.Validacao when erro.Codigo == "PEDIDO_INVALIDO" => (StatusCodes.Status400BadRequest,
                    "PEDIDO_INVALIDO"),

                TipoErroArtigo.Validacao => (StatusCodes.Status422UnprocessableEntity, erro.Codigo),

                _ => (StatusCodes.Status500InternalServerError, "ERRO_INTERNO")
            },

            PedidoInvalidoException => (StatusCodes.Status422UnprocessableEntity, "ENTIDADE_IMPROCESSAVEL"),
            ConfiguracaoPendenteException => (StatusCodes.Status503ServiceUnavailable, "SERVICO_INDISPONIVEL"),
            // ArgumentNullException pode indicar um erro de programação.
            ArgumentNullException => (StatusCodes.Status500InternalServerError, "ERRO_INTERNO"),
            ArgumentException => (StatusCodes.Status400BadRequest, "PEDIDO_INVALIDO"),
            RecursoInativoException => (StatusCodes.Status409Conflict, "RECURSO_INATIVO"),
            LocalizacaoInvalidaException => (StatusCodes.Status422UnprocessableEntity, "ENTIDADE_IMPROCESSAVEL"),
            LigacaoInvalidaException => (StatusCodes.Status422UnprocessableEntity, "ENTIDADE_IMPROCESSAVEL"),
            _ => (StatusCodes.Status500InternalServerError, "ERRO_INTERNO")
        };
    }
}