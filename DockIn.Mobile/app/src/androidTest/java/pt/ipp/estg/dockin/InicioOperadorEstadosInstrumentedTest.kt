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
import org.junit.Before
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import pt.ipp.estg.dockin.data.remote.dto.PaginaExistenciasDto
import pt.ipp.estg.dockin.data.remote.retrofit.InventarioApi
import pt.ipp.estg.dockin.data.remote.retrofit.RetrofitHelper
import pt.ipp.estg.dockin.data.repository.InventarioRepository
import pt.ipp.estg.dockin.di.Dependencias
import pt.ipp.estg.dockin.ui.features.operador.inicio.OperadorScreen
import pt.ipp.estg.dockin.ui.features.operador.inicio.OperadorViewModel
import pt.ipp.estg.dockin.ui.theme.DockInTheme
import retrofit2.Response
import retrofit2.Retrofit
import retrofit2.converter.gson.GsonConverterFactory

// Estados do ecrã inicial do Operador que a base de dados de teste, com stock, não produz.
@RunWith(AndroidJUnit4::class)
class InicioOperadorEstadosInstrumentedTest {
    @get:Rule(order = 0)
    val regra = createComposeRule()

    @get:Rule(order = 1)
    val capturas = CapturaFalha()

    // Pedido e resposta reais; só o termo muda, para a API devolver uma página vazia sem apagar dados.
    private class InventarioSemResultados(
        private val api: InventarioApi = RetrofitHelper.inventarioApi,
    ) : InventarioApi by api {
        override suspend fun pesquisarExistencias(
            autorizacao: String,
            pesquisa: String,
            pagina: Int,
            tamanho: Int,
        ): Response<PaginaExistenciasDto> =
            api.pesquisarExistencias(autorizacao, "MOB-INEXISTENTE", pagina, tamanho)
    }

    @Before
    fun preparar() {
        assertEquals("true", InstrumentationRegistry.getArguments().getString("ambienteDescartavel"))
        runBlocking { Dependencias.sessaoRepository.autenticar("operador.mobile@dockin.test", "MobileTeste!2026") }
    }

    @After
    fun limpar() { runBlocking { Dependencias.sessaoRepository.terminarSessao() } }

    private fun criarModel(api: InventarioApi) =
        OperadorViewModel(InventarioRepository(api, Dependencias.sessaoRepository))

    private fun aguardar(etiqueta: String) {
        regra.waitUntil(15_000) { regra.onAllNodesWithTag(etiqueta).fetchSemanticsNodes().isNotEmpty() }
    }

    @Test
    fun `TC-ST-MOB-STK-092_abrir_inicio_sem_existencias_apresenta_estado_vazio`() {
        // Arrange
        val model = criarModel(InventarioSemResultados())
        // Act
        regra.setContent { DockInTheme { OperadorScreen(model) } }
        // Assert
        aguardar("operador-sem-itens")
        regra.onNodeWithTag("operador-sem-itens").assertIsDisplayed()
        regra.onNodeWithTag("operador-erro").assertDoesNotExist()
    }

    @Test
    fun `TC-ST-MOB-ERR-090_abrir_inicio_com_servidor_inacessivel_apresenta_erro_e_permite_nova_tentativa`() {
        // Arrange — ligação TCP real a uma porta local sem serviço; não se altera a rede do dispositivo.
        val api = Retrofit.Builder().baseUrl("http://127.0.0.1:1/")
            .addConverterFactory(GsonConverterFactory.create()).build().create(InventarioApi::class.java)
        val model = criarModel(api)
        // Act
        regra.setContent { DockInTheme { OperadorScreen(model) } }
        // Assert
        aguardar("operador-erro")
        regra.onNodeWithTag("operador-erro").assertTextContains("Não foi possível contactar o servidor.")
        regra.onNodeWithText("Tentar novamente").assertIsDisplayed()
        regra.onNodeWithTag("operador-sem-itens").assertDoesNotExist()
        assertNotNull(Dependencias.sessaoRepository.sessao.value)
    }
}
