package pt.ipp.estg.dockin.ui.navigation

import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.navigation.NavHostController
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import pt.ipp.estg.dockin.ui.movements.MovementsScreen
import pt.ipp.estg.dockin.ui.pesquisa.MainScreen

@Composable
fun MyNavHost(navController: NavHostController, profile: DemoProfile, modifier: Modifier = Modifier) {
    NavHost(navController = navController, startDestination = InternalRoutes.Home.name, modifier = modifier) {
        composable(InternalRoutes.Home.name) {
            HomeScreen(profile = profile, onAreaClick = { route -> navController.navigate(route.name) { launchSingleTop = true } })
        }
        profile.areas.forEach { route ->
            composable(route.name) {
                when (route) {
                    InternalRoutes.Movements -> MovementsScreen()
                    else -> MainScreen(area = route)
                }
            }
        }
    }
}
