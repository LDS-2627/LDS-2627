package pt.ipp.estg.dockin.data.remote.retrofit

import pt.ipp.estg.dockin.data.remote.dto.acesso.PedidoSessao
import pt.ipp.estg.dockin.data.remote.dto.acesso.RespostaSessao
import retrofit2.Response
import retrofit2.http.Body
import retrofit2.http.DELETE
import retrofit2.http.GET
import retrofit2.http.Header
import retrofit2.http.POST

// Um método por endpoint da API (contrato I015); o Gson converte o corpo para o tipo indicado.
interface AuthApi {
    // Só verifica a comunicação com a API: sem sessão responde 401, o que já prova que está acessível.
    @GET("auth/me")
    suspend fun obterSessao(): Response<Unit>

    // Inicia a sessão. 401 = credenciais inválidas; 403 = perfil sem acesso ao Mobile ou conta desativada.
    @POST("auth/sessoes")
    suspend fun iniciarSessao(@Body pedido: PedidoSessao): Response<RespostaSessao>

    // Termina a sessão no servidor. A autorização tem o formato "Bearer <token>".
    @DELETE("auth/sessao")
    suspend fun terminarSessao(@Header("Authorization") autorizacao: String): Response<Unit>
}
