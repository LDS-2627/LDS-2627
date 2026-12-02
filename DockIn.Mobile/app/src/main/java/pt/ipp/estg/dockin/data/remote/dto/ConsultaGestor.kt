package pt.ipp.estg.dockin.data.remote.dto

data class PesquisaExistenciaDto(
    val stockLocalizacaoId: String,
    val armazemId: String,
    val localizacaoId: String,
    val codigoLocalizacao: String,
    val localizacaoAtiva: Boolean,
    val artigoId: String,
    val nomeArtigo: String,
    val loteId: String,
    val referenciaLote: String,
    val validade: String?,
    val unidade: String,
    val quantidade: String,
    val versao: String,
)

data class PaginaExistenciasDto(
    val itens: List<PesquisaExistenciaDto>,
    val numeroPagina: Int,
    val tamanhoPagina: Int,
    val total: Long,
)

// IDs e quantidades mantêm a representação exata do contrato HTTP.
data class ExistenciaDto(
    val stockLocalizacaoId: String,
    val artigoId: String,
    val nomeArtigo: String,
    val artigoAtivo: Boolean,
    val loteId: String,
    val referenciaLote: String,
    val validade: String?,
    val quantidade: String,
    val expirado: Boolean,
    val unidade: String,
    val versao: String,
)

data class LocalizacaoExistenciasDto(
    val localizacaoId: String,
    val armazemId: String,
    val codigo: String,
    val tipo: String,
    val ativa: Boolean,
    val temStock: Boolean,
    val temRegistos: Boolean,
    val existencias: List<ExistenciaDto>,
)

