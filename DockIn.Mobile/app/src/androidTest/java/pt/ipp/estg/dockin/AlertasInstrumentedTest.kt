package pt.ipp.estg.dockin

import androidx.compose.ui.test.assertIsDisplayed
import androidx.compose.ui.test.assertTextContains
import androidx.compose.ui.test.hasTestTag
import androidx.compose.ui.test.hasText
import androidx.compose.ui.test.junit4.createAndroidComposeRule
import androidx.compose.ui.test.onAllNodesWithTag
import androidx.compose.ui.test.onNodeWithContentDescription
import androidx.compose.ui.test.onNodeWithTag
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.performClick
import androidx.compose.ui.test.performScrollTo
import androidx.compose.ui.test.performScrollToNode
import androidx.compose.ui.test.performTextReplacement
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import kotlinx.coroutines.runBlocking
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Before
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import pt.ipp.estg.dockin.data.remote.retrofit.RetrofitHelper
import pt.ipp.estg.dockin.di.Dependencias

// Alertas do Gestor (F009, F010) com API e PostgreSQL reais. Dados: DadosMobile.sql.
@RunWith(AndroidJUnit4::class)
class AlertasInstrumentedTest {
    @get:Rule(order = 0)
    val regra = createAndroidComposeRule<MainActivity>()

    @get:Rule(order = 1)
    val capturas = CapturaFalha()

    @Before
    fun preparar() {
        assertEquals("true", InstrumentationRegistry.getArguments().getString("ambienteDescartavel"))
        runBlocking { Dependencias.sessaoRepository.terminarSessao() }
        aguardar("identificacao")
        regra.onNodeWithTag("identificacao").performTextReplacement("gestor.mobile@dockin.test")
        regra.onNodeWithTag("palavra-passe").performTextReplacement("MobileTeste!2026")
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        aguardar("localizacao-id")
    }

    @After
    fun limpar() { runBlocking { Dependencias.sessaoRepository.terminarSessao() } }

    private fun aguardar(etiqueta: String) {
        regra.waitUntil(15_000) {
            regra.onAllNodesWithTag(etiqueta).fetchSemanticsNodes(atLeastOneRootRequired = false).isNotEmpty()
        }
    }

    private fun abrir(area: String) {
        regra.onNodeWithContentDescription("Abrir menu de navegação").performClick()
        regra.onNodeWithTag("menu-$area").performClick()
        aguardar("alertas-total")
    }

    private fun pesquisar(termo: String) {
        regra.onNodeWithTag("pesquisa-alertas").performTextReplacement(termo)
        regra.onNodeWithTag("pesquisar-alertas").performClick()
        aguardar("alertas-total")
    }

    private fun mostrar(texto: String) {
        regra.onNodeWithTag("lista-alertas").performScrollToNode(hasText(texto))
        regra.onNodeWithText(texto).assertIsDisplayed()
    }

    @Test
    fun `TC-ST-MOB-STK-080_lotes_expirado_de_hoje_e_a_30_dias_geram_os_unicos_alertas_de_validade`() {
        // Arrange
        abrir("ExpiryAlerts")
        // Act
        pesquisar("MOB-VAL")
        // Assert
        regra.onNodeWithTag("alertas-total").assertTextContains("3 alertas")
        regra.onNodeWithTag("lista-alertas").performScrollToNode(hasTestTag("alertas-expirados"))
        mostrar("Lote: MOB-VAL-ONTEM")
        regra.onNodeWithTag("lista-alertas").performScrollToNode(hasTestTag("alertas-proximos"))
        mostrar("Lote: MOB-VAL-HOJE")
        mostrar("Lote: MOB-VAL-30")
    }

    @Test
    fun `TC-ST-MOB-STK-081_lote_expirado_nao_aparece_nos_proximos`() {
        // Arrange
        abrir("ExpiryAlerts")
        // Act
        pesquisar("MOB-VAL-ONTEM")
        // Assert
        aguardar("alertas-expirados")
        mostrar("Quantidade: 5 Unidade")
        regra.onNodeWithTag("alertas-proximos").assertDoesNotExist()
    }

    @Test
    fun `TC-ST-MOB-STK-082_lote_a_31_dias_nao_gera_alerta`() {
        // Arrange
        abrir("ExpiryAlerts")
        // Act
        pesquisar("MOB-VAL-31")
        // Assert
        aguardar("alertas-sem-resultados")
        regra.onNodeWithTag("alertas-total").assertTextContains("0 alertas")
    }

    @Test
    fun `TC-ST-MOB-STK-083_lote_com_quantidade_zero_nao_gera_alerta_de_validade`() {
        // Arrange
        abrir("ExpiryAlerts")
        // Act
        pesquisar("MOB-VAL-ZERO")
        // Assert
        aguardar("alertas-sem-resultados")
        regra.onNodeWithTag("alertas-total").assertTextContains("0 alertas")
    }

    @Test
    fun `TC-ST-MOB-STK-084_so_o_artigo_abaixo_do_minimo_gera_alerta_de_stock_baixo`() {
        // Arrange — iguais ao mínimo, acima dele e com mínimo zero também estão na base
        abrir("LowStockAlerts")
        // Act
        pesquisar("aLeRtA")
        // Assert
        regra.onNodeWithTag("alertas-total").assertTextContains("1 alertas")
        mostrar("Alerta Abaixo")
        mostrar("Total disponível: 9.999 Litro")
        regra.onNodeWithText("Nível mínimo: 10", substring = true).assertIsDisplayed()
    }

    @Test
    fun `TC-ST-MOB-ERR-003_pesquisar_alertas_com_sessao_revogada_regressa_ao_acesso`() {
        // Arrange
        abrir("LowStockAlerts")
        val token = Dependencias.sessaoRepository.sessao.value!!.token
        runBlocking { RetrofitHelper.api.terminarSessao("Bearer $token").also { assertEquals(204, it.code()) } }
        // Act
        regra.onNodeWithTag("pesquisar-alertas").performClick()
        // Assert
        aguardar("identificacao")
        regra.onNodeWithContentDescription("Terminar sessão").assertDoesNotExist()
    }
}
