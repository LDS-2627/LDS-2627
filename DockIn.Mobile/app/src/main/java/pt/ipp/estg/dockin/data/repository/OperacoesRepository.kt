package pt.ipp.estg.dockin.data.repository

import pt.ipp.estg.dockin.data.remote.dto.MovimentoDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarAjusteDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarSaidaDto
import pt.ipp.estg.dockin.data.remote.mapper.paraDto
import pt.ipp.estg.dockin.data.remote.mapper.paraMovimento
import pt.ipp.estg.dockin.data.remote.retrofit.MovimentosApi
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.model.ErroApi
import pt.ipp.estg.dockin.model.Movimento
import pt.ipp.estg.dockin.model.PedidoEntrada
import retrofit2.Response

class OperacoesRepository(
    private val api: MovimentosApi,
    private val sessoes: SessaoRepository,
) {
    suspend fun registarEntrada(pedido: PedidoEntrada): Movimento =
        registar { api.registarEntrada(it, pedido.paraDto()) }

    suspend fun registarSaida(pedido: RegistarSaidaDto): Movimento =
        registar { api.registarSaida(it, pedido) }

    suspend fun registarAjuste(pedido: RegistarAjusteDto): Movimento =
        registar { api.registarAjuste(it, pedido) }

    private suspend fun registar(pedido: suspend (String) -> Response<MovimentoDto>): Movimento =
        pedidoComSessao(sessoes, pedido).paraMovimento()
            ?: throw ErroApi(0,
                "RESPOSTA_INVALIDA",
                "O servidor devolveu uma resposta inválida.")
}
