package pt.ipp.estg.dockin.data.remote.mapper

import com.google.gson.Gson
import com.google.gson.JsonParseException
import pt.ipp.estg.dockin.data.remote.dto.Problema
import pt.ipp.estg.dockin.model.ErroApi
import retrofit2.Response
import java.io.IOException
import java.net.HttpURLConnection.HTTP_INTERNAL_ERROR

const val CODIGO_SEM_LIGACAO = "SEM_LIGACAO"
const val CODIGO_DESCONHECIDO = "ERRO_DESCONHECIDO"

private const val MENSAGEM_GENERICA = "Ocorreu um erro inesperado. Tente novamente mais tarde."
private const val MENSAGEM_SEM_LIGACAO = "Não foi possível contactar o servidor."

private val gson = Gson()

// Converte uma resposta HTTP sem sucesso (4xx ou 5xx) num ErroApi.
fun paraErroApi(resposta: Response<*>): ErroApi {
    val status = resposta.code()
    val problema = lerProblema(resposta.errorBody()?.string())

    // Nos 5xx não se mostra o detalhe ao utilizador; o traceId fica para diagnóstico.
    if (status >= HTTP_INTERNAL_ERROR || problema?.codigo == null || problema.mensagem == null) {
        return ErroApi(status, problema?.codigo ?: CODIGO_DESCONHECIDO, MENSAGEM_GENERICA, problema?.traceId)
    }

    return ErroApi(status, problema.codigo, problema.mensagem, problema.traceId, problema.erros)
}

// Converte uma exceção (por exemplo, falta de rede) num ErroApi.
fun paraErroApi(erro: Throwable): ErroApi {
    return when (erro) {
        is ErroApi -> erro
        is IOException -> ErroApi(0, CODIGO_SEM_LIGACAO, MENSAGEM_SEM_LIGACAO)
        else -> ErroApi(0, CODIGO_DESCONHECIDO, MENSAGEM_GENERICA)
    }
}

// Devolve null quando o corpo está vazio ou não segue o formato Problema (por exemplo, HTML).
private fun lerProblema(corpo: String?): Problema? {
    if (corpo.isNullOrBlank()) {
        return null
    }

    return try {
        gson.fromJson(corpo, Problema::class.java)
    } catch (erro: JsonParseException) {
        null
    }
}
