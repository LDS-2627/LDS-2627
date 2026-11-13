package pt.ipp.estg.dockin.data.remote.dto.acesso

// Corpo de POST /auth/sessoes (contrato da API, secção 2).
// O Mobile indica sempre a plataforma "Mobile"; a API recusa com 403 os perfis sem acesso.
// Não é data class de propósito: o toString() automático mostraria a palavra-passe nos logs.
class PedidoSessao(
    val email: String,
    val palavraPasse: String,
) {
    val plataforma: String = "Mobile"
}
