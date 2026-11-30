package pt.ipp.estg.dockin.ui.features.operador.inicio

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import pt.ipp.estg.dockin.ui.features.inventario.stock.CartaoExistencia

/**
 * Ecrã inicial do Operador: é o primeiro ecrã depois do login e para onde o botão
 * "voltar" leva a partir das outras áreas (por exemplo, da entrada de stock).
 *
 * Mostra alguns itens de stock para o ecrã não abrir vazio; as operações
 * escolhem-se no menu lateral.
 */
@Composable
fun OperadorScreen(
    operadorViewModel: OperadorViewModel,
) {
    val estado by operadorViewModel.estado.collectAsStateWithLifecycle()

    // Corre de cada vez que o ecrã é apresentado, para o resumo refletir a base de dados.
    LaunchedEffect(operadorViewModel) {
        operadorViewModel.atualizar()
    }

    OperadorConteudo(
        estado = estado,
        aoTentarNovamente = operadorViewModel::atualizar,
    )
}

/** Desenho do ecrã inicial, sem lógica: recebe os itens a mostrar. */
@Composable
fun OperadorConteudo(
    estado: OperadorEstado,
    aoTentarNovamente: () -> Unit,
) {
    LazyColumn(
        modifier = Modifier.fillMaxSize().testTag("operador-lista"),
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

        estado.erro?.let { mensagem ->
            item {
                Text(
                    mensagem,
                    color = MaterialTheme.colorScheme.error,
                    modifier = Modifier.testTag("operador-erro"),
                )
                TextButton(onClick = aoTentarNovamente) {
                    Text("Tentar novamente")
                }
            }
        }

        if (estado.erro == null && estado.carregamentoConcluido) {
            if (estado.itens.isEmpty()) {
                item {
                    Text(
                        "Não existem existências em stock.",
                        modifier = Modifier.testTag("operador-sem-itens"),
                    )
                }
            }
            // Mesmo cartão da Consulta de stock (I065), para os itens terem o mesmo aspeto nos dois ecrãs.
            items(estado.itens, key = { it.stockLocalizacaoId }) { item ->
                CartaoExistencia(item)
            }
        }
    }
}
