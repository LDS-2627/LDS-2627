package pt.ipp.estg.dockin.data.repository

import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.fail
import org.junit.Test
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.core.network.EXPIRA_EM
import pt.ipp.estg.dockin.core.network.OPERADOR
import pt.ipp.estg.dockin.core.network.respostaDeErro
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.model.ErroApi
import java.io.IOException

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
        assertEquals(EXPIRA_EM, sessao?.expiraEm)
        assertEquals(OPERADOR, sessao?.utilizador)
    }

    @Test
    fun `credenciais invalidas lancam ErroApi e nao criam sessao`() = runTest {
        api.respostaLogin = {
            respostaDeErro(401, """{"codigo":"NAO_AUTENTICADO","mensagem":"Credenciais inválidas."}""")
        }

        val erro = erroAoAutenticar()

        assertEquals(401, erro.status)
        assertEquals("Credenciais inválidas.", erro.message)
        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `perfil sem acesso ao Mobile lanca ErroApi 403`() = runTest {
        api.respostaLogin = {
            respostaDeErro(403, """{"codigo":"ACESSO_NEGADO","mensagem":"Perfil sem acesso à plataforma indicada."}""")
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
