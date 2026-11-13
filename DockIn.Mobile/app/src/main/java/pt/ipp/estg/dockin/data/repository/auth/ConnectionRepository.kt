package pt.ipp.estg.dockin.data.repository.auth

import pt.ipp.estg.dockin.data.remote.retrofit.AuthApi
import pt.ipp.estg.dockin.data.remote.retrofit.RetrofitHelper

class ConnectionRepository(private val api: AuthApi = RetrofitHelper.api) {
    suspend fun check(): String {
        val response = api.obterSessao()
        return when (response.code()) {
            401 -> "API acessível. É necessário iniciar sessão (HTTP 401)."
            in 200..299 -> "API acessível (HTTP ${response.code()})."
            else -> "A API respondeu com HTTP ${response.code()}."
        }
    }
}
