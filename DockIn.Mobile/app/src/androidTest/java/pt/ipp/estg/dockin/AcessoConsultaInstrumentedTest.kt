package pt.ipp.estg.dockin

import androidx.compose.ui.test.assertIsDisplayed
import androidx.compose.ui.test.assertIsEnabled
import androidx.compose.ui.test.assertIsNotEnabled
import androidx.compose.ui.test.assertTextContains
import androidx.compose.ui.test.hasTestTag
import androidx.compose.ui.test.hasText
import androidx.compose.ui.test.junit4.createAndroidComposeRule
import androidx.compose.ui.test.onAllNodesWithTag
import androidx.compose.ui.test.onAllNodesWithText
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
import org.junit.Assert.assertNotNull
import org.junit.Before
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import pt.ipp.estg.dockin.data.remote.retrofit.RetrofitHelper
import pt.ipp.estg.dockin.di.Dependencias
import java.net.HttpURLConnection
import java.net.URL

@RunWith(AndroidJUnit4::class)
class AcessoConsultaInstrumentedTest {
    @get:Rule(order = 0)
    val regra = createAndroidComposeRule<MainActivity>()
    @get:Rule(order = 1)
    val capturas = CapturaFalha()

    @Before
    fun preparar() {
        assertEquals("Executar com o ambiente PostgreSQL descartável de testes.", "true",
            InstrumentationRegistry.getArguments().getString("ambienteDescartavel"))
        runBlocking { Dependencias.sessaoRepository.terminarSessao() }
        aguardar("identificacao")
    }

    @After
    fun limpar() { runBlocking { Dependencias.sessaoRepository.terminarSessao() } }

    private fun aguardar(etiqueta: String) {
        regra.waitUntil(15_000) { regra.onAllNodesWithTag(etiqueta).fetchSemanticsNodes(atLeastOneRootRequired = false).isNotEmpty() }
    }

    private fun preencher(email: String, palavraPasse: String = "MobileTeste!2026") {
        regra.onNodeWithTag("identificacao").performTextReplacement(email)
        regra.onNodeWithTag("palavra-passe").performTextReplacement(palavraPasse)
    }

    // O Gestor abre na consulta por localização (F005).
    private fun entrarGestor() {
        preencher("gestor.mobile@dockin.test")
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        aguardar("localizacao-id")
    }

    private fun aguardarInicioOperador() {
        regra.waitUntil(15_000) {
            regra.onAllNodesWithText("Área do Operador")
                .fetchSemanticsNodes(atLeastOneRootRequired = false).isNotEmpty()
        }
    }

    // O Operador abre no Início; os testes de pesquisa navegam para as existências (F011).
    private fun entrarOperador() {
        preencher("operador.mobile@dockin.test")
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        aguardarInicioOperador()
        regra.onNodeWithContentDescription("Abrir menu de navegação").performClick()
        regra.onNodeWithTag("menu-Stock").performClick()
        aguardar("lista-pesquisa")
        aguardar("pesquisa-total")
        esperarPesquisaLivre()
    }

    private fun esperarPesquisaLivre() {
        regra.waitUntil(15_000) {
            runCatching { regra.onNodeWithTag("pesquisar-existencias").assertIsEnabled() }.isSuccess
        }
    }

    private fun pesquisar(termo: String) {
        regra.onNodeWithTag("pesquisa-existencias").performTextReplacement(termo)
        regra.onNodeWithTag("pesquisar-existencias").performClick()
        esperarPesquisaLivre()
        aguardar("pesquisa-total")
    }

    @Test
    fun `TC-ST-MOB-ACC-001_entrar_como_gestor_apresenta_apenas_as_areas_do_gestor`() {
        // Arrange
        preencher("gestor.mobile@dockin.test")
        // Act
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        // Assert
        aguardar("localizacao-id")
        regra.onNodeWithTag("lista-pesquisa").assertDoesNotExist()
        regra.onNodeWithContentDescription("Abrir menu de navegação").performClick()
        regra.onNodeWithTag("menu-StockManagement").assertIsDisplayed()
        regra.onNodeWithTag("menu-ExpiryAlerts").assertIsDisplayed()
        regra.onNodeWithTag("menu-LowStockAlerts").assertIsDisplayed()
        regra.onNodeWithTag("menu-Stock").assertDoesNotExist()
    }

