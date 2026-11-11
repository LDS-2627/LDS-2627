package pt.ipp.estg.dockin.domain.model

// Erro único que os ecrãs recebem, seja qual for a origem da falha.
// A mensagem (message) já vem pronta a mostrar ao utilizador.
class ErroApi(
    val status: Int,
    val codigo: String,
    mensagem: String,
    val traceId: String? = null,
    val erros: Map<String, List<String>>? = null,
) : Exception(mensagem)
