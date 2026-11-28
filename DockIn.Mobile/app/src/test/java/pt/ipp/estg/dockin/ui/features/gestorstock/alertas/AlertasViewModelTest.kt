package pt.ipp.estg.dockin.ui.features.gestorstock.alertas

import com.google.gson.Gson
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.UnconfinedTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Before
import org.junit.Test
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.core.network.respostaDeErro
import pt.ipp.estg.dockin.data.remote.dto.PaginaStockBaixoDto
import pt.ipp.estg.dockin.data.remote.dto.PaginaValidadesDto
import pt.ipp.estg.dockin.data.repository.AlertasRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import retrofit2.Response
import java.io.IOException

@OptIn(ExperimentalCoroutinesApi::class)
class AlertasViewModelTest {
    private lateinit var api: AlertasFalsos
    private lateinit var sessoes: SessaoRepository
    private lateinit var repository: AlertasRepository
    private lateinit var model: AlertasViewModel<PaginaStockBaixoDto>

    @Before
    fun preparar() = runTest {
        Dispatchers.setMain(UnconfinedTestDispatcher(testScheduler))
        api = AlertasFalsos()
        sessoes = SessaoRepository(ApiFalsa())
        sessoes.autenticar("gestor@dockin.local", "segredo")
        repository = AlertasRepository(api, sessoes)
        model = AlertasViewModel(repository::consultarStockBaixo)
    }

    @After
    fun limpar() { Dispatchers.resetMain() }

    @Test
    fun `TC-UT-MOB-STK-082 pesquisar envia o texto sem espacos e a autorizacao da sessao`() {
        // Arrange
        val termo = " DeTeR "
        // Act
        model.pesquisar(termo)
        // Assert
        assertEquals("DeTeR", api.pesquisaRecebida)
        assertEquals(1, api.paginaRecebida)
        assertEquals("Bearer token-123", api.autorizacaoRecebida)
        assertEquals(1, api.pedidos)
    }

    @Test
    fun `TC-UT-MOB-STK-083 alerta de stock baixo preserva ID total e minimo exatos`() {
        // Arrange — resposta por omissão
        // Act
        model.atualizar()
        // Assert
        val alerta = model.estado.value.pagina!!.itens.single()
        assertEquals("9007199254740993", alerta.artigoId)
        assertEquals("4.999", alerta.totalDisponivel)
        assertEquals("5.000", alerta.nivelMinimoStock)
    }

    @Test
    fun `TC-UT-MOB-STK-084 consultar validades conserva a politica do servidor`() {
        // Arrange
        val validades = AlertasViewModel(repository::consultarValidades)
        // Act
        validades.atualizar()
        // Assert
        assertEquals("2026-11-23", validades.estado.value.pagina!!.dataReferencia)
        assertEquals(30, validades.estado.value.pagina!!.antecedenciaDias)
        assertNull(validades.estado.value.erro)
    }

    @Test
    fun `TC-UT-MOB-STK-085 converter validades do contrato preserva valores e estado expirado`() {
        // Arrange
        val json = """{"itens":[{"loteId":"9007199254740993","artigoId":"4","nomeArtigo":"Iogurte",
            "referenciaLote":"L1","validade":"2026-11-22","armazemId":"2","localizacaoId":"7",
            "codigoLocalizacao":"A01","unidade":"Litro","quantidade":"2.500","expirado":true}],
            "numeroPagina":1,"tamanhoPagina":10,"total":"1","dataReferencia":"2026-11-23",
            "antecedenciaDias":30,"incluirExpirados":true,"incluirQuantidadeZero":false}"""
        // Act
        val pagina = Gson().fromJson(json, PaginaValidadesDto::class.java)
        // Assert
        assertEquals("9007199254740993", pagina.itens.single().loteId)
        assertEquals("2.500", pagina.itens.single().quantidade)
        assertEquals(true, pagina.itens.single().expirado)
        assertEquals(1L, pagina.total)
    }

