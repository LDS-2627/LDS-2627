package pt.ipp.estg.dockin.data.remote.retrofit

import pt.ipp.estg.dockin.data.remote.dto.LocalizacaoExistenciasDto
import retrofit2.Response
import retrofit2.http.GET
import retrofit2.http.Header
import retrofit2.http.Path

interface GestorStockApi {
    @GET("localizacoes/{id}/stock")
    suspend fun consultarExistencias(
        @Header("Authorization") autorizacao: String,
        @Path("id") localizacaoId: String,
    ): Response<LocalizacaoExistenciasDto>

}
