package pt.ipp.estg.dockin.core.network

import retrofit2.Response
import retrofit2.http.GET

// Um método por endpoint da API (contrato I015); o Gson converte o corpo para o tipo indicado.
interface DockInApi {
    // Só verifica a comunicação com a API: sem sessão responde 401, o que já prova que está acessível.
    @GET("auth/me")
    suspend fun obterSessao(): Response<Unit>
}
