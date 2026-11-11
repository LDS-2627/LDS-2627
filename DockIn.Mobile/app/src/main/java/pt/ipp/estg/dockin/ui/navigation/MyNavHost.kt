package pt.ipp.estg.dockin.ui.navigation

import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.navigation.NavHostController
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import pt.ipp.estg.dockin.model.Perfil
import pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa.PesquisaScreen
import pt.ipp.estg.dockin.ui.features.gestorstock.GestorStockScreen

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
            composable(InternalRoutes.Stock.name) {
                PesquisaScreen(area = InternalRoutes.Stock)
            }

            composable(InternalRoutes.Movements.name) {
                Box(Modifier.fillMaxSize().padding(24.dp), contentAlignment = Alignment.Center) {
                    Text("${InternalRoutes.Movements.label} — ecrã em preparação")
                }
            }
        }

        if (profile == Perfil.GestorStock) {
            composable(InternalRoutes.StockManagement.name) {
                GestorStockScreen()
            }
        }
    }
}
