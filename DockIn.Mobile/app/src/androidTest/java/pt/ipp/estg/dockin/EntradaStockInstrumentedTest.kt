package pt.ipp.estg.dockin

import androidx.compose.ui.semantics.SemanticsProperties
import androidx.compose.ui.test.assertIsDisplayed
import androidx.compose.ui.test.junit4.createAndroidComposeRule
import androidx.compose.ui.test.onAllNodesWithTag
import androidx.compose.ui.test.onAllNodesWithText
import androidx.compose.ui.test.onNodeWithContentDescription
import androidx.compose.ui.test.onNodeWithTag
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.performClick
import androidx.compose.ui.test.performScrollTo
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
import pt.ipp.estg.dockin.di.Dependencias
import java.math.BigDecimal
import java.text.SimpleDateFormat
import java.util.Calendar
import java.util.Locale
import java.util.TimeZone

@RunWith(AndroidJUnit4::class)
class EntradaStockInstrumentedTest {
    @get:Rule(order = 0)
    val regra = createAndroidComposeRule<MainActivity>()

    @get:Rule(order = 1)
    val capturas = CapturaFalha()

    @Before
    fun preparar() {
        assertEquals(
            "Executar com o ambiente PostgreSQL descartável de testes.",
            "true",
            InstrumentationRegistry.getArguments().getString("ambienteDescartavel"),
        )
        runBlocking { Dependencias.sessaoRepository.terminarSessao() }
        aguardar("identificacao")
    }

    @After
    fun terminar() {
        runBlocking { Dependencias.sessaoRepository.terminarSessao() }
    }

    private fun aguardar(etiqueta: String) {
        regra.waitUntil(20_000) {
            regra.onAllNodesWithTag(etiqueta).fetchSemanticsNodes(atLeastOneRootRequired = false).isNotEmpty()
        }
    }

    private fun preencherCampo(etiqueta: String, valor: String) {
        regra.onNodeWithTag(etiqueta).performScrollTo().performTextReplacement(valor)
    }

    private fun clicar(etiqueta: String) {
        regra.onNodeWithTag(etiqueta).performScrollTo().performClick()
    }

    private fun abrirEntradaComoOperador() {
        preencherCampo("identificacao", "operador.mobile@dockin.test")
        preencherCampo("palavra-passe", "MobileTeste!2026")
        clicar("entrar")
        regra.waitUntil(15_000) {
            regra.onAllNodesWithText("Área do Operador")
                .fetchSemanticsNodes(atLeastOneRootRequired = false).isNotEmpty()
        }
        regra.onNodeWithContentDescription("Abrir menu de navegação").performClick()
        regra.onNodeWithTag("menu-StockEntry").performClick()
        aguardar("localizacao")
    }

    private fun lerQuantidadeComprovativo(): BigDecimal {
        aguardar("quantidade-resultante")
        val texto = regra.onNodeWithTag("quantidade-resultante").fetchSemanticsNode()
            .config[SemanticsProperties.Text].single().text
        return texto.removePrefix("Quantidade resultante: ").toBigDecimal()
    }

    private fun dataUtcMaisDias(dias: Int): String {
        val utc = TimeZone.getTimeZone("UTC")
        val calendario = Calendar.getInstance(utc).apply {
            add(Calendar.DAY_OF_YEAR, dias)
        }
        return SimpleDateFormat("yyyy-MM-dd", Locale.US).apply {
            timeZone = utc
        }.format(calendario.time)
    }

