using DockIn.Application.Dtos.Artigos;

namespace DockIn.Api.Contratos.Artigos;

public static class ArtigosMapeamento
{
    public static FiltroArtigosDto ParaFiltro(this ListarArtigosRequest pedido)
    {
        return new FiltroArtigosDto(pedido.NumeroPagina, pedido.TamanhoPagina, pedido.Pesquisa, pedido.Ativo);
    }

    public static CriarArtigoDto ParaEntrada(this CriarArtigoRequest pedido)
    {
        return new CriarArtigoDto(pedido.Nome, pedido.Descricao, pedido.Unidade, pedido.RequerValidade,
            pedido.NivelMinimoStock);
    }

    public static AtualizarArtigoDto ParaEntrada(this AtualizarArtigoRequest pedido)
    {
        return new AtualizarArtigoDto(pedido.Nome, pedido.Descricao, pedido.Unidade, pedido.RequerValidade,
            pedido.NivelMinimoStock);
    }

    public static AlterarEstadoArtigoDto ParaEntrada(this AlterarEstadoArtigoRequest pedido)
    {
        return new AlterarEstadoArtigoDto(pedido.Ativo);
    }
}
