package pt.ipp.estg.dockin.ui.navigation

import pt.ipp.estg.dockin.ui.viewmodels.HomeViewModel

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel

@Composable
fun HomeScreen(profile: DemoProfile, onAreaClick: (InternalRoutes) -> Unit, model: HomeViewModel = viewModel()) {
    val state by model.uiState.collectAsStateWithLifecycle()
    LazyColumn(
        modifier = Modifier.fillMaxSize(), contentPadding = PaddingValues(20.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp),
    ) {
        item {
            Text("Bem-vindo ao DockIn", style = MaterialTheme.typography.headlineMedium)
            Text(profile.label, style = MaterialTheme.typography.titleMedium)
        }
        item {
            Card(Modifier.fillMaxWidth(), colors = CardDefaults.cardColors(containerColor = MaterialTheme.colorScheme.primaryContainer)) {
                Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                    Text("O seu armazém, à mão", style = MaterialTheme.typography.titleLarge)
                    Text("Consulte as existências e acompanhe o trabalho no armazém.")
                    Text("Dados de demonstração · sem autenticação real", style = MaterialTheme.typography.bodySmall)
                }
            }
        }
        profile.areas.forEach { route ->
            item {
                OutlinedCard(onClick = { onAreaClick(route) }, modifier = Modifier.fillMaxWidth()) {
                    Column(Modifier.padding(20.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                        Text(route.label, style = MaterialTheme.typography.titleMedium)
                        Text(
                            when (route) {
                                InternalRoutes.Stock -> "Pesquise artigos, lotes e localizações."
                                InternalRoutes.Movements -> "Registe entradas e saídas de demonstração."
                                InternalRoutes.StockManagement -> "Acompanhe quantidades e níveis mínimos."
                                InternalRoutes.Alerts -> "Consulte stock baixo e validades próximas."
                                InternalRoutes.Inventory -> "Consulte as existências por lote e localização."
                                else -> "Aceda à sua área."
                            }, style = MaterialTheme.typography.bodyMedium,
                        )
                    }
                }
            }
        }
        item {
            OutlinedButton(onClick = model::checkConnection, enabled = !state.loading, modifier = Modifier.fillMaxWidth()) {
                Text(if (state.loading) "A contactar a API…" else "Verificar ligação à API")
            }
            state.message?.let { Text(it, modifier = Modifier.padding(top = 8.dp)) }
        }
    }
}
