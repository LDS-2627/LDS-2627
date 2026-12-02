using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Existencias;

namespace DockIn.Api.Contratos.Movimentos;

public static class MovimentosMapeamento
{
    public static RegistarEntradaStockDTO ParaEntrada(this RegistarEntradaStockRequest pedido)
    {
        var novoLote = pedido.NovoLote is null
            ? null
            : new NovoLoteEntradaDTO(pedido.NovoLote.ArtigoId, pedido.NovoLote.Referencia, pedido.NovoLote.Validade);

        return new RegistarEntradaStockDTO(pedido.LocalizacaoId, pedido.Quantidade, pedido.LoteId, novoLote);
    }

    public static RegistarSaidaDTO ParaEntrada(this RegistarSaidaRequest pedido)
    {
        return new RegistarSaidaDTO(pedido.Quantidade, pedido.LoteId, pedido.LocalizacaoId);
    }

    public static RegistarAjusteDTO ParaEntrada(this RegistarAjusteRequest pedido)
    {
        return new RegistarAjusteDTO(pedido.LocalizacaoId, pedido.LoteId, pedido.Quantidade, pedido.Justificacao,
            pedido.VersaoObservada);
    }

    public static AlocarStockDTO ParaEntrada(this AlocarStockRequest pedido)
    {
        return new AlocarStockDTO(pedido.LoteId, pedido.LocalizacaoOrigemId, pedido.LocalizacaoDestinoId,
            pedido.Quantidade);
    }
}
