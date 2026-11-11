package pt.ipp.estg.dockin.ui.features.inventario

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

data class PesquisaExistenciasEstado(
    val pesquisa: String = "",
    val resultados: List<PesquisaExistenciaDto> = emptyList(),
    val numeroPagina: Int = 1,
    val tamanhoPagina: Int = 10,
    val total: Long = 0,
    val aCarregar: Boolean = false,
    val pesquisaConcluida: Boolean = false,
    val erro: String? = null,
)

// F011 — pesquisa de existências do Operador (InventarioViewModel no modelo de classes Mobile).
// A pesquisa procura no artigo, no lote e na localização; a paginação é feita pela API.
class PesquisaExistenciasViewModel(
    private val repository: InventarioRepository,
) : ViewModel() {
    private val _estado = MutableStateFlow(PesquisaExistenciasEstado())
    val estado = _estado.asStateFlow()
    private var pedido: Job? = null

    fun pesquisar(termo: String, pagina: Int = 1) {
        if (pagina < 1) {
            return
        }
        if (pedido?.isActive == true) {
            return
        }
        val pesquisa = termo.trim()

        // O que foi pedido guarda-se já, para "atualizar" repetir o mesmo pedido mesmo depois de uma falha.
        _estado.value = _estado.value.copy(
            pesquisa = pesquisa,
            numeroPagina = pagina,
            resultados = emptyList(),
            aCarregar = true,
            pesquisaConcluida = false,
            erro = null,
        )

        pedido = viewModelScope.launch {
            try {
                val resposta = repository.pesquisarExistencias(pesquisa, pagina)

                _estado.value = _estado.value.copy(
                    resultados = resposta.itens,
                    numeroPagina = resposta.numeroPagina,
                    tamanhoPagina = resposta.tamanhoPagina,
                    total = resposta.total,
                    pesquisaConcluida = true,
                )

            } catch (erro: CancellationException) {
                throw erro

            } catch (erro: ErroApi) {
                _estado.value = _estado.value.copy(erro = erro.message)

            } finally {
                _estado.value = _estado.value.copy(aCarregar = false)
            }
        }
    }

    fun irParaPagina(pagina: Int) {
        pesquisar(_estado.value.pesquisa, pagina)
    }

    fun atualizar() {
        pesquisar(_estado.value.pesquisa, _estado.value.numeroPagina)
    }
}
