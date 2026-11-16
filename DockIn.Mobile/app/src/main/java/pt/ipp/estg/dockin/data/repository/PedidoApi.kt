package pt.ipp.estg.dockin.data.repository

import com.google.gson.JsonParseException
import pt.ipp.estg.dockin.data.remote.mapper.paraErroApi
import pt.ipp.estg.dockin.model.ErroApi
import retrofit2.Response
import java.io.IOException

// Só as falhas de transporte e de leitura do JSON são convertidas aqui.
// O cancelamento da corrotina e os erros de programação continuam a propagar-se.
internal suspend fun <T> executarPedidoApi(pedido: suspend () -> Response<T>): Response<T> {
    return try {
        pedido()
    } catch (erro: IOException) {
        throw paraErroApi(erro)
    } catch (erro: JsonParseException) {
        throw paraErroApi(erro)
    }
}

internal fun <T> corpoDaResposta(resposta: Response<T>): T {
    if (!resposta.isSuccessful) {
        throw paraErroApi(resposta)
    }
    return resposta.body() ?: throw respostaInvalida()
}

internal fun respostaInvalida() = ErroApi(
    0, "RESPOSTA_INVALIDA", "O servidor devolveu uma resposta inválida."
)
