package pt.ipp.estg.dockin.data.repository

import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.model.ErroApi
import retrofit2.Response
import java.net.HttpURLConnection.HTTP_UNAUTHORIZED

// Executa um pedido com o token da sessão atual e converte falhas de rede, JSON e HTTP num ErroApi.
// Sem sessão não envia nada; um 401 invalida a sessão local (a aplicação volta ao acesso).
internal suspend fun <T> pedidoComSessao(
    sessoes: SessaoRepository,
    pedido: suspend (autorizacao: String) -> Response<T>,
): T {
    val token = sessoes.sessao.value?.token
        ?: throw ErroApi(HTTP_UNAUTHORIZED, "SEM_SESSAO", "Inicie sessão para continuar.")

    val resposta = executarPedidoApi { pedido("Bearer $token") }
    if (resposta.code() == HTTP_UNAUTHORIZED) {
        sessoes.invalidarSessao(token)
    }
    return corpoDaResposta(resposta)
}
