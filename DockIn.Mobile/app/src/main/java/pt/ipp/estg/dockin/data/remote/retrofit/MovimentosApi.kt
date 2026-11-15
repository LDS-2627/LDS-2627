package pt.ipp.estg.dockin.data.remote.retrofit

import pt.ipp.estg.dockin.data.remote.dto.MovimentoDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarEntradaDto
import retrofit2.Response
import retrofit2.http.Body
import retrofit2.http.Header
import retrofit2.http.POST

/**
 * Endpoints de movimentos de stock usados pelo Operador no Mobile.
 *
 * Corresponde ao MovimentosController do backend. A I059 só precisa do registo de entradas,
 * por isso esta interface tem apenas esse método; as saídas e os ajustes entram na I061.
 *
 * O Retrofit gera a implementação a partir das anotações (ver RetrofitHelper.movimentosApi).
 */
interface MovimentosApi {
    /**
     * Regista uma entrada de stock (F012) — POST /movimentos/entradas.
     *
     * @param autorizacao token da sessão no formato "Bearer <token>". O backend só aceita
     *   utilizadores com perfil Operador que iniciaram sessão na plataforma Mobile.
     * @param pedido localização, quantidade e o lote (existente ou novo) que recebe a entrada.
     * @return 201 com o movimento criado, que é o comprovativo mostrado ao Operador.
     *   Erros mais comuns: 400 (dados inválidos, por exemplo quantidade fora da precisão
     *   da unidade ou validade em falta), 404 (localização, lote ou artigo inexistente),
     *   409 RECURSO_INATIVO e 409 VERSAO_STOCK_DIVERGENTE (o stock mudou entretanto).
     */
    @POST("movimentos/entradas")
    suspend fun registarEntrada(
        @Header("Authorization") autorizacao: String,
        @Body pedido: RegistarEntradaDto,
    ): Response<MovimentoDto>
}
