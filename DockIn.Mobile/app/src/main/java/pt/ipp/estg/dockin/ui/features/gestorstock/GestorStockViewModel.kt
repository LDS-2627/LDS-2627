package pt.ipp.estg.dockin.ui.features.gestorstock

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.Job
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.data.repository.GestorStockRepository
import pt.ipp.estg.dockin.model.ErroApi

data class CartaoConsulta(val id: String, val titulo: String, val linhas: List<String>)

data class GestorStockEstado(
    val localizacaoId: String? = null,
    val resumo: String? = null,
    val itens: List<CartaoConsulta> = emptyList(),
    val consultado: Boolean = false,
    val aCarregar: Boolean = false,
    val erro: String? = null,
)

// F005 — existências de uma localização (ConsultaGestorViewModel no modelo de classes Mobile).
// No Mobile o Gestor só tem o GET /localizacoes/{id}/stock (I015 §6.1), por isso a localização é indicada pelo ID.
class GestorStockViewModel(
    private val repository: GestorStockRepository,
) : ViewModel() {
    private val _estado = MutableStateFlow(GestorStockEstado())
    val estado = _estado.asStateFlow()
    private var pedido: Job? = null

    fun consultar(localizacao: String) {
        val id = localizacao.trim()

        if (id.toLongOrNull()?.let { it > 0 } != true) {
            _estado.value = GestorStockEstado(erro = "Indique um identificador de localização válido, superior a zero.")
            return
        }
        if (pedido?.isActive == true) {
            return
        }

        // O ID pedido guarda-se já, para "atualizar" repetir a mesma consulta mesmo depois de uma falha.
        _estado.value = _estado.value.copy(localizacaoId = id, aCarregar = true, erro = null)

        pedido = viewModelScope.launch {
            try {
                val resposta = repository.consultarExistencias(id)

                _estado.value = _estado.value.copy(
                    resumo = "${resposta.codigo} · ${resposta.tipo}" +
                        (if (resposta.ativa) "" else " · Localização inativa") +
                        when {
                            !resposta.temRegistos -> "\nSem registos de existências nesta localização."
                            !resposta.temStock -> "\nExistem registos, todos com quantidade zero."
                            else -> ""
                        },
                    itens = resposta.existencias.map {
                        CartaoConsulta(
                            it.stockLocalizacaoId, it.nomeArtigo, listOf(
                                "Lote: ${it.referenciaLote}",
                                "Quantidade: ${it.quantidade} ${it.unidade}",
                                "Validade: ${it.validade ?: "Sem validade"}" + if (it.expirado) " · Expirado" else "",
                                if (it.artigoAtivo) "Artigo ativo" else "Artigo inativo",
                            ),
                        )
                    },
                    consultado = true,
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

    fun atualizar() {
        _estado.value.localizacaoId?.let { consultar(it) }
    }

    fun limpar() {
        pedido?.cancel()
        _estado.value = GestorStockEstado()
    }
}
