package pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.data.repository.DemoStockRepository
import pt.ipp.estg.dockin.data.repository.StockItem
import pt.ipp.estg.dockin.data.repository.StockRepository

data class PesquisaUiState(
    val items: List<StockItem> = emptyList(),
    val query: String = "",
    val loading: Boolean = true,
    val error: String? = null,
)

class PesquisaViewModel(private val repository: StockRepository = DemoStockRepository) : ViewModel() {
    private val query = MutableStateFlow("")
    private val loading = MutableStateFlow(true)
    private val error = MutableStateFlow<String?>(null)
    val uiState = combine(repository.stock, query, loading, error) { items, search, busy, failure ->
        PesquisaUiState(
            items.filter {
                listOf(it.name, it.reference, it.location).any { value -> value.contains(search, ignoreCase = true) }
            },
            search, busy, failure,
        )
    }.stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), PesquisaUiState())

    init {
        refresh()
    }

    fun search(value: String) {
        query.value = value
    }

    fun refresh() {
        viewModelScope.launch {
            loading.value = true
            error.value = null
            try {
                repository.refresh()
            } catch (cancelled: CancellationException) {
                throw cancelled
            } catch (_: Exception) {
                error.value = "Não foi possível carregar o stock. Tente novamente."
            } finally {
                loading.value = false
            }
        }
    }
}
