package pt.ipp.estg.dockin.ui.features.inventario.artigos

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
import pt.ipp.estg.dockin.data.remote.dto.ArtigoDto
import pt.ipp.estg.dockin.data.remote.dto.PaginaArtigoDto
import pt.ipp.estg.dockin.data.repository.InventarioRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.ui.features.inventario.InventarioFalso
import retrofit2.Response
import java.io.IOException

@OptIn(ExperimentalCoroutinesApi::class)
class PesquisaArtigosViewModelTest {
    private lateinit var api: InventarioFalso
    private lateinit var sessoes: SessaoRepository
    private lateinit var model: PesquisaArtigosViewModel

    @Before
    fun preparar() = runTest {
        Dispatchers.setMain(UnconfinedTestDispatcher(testScheduler))
        api = InventarioFalso()
        sessoes = SessaoRepository(ApiFalsa())
        sessoes.autenticar("operador@dockin.local", "segredo")
        model = PesquisaArtigosViewModel(InventarioRepository(api, sessoes))
    }

    @After
    fun limpar() { Dispatchers.resetMain() }

    private fun artigo() = ArtigoDto(
        "9007199254740993", "Luvas", null, "Litro", true, "5.000", false,
    )

    @Test
    fun `TC-UT-MOB-ART-001 pesquisar envia o texto sem espacos e a autorizacao da sessao`() {
        // Arrange
        api.respostaArtigos = { Response.success(PaginaArtigoDto(1, 10, 1, listOf(artigo()))) }
        // Act
        model.pesquisar(" LuVaS ")
        // Assert
        assertEquals("LuVaS", api.termoArtigosRecebido)
        assertEquals("Bearer token-123", api.autorizacaoRecebida)
        assertEquals(1, api.consultasArtigos)
        assertEquals(0, api.pesquisas)
    }

    @Test
    fun `TC-UT-MOB-ART-002 resposta preserva ID e nivel minimo exatos e descricao nula`() {
        // Arrange
        api.respostaArtigos = { Response.success(PaginaArtigoDto(1, 10, 1, listOf(artigo()))) }
        // Act
        model.pesquisar("luvas")
        // Assert
        val resultado = model.estado.value.resultados.single()
        assertEquals("9007199254740993", resultado.id)
        assertEquals("5.000", resultado.nivelMinimoStock)
        assertNull(resultado.descricao)
        assertTrue(model.estado.value.pesquisaConcluida)
    }

    @Test
    fun `TC-UT-MOB-ART-003 paginar mantem o termo da pesquisa anterior`() {
        // Arrange
        model.pesquisar(" luvas ")
        api.respostaArtigos = { Response.success(PaginaArtigoDto(2, 10, 11, listOf(artigo()))) }
        // Act
        model.irParaPagina(2)
        // Assert
        assertEquals("luvas", api.termoArtigosRecebido)
        assertEquals(2, api.paginaRecebida)
        assertEquals(2, model.estado.value.numeroPagina)
        assertEquals(11L, model.estado.value.total)
    }

    @Test
    fun `TC-UT-MOB-ART-004 pesquisa sem resultados conclui com lista vazia e sem erro`() {
        // Arrange
        val termo = "nao-existe"
        // Act
        model.pesquisar(termo)
        // Assert
        assertTrue(model.estado.value.pesquisaConcluida)
        assertTrue(model.estado.value.resultados.isEmpty())
        assertNull(model.estado.value.erro)
    }

    @Test
    fun `TC-UT-MOB-ART-005 atualizar apos falha de rede repete termo e pagina`() {
        // Arrange
        api.respostaArtigos = { throw IOException() }
        model.pesquisar("luvas", 2)
        api.respostaArtigos = { Response.success(PaginaArtigoDto(2, 10, 0, emptyList())) }
        // Act
        model.atualizar()
        // Assert
        assertEquals("luvas", api.termoArtigosRecebido)
        assertEquals(2, api.paginaRecebida)
        assertEquals(2, api.consultasArtigos)
        assertNull(model.estado.value.erro)
        assertTrue(model.estado.value.pesquisaConcluida)
    }

    @Test
    fun `TC-UT-MOB-ART-006 pesquisar com sessao revogada limpa a sessao e mostra erro`() {
        // Arrange
        api.respostaArtigos = { respostaDeErro(401, """{"codigo":"SEM_SESSAO","mensagem":"Sessão expirada."}""") }
        // Act
        model.pesquisar("luvas")
        // Assert
        assertNull(sessoes.sessao.value)
        assertNotNull(model.estado.value.erro)
    }

    @Test
    fun `TC-UT-MOB-ART-007 pesquisar durante pedido em curso nao duplica o pedido`() {
        // Arrange
        val pendente = CompletableDeferred<Response<PaginaArtigoDto>>()
        api.respostaArtigos = { pendente.await() }
        model.pesquisar("luvas")
        // Act
        model.pesquisar("oleo")
        // Assert
        assertEquals(1, api.consultasArtigos)
        assertEquals("luvas", api.termoArtigosRecebido)

        pendente.complete(Response.success(PaginaArtigoDto(1, 10, 0, emptyList())))
    }

    @Test
    fun `TC-UT-MOB-ART-008 pesquisar sem sessao nao envia pedidos`() = runTest {
        // Arrange
        sessoes.terminarSessao()
        // Act
        model.pesquisar("luvas")
        // Assert
        assertEquals(0, api.consultasArtigos)
        assertEquals("Inicie sessão para continuar.", model.estado.value.erro)
    }
}
