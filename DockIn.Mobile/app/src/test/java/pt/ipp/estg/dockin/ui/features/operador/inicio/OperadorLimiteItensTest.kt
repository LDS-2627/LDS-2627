package pt.ipp.estg.dockin.ui.features.operador.inicio

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.UnconfinedTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test
import org.junit.runner.RunWith
import org.junit.runners.Parameterized
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.data.repository.InventarioRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.ui.features.inventario.InventarioFalso

@OptIn(ExperimentalCoroutinesApi::class)
@RunWith(Parameterized::class)
class OperadorLimiteItensTest(
    private val devolvidos: Int,
    private val idsApresentados: List<String>,
) {
    private val api = InventarioFalso()
    private val sessoes = SessaoRepository(ApiFalsa())

    @Before
    fun preparar() {
        Dispatchers.setMain(UnconfinedTestDispatcher())
        runTest { sessoes.autenticar("operador@dockin.local", "segredo") }
    }

    @After
    fun limpar() = Dispatchers.resetMain()

    @Test
    fun `TC-UT-MOB-STK-090 atualizar inicio apresenta no maximo os tres primeiros itens`() {
        // Arrange — sem itens e fronteiras do limite de três: 2, 3 e 4.
        api.respostaPesquisa = { respostaCom((1..devolvidos).map { existencia(it) }) }
        val model = OperadorViewModel(InventarioRepository(api, sessoes))

        // Act
        model.atualizar()

        // Assert
        assertEquals(idsApresentados, model.estado.value.itens.map { it.stockLocalizacaoId })
        assertTrue(model.estado.value.carregamentoConcluido)
        assertNull(model.estado.value.erro)
    }

    companion object {
        @JvmStatic
        @Parameterized.Parameters(name = "devolvidos={0}, apresentados={1}")
        fun limitesDeItens(): Collection<Array<Any>> = listOf(
            arrayOf(0, emptyList<String>()),
            arrayOf(2, listOf("1", "2")),
            arrayOf(3, listOf("1", "2", "3")),
            arrayOf(4, listOf("1", "2", "3")),
        )
    }
}
