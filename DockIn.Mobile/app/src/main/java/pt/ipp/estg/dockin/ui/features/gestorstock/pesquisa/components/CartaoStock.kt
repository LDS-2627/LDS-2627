package pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.ElevatedCard
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import pt.ipp.estg.dockin.data.repository.StockItem

@Composable
fun CartaoStock(item: StockItem, showMinimum: Boolean = false) {
    ElevatedCard(Modifier.fillMaxWidth()) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Text(item.name, style = MaterialTheme.typography.titleMedium)
            Text("Lote ${item.reference}", style = MaterialTheme.typography.bodyMedium)
            Text(item.location, style = MaterialTheme.typography.bodyMedium)
            Text("${item.quantity} ${item.unit}", style = MaterialTheme.typography.headlineSmall)
            if (showMinimum) Text("Mínimo: ${item.minimum} ${item.unit}")
            Text("Validade: ${item.validity}", style = MaterialTheme.typography.bodySmall)
            if (item.lowStock) Text("Stock abaixo do mínimo", color = MaterialTheme.colorScheme.error)
            if (item.expiresSoon) Text("Validade próxima · exemplo", color = MaterialTheme.colorScheme.error)
        }
    }
}
