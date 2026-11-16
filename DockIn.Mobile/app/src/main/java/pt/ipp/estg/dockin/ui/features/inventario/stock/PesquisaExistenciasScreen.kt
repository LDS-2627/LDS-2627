package pt.ipp.estg.dockin.ui.features.inventario.stock

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import pt.ipp.estg.dockin.data.remote.dto.PesquisaExistenciaDto
import pt.ipp.estg.dockin.ui.components.BarraPesquisa
import pt.ipp.estg.dockin.ui.navigation.InternalRoutes

@Composable
fun PesquisaExistenciasScreen(
    model: PesquisaExistenciasViewModel,
    titulo: String = InternalRoutes.Stock.label,
    selecionar: ((PesquisaExistenciaDto) -> Unit)? = null,
) {
    val estado by model.estado.collectAsStateWithLifecycle()
    var pesquisa by rememberSaveable { mutableStateOf(estado.pesquisa) }

    LaunchedEffect(Unit) {
        if (!estado.pesquisaConcluida) {
            model.pesquisar(estado.pesquisa)
        }
    }

    LazyColumn(
        modifier = Modifier.testTag("lista-pesquisa"),
        contentPadding = PaddingValues(20.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
        item {
            Text(titulo, style = MaterialTheme.typography.headlineSmall)
        }
        item {
            BarraPesquisa(
                query = pesquisa,
                onQueryChange = { pesquisa = it },
                label = { Text("Artigo, lote ou localização") },
                modifier = Modifier.fillMaxWidth().testTag("pesquisa-existencias"),
            )
        }
        item {
            Button(
                onClick = { model.pesquisar(pesquisa) },
                modifier = Modifier.testTag("pesquisar-existencias"),
            ) { Text("Pesquisar") }
        }

        estado.erro?.let { mensagem ->
            item {
                Text(mensagem, color = MaterialTheme.colorScheme.error,
                    modifier = Modifier.testTag("pesquisa-erro"))
                TextButton(onClick = { model.atualizar() }) {
                    Text("Tentar novamente")
                }
            }
        }

        if (estado.erro == null && estado.pesquisaConcluida) {
            item {
                Text("${estado.total} resultados",
                    modifier = Modifier.testTag("pesquisa-total"))
                if (estado.resultados.isEmpty()) {
                    Text(
                        "Não foram encontradas existências para esta pesquisa.",
                        modifier = Modifier.testTag("pesquisa-sem-resultados"),
                    )
                }
            }
            items(estado.resultados, key = { it.stockLocalizacaoId }) { existencia ->
                Card(Modifier.fillMaxWidth()) {
                    Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
                        Text(existencia.nomeArtigo,
                            style = MaterialTheme.typography.titleMedium)
                        Text("Lote: ${existencia.referenciaLote}")
                        Text("Validade: ${existencia.validade ?: "Sem validade"}")
                        Text("Localização: ${existencia.codigoLocalizacao} · Armazém ${existencia.armazemId}")
                        Text("Quantidade: ${existencia.quantidade} ${existencia.unidade}")
                        if (selecionar != null) {
                            TextButton(onClick = { selecionar(existencia) }) { Text("Selecionar existência") }
                        }
                        if (!existencia.localizacaoAtiva) {
                            Text("Localização inativa")
                        }
                    }
                }
            }
            item {
                Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                    TextButton(
                        onClick = { model.irParaPagina(estado.numeroPagina - 1) },
                        enabled = estado.numeroPagina > 1,
                        modifier = Modifier.testTag("pesquisa-anterior"),
                    ) { Text("Anterior") }
                    Text("Página ${estado.numeroPagina}")
                    TextButton(
                        onClick = { model.irParaPagina(estado.numeroPagina + 1) },
                        enabled = estado.numeroPagina.toLong() * estado.tamanhoPagina < estado.total,
                        modifier = Modifier.testTag("pesquisa-seguinte"),
                    ) { Text("Seguinte") }
                }
            }
        }
    }
}
