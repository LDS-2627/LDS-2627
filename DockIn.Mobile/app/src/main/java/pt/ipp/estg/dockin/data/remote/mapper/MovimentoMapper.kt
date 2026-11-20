package pt.ipp.estg.dockin.data.remote.mapper

import pt.ipp.estg.dockin.data.remote.dto.MovimentoDto
import pt.ipp.estg.dockin.data.remote.dto.NovoLoteDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarEntradaDto
import pt.ipp.estg.dockin.model.LoteDaEntrada
import pt.ipp.estg.dockin.model.Movimento
import pt.ipp.estg.dockin.model.PedidoEntrada

fun PedidoEntrada.paraDto(): RegistarEntradaDto {
    return when (val loteEscolhido = lote) {
        is LoteDaEntrada.Existente -> RegistarEntradaDto(
            localizacaoId = localizacaoId,
            quantidade = quantidade,
            loteId = loteEscolhido.loteId,
        )
        is LoteDaEntrada.Novo -> RegistarEntradaDto(
            localizacaoId = localizacaoId,
            quantidade = quantidade,
            novoLote = NovoLoteDto(loteEscolhido.artigoId,
                loteEscolhido.referencia,
                loteEscolhido.validade),
        )
    }
}

fun MovimentoDto.paraMovimento(): Movimento? {
    if (operacaoStockId == null ||
        stockLocalizacaoId == null ||
        quantidadeResultante == null ||
        data == null) {
        return null
    }

    return Movimento(operacaoStockId,
        stockLocalizacaoId,
        tipo.orEmpty(),
        quantidadeResultante,
        data)
}
