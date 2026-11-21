package pt.ipp.estg.dockin.data.repository

import com.google.gson.JsonParseException
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertSame
import org.junit.Assert.assertTrue
import org.junit.Assert.fail
import org.junit.Test
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.core.network.MovimentosApiFalsa
import pt.ipp.estg.dockin.core.network.MOVIMENTO_ENTRADA
import pt.ipp.estg.dockin.core.network.respostaDeErro
import pt.ipp.estg.dockin.data.remote.dto.NovoLoteDto
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.model.ErroApi
import pt.ipp.estg.dockin.model.LoteDaEntrada
import pt.ipp.estg.dockin.model.Movimento
import pt.ipp.estg.dockin.model.PedidoEntrada
import retrofit2.Response
import java.io.IOException

// Testes do OperacoesRepository: confirmam que o pedido a POST /movimentos/entradas vai no formato
// que o backend espera (token, loteId OU novoLote) e que os erros da API chegam ao ViewModel como ErroApi.
class OperacoesRepositoryTest {
    private val api = MovimentosApiFalsa()
    private val sessoes = SessaoRepository(ApiFalsa())
    private val operacoes = OperacoesRepository(api, sessoes)

    private val entradaLoteExistente = PedidoEntrada("101", "3", LoteDaEntrada.Existente("450"))

    private suspend fun iniciarSessao() = sessoes.autenticar("operador@dockin.local", "segredo")

    @Test
    fun `a entrada leva o token da sessao e devolve o comprovativo`() = runTest {
        iniciarSessao()

        val movimento = operacoes.registarEntrada(entradaLoteExistente)

        assertEquals("Bearer token-123", api.autorizacaoRecebida)
        assertEquals(Movimento("90", "12", "Entrada", "55.000", "2026-11-11T14:00:00Z"), movimento)
    }

    @Test
    fun `sem sessao nao chama a API`() = runTest {
        try {
            operacoes.registarEntrada(entradaLoteExistente)
            fail("Devia ter lançado ErroApi")
        } catch (erro: ErroApi) {
            assertEquals(401, erro.status)
            assertEquals(0, api.pedidosEntrada)
        }
    }

    @Test
    fun `lote existente envia so o loteId`() = runTest {
        iniciarSessao()

        operacoes.registarEntrada(entradaLoteExistente)

        assertEquals("450", api.entradaRecebida!!.loteId)
        assertNull(api.entradaRecebida!!.novoLote)
    }

    @Test
    fun `lote novo envia novoLote e nao envia loteId`() = runTest {
        iniciarSessao()

        operacoes.registarEntrada(PedidoEntrada("101", "50.000", LoteDaEntrada.Novo("5", "LOTE-X1", "2027-01-30")))

        val enviado = api.entradaRecebida!!
        assertEquals("101", enviado.localizacaoId)
        assertEquals("50.000", enviado.quantidade)
        assertNull(enviado.loteId)
        assertEquals(NovoLoteDto("5", "LOTE-X1", "2027-01-30"), enviado.novoLote)
    }

    @Test
    fun `conflito de versao chega com o codigo da API`() = runTest {
        iniciarSessao()
        api.respostaEntrada = {
            respostaDeErro(409, """{"codigo":"VERSAO_STOCK_DIVERGENTE","mensagem":"Versão divergente."}""")
        }

        try {
            operacoes.registarEntrada(entradaLoteExistente)
            fail("Devia ter lançado ErroApi")
        } catch (erro: ErroApi) {
            assertEquals(409, erro.status)
            assertEquals("VERSAO_STOCK_DIVERGENTE", erro.codigo)
        }
    }

    @Test
    fun `resposta 401 termina a sessao local`() = runTest {
        iniciarSessao()
        api.respostaEntrada = { respostaDeErro(401, """{"codigo":"NAO_AUTENTICADO","mensagem":"Sessão expirada."}""") }

        try {
            operacoes.registarEntrada(entradaLoteExistente)
            fail("Devia ter lançado ErroApi")
        } catch (_: ErroApi) {
            assertNull(sessoes.sessao.value)
        }
    }

    @Test
    fun `falha de rede chega como ErroApi sem terminar a sessao`() = runTest {
        iniciarSessao()
        api.respostaEntrada = { throw IOException("Sem rede") }

        val erro = runCatching { operacoes.registarEntrada(entradaLoteExistente) }.exceptionOrNull()

        assertTrue(erro is ErroApi)
        assertEquals("SEM_LIGACAO", (erro as ErroApi).codigo)
        assertEquals("token-123", sessoes.sessao.value?.token)
    }

    @Test
    fun `JSON invalido chega como erro generico sem expor detalhes`() = runTest {
        iniciarSessao()
        api.respostaEntrada = { throw JsonParseException("Detalhes internos do JSON") }

        val erro = runCatching { operacoes.registarEntrada(entradaLoteExistente) }.exceptionOrNull()

        assertTrue(erro is ErroApi)
        assertEquals("ERRO_DESCONHECIDO", (erro as ErroApi).codigo)
        assertEquals("Ocorreu um erro inesperado. Tente novamente mais tarde.", erro.message)
    }

    @Test
    fun `cancelamento propaga sem ser convertido num erro API`() = runTest {
        iniciarSessao()
        val cancelamento = CancellationException("Ecrã fechado")
        api.respostaEntrada = { throw cancelamento }

        val erro = runCatching { operacoes.registarEntrada(entradaLoteExistente) }.exceptionOrNull()

        assertSame(cancelamento, erro)
    }

    @Test
    fun `erro de programacao propaga sem ser confundido com falha de rede`() = runTest {
        iniciarSessao()
        val falha = IllegalStateException("Estado inesperado")
        api.respostaEntrada = { throw falha }

        val erro = runCatching { operacoes.registarEntrada(entradaLoteExistente) }.exceptionOrNull()

        assertSame(falha, erro)
    }

    @Test
    fun `resposta de sucesso sem corpo e recusada`() = runTest {
        iniciarSessao()
        api.respostaEntrada = { Response.success(null) }

        val erro = runCatching { operacoes.registarEntrada(entradaLoteExistente) }.exceptionOrNull()

        assertTrue(erro is ErroApi)
        assertEquals("RESPOSTA_INVALIDA", (erro as ErroApi).codigo)
    }

    @Test
    fun `cada campo obrigatorio em falta impede um comprovativo incompleto`() = runTest {
        iniciarSessao()
        val respostasIncompletas = listOf(
            MOVIMENTO_ENTRADA.copy(operacaoStockId = null),
            MOVIMENTO_ENTRADA.copy(stockLocalizacaoId = null),
            MOVIMENTO_ENTRADA.copy(quantidadeResultante = null),
            MOVIMENTO_ENTRADA.copy(data = null),
        )

        for (resposta in respostasIncompletas) {
            api.respostaEntrada = { Response.success(resposta) }

            val erro = runCatching { operacoes.registarEntrada(entradaLoteExistente) }.exceptionOrNull()

            assertTrue(erro is ErroApi)
            assertEquals("RESPOSTA_INVALIDA", (erro as ErroApi).codigo)
        }
    }
}
