package pt.ipp.estg.dockin.ui.features.gestorstock.alertas

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.LazyListScope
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
import pt.ipp.estg.dockin.data.remote.dto.PaginaAlertas
import pt.ipp.estg.dockin.ui.components.BarraPesquisa

// Estrutura comum aos dois ecrãs de alertas: pesquisa, erro, total e paginação.
// Cada ecrã só define como apresenta os itens da página.
@Composable
internal fun <P : PaginaAlertas> ListaAlertas(
    textos: TextosAlertas,
    model: AlertasViewModel<P>,
    itens: LazyListScope.(P) -> Unit,
) {
    val estado by model.estado.collectAsStateWithLifecycle()
    var pesquisa by rememberSaveable { mutableStateOf(estado.pesquisa) }

    // Abre já com a primeira página; não repete depois de recriar o ecrã.
    LaunchedEffect(Unit) {
        if (estado.pagina == null) {
            model.atualizar()
        }
    }

    LazyColumn(
        modifier = Modifier.testTag("lista-alertas"),
        contentPadding = PaddingValues(20.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
        item { Text(textos.titulo, style = MaterialTheme.typography.headlineSmall) }
        item {
            BarraPesquisa(
                query = pesquisa,
                onQueryChange = { pesquisa = it },
                label = { Text(textos.pesquisa) },
                modifier = Modifier.testTag("pesquisa-alertas"),
            )
        }
        item {
            Button(
                onClick = { model.pesquisar(pesquisa) },
                modifier = Modifier.testTag("pesquisar-alertas"),
            ) { Text("Pesquisar") }
        }
        estado.erro?.let { mensagem -> item { ErroAlertas(mensagem, model::atualizar) } }
        estado.pagina?.let { pagina ->
            item { ResumoAlertas(pagina, textos.semAlertas, model::atualizar) }
            itens(pagina)
            item { PaginacaoAlertas(pagina, model::irParaPagina) }
        }
    }
}

@Composable
private fun ErroAlertas(mensagem: String, tentarNovamente: () -> Unit) {
    Column {
        Text(mensagem, color = MaterialTheme.colorScheme.error, modifier = Modifier.testTag("alertas-erro"))
        TextButton(onClick = tentarNovamente) { Text("Tentar novamente") }
    }
}

@Composable
private fun ResumoAlertas(pagina: PaginaAlertas, semAlertas: String, atualizar: () -> Unit) {
    Column {
        Text("${pagina.total} alertas", modifier = Modifier.testTag("alertas-total"))
        if (pagina.itens.isEmpty()) {
            Text(semAlertas, modifier = Modifier.testTag("alertas-sem-resultados"))
        }
        TextButton(onClick = atualizar) { Text("Atualizar") }
    }
}

@Composable
private fun PaginacaoAlertas(pagina: PaginaAlertas, aoMudarPagina: (Int) -> Unit) {
    Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
        TextButton(
            onClick = { aoMudarPagina(pagina.numeroPagina - 1) },
            enabled = pagina.numeroPagina > 1,
            modifier = Modifier.testTag("alertas-anterior"),
        ) { Text("Anterior") }
        Text("Página ${pagina.numeroPagina}")
        TextButton(
            onClick = { aoMudarPagina(pagina.numeroPagina + 1) },
            enabled = pagina.numeroPagina.toLong() * pagina.tamanhoPagina < pagina.total,
            modifier = Modifier.testTag("alertas-seguinte"),
        ) { Text("Seguinte") }
    }
}

@Composable
internal fun CartaoAlerta(titulo: String, linhas: List<String>) {
    Card(Modifier.fillMaxWidth()) {
        Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
            Text(titulo, style = MaterialTheme.typography.titleMedium)
            linhas.forEach { Text(it) }
        }
    }
}
