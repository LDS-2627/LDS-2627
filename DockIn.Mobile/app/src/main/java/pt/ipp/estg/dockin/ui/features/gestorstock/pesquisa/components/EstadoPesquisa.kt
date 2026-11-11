package pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa.components

import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.material3.LinearProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier

@Composable
fun EstadoPesquisa(loading: Boolean, error: String?, empty: Boolean, emptyMessage: String, onRetry: () -> Unit) {
    Column {
        if (loading) LinearProgressIndicator(Modifier.fillMaxWidth())
        if (error != null) {
            Text(error, color = MaterialTheme.colorScheme.error)
            OutlinedButton(onClick = onRetry) { Text("Tentar novamente") }
        }
        if (!loading && error == null && empty) Text(emptyMessage)
    }
}
