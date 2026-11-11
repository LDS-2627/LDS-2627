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
import pt.ipp.estg.dockin.domain.model.Perfil

@Composable
fun MyNavHost(
    navController: NavHostController,
    profile: Perfil,
    modifier: Modifier = Modifier,
) {
    NavHost(
        navController = navController,
        startDestination = InternalRoutes.Home.name,
        modifier = modifier,
    ) {
        composable(InternalRoutes.Home.name) {
            HomeScreen(profile = profile, onAreaClick = { route -> navController.navigate(route.name) })
        }
        profile.areas.forEach { route ->
            composable(route.name) {
                Box(Modifier.fillMaxSize().padding(24.dp), contentAlignment = Alignment.Center) {
                    Text("${route.label} — ecrã em preparação")
                }
            }
        }
    }
}
