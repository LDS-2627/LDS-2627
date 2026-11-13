package pt.ipp.estg.dockin.ui.navigation.components

import androidx.compose.foundation.layout.padding
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ExitToApp
import androidx.compose.material.icons.filled.Menu
import androidx.compose.material3.DrawerState
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.Scaffold
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.ui.Modifier
import androidx.navigation.NavHostController
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.model.Perfil
import pt.ipp.estg.dockin.ui.navigation.MyNavHost

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun DockInScaffold(
    profile: Perfil,
    drawerState: DrawerState,
    navController: NavHostController,
    onTerminarSessao: () -> Unit,
) {
    val scope = rememberCoroutineScope()
    Scaffold(
        topBar = {
            TopAppBar(
                title = {},
                navigationIcon = {
                    IconButton(onClick = { scope.launch { drawerState.open() } }) {
                        Icon(Icons.Default.Menu, contentDescription = "Abrir menu de navegação")
                    }
                },
                actions = {
                    IconButton(onClick = onTerminarSessao) {
                        Icon(Icons.AutoMirrored.Filled.ExitToApp, contentDescription = "Terminar sessão")
                    }
                },
            )
        },
    ) { padding ->
        MyNavHost(
            navController = navController,
            profile = profile,
            modifier = Modifier.padding(padding),
        )
    }
}
