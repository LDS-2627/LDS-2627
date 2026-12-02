package pt.ipp.estg.dockin.data.repository

import pt.ipp.estg.dockin.data.remote.dto.PaginaArtigoDto
import pt.ipp.estg.dockin.data.remote.dto.PaginaExistenciasDto
import pt.ipp.estg.dockin.data.remote.retrofit.InventarioApi
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository

// F011 — pesquisa de inventário (Operador no Mobile, contrato I015).
class InventarioRepository(
    private val api: InventarioApi,
    private val sessoes: SessaoRepository,
) {
    suspend fun pesquisarExistencias(pesquisa: String, pagina: Int = 1): PaginaExistenciasDto {
        return pedidoComSessao(
            sessoes,
            { autorizacao ->
                api.pesquisarExistencias(autorizacao, pesquisa, pagina)
            })
    }

    suspend fun consultarArtigos(pesquisa: String, pagina: Int = 1): PaginaArtigoDto {
        return pedidoComSessao(
            sessoes,
            { autorizacao ->
                api.consultarArtigos(autorizacao, pagina, pesquisa = pesquisa)
            })
    }
}

