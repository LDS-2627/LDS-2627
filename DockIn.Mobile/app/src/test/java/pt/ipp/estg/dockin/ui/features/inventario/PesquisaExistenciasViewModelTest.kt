package pt.ipp.estg.dockin.ui.features.inventario

import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.UnconfinedTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.*
import org.junit.Before
import org.junit.Test
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.core.network.respostaDeErro
import pt.ipp.estg.dockin.data.remote.dto.PaginaExistenciasDto
import pt.ipp.estg.dockin.data.remote.dto.PesquisaExistenciaDto
import pt.ipp.estg.dockin.data.remote.retrofit.InventarioApi
import pt.ipp.estg.dockin.data.repository.InventarioRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import retrofit2.Response
import java.io.IOException

internal class InventarioFalso : InventarioApi {
    var pesquisas = 0
    var termoRecebido: String? = null
    var paginaRecebida: Int? = null
    var autorizacaoRecebida: String? = null
    var respostaPesquisa: suspend () -> Response<PaginaExistenciasDto> = {
        Response.success(PaginaExistenciasDto(emptyList(), 1, 10, 0))
    }

    override suspend fun pesquisarExistencias(
        autorizacao: String, pesquisa: String, pagina: Int, tamanho: Int,
    ): Response<PaginaExistenciasDto> {
        pesquisas++
        termoRecebido = pesquisa
        paginaRecebida = pagina
        autorizacaoRecebida = autorizacao
        return respostaPesquisa()
    }
}

@OptIn(ExperimentalCoroutinesApi::class)
class PesquisaExistenciasViewModelTest {
    private lateinit var api: InventarioFalso
    private lateinit var sessoes: SessaoRepository
    private lateinit var repository: InventarioRepository
    private lateinit var model: PesquisaExistenciasViewModel

    @Before
    fun preparar() = runTest {
        Dispatchers.setMain(UnconfinedTestDispatcher(testScheduler))
        api = InventarioFalso()
        sessoes = SessaoRepository(ApiFalsa())
        sessoes.autenticar("operador@dockin.local", "segredo")
        repository = InventarioRepository(api, sessoes)
        model = PesquisaExistenciasViewModel(repository)
    }

    @After
    fun limpar() { Dispatchers.resetMain() }

    private fun existencia() = PesquisaExistenciaDto(
        "9007199254740993", "2", "5", "C01", true, "4", "Luvas", "6", "L-01",
        null, "Unidade", "10.000", "0",
    )

    @Test
    fun `TC-UT-MOB-STK-027 pesquisar envia o texto sem espacos e a autorizacao da sessao`() {
        // Arrange
        api.respostaPesquisa = { Response.success(PaginaExistenciasDto(listOf(existencia()), 1, 10, 1)) }
        // Act
        model.pesquisar(" C01 ")
        // Assert
        assertEquals("C01", api.termoRecebido)
        assertEquals("Bearer token-123", api.autorizacaoRecebida)
        assertEquals("9007199254740993", model.estado.value.resultados.single().stockLocalizacaoId)
        assertEquals("10.000", model.estado.value.resultados.single().quantidade)
    }

    @Test
    fun `TC-UT-MOB-STK-028 pesquisar numero trata o numero como texto`() {
        // Arrange
        val termo = "5"
        // Act
        model.pesquisar(termo)
        // Assert
        assertEquals(termo, api.termoRecebido)
        assertEquals(1, api.pesquisas)
    }

    @Test
    fun `TC-UT-MOB-STK-030 paginar mantem o termo da pesquisa anterior`() {
        // Arrange
        model.pesquisar(" luvas ")
        api.respostaPesquisa = { Response.success(PaginaExistenciasDto(listOf(existencia()), 2, 10, 11)) }
        // Act
        model.irParaPagina(2)
        // Assert
        assertEquals("luvas", api.termoRecebido)
        assertEquals(2, api.paginaRecebida)
        assertEquals(2, model.estado.value.numeroPagina)
        assertEquals(11L, model.estado.value.total)
    }