    @Test
    fun `TC-ST-MOB-ACC-002_entrar_com_palavra_passe_errada_apresenta_erro_e_permite_repetir`() {
        // Arrange
        preencher("gestor.mobile@dockin.test", "errada")
        // Act
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        // Assert
        aguardar("mensagem-erro")
        regra.onNodeWithTag("mensagem-erro").performScrollTo().assertIsDisplayed()
        regra.onNodeWithTag("entrar").assertIsEnabled()
        regra.onNodeWithContentDescription("Abrir menu de navegação").assertDoesNotExist()
    }

    @Test
    fun `TC-ST-MOB-ACC-003_entrar_como_administrador_no_mobile_recusa_acesso`() {
        // Arrange
        preencher("admin.mobile@dockin.test")
        // Act
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        // Assert
        aguardar("mensagem-erro")
        regra.onNodeWithTag("mensagem-erro").performScrollTo().assertIsDisplayed()
        regra.onNodeWithContentDescription("Abrir menu de navegação").assertDoesNotExist()
    }

    @Test
    fun `TC-ST-MOB-ACC-004_entrar_como_licitador_no_mobile_recusa_acesso`() {
        // Arrange
        preencher("licitador.mobile@dockin.test")
        // Act
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        // Assert
        aguardar("mensagem-erro")
        regra.onNodeWithTag("mensagem-erro").performScrollTo().assertIsDisplayed()
    }

    @Test
    fun `TC-ST-MOB-ACC-005_entrar_com_conta_inativa_recusa_acesso`() {
        // Arrange
        preencher("inativo.mobile@dockin.test")
        // Act
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        // Assert
        aguardar("mensagem-erro")
        regra.onNodeWithTag("mensagem-erro").performScrollTo().assertIsDisplayed()
    }

    @Test
    fun `TC-ST-MOB-ACC-006_entrar_como_operador_apresenta_inicio_e_areas_do_operador_no_menu`() {
        // Arrange
        preencher("operador.mobile@dockin.test")
        // Act
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        // Assert
        aguardarInicioOperador()
        regra.onNodeWithText("Área do Operador").assertIsDisplayed()
        regra.onNodeWithTag("lista-pesquisa").assertDoesNotExist()
        regra.onNodeWithContentDescription("Abrir menu de navegação").performClick()
        regra.onNodeWithTag("menu-OperatorHome").assertIsDisplayed()
        regra.onNodeWithTag("menu-StockEntry").assertIsDisplayed()
        regra.onNodeWithTag("menu-Stock").assertIsDisplayed()
        regra.onNodeWithTag("menu-Articles").assertIsDisplayed()
        regra.onNodeWithTag("menu-StockManagement").assertDoesNotExist()
        regra.onNodeWithTag("menu-ExpiryAlerts").assertDoesNotExist()
        regra.onNodeWithTag("menu-LowStockAlerts").assertDoesNotExist()
    }

    @Test
    fun `TC-ST-MOB-ACC-007_terminar_sessao_regressa_ao_acesso_e_revoga_token_no_servidor`() {
        // Arrange
        entrarGestor()
        val token = Dependencias.sessaoRepository.sessao.value!!.token
        // Act
        regra.onNodeWithContentDescription("Terminar sessão").performClick()
        // Assert
        aguardar("identificacao")
        regra.waitUntil(15_000) { estadoSessaoNoServidor(token) == 401 }
        regra.onNodeWithTag("identificacao").assertIsDisplayed()
    }

