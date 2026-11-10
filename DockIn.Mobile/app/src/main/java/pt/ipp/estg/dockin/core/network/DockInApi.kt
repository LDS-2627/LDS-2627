package pt.ipp.estg.dockin.core.network

import okhttp3.ResponseBody
import retrofit2.Response
import retrofit2.http.GET
import retrofit2.http.Header
import retrofit2.http.Headers
import retrofit2.http.Url

internal interface DockInApi {
    @Headers("Accept: application/json")
    @GET
    suspend fun get(
        @Url path: String,
        @Header("Authorization") authorization: String? = null,
    ): Response<ResponseBody>
}
