package pt.ipp.estg.dockin.core.network

import pt.ipp.estg.dockin.data.remote.dto.MovimentoDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarEntradaDto
import pt.ipp.estg.dockin.data.remote.retrofit.MovimentosApi
import retrofit2.Response

// Resposta de sucesso por omissão: entrada registada que deixou a posição de stock com 55.000.
val MOVIMENTO_ENTRADA = MovimentoDto("90", "12", "Entrada", "55.000", "2026-11-11T14:00:00Z")

// API de movimentos a fingir, para os testes não precisarem do servidor.
// Cada teste define a resposta em respostaEntrada (sucesso, 409, 401…) e depois
// confirma o que foi enviado: o token, o corpo do pedido e quantos pedidos houve.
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
}
