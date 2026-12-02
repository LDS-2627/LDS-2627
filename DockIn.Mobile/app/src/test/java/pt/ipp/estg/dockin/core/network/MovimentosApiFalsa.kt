package pt.ipp.estg.dockin.core.network

import pt.ipp.estg.dockin.data.remote.dto.MovimentoDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarEntradaDto
import pt.ipp.estg.dockin.data.remote.retrofit.MovimentosApi
import pt.ipp.estg.dockin.data.remote.dto.RegistarSaidaDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarAjusteDto
import retrofit2.Response

val MOVIMENTO_ENTRADA = MovimentoDto("90", "12", "Entrada", "55.000", "2026-11-11T14:00:00Z")

class MovimentosApiFalsa : MovimentosApi {
    var respostaEntrada: () -> Response<MovimentoDto> = { Response.success(MOVIMENTO_ENTRADA) }

    var autorizacaoRecebida: String? = null
    var entradaRecebida: RegistarEntradaDto? = null
    var pedidosEntrada = 0

    override suspend fun registarEntrada(autorizacao: String, pedido: RegistarEntradaDto): Response<MovimentoDto> {
        autorizacaoRecebida = autorizacao
        entradaRecebida = pedido
        pedidosEntrada++
        return respostaEntrada()
    }

    var saidaRecebida: RegistarSaidaDto? = null
    var ajusteRecebido: RegistarAjusteDto? = null
    var respostaMovimento: () -> Response<MovimentoDto> = { Response.success(MOVIMENTO_ENTRADA) }

    override suspend fun registarSaida(autorizacao: String, pedido: RegistarSaidaDto): Response<MovimentoDto> {
        autorizacaoRecebida = autorizacao
        saidaRecebida = pedido
        return respostaMovimento()
    }

    override suspend fun registarAjuste(autorizacao: String, pedido: RegistarAjusteDto): Response<MovimentoDto> {
        autorizacaoRecebida = autorizacao
        ajusteRecebido = pedido
        return respostaMovimento()
    }
}
