package pt.ipp.estg.dockin.data.remote.dto

data class ArtigoDto(
    val id: String,
    val nome: String,
    val descricao: String?,
    val unidade: String,
    val requerValidade: Boolean,
    val nivelMinimoStock: String,
    val ativo: Boolean
)

data class PaginaArtigoDto(
    val numeroPagina: Int,
    val tamanhoPagina: Int,
    val total: Long,
    val itens: List<ArtigoDto>
)
