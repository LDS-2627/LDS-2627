using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Service;

public sealed class ConsultaStockBaixoService(
    IConsultaStockBaixoRepository repository, IAutorizacao autorizacao, TimeProvider relogio)
{
    public Task<Pagina<StockBaixoResultado>> ConsultarAsync(
        FiltroStockBaixoDto filtro, CancellationToken cancellationToken = default)
    {
        autorizacao.ExigirConsultaExistencias();
        ArgumentNullException.ThrowIfNull(filtro);
        if (filtro.NumeroPagina < 1 || filtro.TamanhoPagina is < 1 or > 100)
        {
            throw new ArgumentException("Página inválida: número >= 1 e tamanho entre 1 e 100.");
        }

        if (filtro.ArtigoId is <= 0)
        {
            throw new ArgumentException("Os identificadores devem ser positivos.");
        }

        var dataReferencia = DateOnly.FromDateTime(relogio.GetUtcNow().UtcDateTime);

        // O repositório recebe um critério construído aqui, e não a entrada do caso de uso.
        var criterio = new CriterioStockBaixo
        {
            ArtigoId = filtro.ArtigoId,
            Pesquisa = filtro.Pesquisa?.Trim(),
            NumeroPagina = filtro.NumeroPagina,
            TamanhoPagina = filtro.TamanhoPagina
        };

        return repository.ConsultarAsync(dataReferencia, criterio, cancellationToken);
    }
}
