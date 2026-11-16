using DockIn.Application.Dtos.Alertas;
using DockIn.Application.DTOs;

namespace DockIn.Api.Contratos.Consultas;

public static class ConsultasMapeamento
{
    public static PesquisaExistenciasDto ParaEntrada(this PesquisaExistenciasRequest pedido)
    {
        return new PesquisaExistenciasDto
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

    public static FiltroStockBaixoDto ParaEntrada(this StockBaixoRequest pedido)
    {
        return new FiltroStockBaixoDto
        {
            ArtigoId = pedido.ArtigoId,
            Pesquisa = pedido.Pesquisa,
            NumeroPagina = pedido.NumeroPagina,
            TamanhoPagina = pedido.TamanhoPagina
        };
    }

    public static FiltroValidadesDto ParaEntrada(this ValidadesRequest pedido)
    {
        return new FiltroValidadesDto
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
