package pt.ipp.estg.dockin.core.network

import okhttp3.MediaType
import okhttp3.ResponseBody
import pt.ipp.estg.dockin.data.remote.retrofit.AuthApi
import pt.ipp.estg.dockin.data.remote.dto.acesso.PedidoSessao
import pt.ipp.estg.dockin.data.remote.dto.acesso.RespostaSessao
import pt.ipp.estg.dockin.model.Perfil
import pt.ipp.estg.dockin.model.Utilizador
import retrofit2.Response

val OPERADOR = Utilizador("7", "Operador de Teste", "operador@dockin.local", Perfil.Operador, true)

// Longe no futuro, para a sessão não expirar a meio de um teste que não é sobre a expiração.
const val EXPIRA_EM = "2099-01-01T00:00:00Z"

// API a fingir, partilhada pelos testes: devolve o que cada teste definir e regista o que recebeu.
class ApiFalsa : AuthApi {
    var respostaLogin: () -> Response<RespostaSessao> = {
        Response.success(RespostaSessao("token-123", "Bearer", EXPIRA_EM, OPERADOR))
    }
    var respostaLogout: () -> Response<Unit> = { Response.success(Unit) }

    var pedidoRecebido: PedidoSessao? = null
    var autorizacaoRecebida: String? = null

    override suspend fun obterSessao(): Response<Unit> = Response.success(Unit)

    override suspend fun iniciarSessao(pedido: PedidoSessao): Response<RespostaSessao> {
        pedidoRecebido = pedido
        return respostaLogin()
    }

    override suspend fun terminarSessao(autorizacao: String): Response<Unit> {
        autorizacaoRecebida = autorizacao
        return respostaLogout()
    }
}

// Resposta de erro com um corpo JSON, como a API devolve.
fun <T> respostaDeErro(status: Int, corpo: String): Response<T> {
    return Response.error(status, ResponseBody.create(MediaType.parse("application/json"), corpo))
}
