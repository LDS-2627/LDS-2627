package pt.ipp.estg.dockin.data.remote.retrofit

import pt.ipp.estg.dockin.data.remote.dto.PaginaArtigoDto
import pt.ipp.estg.dockin.data.remote.dto.PaginaExistenciasDto
import retrofit2.Response
import retrofit2.http.GET
import retrofit2.http.Header
import retrofit2.http.Query

// Inventário geral (I015 §6.2): no Mobile só o Operador tem acesso.
interface InventarioApi {
    @GET("inventario/stock")
    suspend fun pesquisarExistencias(
        @Header("Authorization") autorizacao: String,
        @Query("pesquisa") pesquisa: String,
        @Query("numeroPagina") pagina: Int = 1,
        @Query("tamanhoPagina") tamanho: Int = 10,
    ): Response<PaginaExistenciasDto>

    @GET("inventario/artigos")
    suspend fun consultarArtigos(
        @Header("Authorization") autorizacao: String,
        @Query("numeroPagina") pagina: Int = 1,
        @Query("tamanhoPagina") tamanho: Int = 10,
        @Query("pesquisa") pesquisa: String?,
        @Query("ativo") ativo: Boolean? = null,
    ): Response<PaginaArtigoDto>
}
