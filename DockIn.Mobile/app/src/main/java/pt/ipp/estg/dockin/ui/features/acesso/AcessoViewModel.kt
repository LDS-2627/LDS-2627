package pt.ipp.estg.dockin.ui.features.acesso

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.data.repository.SessaoRepository
import pt.ipp.estg.dockin.domain.model.ErroApi
import pt.ipp.estg.dockin.domain.model.Sessao

// O que o ecrã de acesso mostra em cada momento.
data class AcessoEstado(
    val identificacao: String = "",
    val palavraPasse: String = "",
    val aEnviar: Boolean = false,
    val mensagemErro: String? = null,
) {
    // Substitui o toString() automático para as credenciais nunca aparecerem em logs.
    override fun toString(): String = "AcessoEstado(aEnviar=$aEnviar, mensagemErro=$mensagemErro)"
}

// Lógica do ecrã M-ACC-01 (modelo de classes do frontend mobile: AcessoViewModel).
class AcessoViewModel(private val sessoes: SessaoRepository) : ViewModel() {
    private val _estado = MutableStateFlow(AcessoEstado())
    val estado: StateFlow<AcessoEstado> = _estado.asStateFlow()

    // null = sem sessão; com sessão, a aplicação abre a área do perfil.
    val sessao: StateFlow<Sessao?> = sessoes.sessao

    fun alterarIdentificacao(valor: String) {
        _estado.update { it.copy(identificacao = valor, mensagemErro = null) }
    }

    fun alterarPalavraPasse(valor: String) {
        _estado.update { it.copy(palavraPasse = valor, mensagemErro = null) }
    }

    fun autenticar() {
        val atual = _estado.value
        if (atual.aEnviar) {
            return
        }

        val identificacao = atual.identificacao.trim()
        if (identificacao.isEmpty() || atual.palavraPasse.isEmpty()) {
            _estado.update { it.copy(mensagemErro = "Indique a identificação e a palavra-passe.") }
            return
        }

        _estado.update { it.copy(aEnviar = true, mensagemErro = null) }
        viewModelScope.launch {
            try {
                sessoes.autenticar(identificacao, atual.palavraPasse)
                // As credenciais são transitórias: depois de entrar deixam de estar em memória.
                _estado.value = AcessoEstado()
            } catch (erro: ErroApi) {
                _estado.update { it.copy(aEnviar = false, palavraPasse = "", mensagemErro = erro.message) }
            }
        }
    }

    fun terminarSessao() {
        viewModelScope.launch { sessoes.terminarSessao() }
    }
}
