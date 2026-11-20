package pt.ipp.estg.dockin.ui.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.unit.dp
import pt.ipp.estg.dockin.model.Movimento

@Composable
fun ComprovativoMovimento(
    movimento: Movimento, titulo: String, acao: String, aoContinuar: () -> Unit,
    etiquetaAcao: String = "novo-movimento",
) {
    Text(titulo, style = MaterialTheme.typography.titleMedium)
    Card(modifier = Modifier.fillMaxWidth().testTag("comprovativo")) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Text("Movimento n.º: ${movimento.id}")
            Text("Tipo: ${movimento.tipo}")
            Text("Posição de stock: ${movimento.stockLocalizacaoId}")
            Text(
                text = "Quantidade resultante: ${movimento.quantidadeResultante}",
                style = MaterialTheme.typography.titleMedium,
                modifier = Modifier.testTag("quantidade-resultante"),
            )
            Text("Registado em: ${formatarInstante(movimento.data)}")
        }
    }
    Button(onClick = aoContinuar, modifier = Modifier.fillMaxWidth().testTag(etiquetaAcao)) {
        Text(acao)
    }
}

private fun formatarInstante(instante: String): String {
    val semZona = instante.removeSuffix("Z").replace('T', ' ')
    return semZona.take("yyyy-MM-dd HH:mm:ss".length) + " UTC"
}
