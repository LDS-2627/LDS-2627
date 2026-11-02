using System.Globalization;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Artigos;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Mappers;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Service;

public sealed class ConsultaInventarioService(
    IConsultaInventarioRepository inventario,
    IArtigoRepository artigos,
    IAutorizacao autorizacao) : IPesquisaInventario
{
    public async Task<DockIn.Application.Dtos.Pagina<ArtigoDto>> PesquisarArtigosAsync(FiltroArtigosDto filtro)
    {
        autorizacao.ExigirPesquisaInventario();
        ArgumentNullException.ThrowIfNull(filtro);
        ValidarPagina(filtro.NumeroPagina, filtro.TamanhoPagina);

        var (itens, total) = await artigos.ListarAsync(filtro.NumeroPagina, filtro.TamanhoPagina,
            filtro.Pesquisa, filtro.Ativo);
        return new(itens.Select(a => a.ParaDto()).ToArray(), filtro.NumeroPagina, filtro.TamanhoPagina,
            total.ToString(CultureInfo.InvariantCulture));
    }

    public Task<PaginaPesquisa<PesquisaExistenciaResultado>> ConsultarExistenciasAsync(FiltroInventario filtro)
    {
        autorizacao.ExigirPesquisaInventario();
        ArgumentNullException.ThrowIfNull(filtro);
        ValidarPagina(filtro.NumeroPagina, filtro.TamanhoPagina);
        if (filtro.ArmazemId <= 0 || filtro.LocalizacaoId <= 0 || filtro.ArtigoId <= 0 || filtro.LoteId <= 0)
            throw new ConsultaExistenciasInvalidaException("Os identificadores dos filtros devem ser positivos.");

        return inventario.ConsultarAsync(filtro);
    }

    private static void ValidarPagina(int numero, int tamanho)
    {
        if (numero < 1 || tamanho is < 1 or > 100 || (long)(numero - 1) * tamanho > int.MaxValue)
            throw new ConsultaExistenciasInvalidaException("Os parâmetros de paginação são inválidos.");
    }
}
