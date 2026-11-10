package pt.ipp.estg.dockin.core.network

import android.content.Context
import android.net.ConnectivityManager
import android.net.NetworkCapabilities
import org.json.JSONObject
import pt.ipp.estg.dockin.R
import java.io.IOException
import java.net.HttpURLConnection
import java.net.URL

sealed interface ApiResult {
    data class Success(val body: String) : ApiResult
    data class Failure(val message: String, val code: String? = null) : ApiResult
}

/** Cliente comum: as funcionalidades futuras podem fornecer o token da sessão I058. */
class ApiClient(private val context: Context) {
    fun get(path: String, token: String? = null): ApiResult {
        if (!hasConnection()) return ApiResult.Failure("Sem ligação à Internet.")
        val base = context.getString(R.string.api_base_url).trimEnd('/') + "/"
        val connection = try {
            (URL(URL(base), path.trimStart('/')).openConnection() as HttpURLConnection).apply {
                requestMethod = "GET"
                connectTimeout = 10_000
                readTimeout = 10_000
                setRequestProperty("Accept", "application/json")
                if (!token.isNullOrBlank()) setRequestProperty("Authorization", "Bearer $token")
            }
        } catch (_: Exception) {
            return ApiResult.Failure("URL da API inválida.")
        }
        return try {
            val status = connection.responseCode
            val stream = if (status in 200..299) connection.inputStream else connection.errorStream
            val body = stream?.bufferedReader()?.use { it.readText() }.orEmpty()
            if (status in 200..299) ApiResult.Success(body)
            else {
                val problem = runCatching { JSONObject(body) }.getOrNull()
                val message = problem?.optString("mensagem")?.takeIf { it.isNotBlank() }
                    ?: "A API devolveu o erro HTTP $status."
                ApiResult.Failure(message, problem?.optString("codigo")?.takeIf { it.isNotBlank() })
            }
        } catch (_: IOException) {
            ApiResult.Failure("Não foi possível contactar a API. Verifique a ligação e o endereço.")
        } finally {
            connection.disconnect()
        }
    }

    private fun hasConnection(): Boolean {
        val manager = context.getSystemService(ConnectivityManager::class.java)
        val network = manager.activeNetwork ?: return false
        val capabilities = manager.getNetworkCapabilities(network) ?: return false
        return capabilities.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET)
    }
}
