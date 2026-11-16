using DockIn.Application.Dtos.Armazem;

namespace DockIn.Api.Contratos.Armazens;

public static class ArmazensMapeamento
{
    public static FiltroArmazensDto ParaFiltro(this ListarArmazensRequest pedido)
    {
        return new FiltroArmazensDto
        {
            NumeroPagina = pedido.NumeroPagina,
            TamanhoPagina = pedido.TamanhoPagina,
            Pesquisa = pedido.Pesquisa,
            Ativo = pedido.Ativo
        };
    }

    public static CriarArmazemDto ParaEntrada(this CriarArmazemRequest pedido)
    {
        return new CriarArmazemDto(pedido.Nome, pedido.Descricao);
    }

    public static AtualizarArmazemDto ParaEntrada(this AtualizarArmazemRequest pedido)
    {
        return new AtualizarArmazemDto(pedido.Nome, pedido.Descricao);
    }

    public static AlterarEstadoArmazemDto ParaEntrada(this AlterarEstadoArmazemRequest pedido)
    {
        return new AlterarEstadoArmazemDto(pedido.Ativo);
    }
}
