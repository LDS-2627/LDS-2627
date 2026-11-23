package pt.ipp.estg.dockin.ui.features.gestorstock.alertas

import androidx.compose.foundation.lazy.LazyListScope
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import pt.ipp.estg.dockin.data.remote.dto.AlertaValidadeDto
import pt.ipp.estg.dockin.data.remote.dto.PaginaValidadesDto
import pt.ipp.estg.dockin.data.remote.mapper.quantidadeComUnidade
import pt.ipp.estg.dockin.ui.navigation.InternalRoutes

private val TEXTOS = TextosAlertas(
    titulo = InternalRoutes.ExpiryAlerts.label,
    pesquisa = "Artigo, lote ou localização",
    semAlertas = "Não foram encontrados alertas de validade.",
)

// F009 — os lotes expirados aparecem separados dos que expiram em breve.
@Composable
fun AlertasValidadeScreen(model: AlertasViewModel<PaginaValidadesDto>) {
    ListaAlertas(TEXTOS, model) { pagina ->
        val (expirados, proximos) = pagina.itens.partition { it.expirado }

        item {
            Text("Data de referência (UTC): ${pagina.dataReferencia}", Modifier.testTag("alertas-referencia"))
        }
        seccao("Expirados", "alertas-expirados", expirados)
        seccao("Expiram nos próximos ${pagina.antecedenciaDias} dias", "alertas-proximos", proximos)
    }
}

private fun LazyListScope.seccao(titulo: String, etiqueta: String, alertas: List<AlertaValidadeDto>) {
    if (alertas.isEmpty()) {
        return
    }

    item { Text(titulo, Modifier.testTag(etiqueta), style = MaterialTheme.typography.titleLarge) }
    items(alertas, key = { "${it.loteId}-${it.localizacaoId}" }) { alerta ->
        CartaoAlerta(
            alerta.nomeArtigo,
            listOf(
                "Lote: ${alerta.referenciaLote}",
                "Validade: ${alerta.validade}",
                "Localização: ${alerta.codigoLocalizacao} · Armazém ${alerta.armazemId}",
                "Quantidade: ${quantidadeComUnidade(alerta.quantidade, alerta.unidade)}",
            ),
        )
    }
}
