package pt.ipp.estg.dockin.data.repository

import pt.ipp.estg.dockin.data.remote.retrofit.InventarioApi
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository

// F011 — pesquisa de inventário (Operador no Mobile, contrato I015).
class InventarioRepository(
    private val api: InventarioApi,
    private val sessoes: SessaoRepository,
) {
    suspend fun pesquisarExistencias(pesquisa: String, pagina: Int = 1) = pedidoComSessao(sessoes) {
        api.pesquisarExistencias(it, pesquisa, pagina)
    }
}
