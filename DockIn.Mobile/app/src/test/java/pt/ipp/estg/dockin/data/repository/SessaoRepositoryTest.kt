package pt.ipp.estg.dockin.data.repository

import kotlinx.coroutines.test.runTest
import okhttp3.MediaType
import okhttp3.ResponseBody
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.fail
import org.junit.Test
import pt.ipp.estg.dockin.core.network.DockInApi
import pt.ipp.estg.dockin.data.remote.dto.PedidoSessao
import pt.ipp.estg.dockin.data.remote.dto.RespostaSessao
import pt.ipp.estg.dockin.domain.model.ErroApi
import pt.ipp.estg.dockin.domain.model.Perfil
import pt.ipp.estg.dockin.domain.model.Utilizador
import retrofit2.Response
import java.io.IOException

private val OPERADOR = Utilizador("7", "Operador de Teste", "operador@dockin.local", Perfil.Operador, true)

// API a fingir: devolve o que cada teste definir e regista o que recebeu.
private class ApiFalsa : DockInApi {
    var respostaLogin: () -> Response<RespostaSessao> = {
        Response.success(RespostaSessao("token-123", "Bearer", "2026-11-11T15:30:00Z", OPERADOR))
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

private fun <T> erro(status: Int, corpo: String): Response<T> {
    return Response.error(status, ResponseBody.create(MediaType.parse("application/json"), corpo))
}

class SessaoRepositoryTest {
    private val api = ApiFalsa()
    private val repositorio = SessaoRepository(api)

    private suspend fun erroAoAutenticar(): ErroApi {
        try {
            repositorio.autenticar("operador@dockin.local", "segredo")
        } catch (erro: ErroApi) {
            return erro
        }
        fail("Devia ter lançado ErroApi.")
        throw IllegalStateException()
    }

    @Test
    fun `comeca sem sessao`() {
        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `autenticar envia as credenciais com a plataforma Mobile e guarda a sessao`() = runTest {
        repositorio.autenticar("operador@dockin.local", "segredo")

        assertEquals("operador@dockin.local", api.pedidoRecebido?.email)
        assertEquals("segredo", api.pedidoRecebido?.palavraPasse)
        assertEquals("Mobile", api.pedidoRecebido?.plataforma)

        val sessao = repositorio.sessao.value
        assertEquals("token-123", sessao?.token)
        assertEquals("2026-11-11T15:30:00Z", sessao?.expiraEm)
        assertEquals(OPERADOR, sessao?.utilizador)
    }

    @Test
    fun `credenciais invalidas lancam ErroApi e nao criam sessao`() = runTest {
        api.respostaLogin = {
            erro(401, """{"codigo":"NAO_AUTENTICADO","mensagem":"Credenciais inválidas."}""")
        }

        val erro = erroAoAutenticar()

        assertEquals(401, erro.status)
        assertEquals("Credenciais inválidas.", erro.message)
        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `perfil sem acesso ao Mobile lanca ErroApi 403`() = runTest {
        api.respostaLogin = {
            erro(403, """{"codigo":"ACESSO_NEGADO","mensagem":"Perfil sem acesso à plataforma indicada."}""")
        }

        val erro = erroAoAutenticar()

        assertEquals(403, erro.status)
        assertEquals("ACESSO_NEGADO", erro.codigo)
        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `sem ligacao ao autenticar lanca ErroApi SEM_LIGACAO`() = runTest {
        api.respostaLogin = { throw IOException("timeout") }

        val erro = erroAoAutenticar()

        assertEquals("SEM_LIGACAO", erro.codigo)
        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `terminar sessao envia o token e limpa a sessao`() = runTest {
        repositorio.autenticar("operador@dockin.local", "segredo")

        repositorio.terminarSessao()

        assertEquals("Bearer token-123", api.autorizacaoRecebida)
        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `terminar sessao limpa a sessao mesmo sem ligacao`() = runTest {
        repositorio.autenticar("operador@dockin.local", "segredo")
        api.respostaLogout = { throw IOException("timeout") }

        repositorio.terminarSessao()

        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `terminar sessao sem sessao nao chama a API`() = runTest {
        repositorio.terminarSessao()

        assertNull(api.autorizacaoRecebida)
    }
}
