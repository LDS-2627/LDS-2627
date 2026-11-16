package pt.ipp.estg.dockin.data.repository

import pt.ipp.estg.dockin.data.remote.retrofit.GestorStockApi
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository

class GestorStockRepository(
    private val api: GestorStockApi,
    private val sessoes: SessaoRepository,
) {
    suspend fun consultarExistencias(id: String) = run {
        // Uma sessão já expirada não chega a fazer o pedido: volta ao login.
        sessoes.verificarExpiracao()
        pedidoComSessao(sessoes) { api.consultarExistencias(it, id) }
    }
}
