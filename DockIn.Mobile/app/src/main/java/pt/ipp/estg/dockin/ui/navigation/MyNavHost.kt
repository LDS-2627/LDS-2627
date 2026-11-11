package pt.ipp.estg.dockin.ui.navigation

import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.navigation.NavHostController
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import pt.ipp.estg.dockin.di.Dependencias
import pt.ipp.estg.dockin.model.Perfil
import pt.ipp.estg.dockin.ui.features.gestorstock.GestorStockScreen
import pt.ipp.estg.dockin.ui.features.gestorstock.GestorStockViewModel
import pt.ipp.estg.dockin.ui.features.inventario.PesquisaExistenciasScreen
import pt.ipp.estg.dockin.ui.features.inventario.PesquisaExistenciasViewModel

@Composable
fun MyNavHost(
    navController: NavHostController,
    profile: Perfil,
    modifier: Modifier = Modifier,
) {
    NavHost(
        navController = navController,
        startDestination = profile.areas.first().name,
        modifier = modifier,
    ) {
        if (profile == Perfil.Operador) {
            // Pesquisa de existências (I065, F011).
            composable(InternalRoutes.Stock.name) {
                val model: PesquisaExistenciasViewModel = viewModel {
                    PesquisaExistenciasViewModel(Dependencias.inventarioRepository)
                }
                PesquisaExistenciasScreen(model)
            }
        }

        if (profile == Perfil.GestorStock) {
            // Existências de uma localização (I065, F005).
            composable(InternalRoutes.StockManagement.name) {
                val model: GestorStockViewModel = viewModel {
                    GestorStockViewModel(Dependencias.gestorStockRepository)
                }
                GestorStockScreen(model)
            }
        }
    }
}