    @Test
    fun `TC-ST-MOB-ACC-008_pesquisar_com_sessao_revogada_regressa_ao_acesso`() {
        // Arrange
        entrarOperador()
        regra.onNodeWithTag("pesquisa-existencias").performTextReplacement("C01")
        val token = Dependencias.sessaoRepository.sessao.value!!.token
        runBlocking { RetrofitHelper.api.terminarSessao("Bearer $token").also { assertEquals(204, it.code()) } }
        // Act
        regra.onNodeWithTag("pesquisar-existencias").performClick()
        // Assert
        aguardar("identificacao")
        regra.onNodeWithContentDescription("Terminar sessão").assertDoesNotExist()
    }

    @Test
    fun `TC-ST-MOB-STK-001_gestor_consulta_localizacao_pelo_ID_e_apresenta_stock_real`() {
        // Arrange
        entrarGestor()
        regra.onNodeWithTag("localizacao-id").performTextReplacement("101")
        // Act
        regra.onNodeWithTag("consultar-localizacao").performClick()
        // Assert
        aguardar("consulta-resumo")
        regra.onNodeWithTag("consulta-resumo").assertTextContains("C01", substring = true)
        regra.onNodeWithTag("lista-consulta").performScrollToNode(hasText("Lote: MOB-LOTE-200"))
        regra.onNodeWithText("Lote: MOB-LOTE-200").assertIsDisplayed()
        assertNotNull(Dependencias.sessaoRepository.sessao.value)
    }

    @Test
    fun `TC-ST-MOB-STK-002_operador_pesquisa_termo_inexistente_apresenta_resultado_vazio`() {
        // Arrange
        entrarOperador()
        regra.onNodeWithTag("pesquisa-existencias").performTextReplacement("MOB-INEXISTENTE")
        // Act
        regra.onNodeWithTag("pesquisar-existencias").performClick()
        // Assert
        aguardar("pesquisa-sem-resultados")
        regra.onNodeWithTag("pesquisa-total").assertTextContains("0 resultados")
        regra.onNodeWithTag("pesquisa-sem-resultados").assertIsDisplayed()
    }

    @Test
    fun `TC-ST-MOB-STK-003_operador_pesquisa_lote_sem_distinguir_maiusculas_e_apresenta_os_campos`() {
        // Arrange
        entrarOperador()
        // Act
        pesquisar("mob-lote-200")
        // Assert
        regra.onNodeWithTag("pesquisa-total").assertTextContains("1 resultados")
        regra.onNodeWithText("Luvas Mobile").assertIsDisplayed()
        regra.onNodeWithText("Lote: MOB-LOTE-200").assertIsDisplayed()
        regra.onNodeWithText("Validade: Sem validade").assertIsDisplayed()
        regra.onNodeWithText("Localização: C01 · Armazém 10").assertIsDisplayed()
        regra.onNodeWithText("Quantidade: 10", substring = true).assertIsDisplayed()
    }

    @Test
    fun `TC-ST-MOB-STK-004_recriar_activity_conserva_pesquisa_e_sessao`() {
        // Arrange
        entrarOperador()
        pesquisar("MOB-LOTE-200")
        // Act
        regra.activityRule.scenario.recreate()
        // Assert
        aguardar("pesquisa-total")
        regra.onNodeWithTag("pesquisa-existencias").assertTextContains("MOB-LOTE-200")
        regra.onNodeWithTag("pesquisa-total").assertTextContains("1 resultados")
        assertNotNull(Dependencias.sessaoRepository.sessao.value)
    }

    @Test
    fun `TC-ST-MOB-STK-005_pagina_seguinte_mantem_pesquisa_e_termina_no_ultimo_resultado`() {
        // Arrange
        entrarOperador()
        pesquisar("C01")
        regra.onNodeWithTag("lista-pesquisa").performScrollToNode(hasTestTag("pesquisa-seguinte"))
        // Act
        regra.onNodeWithTag("pesquisa-seguinte").performClick()
        // Assert — em ecrãs pequenos, o topo da lista pode já não estar composto
        regra.waitUntil(15_000) {
            runCatching {
                regra.onNodeWithTag("lista-pesquisa").performScrollToNode(hasText("Página 2"))
            }.isSuccess
        }
        regra.onNodeWithTag("lista-pesquisa").performScrollToNode(hasTestTag("pesquisa-seguinte"))
        regra.onNodeWithText("Página 2").assertIsDisplayed()
        regra.onNodeWithTag("pesquisa-seguinte").assertIsNotEnabled()
        regra.onNodeWithTag("pesquisa-anterior").assertIsEnabled()
    }

