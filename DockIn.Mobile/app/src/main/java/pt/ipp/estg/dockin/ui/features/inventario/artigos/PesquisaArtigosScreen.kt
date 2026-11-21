package pt.ipp.estg.dockin.ui.features.inventario.artigos

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import pt.ipp.estg.dockin.data.remote.dto.ArtigoDto
import pt.ipp.estg.dockin.ui.components.BarraPesquisa
import pt.ipp.estg.dockin.ui.navigation.InternalRoutes

// F011 (RF-F011-01) — pesquisa de artigos do Operador: um cartão por artigo do catálogo.
@Composable
fun PesquisaArtigosScreen(model: PesquisaArtigosViewModel) {
    val estado by model.estado.collectAsStateWithLifecycle()
    var pesquisa by rememberSaveable { mutableStateOf(estado.pesquisa) }

    // Abre já com a primeira página (pesquisa vazia = sem filtro); não repete depois de recriar o ecrã.
    LaunchedEffect(Unit) {
        if (!estado.pesquisaConcluida) {
            model.pesquisar(estado.pesquisa)
        }
    }

    LazyColumn(
        modifier = Modifier.testTag("lista-artigos"),
        contentPadding = PaddingValues(20.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
        item {
            Text(InternalRoutes.Articles.label, style = MaterialTheme.typography.headlineSmall)
        }
        item {
            BarraPesquisa(
                query = pesquisa,
                onQueryChange = { pesquisa = it },
                label = { Text("Pesquisar artigo por nome") },
                modifier = Modifier.testTag("pesquisa-artigos"),
            )
        }
        item {
            Button(
                onClick = { model.pesquisar(pesquisa) },
                modifier = Modifier.testTag("pesquisar-artigos"),
            ) { Text("Pesquisar") }
        }

        estado.erro?.let { mensagem ->
            item {
                Text(mensagem, color = MaterialTheme.colorScheme.error, modifier = Modifier.testTag("artigos-erro"))
                TextButton(onClick = { model.atualizar() }) {
                    Text("Tentar novamente")
                }
            }
        }

        if (estado.erro == null && estado.pesquisaConcluida) {
            item {
                Text("${estado.total} resultados", modifier = Modifier.testTag("artigos-total"))
                if (estado.resultados.isEmpty()) {
                    Text(
                        "Não foram encontrados artigos para esta pesquisa.",
                        modifier = Modifier.testTag("artigos-sem-resultados"),
                    )
                }
            }
            items(estado.resultados, key = { it.id }) { artigo ->
                CartaoArtigo(artigo)
            }
            item {
                PaginacaoArtigos(estado, model::irParaPagina)
            }
        }
    }
}

@Composable
private fun CartaoArtigo(artigo: ArtigoDto) {
    Card(Modifier.fillMaxWidth()) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Text(artigo.nome, style = MaterialTheme.typography.titleMedium)
            artigo.descricao?.let { Text(it) }
            Text("Unidade: ${artigo.unidade}")
            Text("Nível mínimo: ${artigo.nivelMinimoStock}")
            Text(if (artigo.requerValidade) "Exige validade" else "Não exige validade")
            Text(if (artigo.ativo) "Ativo" else "Inativo")
        }
    }
}

@Composable
private fun PaginacaoArtigos(estado: PesquisaArtigosEstado, aoMudarPagina: (Int) -> Unit) {
    Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
        TextButton(
            onClick = { aoMudarPagina(estado.numeroPagina - 1) },
            enabled = estado.numeroPagina > 1,
            modifier = Modifier.testTag("artigos-anterior"),
        ) { Text("Anterior") }
        Text("Página ${estado.numeroPagina}")
        TextButton(
            onClick = { aoMudarPagina(estado.numeroPagina + 1) },
            enabled = estado.numeroPagina.toLong() * estado.tamanhoPagina < estado.total,
            modifier = Modifier.testTag("artigos-seguinte"),
        ) { Text("Seguinte") }
    }
}
