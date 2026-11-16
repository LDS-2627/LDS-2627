package pt.ipp.estg.dockin.data.repository

import kotlinx.coroutines.CancellationException
import pt.ipp.estg.dockin.data.remote.mapper.paraDto
import pt.ipp.estg.dockin.data.remote.mapper.paraErroApi
import pt.ipp.estg.dockin.data.remote.mapper.paraMovimento
import pt.ipp.estg.dockin.data.remote.retrofit.MovimentosApi
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.model.ErroApi
import pt.ipp.estg.dockin.model.Movimento
import pt.ipp.estg.dockin.model.PedidoEntrada

/**
 * Operações de stock do Operador no Mobile (modelo de classes do frontend mobile: OperacoesRepository).
 *
 * É a única classe que fala com a [MovimentosApi]: o ViewModel pede "regista esta entrada"
 * e recebe um [Movimento] ou um [ErroApi], sem saber nada de HTTP, tokens ou JSON.
 *
 * Segue o mesmo padrão do GestorStockRepository (I065), para os repositórios do Mobile
 * tratarem a sessão e os erros da mesma forma.
 *
 * @param sessoes fornece o token da sessão atual e permite invalidá-la quando expira.
 */
class OperacoesRepository(
    private val api: MovimentosApi,
    private val sessoes: SessaoRepository,
) {
    /**
     * Regista uma entrada de stock e devolve o comprovativo do movimento criado.
     *
     * @throws ErroApi em qualquer falha, já com a mensagem pronta a mostrar ao utilizador:
     *   - sem sessão (401 local, a API nem é chamada);
     *   - erro devolvido pela API (o código, por exemplo VERSAO_STOCK_DIVERGENTE, vem em [ErroApi.codigo]);
     *   - falta de ligação ou resposta incompleta do servidor.
     */
    suspend fun registarEntrada(pedido: PedidoEntrada): Movimento {
        val token = sessoes.sessao.value?.token ?: throw ErroApi(401, "SEM_SESSAO", "Inicie sessão para continuar.")

        try {
            val resposta = api.registarEntrada("Bearer $token", pedido.paraDto())

            // 401 = o servidor já não reconhece o token (sessão expirada ou revogada).
            // Invalidar a sessão local faz a aplicação voltar ao ecrã de acesso (critério da I058).
            if (resposta.code() == 401) {
                sessoes.invalidarSessao(token)
            }

            // 4xx/5xx: o ErroApiMapper lê o corpo de erro da API (código + mensagem).
            if (!resposta.isSuccessful) {
                throw paraErroApi(resposta)
            }

            return resposta.body()?.paraMovimento()
                ?: throw ErroApi(0, "RESPOSTA_INVALIDA", "O servidor devolveu uma resposta inválida.")
        } catch (erro: CancellationException) {
            // O ecrã foi fechado a meio do pedido: a corrotina tem de terminar, não é um erro a mostrar.
            throw erro
        } catch (erro: Exception) {
            // Falta de rede, JSON inválido, etc. Um ErroApi lançado acima passa sem alterações.
            throw paraErroApi(erro)
        }
    }
}