    @Test
    fun `TC-ST-MOB-ART-001_operador_pesquisa_artigo_sem_distinguir_maiusculas_e_ve_o_catalogo`() {
        // Arrange
        entrarOperador()
        regra.onNodeWithContentDescription("Abrir menu de navegação").performClick()
        regra.onNodeWithTag("menu-Articles").performClick()
        aguardar("pesquisa-artigos")
        aguardar("artigos-total")
        regra.onNodeWithTag("pesquisa-artigos").performTextReplacement("LUVAS MOBILE")
        // Act
        regra.onNodeWithTag("pesquisar-artigos").performClick()
        // Assert
        aguardar("artigos-total")
        regra.onNodeWithTag("artigos-total").assertTextContains("1 resultados")
        regra.onNodeWithText("Luvas Mobile").assertIsDisplayed()
        regra.onNodeWithText("Unidade: Unidade").assertIsDisplayed()
        regra.onNodeWithText("Não exige validade").assertIsDisplayed()
    }

    @Test
    fun `TC-ST-MOB-ART-002_operador_pesquisa_artigo_inexistente_apresenta_resultado_vazio`() {
        // Arrange
        entrarOperador()
        regra.onNodeWithContentDescription("Abrir menu de navegação").performClick()
        regra.onNodeWithTag("menu-Articles").performClick()
        aguardar("pesquisa-artigos")
        aguardar("artigos-total")
        regra.onNodeWithTag("pesquisa-artigos").performTextReplacement("ARTIGO-INEXISTENTE")
        // Act
        regra.onNodeWithTag("pesquisar-artigos").performClick()
        // Assert
        aguardar("artigos-sem-resultados")
        regra.onNodeWithTag("artigos-total").assertTextContains("0 resultados")
    }

    @Test
    fun `TC-ST-MOB-ACC-009_operador_abre_saida_de_stock_pelo_menu`() {
        // Arrange
        preencher("operador.mobile@dockin.test")
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        aguardarInicioOperador()
        // Act
        regra.onNodeWithContentDescription("Abrir menu de navegação").performClick()
        regra.onNodeWithTag("menu-StockExit").performClick()
        // Assert
        regra.waitUntil(15_000) {
            regra.onAllNodesWithText("Saída de stock — escolher existência")
                .fetchSemanticsNodes(atLeastOneRootRequired = false).isNotEmpty()
        }
        regra.onNodeWithText("Saída de stock — escolher existência").assertIsDisplayed()
    }

    @Test
    fun `TC-ST-MOB-ACC-010_operador_abre_ajuste_de_inventario_pelo_menu`() {
        // Arrange
        preencher("operador.mobile@dockin.test")
        regra.onNodeWithTag("entrar").performScrollTo().performClick()
        aguardarInicioOperador()
        // Act
        regra.onNodeWithContentDescription("Abrir menu de navegação").performClick()
        regra.onNodeWithTag("menu-StockAdjustment").performClick()
        // Assert
        regra.waitUntil(15_000) {
            regra.onAllNodesWithText("Ajuste de inventário — escolher existência")
                .fetchSemanticsNodes(atLeastOneRootRequired = false).isNotEmpty()
        }
        regra.onNodeWithText("Ajuste de inventário — escolher existência").assertIsDisplayed()
    }

    private fun estadoSessaoNoServidor(token: String): Int {
        val ligacao = URL(BuildConfig.API_BASE_URL + "auth/me").openConnection() as HttpURLConnection
        return try {
            ligacao.connectTimeout = 2_000
            ligacao.readTimeout = 2_000
            ligacao.setRequestProperty("Authorization", "Bearer $token")
            ligacao.responseCode
        } finally { ligacao.disconnect() }
    }
}
