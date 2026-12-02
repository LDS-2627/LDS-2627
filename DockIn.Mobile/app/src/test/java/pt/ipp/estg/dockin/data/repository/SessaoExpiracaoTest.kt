package pt.ipp.estg.dockin.data.repository

import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.TestScope
import kotlinx.coroutines.test.advanceTimeBy
import kotlinx.coroutines.test.runCurrent
import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.fail
import org.junit.Test
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.core.network.OPERADOR
import pt.ipp.estg.dockin.core.network.respostaDeErro
import pt.ipp.estg.dockin.data.remote.dto.acesso.RespostaSessao
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.data.repository.auth.instanteDe
import pt.ipp.estg.dockin.model.ErroApi
import pt.ipp.estg.dockin.ui.features.gestorstock.ConsultaFalsa
import retrofit2.Response

private const val MINUTO = 60_000L

// Defeito D01: a área autenticada tem de fechar quando a sessão expira ou é revogada.
@OptIn(ExperimentalCoroutinesApi::class)
class SessaoExpiracaoTest {
    private val api = ApiFalsa()

    // O relógio a fingir começa às 15:00; as sessões destes testes expiram às 15:30.
    private val inicio = instanteDe("2026-11-11T15:00:00Z")!!

    private fun sessaoQueExpiraEm(expiraEm: String, token: String = "token-123") {
        api.respostaLogin = { Response.success(RespostaSessao(token, "Bearer", expiraEm, OPERADOR)) }
    }

    // Repositório cujo relógio avança com o tempo virtual do teste.
    private fun TestScope.repositorio() =
        SessaoRepository(api, backgroundScope) { inicio + testScheduler.currentTime }

    @Test
    fun `a sessao mantem-se antes de expirar`() = runTest {
        sessaoQueExpiraEm("2026-11-11T15:30:00Z")
        val repositorio = repositorio()
        repositorio.autenticar("operador@dockin.local", "segredo")

        advanceTimeBy(29 * MINUTO)
        runCurrent()

        assertNotNull(repositorio.sessao.value)
    }

    @Test
    fun `a sessao termina sozinha quando o expiraEm chega`() = runTest {
        sessaoQueExpiraEm("2026-11-11T15:30:00Z")
        val repositorio = repositorio()
        repositorio.autenticar("operador@dockin.local", "segredo")

        advanceTimeBy(30 * MINUTO)
        runCurrent()

        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `o expiraEm com fracoes de segundo tambem termina a sessao`() = runTest {
        sessaoQueExpiraEm("2026-11-11T15:30:00.1234567Z")
        val repositorio = repositorio()
        repositorio.autenticar("operador@dockin.local", "segredo")

        advanceTimeBy(30 * MINUTO)
        runCurrent()

        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `uma sessao que ja chega expirada termina de imediato`() = runTest {
        sessaoQueExpiraEm("2026-11-11T14:00:00Z")
        val repositorio = repositorio()
        repositorio.autenticar("operador@dockin.local", "segredo")

        runCurrent()

        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `verificarExpiracao termina a sessao expirada mesmo sem o temporizador ter corrido`() = runTest {
        // Simula o dispositivo suspenso: o relógio avança, mas o temporizador não dispara.
        var agora = inicio
        sessaoQueExpiraEm("2026-11-11T15:30:00Z")
        val repositorio = SessaoRepository(api, backgroundScope) { agora }
        repositorio.autenticar("operador@dockin.local", "segredo")

        agora = inicio + 29 * MINUTO
        repositorio.verificarExpiracao()
        assertNotNull(repositorio.sessao.value)

        agora = inicio + 31 * MINUTO
        repositorio.verificarExpiracao()
        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `o temporizador de uma sessao terminada nao fecha a sessao seguinte`() = runTest {
        sessaoQueExpiraEm("2026-11-11T15:30:00Z", token = "token-antigo")
        val repositorio = repositorio()
        repositorio.autenticar("operador@dockin.local", "segredo")
        repositorio.terminarSessao()

        sessaoQueExpiraEm("2026-11-11T17:00:00Z", token = "token-novo")
        repositorio.autenticar("operador@dockin.local", "segredo")
        advanceTimeBy(45 * MINUTO)
        runCurrent()

        assertEquals("token-novo", repositorio.sessao.value?.token)
    }

    @Test
    fun `um expiraEm ilegivel nao cria temporizador e a sessao fica a depender do servidor`() = runTest {
        sessaoQueExpiraEm("amanhã")
        val repositorio = repositorio()
        repositorio.autenticar("operador@dockin.local", "segredo")

        repositorio.verificarExpiracao()
        runCurrent()

        assertNotNull(repositorio.sessao.value)
    }

    @Test
    fun `uma consulta autenticada recusada com 401 termina a sessao revogada`() = runTest {
        val repositorio = repositorio()
        repositorio.autenticar("gestor@dockin.local", "segredo")
        val consulta = ConsultaFalsa()
        consulta.resposta = {
            respostaDeErro(401, """{"codigo":"NAO_AUTENTICADO","mensagem":"Sessão ausente, inválida, expirada ou revogada."}""")
        }

        try {
            GestorStockRepository(consulta, repositorio).consultarExistencias("2")
            fail("Devia ter lançado ErroApi.")
        } catch (erro: ErroApi) {
            assertEquals(401, erro.status)
        }

        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `com a sessao expirada a consulta nao chega a ser enviada`() = runTest {
        var agora = inicio
        sessaoQueExpiraEm("2026-11-11T15:30:00Z")
        val repositorio = SessaoRepository(api, backgroundScope) { agora }
        repositorio.autenticar("gestor@dockin.local", "segredo")
        val consulta = ConsultaFalsa()
        agora = inicio + 31 * MINUTO

        try {
            GestorStockRepository(consulta, repositorio).consultarExistencias("2")
            fail("Devia ter lançado ErroApi.")
        } catch (erro: ErroApi) {
            assertEquals(401, erro.status)
        }

        assertEquals(0, consulta.pedidos)
        assertNull(repositorio.sessao.value)
    }

    @Test
    fun `instanteDe so aceita instantes em UTC`() {
        assertEquals(30 * MINUTO, instanteDe("2026-11-11T15:30:00Z")!! - inicio)
        assertNull(instanteDe("2026-11-11T15:30:00"))
        assertNull(instanteDe("2026-13-45T99:99:99Z"))
        assertNull(instanteDe(""))
    }
}
