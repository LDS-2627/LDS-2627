using DockIn.Api.Erros;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Configuracao;

public static class ConfiguracaoErros
{
    public static WebApplicationBuilder AddTratamentoErrosELogging(
        this WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();

        if (!builder.Environment.IsEnvironment("Testing"))
        {
            builder.Logging.AddJsonConsole(options =>
            {
                options.IncludeScopes = true;
                options.UseUtcTimestamp = true;
                options.TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";
            });
        }

        builder.Services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var erros = context.ModelState
                    .Where(item => item.Value is { Errors.Count: > 0 })
                    .ToDictionary(
                        item => item.Key,
                        item => item.Value!.Errors
                            .Select(_ =>
                                "Valor inválido ou campo obrigatório em falta.")
                            .ToArray());

                var problema = new Problema(
                    "PEDIDO_INVALIDO",
                    "O pedido contém dados inválidos.",
                    context.HttpContext.TraceIdentifier,
                    erros);

                return new BadRequestObjectResult(problema);
            };
        });

        return builder;
    }
}