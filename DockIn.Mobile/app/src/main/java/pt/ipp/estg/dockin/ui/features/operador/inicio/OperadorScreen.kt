package pt.ipp.estg.dockin.ui.features.operador.inicio

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import pt.ipp.estg.dockin.data.repository.StockItem
import pt.ipp.estg.dockin.ui.components.CartaoStock

/**
 * Ecrã inicial do Operador: é o primeiro ecrã depois do login e para onde o botão
 * "voltar" leva a partir das outras áreas (por exemplo, da entrada de stock).
 *
 * Mostra alguns itens de stock para o ecrã não abrir vazio; as operações
 * escolhem-se no menu lateral.
 */
@Composable
fun OperadorScreen() {
    val model: OperadorViewModel = viewModel()
    val itens by model.itens.collectAsStateWithLifecycle()

    OperadorConteudo(itens = itens)
}

/** Desenho do ecrã inicial, sem lógica: recebe os itens a mostrar. */
@Composable
fun OperadorConteudo(itens: List<StockItem>) {
    LazyColumn(
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(20.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
        item { Text("Área do Operador", style = MaterialTheme.typography.headlineSmall) }
        item {
            Text(
                "Use o menu para registar entradas ou consultar o stock.",
                style = MaterialTheme.typography.bodyMedium,
            )
        }
        item { Text("Alguns itens em stock", style = MaterialTheme.typography.titleMedium) }

        // Mesmo cartão da Consulta de stock (I065), para os itens terem o mesmo aspeto nos dois ecrãs.
        items(itens, key = { it.id }) { item ->
            CartaoStock(item = item)
        }
    }
}
