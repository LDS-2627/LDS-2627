package pt.ipp.estg.dockin.data.repository.auth

import pt.ipp.estg.dockin.data.remote.retrofit.AuthApi
import pt.ipp.estg.dockin.data.remote.retrofit.RetrofitHelper
import java.net.HttpURLConnection.HTTP_OK
import java.net.HttpURLConnection.HTTP_MULT_CHOICE
import java.net.HttpURLConnection.HTTP_UNAUTHORIZED

class ConnectionRepository(private val api: AuthApi = RetrofitHelper.api) {
    suspend fun check(): String {
        val response = api.obterSessao()
        return when (response.code()) {
            HTTP_UNAUTHORIZED -> "API acessível. É necessário iniciar sessão (HTTP 401)."
            in HTTP_OK until HTTP_MULT_CHOICE -> "API acessível (HTTP ${response.code()})."
            else -> "A API respondeu com HTTP ${response.code()}."
        }
    }
}
