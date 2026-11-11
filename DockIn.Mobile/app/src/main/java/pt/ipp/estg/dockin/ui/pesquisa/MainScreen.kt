package pt.ipp.estg.dockin.ui.pesquisa

import pt.ipp.estg.dockin.ui.viewmodels.PesquisaViewModel

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.FilterChip
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import pt.ipp.estg.dockin.ui.navigation.InternalRoutes
import pt.ipp.estg.dockin.ui.pesquisa.subcomponentes.BarraPesquisa
import pt.ipp.estg.dockin.ui.pesquisa.subcomponentes.CabecalhoPesquisa
import pt.ipp.estg.dockin.ui.pesquisa.subcomponentes.CartaoStock
import pt.ipp.estg.dockin.ui.pesquisa.subcomponentes.EstadoPesquisa
import pt.ipp.estg.dockin.ui.pesquisa.subcomponentes.ResumoPesquisa

@Composable
fun MainScreen(
    area: InternalRoutes = InternalRoutes.Stock,
    model: PesquisaViewModel = viewModel(),
) {
    val state by model.uiState.collectAsStateWithLifecycle()
    var onlyLow by rememberSaveable { mutableStateOf(false) }
    val visible = state.items.filter {
        when (area) {
            InternalRoutes.Alerts -> it.lowStock || it.expiresSoon
            InternalRoutes.StockManagement -> !onlyLow || it.lowStock
            else -> true
        }
    }
    LazyColumn(
        modifier = Modifier.fillMaxSize(),
        contentPadding = PaddingValues(20.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
        item { CabecalhoPesquisa(title = area.label) }
        item { BarraPesquisa(query = state.query, onQueryChange = model::search) }
        if (area == InternalRoutes.StockManagement) {
            item {
                FilterChip(selected = onlyLow, onClick = { onlyLow = !onlyLow }, label = { Text("Stock baixo") })
            }
        }
        item { ResumoPesquisa(count = visible.size, loading = state.loading, onRefresh = model::refresh) }
        item {
            EstadoPesquisa(
                loading = state.loading,
                error = state.error,
                empty = visible.isEmpty(),
                emptyMessage = if (area == InternalRoutes.Alerts && state.query.isBlank()) {
                    "Sem alertas de stock ou validade."
                } else "Nenhum resultado para esta pesquisa.",
                onRetry = model::refresh,
            )
        }
        items(visible, key = { it.id }) { stockItem ->
            CartaoStock(
                item = stockItem,
                showMinimum = area == InternalRoutes.Inventory || area == InternalRoutes.StockManagement,
            )
        }
    }
}
