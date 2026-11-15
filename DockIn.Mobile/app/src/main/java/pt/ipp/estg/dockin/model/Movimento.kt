package pt.ipp.estg.dockin.model

/**
 * Comprovativo de um movimento de stock registado — o que o Operador vê depois da entrada.
 *
 * Vem da resposta de POST /movimentos/entradas; não é preciso outro pedido à API.
 *
 * @property id número do movimento (operação de stock) atribuído pelo servidor.
 * @property stockLocalizacaoId posição de stock afetada (o par lote + localização).
 * @property tipo tipo do movimento tal como a API o envia (ex.: "Entrada").
 * @property quantidadeResultante saldo da posição de stock depois do movimento,
 *   que é o valor que os critérios de aceitação da I059 pedem para mostrar.
 * @property data instante do registo em ISO 8601 UTC.
 */
data class Movimento(
    val id: String,
    val stockLocalizacaoId: String,
    val tipo: String,
    val quantidadeResultante: String,
    val data: String,
)
