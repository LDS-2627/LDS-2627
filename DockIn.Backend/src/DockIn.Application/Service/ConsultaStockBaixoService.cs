using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Service;

public sealed class ConsultaStockBaixoService(
    IConsultaStockBaixoRepository repository, IAutorizacao autorizacao, TimeProvider relogio)
{
    public Task<PaginaDto<StockBaixoResultado>> ConsultarAsync(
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
        return repository.ConsultarAsync(dataReferencia,
            filtro with { Pesquisa = filtro.Pesquisa?.Trim() }, cancellationToken);
    }
}
