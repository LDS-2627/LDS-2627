package pt.ipp.estg.dockin.core.network

import android.content.Context
import android.net.ConnectivityManager
import android.net.NetworkCapabilities
import org.json.JSONObject
import pt.ipp.estg.dockin.R
import retrofit2.Retrofit
import retrofit2.converter.gson.GsonConverterFactory
import java.io.IOException

sealed interface ApiResult {
    data class Success(val body: String) : ApiResult
    data class Failure(val message: String, val code: String? = null) : ApiResult
}

class ApiClient(private val context: Context) {
    private val api by lazy {
        val baseUrl = context.getString(R.string.api_base_url).trimEnd('/') + "/"
        Retrofit.Builder()
            .baseUrl(baseUrl)
            .addConverterFactory(GsonConverterFactory.create())
            .build()
            .create(DockInApi::class.java)
    }

    suspend fun get(path: String, token: String? = null): ApiResult {
        if (!hasConnection()) return ApiResult.Failure("Sem ligação à Internet.")

        return try {
            val authorization = token?.takeIf { it.isNotBlank() }?.let { "Bearer $it" }
            val response = api.get(path.trimStart('/'), authorization)

            if (response.isSuccessful) {
                ApiResult.Success(response.body()?.string().orEmpty())
            } else {
                val body = response.errorBody()?.string().orEmpty()
                val problem = runCatching { JSONObject(body) }.getOrNull()
                val message = problem?.optString("mensagem")?.takeIf { it.isNotBlank() }
                    ?: "A API devolveu o erro HTTP ${response.code()}."
                val code = problem?.optString("codigo")?.takeIf { it.isNotBlank() }
                ApiResult.Failure(message, code)
            }
        } catch (_: IllegalArgumentException) {
            ApiResult.Failure("URL da API inválida.")
        } catch (_: IOException) {
            ApiResult.Failure("Não foi possível contactar a API. Verifique a ligação e o endereço.")
        }
    }

    private fun hasConnection(): Boolean {
        val manager = context.getSystemService(ConnectivityManager::class.java)
        val network = manager.activeNetwork ?: return false
        val capabilities = manager.getNetworkCapabilities(network) ?: return false
        return capabilities.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET)
    }
}
