package pt.ipp.estg.dockin.ui.features.gestorstock

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.UnconfinedTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotNull
import org.junit.Before
import org.junit.Test
import org.junit.runner.RunWith
import org.junit.runners.Parameterized
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.data.repository.GestorStockRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository

@OptIn(ExperimentalCoroutinesApi::class)
@RunWith(Parameterized::class)
class LocalizacaoInvalidaTest(private val id: String) {
    companion object {
        @JvmStatic
        @Parameterized.Parameters(name = "identificador={0}")
        fun valores() = listOf("", " ", "0", "-1", "1.5", "abc", "9223372036854775808")
    }

    @Before
    fun preparar() { Dispatchers.setMain(UnconfinedTestDispatcher()) }

    @After
    fun limpar() { Dispatchers.resetMain() }

    @Test
    fun `TC-UT-MOB-STK-026 consultar ID invalido apresenta erro sem enviar pedido`() {
        // Arrange
        val api = ConsultaFalsa()
        val model = GestorStockViewModel(GestorStockRepository(api, SessaoRepository(ApiFalsa())))
        // Act
        model.consultar(id)
        // Assert
        assertEquals(0, api.pedidos)
        assertNotNull(model.estado.value.erro)
    }
}
