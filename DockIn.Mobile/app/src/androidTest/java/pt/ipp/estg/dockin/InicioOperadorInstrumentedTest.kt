package pt.ipp.estg.dockin

import androidx.compose.ui.test.SemanticsMatcher
import androidx.compose.ui.test.assertIsDisplayed
import androidx.compose.ui.test.hasAnySibling
import androidx.compose.ui.test.hasText
import androidx.compose.ui.test.junit4.createAndroidComposeRule
import androidx.compose.ui.test.onAllNodesWithTag
import androidx.compose.ui.test.onNodeWithContentDescription
import androidx.compose.ui.test.onNodeWithTag
import androidx.compose.ui.test.performClick
import androidx.compose.ui.test.performScrollTo
import androidx.compose.ui.test.performScrollToNode
import androidx.compose.ui.test.performTextReplacement
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import kotlinx.coroutines.runBlocking
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotEquals
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import pt.ipp.estg.dockin.data.remote.dto.PesquisaExistenciaDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarSaidaDto
import pt.ipp.estg.dockin.data.remote.retrofit.RetrofitHelper
import pt.ipp.estg.dockin.di.Dependencias

// Ecrã inicial do Operador na aplicação completa, com a navegação e a API reais.
@RunWith(AndroidJUnit4::class)
class InicioOperadorInstrumentedTest {
    @get:Rule(order = 0)
    val regra = createAndroidComposeRule<MainActivity>()

    @get:Rule(order = 1)
    val capturas = CapturaFalha()

    @Before
    fun preparar() {
        assertEquals("true", InstrumentationRegistry.getArguments().getString("ambienteDescartavel"))
        runBlocking { Dependencias.sessaoRepository.terminarSessao() }
        aguardar("identificacao")
    }

    @After
    fun limpar() { runBlocking { Dependencias.sessaoRepository.terminarSessao() } }

    private fun aguardar(etiqueta: String) {
        regra.waitUntil(15_000) {
            regra.onAllNodesWithTag(etiqueta).fetchSemanticsNodes(atLeastOneRootRequired = false).isNotEmpty()
        }
    }

    private fun entrar() {
        regra.onNodeWithTag("identificacao").performTextReplacement("operador.mobile@dockin.test")
        regra.onNodeWithTag("palavra-passe").performTextReplacement("MobileTeste!2026")
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        aguardar("operador-lista")
    }

    private fun abrirArea(area: String) {
        regra.onNodeWithContentDescription("Abrir menu de navegação").performClick()
        regra.onNodeWithTag("menu-$area").performClick()
    }

    // Quantidade no mesmo cartão do lote: os outros cartões podem ter a mesma quantidade.
    private fun quantidadeDe(existencia: PesquisaExistenciaDto): SemanticsMatcher =
        hasText("Quantidade: ${existencia.quantidade} ${existencia.unidade}") and
            hasAnySibling(hasText("Lote: ${existencia.referenciaLote}"))

    private fun encontrarNoInicio(elemento: SemanticsMatcher): Boolean =
        runCatching { regra.onNodeWithTag("operador-lista").performScrollToNode(elemento) }.isSuccess

    // O pedido à API é assíncrono: repete a procura até os dados chegarem ao ecrã.
    private fun verificarNoInicio(existencia: PesquisaExistenciaDto) {
        val quantidade = quantidadeDe(existencia)
        regra.waitUntil(15_000) { encontrarNoInicio(quantidade) }
        regra.onNode(quantidade).assertIsDisplayed()
    }

    private fun consultar(pesquisa: String) = runBlocking {
        Dependencias.inventarioRepository.pesquisarExistencias(pesquisa).itens
    }

    @Test
    fun `TC-ST-MOB-STK-090_abrir_inicio_apresenta_so_os_tres_primeiros_itens_da_API`() {
        // Arrange
        regra.onNodeWithTag("identificacao").assertIsDisplayed()
        // Act
        entrar()
        // Assert
        val existencias = consultar("")
        verificarNoInicio(existencias[0])
        verificarNoInicio(existencias[1])
        verificarNoInicio(existencias[2])
        assertTrue(!encontrarNoInicio(hasText("Lote: ${existencias[3].referenciaLote}")))
    }

    // O lote 201 faz parte do resumo e não é usado por mais nenhum teste.
    @Test
    fun `TC-ST-MOB-STK-091_voltar_ao_inicio_apos_saida_apresenta_o_saldo_atualizado`() {
        // Arrange
        entrar()
        val anterior = consultar("MOB-LOTE-201").single()
        verificarNoInicio(anterior)
        abrirArea("Articles")
        aguardar("pesquisa-artigos")
        runBlocking {
            Dependencias.operacoesRepository.registarSaida(
                RegistarSaidaDto(anterior.localizacaoId, anterior.loteId, "1"),
            )
        }
        // Act
        abrirArea("OperatorHome")
        // Assert
        val atual = consultar("MOB-LOTE-201").single()
        assertNotEquals(anterior.quantidade, atual.quantidade)
        verificarNoInicio(atual)
    }

    @Test
    fun `TC-ST-MOB-ACC-090_voltar_ao_inicio_com_sessao_revogada_regressa_ao_acesso`() {
        // Arrange
        entrar()
        verificarNoInicio(consultar("").first())
        abrirArea("Articles")
        aguardar("artigos-total")
        val token = Dependencias.sessaoRepository.sessao.value!!.token
        runBlocking { RetrofitHelper.api.terminarSessao("Bearer $token").also { assertEquals(204, it.code()) } }
        // Act
        abrirArea("OperatorHome")
        // Assert
        aguardar("identificacao")
        regra.onNodeWithContentDescription("Terminar sessão").assertDoesNotExist()
    }
}
