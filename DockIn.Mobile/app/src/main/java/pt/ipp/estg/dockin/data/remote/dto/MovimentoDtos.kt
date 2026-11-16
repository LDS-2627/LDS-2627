package pt.ipp.estg.dockin.data.remote.dto

// DTOs (Data Transfer Objects): o formato exato do JSON trocado com POST /movimentos/entradas.
// Os nomes dos campos têm de ser iguais aos do backend (camelCase), porque o Gson faz a
// correspondência pelo nome. Ids e quantidades viajam como texto: o backend lê e escreve
// números como strings para não perder precisão (ids de 64 bits e decimais).

/**
 * Corpo do pedido — corresponde a RegistarEntradaStockDto no backend.
 *
 * Tem de levar exatamente um de [loteId] ou [novoLote]; o backend recusa com 400 se vierem
 * os dois ou nenhum. O campo que fica a null não é enviado (o Gson omite nulls), o que é
 * importante porque o backend rejeita campos que não espera.
 *
 * @property localizacaoId localização onde o stock entra.
 * @property quantidade quantidade a acrescentar, com ponto decimal (ex.: "12.500").
 * @property loteId lote que já existe, quando a entrada é de um lote existente.
 * @property novoLote dados do lote a criar, quando a entrada é de um lote novo.
 */
data class RegistarEntradaDto(
    val localizacaoId: String,
    val quantidade: String,
    val loteId: String? = null,
    val novoLote: NovoLoteDto? = null,
)

/**
 * Lote a criar com a entrada — corresponde a NovoLoteEntradaDto no backend.
 *
 * @property validade data no formato AAAA-MM-DD; obrigatória só quando o artigo exige
 *   validade (o backend verifica e responde 400 se faltar).
 */
data class NovoLoteDto(
    val artigoId: String,
    val referencia: String,
    val validade: String? = null,
)

/**
 * Resposta 201 — corresponde a MovimentoStockDto no backend. É o comprovativo da entrada.
 *
 * Os campos aceitam null porque o Gson cria o objeto sem passar pelo construtor do Kotlin:
 * se o servidor omitir um campo, ele fica a null em vez de dar erro. A conversão para o
 * modelo (MovimentoMapper) verifica isso.
 *
 * @property quantidadeResultante saldo da posição de stock depois da entrada.
 * @property data instante do registo em ISO 8601 UTC (termina em "Z").
 */
data class MovimentoDto(
    val operacaoStockId: String?,
    val stockLocalizacaoId: String?,
    val tipo: String?,
    val quantidadeResultante: String?,
    val data: String?,
)

data class RegistarSaidaDto(
    val localizacaoId: String,
    val loteId: String,
    val quantidade: String,
)

data class RegistarAjusteDto(
    val localizacaoId: String,
    val loteId: String,
    val quantidade: String,
    val justificacao: String,
    val versaoObservada: String,
)
