package pt.ipp.estg.dockin.ui.components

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

/**
 * Cartão com os dados de um item de stock: artigo, lote, localização, quantidade e validade,
 * com avisos de stock baixo e de validade próxima.
 *
 * Fica em ui/components porque é reutilizado por vários ecrãs (Consulta de stock e
 * Início do Operador), para os itens terem o mesmo aspeto em toda a aplicação.
 *
 * @param showMinimum mostra também o nível mínimo do artigo.
 */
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
