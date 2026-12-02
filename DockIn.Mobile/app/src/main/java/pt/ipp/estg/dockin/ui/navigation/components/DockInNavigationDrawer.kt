package pt.ipp.estg.dockin.ui.navigation.components

import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.DrawerValue
import androidx.compose.material3.MaterialTheme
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
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.navigation.compose.currentBackStackEntryAsState
import androidx.navigation.compose.rememberNavController
import androidx.navigation.NavDestination.Companion.hierarchy
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.model.Perfil
import pt.ipp.estg.dockin.ui.navigation.areas

@Composable
fun DockInNavigationDrawer(profile: Perfil, onTerminarSessao: () -> Unit) {
    val drawerState = rememberDrawerState(initialValue = DrawerValue.Closed)
    val navController = rememberNavController()
    val scope = rememberCoroutineScope()
    val backStackEntry by navController.currentBackStackEntryAsState()

    ModalNavigationDrawer(
        drawerState = drawerState,
        drawerContent = {
            ModalDrawerSheet {
                Spacer(Modifier.height(12.dp))
                Text(
                    text = "DockIn",
                    style = MaterialTheme.typography.titleLarge,
                    textAlign = TextAlign.Center,
                    modifier = Modifier.fillMaxWidth().padding(16.dp),
                )
                profile.areas.forEach { route ->

                    NavigationDrawerItem(
                        label = { Text(route.label) },
                        selected = backStackEntry?.destination?.hierarchy?.any { it.route == route.name } == true,
                        onClick = {
                            navController.navigate(route.name) {
                                popUpTo(profile.areas.first().name) { saveState = true }
                                launchSingleTop = true
                                restoreState = false
                            }
                            scope.launch { drawerState.close() }
                        },
                        modifier = Modifier
                            .padding(NavigationDrawerItemDefaults.ItemPadding)
                            .testTag("menu-${route.name}"),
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
