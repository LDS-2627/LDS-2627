package pt.ipp.estg.dockin.model

data class Movimento(
    val id: String,
    val stockLocalizacaoId: String,
    val tipo: String,
    val quantidadeResultante: String,
    val data: String,
)
