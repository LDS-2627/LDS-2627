package pt.ipp.estg.dockin

import androidx.compose.ui.semantics.SemanticsProperties
import androidx.compose.ui.test.assertTextContains
import androidx.compose.ui.test.junit4.createComposeRule
import androidx.compose.ui.test.onAllNodesWithTag
import androidx.compose.ui.test.onNodeWithTag
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.performClick
import androidx.compose.ui.test.performScrollTo
import androidx.compose.ui.test.performTextInput
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import kotlinx.coroutines.runBlocking
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Before
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import pt.ipp.estg.dockin.data.remote.dto.RegistarSaidaDto
import pt.ipp.estg.dockin.di.Dependencias
import pt.ipp.estg.dockin.ui.features.inventario.stock.PesquisaExistenciasViewModel
import pt.ipp.estg.dockin.ui.features.operador.movimento.*
import pt.ipp.estg.dockin.ui.theme.DockInTheme

@Suppress("TestFunctionName")
@RunWith(AndroidJUnit4::class)
class MovimentoStockInstrumentedTest {
    @get:Rule(order = 0) val ui = createComposeRule()
    @get:Rule(order = 1) val capturas = CapturaFalha()

    @Before
    fun iniciar() {
        assertEquals("true", InstrumentationRegistry.getArguments().getString("ambienteDescartavel"))
        runBlocking { Dependencias.sessaoRepository.autenticar("operador.mobile@dockin.test", "MobileTeste!2026") }
    }

    @After
    fun terminar() {
        runBlocking { Dependencias.sessaoRepository.terminarSessao() }
    }

    private fun existencia(lote: String) = runBlocking {
        Dependencias.inventarioRepository.pesquisarExistencias(lote).itens.single()
    }

    private fun abrir(tipo: TipoRegisto, lote: String) {
        val model = MovimentoStockViewModel(tipo, Dependencias.operacoesRepository)
        val pesquisa = PesquisaExistenciasViewModel(Dependencias.inventarioRepository)
        ui.setContent { DockInTheme { MovimentoStockScreen(tipo, model, pesquisa) } }
        ui.waitUntil(20_000) { pesquisa.estado.value.pesquisaConcluida }
        ui.onNodeWithTag("pesquisa-existencias").performTextInput(lote)
        ui.onNodeWithTag("pesquisar-existencias").performClick()
        ui.waitUntil(20_000) {
            pesquisa.estado.value.resultados.singleOrNull()?.referenciaLote == lote
        }
        ui.onNodeWithText("Selecionar existência").performScrollTo().performClick()
    }

    private fun registar() = ui.onNodeWithTag("movimento-registar").performScrollTo().performClick()

    private fun esperar(etiqueta: String) {
        ui.waitUntil(20_000) { ui.onAllNodesWithTag(etiqueta).fetchSemanticsNodes().isNotEmpty() }
    }

    private fun verificarSaldoNoComprovativo(saldo: String) {
        esperar("quantidade-resultante")
        val texto = ui.onNodeWithTag("quantidade-resultante").fetchSemanticsNode()
            .config[SemanticsProperties.Text].single().text
        val apresentado = texto.removePrefix("Quantidade resultante: ").toBigDecimal()
        assertEquals(0, saldo.toBigDecimal().compareTo(apresentado))
    }

    @Test
    fun TC_ST_MOB_STK_061_saida_e_comprovativo() {
        val lote = "MOB-LOTE-208"
        val anterior = existencia(lote).quantidade.toBigDecimal()
        abrir(TipoRegisto.Saida, lote)
        ui.onNodeWithTag("movimento-quantidade").performTextInput("1")
        registar()
        esperar("quantidade-resultante")
        val saldo = existencia(lote).quantidade
        assertEquals(0, (anterior - java.math.BigDecimal.ONE).compareTo(saldo.toBigDecimal()))
        verificarSaldoNoComprovativo(saldo)
    }

    @Test
    fun TC_ST_MOB_STK_062_saida_acima_do_saldo() {
        val lote = "MOB-LOTE-209"
        val anterior = existencia(lote).quantidade
        abrir(TipoRegisto.Saida, lote)
        ui.onNodeWithTag("movimento-quantidade").performTextInput("999")
        registar()
        ui.onNodeWithTag("movimento-erro").assertTextContains("superior", substring = true)
        assertEquals(anterior, existencia(lote).quantidade)
    }

    @Test
    fun TC_ST_MOB_STK_063_ajuste_exige_justificacao_e_devolve_saldo() {
        val lote = "MOB-LOTE-210"
        abrir(TipoRegisto.Ajuste, lote)
        ui.onNodeWithTag("movimento-quantidade").performTextInput("3")
        registar()
        ui.onNodeWithTag("movimento-erro").assertTextContains("justificação", substring = true)
        ui.onNodeWithTag("movimento-justificacao").performScrollTo().performTextInput("Contagem física")
        registar()
        esperar("quantidade-resultante")
        verificarSaldoNoComprovativo("3")
        assertEquals(0, existencia(lote).quantidade.toBigDecimal().compareTo("3".toBigDecimal()))
    }

    @Test
    fun TC_ST_MOB_STK_064_conflito_de_versao_pede_nova_consulta() {
        val lote = "MOB-LOTE-211"
        abrir(TipoRegisto.Ajuste, lote)
        val posicao = existencia(lote)
        val saida = runBlocking {
            Dependencias.operacoesRepository.registarSaida(RegistarSaidaDto(posicao.localizacaoId, posicao.loteId, "1"))
        }
        ui.onNodeWithTag("movimento-quantidade").performTextInput("2")
        ui.onNodeWithTag("movimento-justificacao").performTextInput("Contagem anterior à saída")
        registar()
        esperar("movimento-erro")
        ui.onNodeWithTag("movimento-erro").assertTextContains("Volte a consultar", substring = true)
        assertEquals(0, saida.quantidadeResultante.toBigDecimal().compareTo(existencia(lote).quantidade.toBigDecimal()))
    }

    @Test
    fun TC_ST_MOB_STK_014_ajuste_com_contagem_igual_ao_saldo_recusa_e_mantem_estado() {
        // Arrange
        val lote = "MOB-AJUSTE-2L"
        val anterior = existencia(lote)
        assertEquals(0, "2.000".toBigDecimal().compareTo(anterior.quantidade.toBigDecimal()))
        abrir(TipoRegisto.Ajuste, lote)
        // Act
        ui.onNodeWithTag("movimento-quantidade").performTextInput("2.000")
        ui.onNodeWithTag("movimento-justificacao").performScrollTo().performTextInput("Contagem igual ao saldo")
        registar()
        // Assert
        ui.onNodeWithTag("movimento-erro").performScrollTo().assertTextContains("diferente", substring = true)
        ui.onNodeWithTag("quantidade-resultante").assertDoesNotExist()
        val depois = existencia(lote)
        assertEquals(0, anterior.quantidade.toBigDecimal().compareTo(depois.quantidade.toBigDecimal()))
        assertEquals(anterior.versao, depois.versao)
    }
}
