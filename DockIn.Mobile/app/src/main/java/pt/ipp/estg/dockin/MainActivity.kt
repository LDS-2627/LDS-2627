package pt.ipp.estg.dockin

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Button
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import pt.ipp.estg.dockin.core.network.ApiClient
import pt.ipp.estg.dockin.core.network.ApiResult
import java.util.concurrent.Executors

private enum class Profile(val label: String) { OPERADOR("Operador"), GESTOR("Gestor de Stock") }

class MainActivity : ComponentActivity() {
    private val executor = Executors.newSingleThreadExecutor()
    private var profile by mutableStateOf<Profile?>(null)
    private var result by mutableStateOf<String?>(null)
    private var area by mutableStateOf<String?>(null)
    private var loading by mutableStateOf(false)

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContent { MaterialTheme { Surface(Modifier.fillMaxSize()) { Home() } } }
    }

    @Composable
    private fun Home() {
        Column(Modifier.fillMaxSize().padding(24.dp), verticalArrangement = Arrangement.Center) {
            Text("DockIn", style = MaterialTheme.typography.headlineLarge)
            Spacer(Modifier.height(12.dp))
            if (profile == null) {
                Text("Demonstração da navegação por perfil. A autenticação será integrada na I058.")
                Spacer(Modifier.height(20.dp))
                Button(onClick = { profile = Profile.OPERADOR }, modifier = Modifier.fillMaxWidth()) {
                    Text("Entrar como Operador")
                }
                Button(onClick = { profile = Profile.GESTOR }, modifier = Modifier.fillMaxWidth()) {
                    Text("Entrar como Gestor de Stock")
                }
            } else {
                Text("Área: ${profile!!.label}", style = MaterialTheme.typography.titleLarge)
                Spacer(Modifier.height(12.dp))
                if (area != null) {
                    Text(area!!, style = MaterialTheme.typography.headlineSmall)
                    Text("Ecrã base para a funcionalidade desta área.")
                    OutlinedButton(onClick = { area = null }) { Text("Voltar às áreas") }
                } else {
                    val areas = when (profile) {
                        Profile.OPERADOR -> listOf("Consulta de stock", "Movimentos")
                        Profile.GESTOR -> listOf("Gestão de stock", "Alertas", "Inventário")
                        null -> emptyList()
                    }
                    areas.forEach { name ->
                        OutlinedButton(onClick = { area = name }, modifier = Modifier.fillMaxWidth()) {
                            Text(name)
                        }
                    }
                }
                Spacer(Modifier.height(20.dp))
                Button(onClick = ::checkApi, enabled = !loading, modifier = Modifier.fillMaxWidth()) {
                    Text(if (loading) "A contactar a API…" else "Verificar comunicação com a API")
                }
                result?.let {
                    Spacer(Modifier.height(12.dp))
                    Text(it)
                }
                OutlinedButton(onClick = { profile = null; area = null; result = null }, modifier = Modifier.fillMaxWidth()) {
                    Text("Trocar perfil de demonstração")
                }
            }
        }
    }

    private fun checkApi() {
        loading = true
        result = null
        executor.execute {
            val response = ApiClient(this).get("auth/me")
            runOnUiThread {
                result = when (response) {
                    is ApiResult.Success -> "API acessível."
                    is ApiResult.Failure -> listOfNotNull(response.code, response.message).joinToString(": ")
                }
                loading = false
            }
        }
    }

    override fun onDestroy() {
        executor.shutdownNow()
        super.onDestroy()
    }
}
