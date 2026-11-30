package pt.ipp.estg.dockin.ui.features.operador.inicio

import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.UnconfinedTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.core.network.respostaDeErro
import pt.ipp.estg.dockin.data.remote.dto.PaginaExistenciasDto
import pt.ipp.estg.dockin.data.repository.InventarioRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.ui.features.inventario.InventarioFalso
import retrofit2.Response
import java.io.IOException

// Testes do ecrã inicial do Operador. O limite de itens está em OperadorLimiteItensTest.
@OptIn(ExperimentalCoroutinesApi::class)
class OperadorViewModelTest {
    private lateinit var api: InventarioFalso
    private lateinit var sessoes: SessaoRepository
    private lateinit var model: OperadorViewModel

    @Before
    fun preparar() = runTest {
        Dispatchers.setMain(UnconfinedTestDispatcher(testScheduler))
        api = InventarioFalso()
        sessoes = SessaoRepository(ApiFalsa())
        sessoes.autenticar("operador@dockin.local", "segredo")
        model = OperadorViewModel(InventarioRepository(api, sessoes))
    }

    @After
    fun limpar() {
        Dispatchers.resetMain()
    }

    @Test
    fun `TC-UT-MOB-STK-091 atualizar inicio pede a primeira pagina sem filtro e com a sessao`() {
        // Arrange
        api.respostaPesquisa = { respostaCom(listOf(existencia())) }
        // Act
        model.atualizar()
        // Assert
        assertEquals("", api.termoRecebido)
        assertEquals(1, api.paginaRecebida)
        assertEquals("Bearer token-123", api.autorizacaoRecebida)
        assertEquals(1, api.pesquisas)
    }

    @Test
    fun `TC-UT-MOB-STK-092 atualizar inicio apos movimento apresenta a nova quantidade`() {
        // Arrange
        api.respostaPesquisa = { respostaCom(listOf(existencia(quantidade = "10"))) }
        model.atualizar()
        api.respostaPesquisa = { respostaCom(listOf(existencia(quantidade = "7"))) }
        // Act
        model.atualizar()
        // Assert
        assertEquals("7", model.estado.value.itens.single().quantidade)
        assertEquals(2, api.pesquisas)
    }

    @Test
    fun `TC-UT-MOB-STK-093 atualizar inicio durante pedido em curso nao duplica o pedido`() {
        // Arrange
        val pendente = CompletableDeferred<Response<PaginaExistenciasDto>>()
        api.respostaPesquisa = { pendente.await() }
        model.atualizar()
        // Act
        model.atualizar()
        // Assert
        assertEquals(1, api.pesquisas)
        assertFalse(model.estado.value.carregamentoConcluido)

        pendente.complete(respostaCom(emptyList()))
    }

    @Test
    fun `TC-UT-MOB-ERR-090 atualizar inicio sem rede retira os itens antigos e apresenta erro`() {
        // Arrange
        api.respostaPesquisa = { respostaCom(listOf(existencia())) }
        model.atualizar()
        api.respostaPesquisa = { throw IOException() }
        // Act
        model.atualizar()
        // Assert
        assertEquals("Não foi possível contactar o servidor.", model.estado.value.erro)
        assertTrue(model.estado.value.itens.isEmpty())
        assertFalse(model.estado.value.carregamentoConcluido)
        assertNotNull(sessoes.sessao.value)
    }

    @Test
    fun `TC-UT-MOB-ERR-091 atualizar inicio apos falha limpa o erro e apresenta os itens`() {
        // Arrange
        api.respostaPesquisa = { throw IOException() }
        model.atualizar()
        api.respostaPesquisa = { respostaCom(listOf(existencia())) }
        // Act
        model.atualizar()
        // Assert
        assertNull(model.estado.value.erro)
        assertTrue(model.estado.value.carregamentoConcluido)
        assertEquals("1", model.estado.value.itens.single().stockLocalizacaoId)
        assertEquals(2, api.pesquisas)
    }

    @Test
    fun `TC-UT-MOB-ERR-092 atualizar inicio com erro interno oculta detalhe do servidor`() {
        // Arrange
        api.respostaPesquisa = { respostaDeErro(500, """{"codigo":"INTERNO","mensagem":"password=segredo"}""") }
        // Act
        model.atualizar()
        // Assert
        assertFalse(model.estado.value.erro!!.contains("segredo"))
        assertNotNull(sessoes.sessao.value)
        assertEquals(1, api.pesquisas)
    }

    @Test
    fun `TC-UT-MOB-ACC-090 atualizar inicio com sessao revogada limpa a sessao`() {
        // Arrange
        api.respostaPesquisa = { respostaDeErro(401, """{"codigo":"SEM_SESSAO","mensagem":"Sessão expirada."}""") }
        // Act
        model.atualizar()
        // Assert
        assertNull(sessoes.sessao.value)
        assertNotNull(model.estado.value.erro)
        assertEquals(1, api.pesquisas)
    }
}
