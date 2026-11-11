package pt.ipp.estg.dockin.ui.features.operador.entrada

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.UnconfinedTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.core.network.MovimentosApiFalsa
import pt.ipp.estg.dockin.core.network.respostaDeErro
import pt.ipp.estg.dockin.data.repository.OperacoesRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository

// Testes do EntradaStockViewModel, um por cenário dos critérios de aceitação da I059:
// campos em falta, lote existente e lote novo, comprovativo com a quantidade resultante,
// conflito de versão e mensagens de erro da API.
@OptIn(ExperimentalCoroutinesApi::class)
class EntradaStockViewModelTest {
    private val api = MovimentosApiFalsa()
    private val sessoes = SessaoRepository(ApiFalsa())
    private lateinit var viewModel: EntradaStockViewModel

    @Before
    fun preparar() {
        // O ViewModel trabalha na thread principal do Android; nos testes usa-se uma a fingir.
        Dispatchers.setMain(UnconfinedTestDispatcher())
        runTest { sessoes.autenticar("operador@dockin.local", "segredo") }
        viewModel = EntradaStockViewModel(OperacoesRepository(api, sessoes))
    }

    @After
    fun limpar() {
        Dispatchers.resetMain()
    }

    private fun preencherLoteExistente(quantidade: String = "2,5") {
        viewModel.alterarLocalizacaoId("101")
        viewModel.alterarQuantidade(quantidade)
        viewModel.alterarLoteId("450")
    }

    private fun preencherLoteNovo(referencia: String) {
        viewModel.alterarLocalizacaoId("101")
        viewModel.alterarQuantidade("1")
        viewModel.escolherModo(ModoLote.Novo)
        viewModel.alterarArtigoId("5")
        viewModel.alterarReferenciaLote(referencia)
    }

    @Test
    fun `sem localizacao nao chama a API`() {
        viewModel.registar()

        assertEquals("Indique a localização.", viewModel.estado.value.mensagemErro)
        assertEquals(0, api.pedidosEntrada)
    }

    @Test
    fun `lote novo sem referencia nao chama a API`() {
        preencherLoteNovo(referencia = "")

        viewModel.registar()

        assertEquals("Indique a referência do lote novo.", viewModel.estado.value.mensagemErro)
        assertEquals(0, api.pedidosEntrada)
    }

    @Test
    fun `entrada valida mostra o comprovativo com a quantidade resultante`() {
        preencherLoteExistente()

        viewModel.registar()

        assertEquals("2.5", api.entradaRecebida!!.quantidade)
        assertEquals("55.000", viewModel.estado.value.comprovativo!!.quantidadeResultante)
        assertFalse(viewModel.estado.value.aEnviar)
    }

    @Test
    fun `lote novo envia artigo, referencia e validade`() {
        preencherLoteNovo(referencia = " LOTE-X1 ")
        viewModel.alterarValidade("2027-01-30")

        viewModel.registar()

        val novoLote = api.entradaRecebida!!.novoLote!!
        assertEquals("5", novoLote.artigoId)
        assertEquals("LOTE-X1", novoLote.referencia)
        assertEquals("2027-01-30", novoLote.validade)
    }

    @Test
    fun `conflito de versao pede para voltar a consultar`() {
        api.respostaEntrada = {
            respostaDeErro(409, """{"codigo":"VERSAO_STOCK_DIVERGENTE","mensagem":"Versão divergente."}""")
        }
        preencherLoteExistente()

        viewModel.registar()

        val estado = viewModel.estado.value
        assertTrue(estado.conflitoVersao)
        assertTrue(estado.mensagemErro!!.contains("Volte a consultar"))
        assertNull(estado.comprovativo)
    }

    @Test
    fun `erros de validacao da API aparecem com a mensagem recebida`() {
        api.respostaEntrada = {
            respostaDeErro(400, """{"codigo":"PEDIDO_INVALIDO","mensagem":"A quantidade não respeita a unidade."}""")
        }
        preencherLoteExistente(quantidade = "1.5")

        viewModel.registar()

        assertEquals("A quantidade não respeita a unidade.", viewModel.estado.value.mensagemErro)
        assertFalse(viewModel.estado.value.conflitoVersao)
    }

    @Test
    fun `nova entrada limpa o formulario e o comprovativo`() {
        preencherLoteExistente()
        viewModel.registar()

        viewModel.novaEntrada()

        assertEquals(EntradaStockEstado(), viewModel.estado.value)
    }
}
