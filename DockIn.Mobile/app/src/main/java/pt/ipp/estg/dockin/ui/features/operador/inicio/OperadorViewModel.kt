package pt.ipp.estg.dockin.ui.features.operador.inicio

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.stateIn
import pt.ipp.estg.dockin.data.repository.DemoStockRepository
import pt.ipp.estg.dockin.data.repository.StockItem
import pt.ipp.estg.dockin.data.repository.StockRepository

/** Número de itens mostrados no ecrã inicial: só alguns, para dar contexto sem ocupar o ecrã todo. */
const val MAXIMO_ITENS_INICIO = 3
private const val ESPERA_SEM_SUBSCRITORES_MS = 5_000L

/**
 * Lógica do ecrã inicial do Operador.
 *
 * Usa o mesmo [StockRepository] da Consulta de stock (I065), para os dois ecrãs mostrarem
 * os mesmos dados; quando a consulta passar a usar a API, o início acompanha sem alterações.
 *
 * @param repository fonte do stock; por omissão a mesma da Consulta de stock.
 */
class OperadorViewModel(repository: StockRepository = DemoStockRepository) : ViewModel() {
    /**
     * Primeiros itens do stock, no máximo [MAXIMO_ITENS_INICIO].
     * Deixa de observar 5 segundos depois de o ecrã sair de vista (por exemplo, ao rodar
     * o ecrã não volta a começar do zero).
     */
    val itens: StateFlow<List<StockItem>> = repository.stock
        .map { it.take(MAXIMO_ITENS_INICIO) }
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(ESPERA_SEM_SUBSCRITORES_MS), emptyList())
}
