package pt.ipp.estg.dockin.data.repository

import pt.ipp.estg.dockin.data.remote.retrofit.GestorStockApi
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository

// F005 — existências de uma localização (GestorStock no Mobile, contrato I015).
class GestorStockRepository(
    private val api: GestorStockApi,
    private val sessoes: SessaoRepository,
) {
    suspend fun consultarExistencias(id: String) = pedidoComSessao(sessoes) {
        api.consultarExistencias(it, id)
    }
}
