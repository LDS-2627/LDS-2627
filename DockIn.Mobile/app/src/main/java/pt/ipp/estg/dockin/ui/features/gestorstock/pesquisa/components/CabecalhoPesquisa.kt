package pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier

@Composable
fun CabecalhoPesquisa(title: String) {
    Column {
        Text(title, style = MaterialTheme.typography.headlineMedium)
        Text("Dados de demonstração · alterações apenas nesta sessão", style = MaterialTheme.typography.bodySmall)
    }
}

@Composable
fun ResumoPesquisa(count: Int, loading: Boolean, onRefresh: () -> Unit) {
    Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
        Text("$count lotes", style = MaterialTheme.typography.titleMedium)
        TextButton(onClick = onRefresh, enabled = !loading) { Text("Atualizar") }
    }
}
