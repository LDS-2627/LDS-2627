package pt.ipp.estg.dockin.data.remote.dto

// Corpo de erro devolvido pela API (contrato da API, secção 11).
// Os campos aceitam null porque o Gson não garante que venham preenchidos.
data class Problema(
    val codigo: String?,
    val mensagem: String?,
    val traceId: String?,
    val erros: Map<String, List<String>>?,
)
