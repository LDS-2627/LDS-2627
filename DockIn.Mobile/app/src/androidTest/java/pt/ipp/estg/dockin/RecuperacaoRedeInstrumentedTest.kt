package pt.ipp.estg.dockin

import androidx.compose.ui.test.assertIsDisplayed
import androidx.compose.ui.test.assertTextContains
import androidx.compose.ui.test.junit4.createComposeRule
import androidx.compose.ui.test.onAllNodesWithTag
import androidx.compose.ui.test.onNodeWithTag
import androidx.compose.ui.test.onNodeWithText
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import kotlinx.coroutines.runBlocking
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import pt.ipp.estg.dockin.data.remote.retrofit.GestorStockApi
import pt.ipp.estg.dockin.data.repository.GestorStockRepository
import pt.ipp.estg.dockin.di.Dependencias
import pt.ipp.estg.dockin.ui.features.gestorstock.GestorStockScreen
import pt.ipp.estg.dockin.ui.features.gestorstock.GestorStockViewModel
import pt.ipp.estg.dockin.ui.theme.DockInTheme
import retrofit2.Retrofit
import retrofit2.converter.gson.GsonConverterFactory

@RunWith(AndroidJUnit4::class)
class RecuperacaoRedeInstrumentedTest {
    @get:Rule(order = 0)
    val regra = createComposeRule()
    @get:Rule(order = 1)
    val capturas = CapturaFalha()

    @After
    fun limpar() { runBlocking { Dependencias.sessaoRepository.terminarSessao() } }

    @Test
    fun `TC-ST-MOB-ERR-002_servidor_inacessivel_apresenta_erro_de_rede_e_permite_nova_tentativa`() {
        // Arrange
        assertEquals("true", InstrumentationRegistry.getArguments().getString("ambienteDescartavel"))
        runBlocking { Dependencias.sessaoRepository.autenticar("gestor.mobile@dockin.test", "MobileTeste!2026") }
        // Ligação TCP real a uma porta local sem serviço; não se altera a rede do dispositivo.
        val api = Retrofit.Builder().baseUrl("http://127.0.0.1:1/")
            .addConverterFactory(GsonConverterFactory.create()).build().create(GestorStockApi::class.java)
        val model = GestorStockViewModel(GestorStockRepository(api, Dependencias.sessaoRepository))
        regra.setContent { DockInTheme { GestorStockScreen(model) } }
        // Act
        regra.runOnIdle { model.consultar("101") }
        // Assert
        regra.waitUntil(15_000) { regra.onAllNodesWithTag("consulta-erro").fetchSemanticsNodes().isNotEmpty() }
        regra.onNodeWithTag("consulta-erro").assertTextContains("Não foi possível contactar o servidor.")
        regra.onNodeWithText("Tentar novamente").assertIsDisplayed()
        assertNotNull(Dependencias.sessaoRepository.sessao.value)
    }
}
