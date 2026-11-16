using DockIn.Application.DTOs.Artigos;

namespace DockIn.Api.Contratos.Artigos;

public static class ArtigosMapeamento
{
    public static FiltroArtigosDTO ParaFiltro(this ListarArtigosRequest pedido)
    {
        return new FiltroArtigosDTO(pedido.NumeroPagina, pedido.TamanhoPagina, pedido.Pesquisa, pedido.Ativo);
    }

    public static CriarArtigoDTO ParaEntrada(this CriarArtigoRequest pedido)
    {
        return new CriarArtigoDTO(pedido.Nome, pedido.Descricao, pedido.Unidade, pedido.RequerValidade,
            pedido.NivelMinimoStock);
    }

    public static AtualizarArtigoDTO ParaEntrada(this AtualizarArtigoRequest pedido)
    {
        return new AtualizarArtigoDTO(pedido.Nome, pedido.Descricao, pedido.Unidade, pedido.RequerValidade,
            pedido.NivelMinimoStock);
    }

    public static AlterarEstadoArtigoDTO ParaEntrada(this AlterarEstadoArtigoRequest pedido)
    {
        return new AlterarEstadoArtigoDTO(pedido.Ativo);
    }
}
