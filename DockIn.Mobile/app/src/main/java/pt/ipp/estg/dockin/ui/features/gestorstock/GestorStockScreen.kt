package pt.ipp.estg.dockin.ui.features.gestorstock

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import pt.ipp.estg.dockin.ui.navigation.InternalRoutes

// F005 — o Gestor indica o ID da localização e vê as suas existências,
// distinguindo localização sem registos de registos com quantidade zero.
@Composable
fun GestorStockScreen(model: GestorStockViewModel) {
    val estado by model.estado.collectAsStateWithLifecycle()
    var localizacao by rememberSaveable { mutableStateOf(estado.localizacaoId.orEmpty()) }

    LazyColumn(
        modifier = Modifier.testTag("lista-consulta"),
        contentPadding = PaddingValues(20.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
        item {
            Text(InternalRoutes.StockManagement.label, style = MaterialTheme.typography.headlineSmall)
        }
        item {
            OutlinedTextField(
                value = localizacao,
                onValueChange = { localizacao = it },
                label = { Text("Identificador da localização") },
                singleLine = true,
                keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                modifier = Modifier.fillMaxWidth().testTag("localizacao-id"),
            )
        }
        item {
            Button(
                onClick = { model.consultar(localizacao) },
                enabled = !estado.aCarregar,
                modifier = Modifier.testTag("consultar-localizacao"),
            ) { Text("Consultar") }
        }

        if (estado.aCarregar) {
            item { CircularProgressIndicator(Modifier.testTag("consulta-a-carregar")) }
        }

        estado.erro?.let { mensagem ->
            item {
                Text(mensagem, color = MaterialTheme.colorScheme.error, modifier = Modifier.testTag("consulta-erro"))
                TextButton(onClick = { model.atualizar() }) {
                    Text("Tentar novamente")
                }
            }
        }

        if (estado.erro == null && estado.consultado) {
            item {
                Text(estado.resumo.orEmpty(), modifier = Modifier.testTag("consulta-resumo"))
                TextButton(onClick = { model.atualizar() }) { Text("Atualizar") }
            }
            items(estado.itens, key = { it.id }) { cartao ->
                Card(Modifier.fillMaxWidth()) {
                    Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                        Text(cartao.titulo, style = MaterialTheme.typography.titleMedium)
                        cartao.linhas.forEach { Text(it) }
                    }
                }
            }
        }
    }
}