    @Test
    fun `TC-UT-MOB-STK-031 pesquisa sem resultados conclui com lista vazia e sem erro`() {
        // Arrange
        val termo = "nao-existe"
        // Act
        model.pesquisar(termo)
        // Assert
        assertTrue(model.estado.value.pesquisaConcluida)
        assertTrue(model.estado.value.resultados.isEmpty())
        assertNull(model.estado.value.erro)
        assertFalse(model.estado.value.aCarregar)
    }

    @Test
    fun `TC-UT-MOB-ERR-022 atualizar pesquisa apos falha repete termo e pagina`() {
        // Arrange
        api.respostaPesquisa = { throw IOException() }
        model.pesquisar("C01", 2)
        api.respostaPesquisa = { Response.success(PaginaExistenciasDto(emptyList(), 2, 10, 0)) }
        // Act
        model.atualizar()
        // Assert
        assertEquals("C01", api.termoRecebido)
        assertEquals(2, api.paginaRecebida)
        assertEquals(2, api.pesquisas)
        assertNull(model.estado.value.erro)
        assertTrue(model.estado.value.pesquisaConcluida)
    }

    @Test
    fun `TC-UT-MOB-ACC-022 pesquisar com sessao revogada limpa a sessao`() {
        // Arrange
        api.respostaPesquisa = { respostaDeErro(401, """{"codigo":"SEM_SESSAO","mensagem":"Sessão expirada."}""") }
        // Act
        model.pesquisar("C01")
        // Assert
        assertNull(sessoes.sessao.value)
        assertNotNull(model.estado.value.erro)
    }

    @Test
    fun `TC-UT-MOB-STK-033 pesquisar durante pedido em curso nao duplica o pedido`() {
        // Arrange
        val pendente = CompletableDeferred<Response<PaginaExistenciasDto>>()
        api.respostaPesquisa = { pendente.await() }
        model.pesquisar("C01")
        // Act
        model.pesquisar("C02")
        // Assert
        assertEquals(1, api.pesquisas)
        assertEquals("C01", api.termoRecebido)
        assertTrue(model.estado.value.aCarregar)

        pendente.complete(Response.success(PaginaExistenciasDto(emptyList(), 1, 10, 0)))
        assertFalse(model.estado.value.aCarregar)
    }

    @Test
    fun `TC-UT-MOB-ERR-023 pesquisar com erro interno oculta detalhe do servidor`() {
        // Arrange
        api.respostaPesquisa = { respostaDeErro(500, """{"codigo":"INTERNO","mensagem":"password=segredo"}""") }
        // Act
        model.pesquisar("C01")
        // Assert
        assertFalse(model.estado.value.erro!!.contains("segredo"))
        assertNotNull(sessoes.sessao.value)
        assertEquals(1, api.pesquisas)
    }

    @Test
    fun `TC-UT-MOB-ERR-024 resposta sem corpo apresenta erro e permite repetir`() {
        // Arrange
        api.respostaPesquisa = { Response.success(null) }
        // Act
        model.pesquisar("C01")
        // Assert
        assertEquals("O servidor devolveu uma resposta inválida.", model.estado.value.erro)
        assertFalse(model.estado.value.pesquisaConcluida)
        assertEquals(1, api.pesquisas)
    }

    @Test
    fun `TC-UT-MOB-ACC-023 pesquisar sem sessao nao envia pedidos`() = runTest {
        // Arrange
        sessoes.terminarSessao()
        // Act
        model.pesquisar("C01")
        // Assert
        assertEquals(0, api.pesquisas)
        assertEquals("Inicie sessão para continuar.", model.estado.value.erro)
    }

    @Test
    fun `TC-UT-MOB-ERR-025 cancelamento de corrotina propaga sem converter em erro API`() = runTest {
        // Arrange
        api.respostaPesquisa = { throw CancellationException("Pedido cancelado") }
        // Act
        val resultado = runCatching { repository.pesquisarExistencias("C01") }
        // Assert
        assertTrue(resultado.exceptionOrNull() is CancellationException)
        assertNotNull(sessoes.sessao.value)
        assertEquals(1, api.pesquisas)
    }
}
