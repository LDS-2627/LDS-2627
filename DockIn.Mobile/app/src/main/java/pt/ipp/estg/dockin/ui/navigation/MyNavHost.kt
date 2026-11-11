package pt.ipp.estg.dockin.ui.navigation

import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.navigation.NavHostController
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import pt.ipp.estg.dockin.model.Perfil
import pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa.PesquisaScreen
import pt.ipp.estg.dockin.ui.features.gestorstock.GestorStockScreen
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
            // Ecrã inicial do Operador: mostra alguns itens de stock para não abrir vazio.
            composable(InternalRoutes.OperatorHome.name) {
                OperadorScreen()
            }

            // Registo de entradas de stock e comprovativo (I059).
            composable(InternalRoutes.StockEntry.name) {
                EntradaStockScreen()
            }

            composable(InternalRoutes.Stock.name) {
                PesquisaScreen(area = InternalRoutes.Stock)
            }
        }

        if (profile == Perfil.GestorStock) {
            composable(InternalRoutes.StockManagement.name) {
                GestorStockScreen()
            }
        }
    }
}
