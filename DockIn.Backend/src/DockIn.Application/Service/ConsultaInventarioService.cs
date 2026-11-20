using System.Globalization;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Artigos;
using DockIn.Application.DTOs.Existencias;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Mappers;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Service;

public sealed class ConsultaInventarioService(
    IConsultaInventario inventario,
    IArtigoRepository artigos,
    IAutorizacao autorizacao) : IPesquisaInventario
{
    public async Task<DockIn.Application.DTOs.Pagina<ArtigoDTO>> PesquisarArtigosAsync(FiltroArtigosDTO filtro)
    {
        autorizacao.ExigirPesquisaInventario();
        ArgumentNullException.ThrowIfNull(filtro);
        ValidarPagina(filtro.NumeroPagina, filtro.TamanhoPagina);

        var (itens, total) = await artigos.ListarAsync(filtro.NumeroPagina, filtro.TamanhoPagina,
            filtro.Pesquisa, filtro.Ativo);
        return new(itens.Select(a => a.ParaDTO()).ToArray(), filtro.NumeroPagina, filtro.TamanhoPagina,
            total);
    }

    public Task<PaginaPesquisa<PesquisaExistenciaResultado>> ConsultarExistenciasAsync(PesquisaExistenciasDTO pedido)
    {
        autorizacao.ExigirPesquisaInventario();
        ArgumentNullException.ThrowIfNull(pedido);
        ValidarPagina(pedido.NumeroPagina, pedido.TamanhoPagina);
        if (pedido.ArmazemId <= 0 || pedido.LocalizacaoId <= 0 || pedido.ArtigoId <= 0 || pedido.LoteId <= 0)
            throw new ConsultaExistenciasInvalidaException("Os identificadores dos filtros devem ser positivos.");

        // O repositório recebe um critério construído aqui, como na F009 (PoliticaValidade + FiltroInventario).
        var filtro = new FiltroInventario
        {
            ArmazemId = pedido.ArmazemId,
            LocalizacaoId = pedido.LocalizacaoId,
            ArtigoId = pedido.ArtigoId,
            LoteId = pedido.LoteId,
            Pesquisa = pedido.Pesquisa,
            NumeroPagina = pedido.NumeroPagina,
            TamanhoPagina = pedido.TamanhoPagina
        };

        return inventario.ConsultarAsync(filtro);
    }

    private static void ValidarPagina(int numero, int tamanho)
    {
        if (numero < 1 || tamanho is < 1 or > 100 || (long)(numero - 1) * tamanho > int.MaxValue)
            throw new ConsultaExistenciasInvalidaException("Os parâmetros de paginação são inválidos.");
    }
}
