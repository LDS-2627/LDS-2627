package pt.ipp.estg.dockin.data.remote.dto

data class RegistarEntradaDto(
    val localizacaoId: String,
    val quantidade: String,
    val loteId: String? = null,
    val novoLote: NovoLoteDto? = null,
)


data class NovoLoteDto(
    val artigoId: String,
    val referencia: String,
    val validade: String? = null,
)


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
