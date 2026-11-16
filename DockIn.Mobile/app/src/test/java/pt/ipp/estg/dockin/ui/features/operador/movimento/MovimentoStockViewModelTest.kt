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
        val model = formulario(TipoRegisto.Saida, "0,001")
        api.respostaMovimento = { Response.success(MOVIMENTO_ENTRADA.copy(tipo = "Saida", quantidadeResultante = "1.199")) }
        model.registar()
        assertEquals(RegistarSaidaDto("101", "302", "0.001"), api.saidaRecebida)
        assertEquals("Bearer token-123", api.autorizacaoRecebida)
        assertEquals("1.199", model.estado.value.comprovativo?.quantidadeResultante)
    }

    @Test
    fun `TC-UT-MOB-STK-062 saida acima do saldo e recusada`() {
        val model = formulario(TipoRegisto.Saida, "1,201")
        model.registar()
        assertTrue(model.estado.value.erro!!.contains("superior"))
        assertNull(api.saidaRecebida)
    }

    @Test
    fun `TC-UT-MOB-STK-063 caixas nao admitem fracao`() {
        val model = formulario(TipoRegisto.Saida, "0,1", "Caixa")
        model.registar()
        assertNull(api.saidaRecebida)
        assertTrue(model.estado.value.erro!!.contains("decimais"))
    }

    @Test
    fun `TC-UT-MOB-STK-064 ajuste exige justificacao`() {
        val model = formulario(TipoRegisto.Ajuste, "0")
        model.alterarJustificacao("  ")
        model.registar()
        assertNull(api.ajusteRecebido)
        assertTrue(model.estado.value.erro!!.contains("justificação"))
    }

    @Test
    fun `TC-UT-MOB-STK-065 contagem zero preserva versao observada`() {
        val model = formulario(TipoRegisto.Ajuste, "0")
        model.alterarJustificacao(" Contagem física ")
        api.respostaMovimento = { Response.success(MOVIMENTO_ENTRADA.copy(tipo = "Ajuste", quantidadeResultante = "0")) }
        model.registar()
        assertEquals(RegistarAjusteDto("101", "302", "0", "Contagem física", posicao.versao), api.ajusteRecebido)
        assertEquals("0", model.estado.value.comprovativo?.quantidadeResultante)
    }

    @Test
    fun `TC-UT-MOB-STK-066 ajuste recusa contagem igual`() {
        val model = formulario(TipoRegisto.Ajuste, "1,2")
        model.alterarJustificacao("Contagem")
        model.registar()
        assertNull(api.ajusteRecebido)
        assertTrue(model.estado.value.erro!!.contains("diferente"))
    }

    @Test
    fun `TC-UT-MOB-STK-068 contagem fora do intervalo ou da precisao nao e enviada`() {
        for (quantidade in listOf("-1", "0,0001", "1000000000000000")) {
            val model = formulario(TipoRegisto.Ajuste, quantidade)
            model.alterarJustificacao("Contagem")
            model.registar()
            assertNotNull(quantidade, model.estado.value.erro)
            assertNull(api.ajusteRecebido)
        }
    }

    @Test
    fun `TC-UT-MOB-STK-067 conflito obriga a consultar antes de repetir`() {
        val model = formulario(TipoRegisto.Ajuste, "2")
        model.alterarJustificacao("Contagem")
        api.respostaMovimento = { respostaDeErro(409, """{"codigo":"VERSAO_STOCK_DIVERGENTE","mensagem":"Versão desatualizada."}""") }
        model.registar()
        assertTrue(model.estado.value.consultarNovamente)
        assertNull(model.estado.value.comprovativo)
        api.ajusteRecebido = null
        model.registar()
        assertNull(api.ajusteRecebido)
    }
}
