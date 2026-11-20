package pt.ipp.estg.dockin.ui.features.operador.movimento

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
import pt.ipp.estg.dockin.core.network.*
import pt.ipp.estg.dockin.data.remote.dto.*
import pt.ipp.estg.dockin.data.repository.OperacoesRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import retrofit2.Response

@OptIn(ExperimentalCoroutinesApi::class)
class MovimentoStockViewModelTest {
    private val api = MovimentosApiFalsa()
    private val sessoes = SessaoRepository(ApiFalsa())
    private val repo = OperacoesRepository(api, sessoes)
    private val posicao = PesquisaExistenciaDto(
        "30", "1", "101", "A", true, "5", "Óleo", "302", "L1", null, "Litro", "1.200", "9007199254740993",
    )

    @Before
    fun preparar() {
        Dispatchers.setMain(UnconfinedTestDispatcher())
        runTest { sessoes.autenticar("operador@dockin.local", "segredo") }
    }

    @After
    fun limpar() = Dispatchers.resetMain()

    private fun formulario(tipo: TipoRegisto, quantidade: String, unidade: String = "Litro") =
        MovimentoStockViewModel(tipo, repo).apply {
            selecionar(posicao.copy(unidade = unidade))
            alterarQuantidade(quantidade)
        }

    @Test
    fun `TC-UT-MOB-STK-061 saida apresenta o saldo confirmado`() {
        // Arrange
        val model = formulario(TipoRegisto.Saida, "0,001")
        api.respostaMovimento = { Response.success(MOVIMENTO_ENTRADA.copy(tipo = "Saida", quantidadeResultante = "1.199")) }

        // Act
        model.registar()

        // Assert
        assertEquals(RegistarSaidaDto("101", "302", "0.001"), api.saidaRecebida)
        assertEquals("Bearer token-123", api.autorizacaoRecebida)
        assertEquals("1.199", model.estado.value.comprovativo?.quantidadeResultante)
    }

    @Test
    fun `TC-UT-MOB-STK-062 saida acima do saldo e recusada`() {
        // Arrange
        val model = formulario(TipoRegisto.Saida, "1,201")

        // Act
        model.registar()

        // Assert
        assertTrue(model.estado.value.erro!!.contains("superior"))
        assertNull(api.saidaRecebida)
    }

    @Test
    fun `TC-UT-MOB-STK-063 caixas nao admitem fracao`() {
        // Arrange
        val model = formulario(TipoRegisto.Saida, "0,1", "Caixa")

        // Act
        model.registar()

        // Assert
        assertNull(api.saidaRecebida)
        assertTrue(model.estado.value.erro!!.contains("decimais"))
    }

    @Test
    fun `TC-UT-MOB-STK-064 ajuste exige justificacao`() {
        // Arrange
        val model = formulario(TipoRegisto.Ajuste, "0")
        model.alterarJustificacao("  ")

        // Act
        model.registar()

        // Assert
        assertNull(api.ajusteRecebido)
        assertTrue(model.estado.value.erro!!.contains("justificação"))
    }

    @Test
    fun `TC-UT-MOB-STK-065 contagem zero preserva versao observada`() {
        // Arrange
        val model = formulario(TipoRegisto.Ajuste, "0")
        model.alterarJustificacao(" Contagem física ")
        api.respostaMovimento = { Response.success(MOVIMENTO_ENTRADA.copy(tipo = "Ajuste", quantidadeResultante = "0")) }

        // Act
        model.registar()

        // Assert
        assertEquals(RegistarAjusteDto("101", "302", "0", "Contagem física", posicao.versao), api.ajusteRecebido)
        assertEquals("0", model.estado.value.comprovativo?.quantidadeResultante)
    }

    @Test
    fun `TC-UT-MOB-STK-066 ajuste recusa contagem igual`() {
        // Arrange
        val model = formulario(TipoRegisto.Ajuste, "1,2")
        model.alterarJustificacao("Contagem")

        // Act
        model.registar()

        // Assert
        assertNull(api.ajusteRecebido)
        assertTrue(model.estado.value.erro!!.contains("diferente"))
    }

    @Test
    fun `TC-UT-MOB-STK-067 conflito obriga a consultar antes de repetir`() {
        // Arrange
        val model = formulario(TipoRegisto.Ajuste, "2")
        model.alterarJustificacao("Contagem")
        api.respostaMovimento = { respostaDeErro(409, """{"codigo":"VERSAO_STOCK_DIVERGENTE","mensagem":"Versão desatualizada."}""") }

        // Act
        model.registar()

        // Assert
        assertTrue(model.estado.value.consultarNovamente)
        assertNull(model.estado.value.comprovativo)
        assertTrue(model.estado.value.erro!!.contains("Volte a consultar"))
    }

    @Test
    fun `TC-UT-MOB-STK-071 conflito impede novo pedido sem consulta`() {
        // Arrange — simular um conflito anterior para preparar o estado bloqueado.
        val model = formulario(TipoRegisto.Ajuste, "2")
        model.alterarJustificacao("Contagem")
        var pedidos = 0
        api.respostaMovimento = {
            pedidos++
            respostaDeErro(409, """{"codigo":"VERSAO_STOCK_DIVERGENTE","mensagem":"Versão desatualizada."}""")
        }
        model.registar()

        // Act
        model.registar()

        // Assert
        assertEquals(1, pedidos)
        assertTrue(model.estado.value.consultarNovamente)
        assertNull(model.estado.value.comprovativo)
    }

}