    @Test
    fun `TC-UT-MOB-STK-086 mudar de pagina mantem o termo da pesquisa`() {
        // Arrange
        model.pesquisar("deter")
        api.respostaStockBaixo = { Response.success(paginaStockBaixo(2, 11)) }
        // Act
        model.irParaPagina(2)
        // Assert
        assertEquals("deter", api.pesquisaRecebida)
        assertEquals(2, model.estado.value.numeroPagina)
        assertEquals(11L, model.estado.value.pagina!!.total)
    }

    @Test
    fun `TC-UT-MOB-STK-087 pagina que ficou sem alertas volta a primeira`() {
        // Arrange
        api.respostaStockBaixo = {
            api.respostaStockBaixo = { Response.success(paginaStockBaixo()) }
            Response.success(PaginaStockBaixoDto(emptyList(), 2, 10, 1))
        }
        // Act
        model.irParaPagina(2)
        // Assert
        assertEquals(1, api.paginaRecebida)
        assertEquals(2, api.pedidos)
        assertEquals(1, model.estado.value.numeroPagina)
    }

    @Test
    fun `TC-UT-MOB-STK-088 pesquisar durante pedido em curso nao duplica o pedido`() {
        // Arrange
        val pendente = CompletableDeferred<Response<PaginaStockBaixoDto>>()
        api.respostaStockBaixo = { pendente.await() }
        model.pesquisar("primeiro")
        // Act
        model.pesquisar("segundo")
        // Assert
        assertEquals(1, api.pedidos)
        assertEquals("primeiro", model.estado.value.pesquisa)
        pendente.complete(Response.success(paginaStockBaixo()))
    }

    @Test
    fun `TC-UT-MOB-STK-089 falha retira os alertas anteriores`() {
        // Arrange
        model.atualizar()
        api.respostaStockBaixo = { throw IOException() }
        // Act
        model.atualizar()
        // Assert
        assertNull(model.estado.value.pagina)
        assertEquals("Não foi possível contactar o servidor.", model.estado.value.erro)
    }

    @Test
    fun `TC-UT-MOB-ERR-080 atualizar apos falha repete termo e pagina e recupera`() {
        // Arrange
        api.respostaStockBaixo = { throw IOException() }
        model.pesquisar("deter")
        model.irParaPagina(2)
        api.respostaStockBaixo = { Response.success(paginaStockBaixo(2, 11)) }
        // Act
        model.atualizar()
        // Assert
        assertEquals("deter", api.pesquisaRecebida)
        assertEquals(2, api.paginaRecebida)
        assertNull(model.estado.value.erro)
        assertNotNull(model.estado.value.pagina)
    }

    @Test
    fun `TC-UT-MOB-ERR-081 recusa de acesso mostra o problema da API e mantem a sessao`() {
        // Arrange
        api.respostaStockBaixo = { respostaDeErro(403, """{"codigo":"ACESSO_NEGADO","mensagem":"Sem permissão."}""") }
        // Act
        model.atualizar()
        // Assert
        assertEquals("Sem permissão.", model.estado.value.erro)
        assertNotNull(sessoes.sessao.value)
    }

    @Test
    fun `TC-UT-MOB-ACC-080 sessao revogada limpa a sessao local`() {
        // Arrange
        api.respostaStockBaixo = { respostaDeErro(401, """{"codigo":"SEM_SESSAO","mensagem":"Sessão expirada."}""") }
        // Act
        model.atualizar()
        // Assert
        assertNull(sessoes.sessao.value)
    }

    @Test
    fun `TC-UT-MOB-ACC-081 sem sessao nao envia pedidos`() = runTest {
        // Arrange
        sessoes.terminarSessao()
        // Act
        model.atualizar()
        // Assert
        assertEquals(0, api.pedidos)
        assertEquals("Inicie sessão para continuar.", model.estado.value.erro)
    }
}
