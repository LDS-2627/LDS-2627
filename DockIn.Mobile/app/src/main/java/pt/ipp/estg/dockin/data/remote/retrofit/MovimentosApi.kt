package pt.ipp.estg.dockin.data.remote.retrofit

import pt.ipp.estg.dockin.data.remote.dto.MovimentoDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarEntradaDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarSaidaDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarAjusteDto
import retrofit2.Response
import retrofit2.http.Body
import retrofit2.http.Header
import retrofit2.http.POST

interface MovimentosApi {
    @POST("movimentos/entradas")
    suspend fun registarEntrada(
        @Header("Authorization") autorizacao: String,
        @Body pedido: RegistarEntradaDto,
    ): Response<MovimentoDto>

    @POST("movimentos/saidas")
    suspend fun registarSaida(
        @Header("Authorization") autorizacao: String,
        @Body pedido: RegistarSaidaDto,
    ): Response<MovimentoDto>

    @POST("movimentos/ajustes")
    suspend fun registarAjuste(
        @Header("Authorization") autorizacao: String,
        @Body pedido: RegistarAjusteDto,
    ): Response<MovimentoDto>
}
