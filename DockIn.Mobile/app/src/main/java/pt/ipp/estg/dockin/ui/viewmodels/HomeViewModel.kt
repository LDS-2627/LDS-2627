package pt.ipp.estg.dockin.ui.viewmodels

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.data.ConnectionRepository

data class HomeUiState(val loading: Boolean = false, val message: String? = null)

class HomeViewModel(private val repository: ConnectionRepository = ConnectionRepository()) : ViewModel() {
    private val state = MutableStateFlow(HomeUiState())
    val uiState = state.asStateFlow()

    fun checkConnection() {
        if (state.value.loading) return
        state.value = HomeUiState(loading = true)
        viewModelScope.launch {
            try {
                state.value = HomeUiState(message = repository.check())
            } catch (cancelled: CancellationException) {
                throw cancelled
            } catch (_: Exception) {
                state.value = HomeUiState(message = "Não foi possível contactar a API. Verifique a ligação e o endereço.")
            }
        }
    }
}
