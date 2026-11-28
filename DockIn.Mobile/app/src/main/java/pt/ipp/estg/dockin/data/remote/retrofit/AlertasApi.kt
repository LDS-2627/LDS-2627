package pt.ipp.estg.dockin.data.remote.retrofit

import pt.ipp.estg.dockin.data.remote.dto.PaginaStockBaixoDto
import pt.ipp.estg.dockin.data.remote.dto.PaginaValidadesDto
import retrofit2.Response
import retrofit2.http.GET
import retrofit2.http.Header
import retrofit2.http.Query

// Alertas do Gestor de Stock (F009, F010).
interface AlertasApi {
    @GET("alertas/validade")
    suspend fun consultarValidades(
        @Header("Authorization") autorizacao: String,
        @Query("pesquisa") pesquisa: String,
        @Query("numeroPagina") pagina: Int,
        @Query("tamanhoPagina") tamanho: Int = 10,
    ): Response<PaginaValidadesDto>

    @GET("alertas/stock-baixo")
    suspend fun consultarStockBaixo(
        @Header("Authorization") autorizacao: String,
        @Query("pesquisa") pesquisa: String,
        @Query("numeroPagina") pagina: Int,
        @Query("tamanhoPagina") tamanho: Int = 10,
    ): Response<PaginaStockBaixoDto>
}
