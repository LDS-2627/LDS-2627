using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Alertas;
using DockIn.Application.DTOs.Existencias;

namespace DockIn.Api.Contratos.Consultas;

public static class ConsultasMapeamento
{
    public static PesquisaExistenciasDTO ParaEntrada(this PesquisaExistenciasRequest pedido)
    {
        return new PesquisaExistenciasDTO
        {
            ArmazemId = pedido.ArmazemId,
            LocalizacaoId = pedido.LocalizacaoId,
            ArtigoId = pedido.ArtigoId,
            LoteId = pedido.LoteId,
            Pesquisa = pedido.Pesquisa,
            NumeroPagina = pedido.NumeroPagina,
            TamanhoPagina = pedido.TamanhoPagina
        };
    }

    public static FiltroStockBaixoDTO ParaEntrada(this StockBaixoRequest pedido)
    {
        return new FiltroStockBaixoDTO
        {
            ArtigoId = pedido.ArtigoId,
            Pesquisa = pedido.Pesquisa,
            NumeroPagina = pedido.NumeroPagina,
            TamanhoPagina = pedido.TamanhoPagina
        };
    }

    public static FiltroValidadesDTO ParaEntrada(this ValidadesRequest pedido)
    {
        return new FiltroValidadesDTO
        {
            ArmazemId = pedido.ArmazemId,
            LocalizacaoId = pedido.LocalizacaoId,
            ArtigoId = pedido.ArtigoId,
            LoteId = pedido.LoteId,
            Pesquisa = pedido.Pesquisa,
            NumeroPagina = pedido.NumeroPagina,
            TamanhoPagina = pedido.TamanhoPagina
        };
    }
}
