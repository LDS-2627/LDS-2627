using DockIn.Application.DTOs.Armazem;

namespace DockIn.Api.Contratos.Armazens;

public static class ArmazensMapeamento
{
    public static FiltroArmazensDTO ParaFiltro(this ListarArmazensRequest pedido)
    {
        return new FiltroArmazensDTO
        {
            NumeroPagina = pedido.NumeroPagina,
            TamanhoPagina = pedido.TamanhoPagina,
            Pesquisa = pedido.Pesquisa,
            Ativo = pedido.Ativo
        };
    }

    public static CriarArmazemDTO ParaEntrada(this CriarArmazemRequest pedido)
    {
        return new CriarArmazemDTO(pedido.Nome, pedido.Descricao);
    }

    public static AtualizarArmazemDTO ParaEntrada(this AtualizarArmazemRequest pedido)
    {
        return new AtualizarArmazemDTO(pedido.Nome, pedido.Descricao);
    }

    public static AlterarEstadoArmazemDTO ParaEntrada(this AlterarEstadoArmazemRequest pedido)
    {
        return new AlterarEstadoArmazemDTO(pedido.Ativo);
    }
}
