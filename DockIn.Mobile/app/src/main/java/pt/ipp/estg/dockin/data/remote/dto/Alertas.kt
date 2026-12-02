package pt.ipp.estg.dockin.data.remote.dto

// O que as duas páginas de alertas têm em comum.
interface PaginaAlertas {
    val itens: List<*>
    val numeroPagina: Int
    val tamanhoPagina: Int
    val total: Long
}

// F009: um lote numa localização. IDs e quantidades mantêm a representação exata do contrato HTTP.
data class AlertaValidadeDto(
    val loteId: String,
    val artigoId: String,
    val nomeArtigo: String,
    val referenciaLote: String,
    val validade: String,
    val armazemId: String,
    val localizacaoId: String,
    val codigoLocalizacao: String,
    val unidade: String,
    val quantidade: String,
    val expirado: Boolean,
)

// A política (data de referência e antecedência) é decidida pelo servidor.
data class PaginaValidadesDto(
    override val itens: List<AlertaValidadeDto>,
    override val numeroPagina: Int,
    override val tamanhoPagina: Int,
    override val total: Long,
    val dataReferencia: String,
    val antecedenciaDias: Int,
) : PaginaAlertas

// F010: um artigo com o total disponível abaixo do mínimo.
data class AlertaStockBaixoDto(
    val artigoId: String,
    val nomeArtigo: String,
    val unidade: String,
    val totalDisponivel: String,
    val nivelMinimoStock: String,
)

data class PaginaStockBaixoDto(
    override val itens: List<AlertaStockBaixoDto>,
    override val numeroPagina: Int,
    override val tamanhoPagina: Int,
    override val total: Long,
) : PaginaAlertas
