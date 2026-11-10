package pt.ipp.estg.dockin.ui.navigation

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.core.network.ApiClient
import pt.ipp.estg.dockin.core.network.ApiResult

private enum class Profile(val label: String, val areas: List<String>) {
    OPERADOR("Operador", listOf("Consulta de stock", "Movimentos")),
    GESTOR("Gestor de Stock", listOf("Gestão de stock", "Alertas", "Inventário")),
}

@Composable
fun HomeScreen() {
    val context = LocalContext.current
    val api = remember(context) { ApiClient(context.applicationContext) }
    val scope = rememberCoroutineScope()

    var profile by remember { mutableStateOf<Profile?>(null) }
    var area by remember { mutableStateOf<String?>(null) }
    var result by remember { mutableStateOf<ApiResult?>(null) }
    var loading by remember { mutableStateOf(false) }

    Scaffold { innerPadding ->
        Column(
            modifier = Modifier
                .fillMaxSize()
                .padding(innerPadding)
                .verticalScroll(rememberScrollState())
                .padding(24.dp),
            verticalArrangement = Arrangement.Center,
        ) {
            Text("DockIn", style = MaterialTheme.typography.headlineLarge)
            Spacer(Modifier.height(16.dp))

            val selectedProfile = profile
            if (selectedProfile == null) {
                Text("Demonstração da navegação por perfil. A autenticação será integrada na I058.")
                Spacer(Modifier.height(16.dp))
                Profile.entries.forEach { option ->
                    Button(
                        onClick = { profile = option },
                        modifier = Modifier.fillMaxWidth(),
                    ) {
                        Text("Entrar como ${option.label}")
                    }
                }
            } else {
                Text("Área: ${selectedProfile.label}", style = MaterialTheme.typography.titleLarge)
                Spacer(Modifier.height(12.dp))

                val selectedArea = area
                if (selectedArea == null) {
                    selectedProfile.areas.forEach { name ->
                        OutlinedButton(
                            onClick = { area = name },
                            modifier = Modifier.fillMaxWidth(),
                        ) {
                            Text(name)
                        }
                    }
                } else {
                    Text(selectedArea, style = MaterialTheme.typography.headlineSmall)
                    OutlinedButton(onClick = { area = null }) { Text("Voltar às áreas") }
                }

                Spacer(Modifier.height(16.dp))
                Button(
                    onClick = {
                        scope.launch {
                            loading = true
                            result = null
                            try {
                                result = api.get("auth/me")
                            } finally {
                                loading = false
                            }
                        }
                    },
                    enabled = !loading,
                    modifier = Modifier.fillMaxWidth(),
                ) {
                    Text(if (loading) "A contactar a API…" else "Verificar comunicação com a API")
                }

                result?.let { response ->
                    Spacer(Modifier.height(12.dp))
                    Text(
                        when (response) {
                            is ApiResult.Success -> "API acessível."
                            is ApiResult.Failure -> listOfNotNull(response.code, response.message)
                                .joinToString(": ")
                        },
                    )
                }

                OutlinedButton(
                    onClick = { profile = null; area = null; result = null },
                    modifier = Modifier.fillMaxWidth(),
                ) {
                    Text("Trocar perfil de demonstração")
                }
            }
        }
    }
}
