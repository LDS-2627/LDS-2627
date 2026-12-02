package pt.ipp.estg.dockin.ui

import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LifecycleEventEffect
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import pt.ipp.estg.dockin.di.Dependencias
import pt.ipp.estg.dockin.ui.features.acesso.AcessoScreen
import pt.ipp.estg.dockin.ui.features.acesso.AcessoViewModel
import pt.ipp.estg.dockin.ui.navigation.components.DockInNavigationDrawer

// Ponto de entrada: a sessão determina se mostra o acesso ou a navegação do perfil.
@Composable
fun HomeScreen() {
    val homeViewModel: HomeViewModel = viewModel { HomeViewModel(Dependencias.sessaoRepository) }
    val estadoSessao by homeViewModel.sessao.collectAsStateWithLifecycle()
    val atual = estadoSessao

    // Ao voltar à aplicação, uma sessão que expirou entretanto dá lugar ao acesso.
    LifecycleEventEffect(Lifecycle.Event.ON_RESUME) { homeViewModel.verificarSessao() }

    if (atual == null) {
        val acesso = viewModel {
            AcessoViewModel(Dependencias.sessaoRepository)
        }

        AcessoScreen(acesso)
    } else {

        DockInNavigationDrawer(
            profile = atual.utilizador.perfil,
            onTerminarSessao = { homeViewModel.terminarSessao() },
        )
    }
}
