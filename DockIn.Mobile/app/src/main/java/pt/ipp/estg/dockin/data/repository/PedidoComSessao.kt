package pt.ipp.estg.dockin.data.repository

import kotlinx.coroutines.CancellationException
import pt.ipp.estg.dockin.data.remote.mapper.paraErroApi
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.model.ErroApi
import retrofit2.Response

// Executa um pedido com o token da sessão atual e converte qualquer falha num ErroApi.
// Sem sessão não envia nada; um 401 invalida a sessão local (a aplicação volta ao acesso).
internal suspend fun <T> pedidoComSessao(
    sessoes: SessaoRepository,
    pedido: suspend (autorizacao: String) -> Response<T>,
): T {
    val token = sessoes.sessao.value?.token
        ?: throw ErroApi(401, "SEM_SESSAO", "Inicie sessão para continuar.")

    try {
        val resposta = pedido("Bearer $token")

        if (resposta.code() == 401) {
            sessoes.invalidarSessao(token)
        }

        if (!resposta.isSuccessful) {
            throw paraErroApi(resposta)
        }

        return resposta.body() ?: throw ErroApi(
            0, "RESPOSTA_INVALIDA", "O servidor devolveu uma resposta inválida."
        )

    } catch (erro: CancellationException) {
        throw erro

    } catch (erro: Exception) {
        throw paraErroApi(erro)
    }
}
