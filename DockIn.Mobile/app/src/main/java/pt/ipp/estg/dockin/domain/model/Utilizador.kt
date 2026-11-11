package pt.ipp.estg.dockin.domain.model

// Utilizador autenticado, tal como a API o devolve.
// O id viaja como texto para não perder precisão (contrato da API, secção 1.1).
data class Utilizador(
    val id: String,
    val nome: String,
    val email: String,
    val perfil: Perfil,
    val ativo: Boolean,
)
