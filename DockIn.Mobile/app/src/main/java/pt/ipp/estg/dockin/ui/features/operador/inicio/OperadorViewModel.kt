package pt.ipp.estg.dockin.ui.features.operador.inicio

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.Job
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.data.remote.dto.PesquisaExistenciaDto
import pt.ipp.estg.dockin.data.repository.InventarioRepository
import pt.ipp.estg.dockin.model.ErroApi

/** Número de itens mostrados no ecrã inicial: só alguns, para dar contexto sem ocupar o ecrã todo. */
const val MAXIMO_ITENS_INICIO = 3

data class OperadorEstado(
    val itens: List<PesquisaExistenciaDto> = emptyList(),
    val carregamentoConcluido: Boolean = false,
    val erro: String? = null
)

class OperadorViewModel(
    private val repository: InventarioRepository
) : ViewModel() {

    private val _estado = MutableStateFlow(OperadorEstado())
    val estado = _estado.asStateFlow()
    private var pedido: Job? = null

    init {
        carregar()
    }

    fun atualizar() {
        carregar()
    }

    private fun carregar() {
        if (pedido?.isActive == true) {
            return
        }
        _estado.value = _estado.value.copy(
            itens = emptyList(),
            carregamentoConcluido = false,
            erro = null,
        )
        pedido = viewModelScope.launch {
            try {
                val resposta = repository.pesquisarExistencias("", 1)

                _estado.value = _estado.value.copy(
                    itens = resposta.itens.take(MAXIMO_ITENS_INICIO),
                    carregamentoConcluido = true,
                    erro = null
                )

            } catch (erro: CancellationException) {
                throw erro

            } catch (erro: ErroApi) {
                _estado.value = _estado.value.copy(
                    erro = erro.message
                )
            }
        }
    }

}
