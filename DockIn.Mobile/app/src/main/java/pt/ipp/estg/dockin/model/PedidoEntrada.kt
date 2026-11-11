package pt.ipp.estg.dockin.model

/**
 * Lote que recebe a entrada de stock.
 *
 * É uma `sealed interface` porque só há duas possibilidades e são exclusivas:
 * ou a entrada é num lote que já existe, ou cria um lote novo. Com este tipo o compilador
 * obriga a tratar os dois casos e torna impossível construir um pedido com os dois ao mesmo
 * tempo — exatamente a regra do backend ("indique loteId ou novoLote, exclusivamente").
 */
sealed interface LoteDaEntrada {
    /** Entrada num lote já registado, identificado pelo seu id. */
    data class Existente(val loteId: String) : LoteDaEntrada

    /**
     * Entrada que cria um lote novo do artigo indicado.
     *
     * @property validade AAAA-MM-DD, ou null quando o artigo não exige validade.
     */
    data class Novo(
        val artigoId: String,
        val referencia: String,
        val validade: String?,
    ) : LoteDaEntrada
}

/**
 * Entrada de stock pronta a enviar a POST /movimentos/entradas.
 *
 * Os valores já vêm limpos pelo ViewModel (sem espaços a mais e com ponto decimal).
 *
 * @property localizacaoId localização onde o stock entra.
 * @property quantidade quantidade a acrescentar, com ponto decimal.
 * @property lote lote existente ou lote novo que recebe a entrada.
 */
data class PedidoEntrada(
    val localizacaoId: String,
    val quantidade: String,
    val lote: LoteDaEntrada,
)
