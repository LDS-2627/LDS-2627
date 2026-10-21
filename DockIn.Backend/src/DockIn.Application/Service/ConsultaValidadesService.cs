using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Interfaces;
using DockIn.Domain.Models;

namespace DockIn.Application.Service;

public sealed class ConsultaValidadesService(
    IConsultaValidadesRepository repository,
    IAutorizacao autorizacao,
    TimeProvider relogio)
{
    public Task<PaginaValidadesDto> ConsultarAsync(
        FiltroValidadesDto filtro,
        CancellationToken cancellationToken = default)
    {

        autorizacao.ExigirConsultaExistencias();

        ArgumentNullException.ThrowIfNull(filtro);

        ValidarPaginacao(filtro);
        ValidarIdentificadores(filtro);

        var dataReferencia = DateOnly.FromDateTime(
            relogio.GetUtcNow().UtcDateTime);

        var politica = new PoliticaValidade(dataReferencia);

        var filtroNormalizado = filtro with
        {
            Pesquisa = filtro.Pesquisa?.Trim()
        };

        return repository.ConsultarAsync(
            politica,
            filtroNormalizado,
            cancellationToken);
    }

    private static void ValidarPaginacao(FiltroValidadesDto filtro)
    {
        if (filtro.NumeroPagina < 1 ||
            filtro.TamanhoPagina is < 1 or > 100)
        {
            throw new ArgumentException(
                "Página inválida: número >= 1 e tamanho entre 1 e 100.");
        }

        var registosIgnorados =
            (long)(filtro.NumeroPagina - 1) * filtro.TamanhoPagina;

        if (registosIgnorados > int.MaxValue)
        {
            throw new ArgumentException(
                "Página inválida: número >= 1 e tamanho entre 1 e 100.");
        }
    }

    private static void ValidarIdentificadores(FiltroValidadesDto filtro)
    {
        if (filtro.ArmazemId is <= 0 ||
            filtro.LocalizacaoId is <= 0 ||
            filtro.ArtigoId is <= 0 ||
            filtro.LoteId is <= 0)
        {
            throw new ArgumentException(
                "Os identificadores devem ser positivos.");
        }
    }
}