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
import androidx.compose.material3.LinearProgressIndicator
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
import androidx.lifecycle.viewmodel.compose.viewModel
import pt.ipp.estg.dockin.di.Dependencias
import pt.ipp.estg.dockin.ui.navigation.InternalRoutes

@Composable
fun GestorStockScreen() {
    val model = viewModel { GestorStockViewModel(Dependencias.gestorStockRepository) }
    val estado by model.estado.collectAsStateWithLifecycle()
    var localizacao by rememberSaveable { mutableStateOf("") }

    LazyColumn(contentPadding = PaddingValues(20.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
        item { Text(InternalRoutes.StockManagement.label, style = MaterialTheme.typography.headlineSmall) }
        item {
            OutlinedTextField(
                value = localizacao,
                onValueChange = { localizacao = it },
                label = { Text("Identificador da localização") },
                singleLine = true,
                enabled = !estado.aCarregar,
                keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                modifier = Modifier.fillMaxWidth().testTag("localizacao-id"),
            )
        }
        item {
            Button(
                onClick = { model.consultar(localizacao) },
                enabled = !estado.aCarregar,
                modifier = Modifier.testTag("consultar-existencias"),
            ) { Text("Consultar existências") }
        }
        if (estado.aCarregar) {
            item { LinearProgressIndicator(Modifier.fillMaxWidth().testTag("consulta-a-carregar")) }
        }
        estado.erro?.let { mensagem ->
            item {
                Text(mensagem, color = MaterialTheme.colorScheme.error, modifier = Modifier.testTag("consulta-erro"))
                TextButton(onClick = { model.atualizar() }, enabled = !estado.aCarregar) { Text("Tentar novamente") }
            }
        }
        // Durante um novo pedido ou erro, não apresentar resultados da consulta anterior como atuais.
        if (!estado.aCarregar && estado.erro == null && estado.consultado) {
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
