package pt.ipp.estg.dockin.data.repository

import pt.ipp.estg.dockin.data.remote.dto.PaginaStockBaixoDto
import pt.ipp.estg.dockin.data.remote.dto.PaginaValidadesDto
import pt.ipp.estg.dockin.data.remote.retrofit.AlertasApi
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import retrofit2.Response

// F009 e F010 — alertas calculados pela API; a aplicação só os apresenta.
class AlertasRepository(
    private val api: AlertasApi,
    private val sessoes: SessaoRepository,
) {
    suspend fun consultarValidades(pesquisa: String, pagina: Int): PaginaValidadesDto =
        consultar { api.consultarValidades(it, pesquisa, pagina) }

    suspend fun consultarStockBaixo(pesquisa: String, pagina: Int): PaginaStockBaixoDto =
        consultar { api.consultarStockBaixo(it, pesquisa, pagina) }

    private suspend fun <T> consultar(pedido: suspend (String) -> Response<T>): T {
        // Uma sessão já expirada não chega a fazer o pedido: volta ao login.
        sessoes.verificarExpiracao()
        return pedidoComSessao(sessoes, pedido)
    }
}
