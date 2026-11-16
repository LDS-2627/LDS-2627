package pt.ipp.estg.dockin.data.repository

import pt.ipp.estg.dockin.data.remote.mapper.paraDto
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
        val resposta = pedidoComSessao(sessoes) { autorizacao ->
            api.registarEntrada(autorizacao, pedido.paraDto())
        }
        return resposta.paraMovimento() ?: throw respostaInvalida()
    }
}
