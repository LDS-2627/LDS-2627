using DockIn.Application.DTOs;

namespace DockIn.Api.Contratos.Movimentos;

public static class MovimentosMapeamento
{
    public static RegistarEntradaStockDto ParaEntrada(this RegistarEntradaStockRequest pedido)
    {
        var novoLote = pedido.NovoLote is null
            ? null
            : new NovoLoteEntradaDto(pedido.NovoLote.ArtigoId, pedido.NovoLote.Referencia, pedido.NovoLote.Validade);

        return new RegistarEntradaStockDto(pedido.LocalizacaoId, pedido.Quantidade, pedido.LoteId, novoLote);
    }

    public static RegistarSaidaDto ParaEntrada(this RegistarSaidaRequest pedido)
    {
        return new RegistarSaidaDto(pedido.Quantidade, pedido.LoteId, pedido.LocalizacaoId);
    }

    public static RegistarAjusteDto ParaEntrada(this RegistarAjusteRequest pedido)
    {
        return new RegistarAjusteDto(pedido.LocalizacaoId, pedido.LoteId, pedido.Quantidade, pedido.Justificacao,
            pedido.VersaoObservada);
    }

    public static AlocarStockDto ParaEntrada(this AlocarStockRequest pedido)
    {
        return new AlocarStockDto(pedido.LoteId, pedido.LocalizacaoOrigemId, pedido.LocalizacaoDestinoId,
            pedido.Quantidade);
    }
}
