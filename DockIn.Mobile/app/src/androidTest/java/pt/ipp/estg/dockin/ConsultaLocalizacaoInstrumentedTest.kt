package pt.ipp.estg.dockin

import androidx.compose.ui.semantics.SemanticsProperties
import androidx.compose.ui.semantics.getOrNull
import androidx.compose.ui.test.SemanticsMatcher
import androidx.compose.ui.test.assertIsDisplayed
import androidx.compose.ui.test.assertTextContains
import androidx.compose.ui.test.hasText
import androidx.compose.ui.test.junit4.createComposeRule
import androidx.compose.ui.test.onAllNodesWithTag
import androidx.compose.ui.test.onNodeWithTag
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.performScrollToNode
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import kotlinx.coroutines.runBlocking
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Before
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import pt.ipp.estg.dockin.di.Dependencias
import pt.ipp.estg.dockin.ui.features.gestorstock.GestorStockScreen
import pt.ipp.estg.dockin.ui.features.gestorstock.GestorStockViewModel
import pt.ipp.estg.dockin.ui.theme.DockInTheme

// Exercita o ecrã com API e PostgreSQL reais; inclui alvos sem resultados na pesquisa.
@RunWith(AndroidJUnit4::class)
class ConsultaLocalizacaoInstrumentedTest {
    @get:Rule(order = 0)
    val regra = createComposeRule()

    @get:Rule(order = 1)
    val capturas = CapturaFalha()
    private lateinit var model: GestorStockViewModel

    @Before
    fun preparar() {
        assertEquals("true", InstrumentationRegistry.getArguments().getString("ambienteDescartavel"))
        runBlocking { Dependencias.sessaoRepository.autenticar("gestor.mobile@dockin.test", "MobileTeste!2026") }

        model = GestorStockViewModel(Dependencias.gestorStockRepository)
        regra.setContent { DockInTheme { GestorStockScreen(model) } }
    }

    @After
    fun limpar() {
        regra.runOnIdle { model.limpar() }
        runBlocking { Dependencias.sessaoRepository.terminarSessao() }
    }

    private fun consultar(id: String, etiqueta: String = "consulta-resumo") {
        regra.runOnIdle { model.consultar(id) }
        regra.waitUntil(15_000) { regra.onAllNodesWithTag(etiqueta).fetchSemanticsNodes().isNotEmpty() }
    }

    @Test
    fun `TC-ST-MOB-STK-006_consultar_localizacao_vazia_distingue_ausencia_de_registos`() {
        // Arrange
        val id = "103"
        // Act
        consultar(id)
        // Assert
        regra.onNodeWithTag("consulta-resumo").assertTextContains("Sem registos de existências", substring = true)
    }

    @Test
    fun `TC-ST-MOB-STK-007_consultar_saldo_zero_apresenta_registo_e_estado_inativo`() {
        // Arrange
        val id = "102"
        // Act
        consultar(id)
        // Assert
        regra.onNodeWithTag("consulta-resumo").assertTextContains("quantidade zero", substring = true)
        regra.onNodeWithTag("consulta-resumo").assertTextContains("Localização inativa", substring = true)
        // O decimal da API pode conservar casas decimais (0, 0.000, ...).
        // Exige zero e a unidade exata; não aceita, por exemplo, 0.001 ou 10.
        val quantidadeZero = SemanticsMatcher("Quantidade zero em Unidade") { no ->
            no.config.getOrNull(SemanticsProperties.Text)?.any {
                Regex("Quantidade: 0(?:\\.0+)? Unidade").matches(it.text)
            } == true
        }
        regra.onNodeWithTag("lista-consulta").performScrollToNode(quantidadeZero)
        regra.onNode(quantidadeZero).assertIsDisplayed()
    }

    @Test
    fun `TC-ST-MOB-STK-008_consultar_ID_grande_apresenta_quantidade_fracionaria_exata`() {
        // Arrange
        val id = "9007199254740993"
        // Act
        consultar(id)
        // Assert
        regra.onNodeWithTag("consulta-resumo").assertTextContains("PRECISAO", substring = true)
        regra.onNodeWithTag("lista-consulta").performScrollToNode(hasText("Quantidade: 0.001 Litro"))
        regra.onNodeWithText("Quantidade: 0.001 Litro").assertIsDisplayed()
    }

    @Test
    fun `TC-ST-MOB-ERR-001_consultar_localizacao_inexistente_apresenta_problema_da_API`() {
        // Arrange
        val id = "999999"
        // Act
        consultar(id, "consulta-erro")
        // Assert
        regra.onNodeWithTag("consulta-erro").assertIsDisplayed()
        regra.onNodeWithText("Tentar novamente").assertIsDisplayed()
    }
}
