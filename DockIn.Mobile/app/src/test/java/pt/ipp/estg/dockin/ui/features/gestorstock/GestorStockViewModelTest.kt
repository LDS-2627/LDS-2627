package pt.ipp.estg.dockin.ui.features.gestorstock

import com.google.gson.Gson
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
import pt.ipp.estg.dockin.data.remote.dto.ExistenciaDto
import pt.ipp.estg.dockin.data.remote.dto.LocalizacaoExistenciasDto
import pt.ipp.estg.dockin.data.remote.retrofit.GestorStockApi
import pt.ipp.estg.dockin.data.repository.GestorStockRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import retrofit2.Response
import java.io.IOException

internal class ConsultaFalsa : GestorStockApi {
    var pedidos = 0
    var idRecebido: String? = null
    var autorizacaoRecebida: String? = null
    var resposta: suspend () -> Response<LocalizacaoExistenciasDto> = { Response.success(localizacao()) }

    override suspend fun consultarExistencias(autorizacao: String, localizacaoId: String): Response<LocalizacaoExistenciasDto> {
        pedidos++
        idRecebido = localizacaoId
        autorizacaoRecebida = autorizacao
        return resposta()
    }
}

internal fun localizacao() = LocalizacaoExistenciasDto("9007199254740993", "2", "A01", "Prateleira", true, false, false, emptyList())

@OptIn(ExperimentalCoroutinesApi::class)
class GestorStockViewModelTest {
    private lateinit var api: ConsultaFalsa
    private lateinit var sessoes: SessaoRepository
    private lateinit var model: GestorStockViewModel

    @Before
    fun preparar() = runTest {
        Dispatchers.setMain(UnconfinedTestDispatcher(testScheduler))
        api = ConsultaFalsa()
        sessoes = SessaoRepository(ApiFalsa())
        sessoes.autenticar("gestor@dockin.local", "segredo")
        model = GestorStockViewModel(GestorStockRepository(api, sessoes))
    }

    @After
    fun limpar() { Dispatchers.resetMain() }

    @Test
    fun `TC-UT-MOB-STK-020 consultar com ID grande preserva o identificador e envia autorizacao`() {
        // Arrange
        val id = "9007199254740993"
        // Act
        model.consultar(" $id ")
        // Assert
        assertEquals(id, api.idRecebido)
        assertEquals("Bearer token-123", api.autorizacaoRecebida)
        assertEquals(1, api.pedidos)
        assertTrue(model.estado.value.consultado)
    }

    @Test
    fun `TC-UT-MOB-STK-021 consultar localizacao sem registos mostra ausencia de registos`() {
        // Arrange
        api.resposta = { Response.success(localizacao()) }
        // Act
        model.consultar("1")
        // Assert
        assertTrue(model.estado.value.resumo!!.contains("Sem registos"))
        assertTrue(model.estado.value.itens.isEmpty())
    }

    @Test
    fun `TC-UT-MOB-STK-022 consultar quantidade zero mantem o registo visivel`() {
        // Arrange
        val existencia = ExistenciaDto("3", "4", "Artigo", false, "5", "LOTE", null, "0", false, "Unidade", "0")
        api.resposta = { Response.success(localizacao().copy(temRegistos = true, existencias = listOf(existencia))) }
        // Act
        model.consultar("1")
        // Assert
        assertTrue(model.estado.value.resumo!!.contains("quantidade zero"))
        assertEquals(1, model.estado.value.itens.size)
        assertTrue(model.estado.value.itens.single().linhas.contains("Quantidade: 0 Unidade"))
    }

    @Test
    fun `TC-UT-MOB-STK-023 consultar durante pedido em curso nao duplica o pedido`() {
        // Arrange
        val pendente = CompletableDeferred<Response<LocalizacaoExistenciasDto>>()
        api.resposta = { pendente.await() }
        model.consultar("1")
        // Act
        model.consultar("2")
        // Assert
        assertEquals(1, api.pedidos)

        pendente.complete(Response.success(localizacao()))

    }

    @Test
    fun `TC-UT-MOB-ERR-020 consultar sem rede mostra erro e permite nova tentativa`() {
        // Arrange
        api.resposta = { throw IOException() }
        // Act
        model.consultar("1")
        // Assert
        assertEquals("Não foi possível contactar o servidor.", model.estado.value.erro)

        assertEquals(1, api.pedidos)
    }

    @Test
    fun `TC-UT-MOB-ERR-021 consultar localizacao inexistente mostra o problema da API`() {
        // Arrange
        api.resposta = { respostaDeErro(404, """{"codigo":"NAO_ENCONTRADA","mensagem":"Localização não encontrada."}""") }
        // Act
        model.consultar("1")
        // Assert
        assertEquals("Localização não encontrada.", model.estado.value.erro)
        assertNotNull(sessoes.sessao.value)
    }

    @Test
    fun `TC-UT-MOB-ACC-021 consultar com sessao revogada limpa a sessao local`() {
        // Arrange
        api.resposta = { respostaDeErro(401, """{"codigo":"SEM_SESSAO","mensagem":"Sessão expirada."}""") }
        // Act
        model.consultar("1")
        // Assert
        assertNull(sessoes.sessao.value)

    }

    @Test
    fun `TC-UT-MOB-STK-024 atualizar apos falha repete a mesma localizacao e recupera`() {
        // Arrange
        api.resposta = { throw IOException() }
        model.consultar("9")
        api.resposta = { Response.success(localizacao()) }
        // Act
        model.atualizar()
        // Assert
        assertEquals("9", api.idRecebido)
        assertEquals(2, api.pedidos)
        assertNull(model.estado.value.erro)
        assertTrue(model.estado.value.consultado)
    }

    @Test
    fun `TC-UT-MOB-STK-025 converter resposta numerica preserva IDs e quantidades exatas`() {
        // Arrange
        val json = """{"stockLocalizacaoId":9007199254740993,"artigoId":"4","nomeArtigo":"Óleo","artigoAtivo":true,"loteId":"5","referenciaLote":"L1","validade":null,"quantidade":999999999999999.999,"expirado":false,"unidade":"Litro","versao":"0"}"""
        // Act
        val resultado = Gson().fromJson(json, ExistenciaDto::class.java)
        // Assert
        assertEquals("9007199254740993", resultado.stockLocalizacaoId)
        assertEquals("999999999999999.999", resultado.quantidade)
    }

    @Test
    fun `TC-UT-MOB-STK-035 limpar durante consulta descarta resposta atrasada`() {
        // Arrange
        val pendente = CompletableDeferred<Response<LocalizacaoExistenciasDto>>()
        api.resposta = { pendente.await() }
        model.consultar("101")
        // Act
        model.limpar()
        // Assert
        assertEquals(GestorStockEstado(), model.estado.value)
        pendente.complete(Response.success(localizacao()))
        assertEquals(GestorStockEstado(), model.estado.value)
        assertEquals(1, api.pedidos)
    }
}
