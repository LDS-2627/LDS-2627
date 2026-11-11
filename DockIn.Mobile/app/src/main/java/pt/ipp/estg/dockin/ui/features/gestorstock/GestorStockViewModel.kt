package pt.ipp.estg.dockin.ui.features.gestorstock

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.data.repository.GestorStockRepository
import pt.ipp.estg.dockin.model.ErroApi

data class CartaoConsulta(val id: String, val titulo: String, val linhas: List<String>)

data class GestorStockEstado(
    val aCarregar: Boolean = false,
    val erro: String? = null,
    val resumo: String? = null,
    val itens: List<CartaoConsulta> = emptyList(),
    val consultado: Boolean = false,
)

class GestorStockViewModel(
    private val repository: GestorStockRepository,
) : ViewModel() {
    private val _estado = MutableStateFlow(GestorStockEstado())
    val estado = _estado.asStateFlow()
    private var ultimaLocalizacao = ""

    fun consultar(localizacao: String = ultimaLocalizacao) {
        if (_estado.value.aCarregar) return
        val id = localizacao.trim()
        ultimaLocalizacao = id
        if (id.toLongOrNull()?.let { it > 0 } != true) {
            _estado.value = GestorStockEstado(erro = "Indique um identificador de localização válido, superior a zero.")
            return
        }
        _estado.value = _estado.value.copy(aCarregar = true, erro = null)
        viewModelScope.launch {
            try {
                val resposta = repository.consultarExistencias(id)
                val resultado = GestorStockEstado(
                    resumo = "${resposta.codigo} · ${resposta.tipo} · Armazém ${resposta.armazemId}" +
                        (if (resposta.ativa) "" else " · Localização inativa") +
                        when {
                            !resposta.temRegistos -> "\nSem registos de existências nesta localização."
                            !resposta.temStock -> "\nExistem registos, todos com quantidade zero."
                            else -> ""
                        },
                    itens = resposta.existencias.map {
                        CartaoConsulta(it.stockLocalizacaoId, it.nomeArtigo, listOf(
                            "Lote: ${it.referenciaLote}",
                            "Quantidade: ${it.quantidade} ${it.unidade}",
                            "Validade: ${it.validade ?: "Sem validade"}" + if (it.expirado) " · Expirado" else "",
                            if (it.artigoAtivo) "Artigo ativo" else "Artigo inativo",
                        ))
                    },
                    consultado = true,
                )
                _estado.value = resultado
            } catch (erro: CancellationException) {
                throw erro
            } catch (erro: ErroApi) {
                _estado.value = _estado.value.copy(aCarregar = false, erro = erro.message)
            }
        }
    }

    fun atualizar() = consultar()
}
