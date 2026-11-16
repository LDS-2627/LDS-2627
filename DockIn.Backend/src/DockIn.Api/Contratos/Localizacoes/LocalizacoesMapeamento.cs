using DockIn.Application.Dtos.Localizacao;

namespace DockIn.Api.Contratos.Localizacoes;

public static class LocalizacoesMapeamento
{
    public static CriarLocalizacaoDto ParaEntrada(this CriarLocalizacaoRequest pedido)
    {
        return new CriarLocalizacaoDto(pedido.ArmazemId, pedido.Codigo, pedido.Tipo);
    }

    public static AlterarLocalizacaoDto ParaEntrada(this AlterarLocalizacaoRequest pedido)
    {
        return new AlterarLocalizacaoDto(pedido.Codigo, pedido.Tipo);
    }
}
