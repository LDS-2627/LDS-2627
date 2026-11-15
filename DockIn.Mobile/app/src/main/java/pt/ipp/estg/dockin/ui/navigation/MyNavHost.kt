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
import pt.ipp.estg.dockin.ui.features.inventario.artigos.PesquisaArtigosScreen
import pt.ipp.estg.dockin.ui.features.inventario.artigos.PesquisaArtigosViewModel
import pt.ipp.estg.dockin.ui.features.inventario.stock.PesquisaExistenciasScreen
import pt.ipp.estg.dockin.ui.features.inventario.stock.PesquisaExistenciasViewModel
import pt.ipp.estg.dockin.ui.features.operador.entrada.EntradaStockScreen
import pt.ipp.estg.dockin.ui.features.operador.inicio.OperadorScreen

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
            composable(InternalRoutes.OperatorHome.name) {
                OperadorScreen()
            }

            composable(InternalRoutes.StockEntry.name) {
                EntradaStockScreen()
            }

            // Consulta de stock: pesquisa de existências (I065, F011).
            composable(InternalRoutes.Stock.name) {
                val model: PesquisaExistenciasViewModel = viewModel {
                    PesquisaExistenciasViewModel(Dependencias.inventarioRepository)
                }
                PesquisaExistenciasScreen(model)
            }

            // Pesquisa de artigos (I065, F011, RF-F011-01).
            composable(InternalRoutes.Articles.name) {
                val model: PesquisaArtigosViewModel = viewModel {
                    PesquisaArtigosViewModel(Dependencias.inventarioRepository)
                }
                PesquisaArtigosScreen(model)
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
