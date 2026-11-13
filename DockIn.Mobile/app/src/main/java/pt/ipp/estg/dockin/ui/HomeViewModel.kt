package pt.ipp.estg.dockin.ui

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository

class HomeViewModel(
    private val sessoes: SessaoRepository
) : ViewModel() {
    // Observa a mesma sessão usada pelo acesso; não mantém uma cópia independente.
    val sessao = sessoes.sessao

    fun terminarSessao() {
        viewModelScope.launch { sessoes.terminarSessao() }
    }
}
