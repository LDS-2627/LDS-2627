using DockIn.Application.DTOs.Ligacao;

namespace DockIn.Api.Contratos.Ligacoes;

public static class LigacoesMapeamento
{
    public static FiltroLigacoesDTO ParaFiltro(this ListarLigacoesRequest pedido)
    {
        return new FiltroLigacoesDTO(pedido.NumeroPagina, pedido.TamanhoPagina, pedido.ArmazemId);
    }
}
