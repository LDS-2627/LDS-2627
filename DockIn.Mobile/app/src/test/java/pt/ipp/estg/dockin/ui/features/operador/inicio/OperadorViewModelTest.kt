package pt.ipp.estg.dockin.ui.features.operador.inicio

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.launch
import kotlinx.coroutines.test.UnconfinedTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Before
import org.junit.Test
import pt.ipp.estg.dockin.data.repository.MovementType
import pt.ipp.estg.dockin.data.repository.StockItem
import pt.ipp.estg.dockin.data.repository.StockMovement
import pt.ipp.estg.dockin.data.repository.StockRepository

// Testes do ecrã inicial do Operador: mostra só alguns itens do stock, para não abrir vazio.
@OptIn(ExperimentalCoroutinesApi::class)
class OperadorViewModelTest {
    // Repositório a fingir com o número de itens que cada teste precisar.
    private class StockFalso(quantos: Int) : StockRepository {
        override val stock: StateFlow<List<StockItem>> = MutableStateFlow(
            (1..quantos).map { StockItem(it.toLong(), "Artigo $it", "L-$it", "A0$it", 10, 5, "un", "Sem validade") },
        )
        override val movements: StateFlow<List<StockMovement>> = MutableStateFlow(emptyList())
        override suspend fun refresh() = Unit
        override suspend fun registerMovement(itemId: Long, type: MovementType, quantity: Int) = Unit
    }

    @Before
    fun preparar() {
        Dispatchers.setMain(UnconfinedTestDispatcher())
    }

    @After
    fun limpar() {
        Dispatchers.resetMain()
    }

    // Nos testes abaixo, o "observacao" faz o papel do ecrã: o StateFlow do ViewModel
    // só começa a receber dados quando alguém o observa (SharingStarted.WhileSubscribed).

    @Test
    fun `mostra no maximo tres itens`() = runTest {
        val viewModel = OperadorViewModel(StockFalso(quantos = 6))
        val observacao = launch(UnconfinedTestDispatcher(testScheduler)) { viewModel.itens.collect {} }

        assertEquals(listOf(1L, 2L, 3L), viewModel.itens.value.map { it.id })
        observacao.cancel()
    }

    @Test
    fun `com menos itens mostra todos`() = runTest {
        val viewModel = OperadorViewModel(StockFalso(quantos = 2))
        val observacao = launch(UnconfinedTestDispatcher(testScheduler)) { viewModel.itens.collect {} }

        assertEquals(2, viewModel.itens.value.size)
        observacao.cancel()
    }
}
