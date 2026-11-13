package pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa.components

import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier

@Composable
fun BarraPesquisa(query: String, onQueryChange: (String) -> Unit) {
    OutlinedTextField(
        value = query,
        onValueChange = onQueryChange,
        label = { Text("Pesquisar artigo, lote ou localização") },
        singleLine = true,
        modifier = Modifier.fillMaxWidth(),
    )
}
