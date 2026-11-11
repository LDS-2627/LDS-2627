package pt.ipp.estg.dockin.ui.navigation

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Button
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import pt.ipp.estg.dockin.ui.navigation.components.DockInNavigationDrawer

@Composable
fun DockInApp() {
    var profile by remember { mutableStateOf<DemoProfile?>(null) }

    val selectedProfile = profile
    if (selectedProfile == null) {
        Column(
            modifier = Modifier.fillMaxSize().padding(24.dp),
            verticalArrangement = Arrangement.Center,
        ) {
            Text("DockIn", style = MaterialTheme.typography.headlineLarge)
            Spacer(Modifier.height(16.dp))
            Text("Demonstração da navegação por perfil. A autenticação será integrada na I058.")
            Spacer(Modifier.height(16.dp))
            DemoProfile.entries.forEach { option ->
                Button(
                    onClick = { profile = option },
                    modifier = Modifier.fillMaxWidth(),
                ) {
                    Text("Entrar como ${option.label}")
                }
            }
        }
    } else {
        key(selectedProfile) {
            DockInNavigationDrawer(
                profile = selectedProfile,
                onChangeProfile = { profile = null },
            )
        }
    }
}
