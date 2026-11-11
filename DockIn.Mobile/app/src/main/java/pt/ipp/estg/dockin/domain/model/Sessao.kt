package pt.ipp.estg.dockin.domain.model

// Sessão do utilizador autenticado. Só existe em memória: fechar a aplicação termina-a.
// Não é data class de propósito: o toString() automático mostraria o token nos logs.
class Sessao(
    val token: String,
    val expiraEm: String,
    val utilizador: Utilizador,
)
