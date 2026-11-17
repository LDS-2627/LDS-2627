using DockIn.Application.DTOs.Localizacao;

namespace DockIn.Api.Contratos.Localizacoes;

public static class LocalizacoesMapeamento
{
    public static FiltroLocalizacoesDTO ParaFiltro(this ListarLocalizacoesRequest pedido)
    {
        return new FiltroLocalizacoesDTO(pedido.NumeroPagina, pedido.TamanhoPagina, pedido.ArmazemId, pedido.Ativa);
    }

    public static CriarLocalizacaoDTO ParaEntrada(this CriarLocalizacaoRequest pedido)
    {
        return new CriarLocalizacaoDTO(pedido.ArmazemId, pedido.Codigo, pedido.Tipo);
    }

    public static AlterarLocalizacaoDTO ParaEntrada(this AlterarLocalizacaoRequest pedido)
    {
        return new AlterarLocalizacaoDTO(pedido.Codigo, pedido.Tipo);
    }
}
