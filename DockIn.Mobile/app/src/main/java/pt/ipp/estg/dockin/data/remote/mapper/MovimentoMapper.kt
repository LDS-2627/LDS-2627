package pt.ipp.estg.dockin.data.remote.mapper

import pt.ipp.estg.dockin.data.remote.dto.MovimentoDto
import pt.ipp.estg.dockin.data.remote.dto.NovoLoteDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarEntradaDto
import pt.ipp.estg.dockin.model.LoteDaEntrada
import pt.ipp.estg.dockin.model.Movimento
import pt.ipp.estg.dockin.model.PedidoEntrada

// Conversões entre o modelo do Mobile (pacote model) e o JSON da API (DTOs).
// Ficam separadas para o resto da aplicação não depender do formato do JSON:
// se o contrato mudar, só este ficheiro e os DTOs precisam de ser alterados.

/**
 * Converte o pedido do ecrã no corpo JSON de POST /movimentos/entradas.
 *
 * O `when` sobre [LoteDaEntrada] garante que só um dos campos é preenchido:
 * lote existente → só loteId; lote novo → só novoLote. Assim nunca se envia
 * a combinação inválida que o backend recusaria.
 */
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
            novoLote = NovoLoteDto(loteEscolhido.artigoId, loteEscolhido.referencia, loteEscolhido.validade),
        )
    }
}

/**
 * Converte a resposta da API no comprovativo mostrado no ecrã.
 *
 * Devolve null quando falta um campo de que o comprovativo precisa; quem chama
 * (OperacoesRepository) trata isso como "resposta inválida" em vez de mostrar dados incompletos.
 * O tipo é opcional para o ecrã: se faltar, mostra-se vazio.
 */
fun MovimentoDto.paraMovimento(): Movimento? {
    if (operacaoStockId == null || stockLocalizacaoId == null) {
        return null
    }
    return if (quantidadeResultante == null || data == null) {
        null
    } else {
        Movimento(operacaoStockId, stockLocalizacaoId, tipo.orEmpty(), quantidadeResultante, data)
    }
}
