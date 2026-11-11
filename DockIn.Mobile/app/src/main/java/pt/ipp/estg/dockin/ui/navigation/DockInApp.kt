package pt.ipp.estg.dockin.ui.navigation

import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.lifecycle.viewmodel.compose.viewModel
import pt.ipp.estg.dockin.app.di.Dependencias
import pt.ipp.estg.dockin.ui.features.acesso.AcessoScreen
import pt.ipp.estg.dockin.ui.features.acesso.AcessoViewModel
import pt.ipp.estg.dockin.ui.navigation.components.DockInNavigationDrawer

// Sem sessão mostra o ecrã de acesso; com sessão abre a área do perfil autenticado.
@Composable
fun DockInApp() {
    val acesso: AcessoViewModel = viewModel { AcessoViewModel(Dependencias.sessaoRepository) }
    val sessao by acesso.sessao.collectAsState()

    val atual = sessao
    if (atual == null) {
        AcessoScreen(acesso)
    } else {
        // A chave é o token: cada sessão nova começa com a navegação limpa, sem ecrãs da anterior.
        key(atual.token) {
            DockInNavigationDrawer(
                profile = atual.utilizador.perfil,
                onTerminarSessao = acesso::terminarSessao,
            )
        }
    }
}
