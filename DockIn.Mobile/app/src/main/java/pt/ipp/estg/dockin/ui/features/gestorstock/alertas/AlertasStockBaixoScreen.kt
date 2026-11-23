package pt.ipp.estg.dockin.ui.features.gestorstock.alertas

import androidx.compose.foundation.lazy.items
import androidx.compose.runtime.Composable
import pt.ipp.estg.dockin.data.remote.dto.PaginaStockBaixoDto
import pt.ipp.estg.dockin.data.remote.mapper.quantidadeComUnidade
import pt.ipp.estg.dockin.ui.navigation.InternalRoutes

private val TEXTOS = TextosAlertas(
    titulo = InternalRoutes.LowStockAlerts.label,
    pesquisa = "Pesquisar artigo por nome",
    semAlertas = "Não foram encontrados alertas de stock baixo.",
)

// F010 — um alerta por artigo, com o total disponível e o nível mínimo.
@Composable
fun AlertasStockBaixoScreen(model: AlertasViewModel<PaginaStockBaixoDto>) {
    ListaAlertas(TEXTOS, model) { pagina ->
        items(pagina.itens, key = { it.artigoId }) { alerta ->
            CartaoAlerta(
                alerta.nomeArtigo,
                listOf(
                    "Total disponível: ${quantidadeComUnidade(alerta.totalDisponivel, alerta.unidade)}",
                    "Nível mínimo: ${quantidadeComUnidade(alerta.nivelMinimoStock, alerta.unidade)}",
                ),
            )
        }
    }
}
