package pt.ipp.estg.dockin.data.remote.dto

import pt.ipp.estg.dockin.domain.model.Utilizador

// Resposta 200 de POST /auth/sessoes.
// Não é data class de propósito: o toString() automático mostraria o token nos logs.
class RespostaSessao(
    val accessToken: String,
    val tokenType: String,
    val expiraEm: String,
    val utilizador: Utilizador,
)