    @Test
    fun `TC-ST-MOB-STK-012_entrada_em_lote_expirado_recusa_sem_comprovativo_e_mantem_saldo`() {
        // Arrange
        abrirEntradaComoOperador()
        val antes = runBlocking {
            Dependencias.inventarioRepository.pesquisarExistencias("MOB-VAL-ONTEM").itens.single()
        }

        // Act
        clicar("modo-existente")
        preencherCampo("localizacao", "104")
        preencherCampo("quantidade", "1")
        preencherCampo("lote", "320")
        clicar("registar")

        // Assert
        aguardar("mensagem-erro")
        regra.onNodeWithTag("mensagem-erro").performScrollTo().assertIsDisplayed()
        regra.onNodeWithTag("comprovativo").assertDoesNotExist()
        val depois = runBlocking {
            Dependencias.inventarioRepository.pesquisarExistencias("MOB-VAL-ONTEM").itens.single()
        }
        assertEquals(0, antes.quantidade.toBigDecimal().compareTo(depois.quantidade.toBigDecimal()))
        assertEquals(antes.versao, depois.versao)
    }

    @Test
    fun `TC-ST-MOB-STK-100_entrada_em_lote_existente_apresenta_comprovativo_e_atualiza_saldo`() {
        // Arrange
        abrirEntradaComoOperador()
        val antes = runBlocking {
            Dependencias.inventarioRepository.pesquisarExistencias("MOB-LOTE-203").itens.single()
        }
        val esperado = antes.quantidade.toBigDecimal() + BigDecimal.ONE

        // Act
        clicar("modo-existente")
        preencherCampo("localizacao", "101")
        preencherCampo("quantidade", "1")
        preencherCampo("lote", "203")
        clicar("registar")

        // Assert
        aguardar("comprovativo")
        regra.onNodeWithText("Tipo: Entrada").performScrollTo().assertIsDisplayed()
        assertEquals(0, esperado.compareTo(lerQuantidadeComprovativo()))
        val depois = runBlocking {
            Dependencias.inventarioRepository.pesquisarExistencias("MOB-LOTE-203").itens.single()
        }
        assertEquals(0, esperado.compareTo(depois.quantidade.toBigDecimal()))
        assertNotEquals(antes.versao, depois.versao)
    }

    @Test
    fun `TC-ST-MOB-STK-101_entrada_com_lote_novo_e_validade_cria_existencia_e_apresenta_comprovativo`() {
        // Arrange
        abrirEntradaComoOperador()
        val validade = dataUtcMaisDias(60)
        assertTrue(
            runBlocking { Dependencias.inventarioRepository.pesquisarExistencias("ENT-NOVO-101").itens.isEmpty() },
        )

        // Act
        clicar("modo-novo")
        preencherCampo("localizacao", "104")
        preencherCampo("quantidade", "5")
        preencherCampo("artigo", "114")
        preencherCampo("referencia", "ENT-NOVO-101")
        preencherCampo("validade", validade)
        clicar("registar")

        // Assert
        aguardar("comprovativo")
        assertEquals(0, BigDecimal("5").compareTo(lerQuantidadeComprovativo()))
        val criada = runBlocking {
            Dependencias.inventarioRepository.pesquisarExistencias("ENT-NOVO-101").itens.single()
        }
        assertEquals(0, BigDecimal("5").compareTo(criada.quantidade.toBigDecimal()))
        assertEquals(validade, criada.validade)
        assertEquals("104", criada.localizacaoId)
    }

    @Test
    fun `TC-ST-MOB-STK-102_entrada_com_lote_novo_sem_validade_exigida_recusa_sem_criar_lote`() {
        // Arrange
        abrirEntradaComoOperador()
        assertTrue(
            runBlocking { Dependencias.inventarioRepository.pesquisarExistencias("ENT-SEM-VAL-102").itens.isEmpty() },
        )

        // Act
        clicar("modo-novo")
        preencherCampo("localizacao", "104")
        preencherCampo("quantidade", "5")
        preencherCampo("artigo", "114")
        preencherCampo("referencia", "ENT-SEM-VAL-102")
        clicar("registar")

        // Assert
        aguardar("mensagem-erro")
        regra.onNodeWithTag("mensagem-erro").performScrollTo().assertIsDisplayed()
        regra.onNodeWithTag("comprovativo").assertDoesNotExist()
        assertTrue(
            runBlocking { Dependencias.inventarioRepository.pesquisarExistencias("ENT-SEM-VAL-102").itens.isEmpty() },
        )
    }
}
