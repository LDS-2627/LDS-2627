using System.Text.Json;
using DockIn.Api.Middleware;
using DockIn.Application.Exceptions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace DockIn.Api.IntegrationTests;

[Trait("Area", "API")]
public sealed class ExcecoesMiddlewareTests
{
    [Theory]
    [InlineData("CONFLITO")]
    [InlineData("LICITACAO_ENCERRADA")]
    [InlineData("PRAZO_TERMINADO")]
    [InlineData("REFERENCIA_DUPLICADA")]
    [InlineData("VERSAO_STOCK_DIVERGENTE")]
    [Trait("TestCase", "TC-IT-API-9801")]
    public async Task InvokeAsync_ComConflitoAplicacional_PreservaCodigoMensagemEEstado(string codigo)
    {
        // Arrange
        var contexto = new DefaultHttpContext { TraceIdentifier = "traducao-erros" };
        using var corpo = new MemoryStream();
        contexto.Response.Body = corpo;
        var middleware = new ExcecoesMiddleware(
            _ => throw new ConflitoException("Operação recusada.", codigo),
            NullLogger<ExcecoesMiddleware>.Instance);

        // Act
        await middleware.InvokeAsync(contexto);

        // Assert
        contexto.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        corpo.Position = 0;
        using var resposta = await JsonDocument.ParseAsync(corpo);
        resposta.RootElement.GetProperty("codigo").GetString().Should().Be(codigo);
        resposta.RootElement.GetProperty("mensagem").GetString().Should().Be("Operação recusada.");
        resposta.RootElement.GetProperty("traceId").GetString().Should().Be("traducao-erros");
    }
}
