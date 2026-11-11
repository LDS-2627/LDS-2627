package pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import pt.ipp.estg.dockin.ui.navigation.InternalRoutes
import pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa.components.BarraPesquisa
import pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa.components.CabecalhoPesquisa
import pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa.components.CartaoStock
import pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa.components.EstadoPesquisa
import pt.ipp.estg.dockin.ui.features.gestorstock.pesquisa.components.ResumoPesquisa

@Composable
fun PesquisaScreen(
    area: InternalRoutes = InternalRoutes.Stock,
) {
    val model: PesquisaViewModel = viewModel()
    val state by model.uiState.collectAsStateWithLifecycle()
    val visible = state.items
    LazyColumn(
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(20.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
        item { CabecalhoPesquisa(title = area.label) }
        item { BarraPesquisa(query = state.query, onQueryChange = { model.search(it) }) }
        item { ResumoPesquisa(count = visible.size, loading = state.loading, onRefresh = { model.refresh() }) }
        item {
            EstadoPesquisa(
                loading = state.loading,
                error = state.error,
                empty = visible.isEmpty(),
                emptyMessage = "Nenhum resultado para esta pesquisa.",
                onRetry = { model.refresh() },
            )
        }
        items(visible, key = { it.id }) { stockItem ->
            CartaoStock(
                item = stockItem,
                showMinimum = false,
            )
        }
    }
}
