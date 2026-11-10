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

@Composable
fun HomeScreen(profile: DemoProfile, onAreaClick: (InternalRoutes) -> Unit) {
    val context = LocalContext.current
    val api = remember(context) { ApiClient(context.applicationContext) }
    val scope = rememberCoroutineScope()

    var result by remember { mutableStateOf<ApiResult?>(null) }
    var loading by remember { mutableStateOf(false) }

    Column(
        modifier = Modifier.fillMaxSize().verticalScroll(rememberScrollState()).padding(24.dp),
        verticalArrangement = Arrangement.Center,
    ) {
        Text("Início", style = MaterialTheme.typography.headlineLarge)
        Spacer(Modifier.height(16.dp))
        Text("Área: ${profile.label}", style = MaterialTheme.typography.titleLarge)
        Spacer(Modifier.height(12.dp))
        profile.areas.forEach { route ->
            OutlinedButton(
                onClick = { onAreaClick(route) },
                modifier = Modifier.fillMaxWidth(),
            ) {
                Text(route.label)
            }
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
    }
}
