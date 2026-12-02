package pt.ipp.estg.dockin.ui.features.gestorstock.alertas

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.data.remote.dto.PaginaAlertas
import pt.ipp.estg.dockin.model.ErroApi

private const val PRIMEIRA_PAGINA = 1

// Sem página e sem erro, o pedido ainda está em curso ou por fazer.
data class AlertasEstado<P : PaginaAlertas>(
    val pesquisa: String = "",
    val numeroPagina: Int = PRIMEIRA_PAGINA,
    val pagina: P? = null,
    val erro: String? = null,
)

// F009 e F010 — o mesmo comportamento para os dois alertas; só muda a consulta feita à API.
class AlertasViewModel<P : PaginaAlertas>(
    private val consultar: suspend (pesquisa: String, pagina: Int) -> P,
) : ViewModel() {
    private val _estado = MutableStateFlow(AlertasEstado<P>())
    val estado = _estado.asStateFlow()
    private var pedido: Job? = null

    fun pesquisar(termo: String) {
        carregar(termo.trim(), PRIMEIRA_PAGINA)
    }

    fun irParaPagina(pagina: Int) {
        carregar(_estado.value.pesquisa, pagina)
    }

    fun atualizar() {
        carregar(_estado.value.pesquisa, _estado.value.numeroPagina)
    }

    private fun carregar(pesquisa: String, numeroPagina: Int) {
        if (numeroPagina < PRIMEIRA_PAGINA || pedido?.isActive == true) {
            return
        }

        // O que foi pedido guarda-se já, para "atualizar" repetir o mesmo pedido depois de uma falha.
        _estado.value = AlertasEstado(pesquisa, numeroPagina)

        pedido = viewModelScope.launch {
            try {
                val pagina = consultarPaginaComItens(pesquisa, numeroPagina)
                _estado.value = AlertasEstado(pesquisa, pagina.numeroPagina, pagina)
            } catch (erro: ErroApi) {
                _estado.value = AlertasEstado(pesquisa, numeroPagina, erro = erro.message)
            }
        }
    }

    // Se os alertas da página entretanto desapareceram, volta à primeira.
    private suspend fun consultarPaginaComItens(pesquisa: String, numeroPagina: Int): P {
        val pagina = consultar(pesquisa, numeroPagina)
        val ficouVazia = pagina.itens.isEmpty() && numeroPagina > PRIMEIRA_PAGINA
        return if (ficouVazia) consultar(pesquisa, PRIMEIRA_PAGINA) else pagina
    }
}
