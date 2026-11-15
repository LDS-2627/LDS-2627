package pt.ipp.estg.dockin.data.repository

import kotlinx.coroutines.CancellationException
import pt.ipp.estg.dockin.data.remote.mapper.paraErroApi
import pt.ipp.estg.dockin.data.remote.retrofit.GestorStockApi
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.model.ErroApi
import retrofit2.Response

class GestorStockRepository(
    private val api: GestorStockApi,
    private val sessoes: SessaoRepository,
) {
    suspend fun consultarExistencias(id: String) = executar { api.consultarExistencias(it, id) }

    private suspend fun <T> executar(pedido: suspend (String) -> Response<T>): T {
        // Uma sessão já expirada não chega a fazer o pedido: volta ao login.
        sessoes.verificarExpiracao()
        val token = sessoes.sessao.value?.token ?: throw ErroApi(401, "SEM_SESSAO", "Inicie sessão para continuar.")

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
}
