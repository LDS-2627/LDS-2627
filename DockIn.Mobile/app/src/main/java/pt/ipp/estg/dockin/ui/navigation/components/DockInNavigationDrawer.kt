package pt.ipp.estg.dockin.ui.navigation.components

import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.DrawerValue
import androidx.compose.material3.ModalDrawerSheet
import androidx.compose.material3.ModalNavigationDrawer
import androidx.compose.material3.NavigationDrawerItem
import androidx.compose.material3.NavigationDrawerItemDefaults
import androidx.compose.material3.Text
import androidx.compose.material3.rememberDrawerState
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.navigation.compose.currentBackStackEntryAsState
import androidx.navigation.compose.rememberNavController
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.domain.model.Perfil
import pt.ipp.estg.dockin.ui.navigation.areas
import pt.ipp.estg.dockin.ui.navigation.InternalRoutes

@Composable
fun DockInNavigationDrawer(profile: Perfil, onTerminarSessao: () -> Unit) {
    val drawerState = rememberDrawerState(initialValue = DrawerValue.Closed)
    val navController = rememberNavController()
    val scope = rememberCoroutineScope()
    val backStackEntry by navController.currentBackStackEntryAsState()
    val currentRoute = backStackEntry?.destination?.route

    ModalNavigationDrawer(
        drawerState = drawerState,
        drawerContent = {
            ModalDrawerSheet {
                Spacer(Modifier.height(12.dp))
                (listOf(InternalRoutes.Home) + profile.areas).forEach { route ->
                    NavigationDrawerItem(
                        label = { Text(route.label) },
                        selected = currentRoute == route.name,
                        onClick = {
                            navController.navigate(route.name) {
                                popUpTo(InternalRoutes.Home.name) { saveState = true }
                                launchSingleTop = true
                                restoreState = route != InternalRoutes.Home
                            }
                            scope.launch { drawerState.close() }
                        },
                        modifier = Modifier.padding(NavigationDrawerItemDefaults.ItemPadding),
                    )
                }
            }
        },
    ) {
        DockInScaffold(
            profile = profile,
            drawerState = drawerState,
            navController = navController,
            onTerminarSessao = onTerminarSessao,
        )
    }
}
