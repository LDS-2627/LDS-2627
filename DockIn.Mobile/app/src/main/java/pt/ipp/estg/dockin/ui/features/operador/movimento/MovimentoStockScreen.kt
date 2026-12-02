package pt.ipp.estg.dockin.ui.features.operador.movimento

import androidx.activity.compose.BackHandler
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import pt.ipp.estg.dockin.di.Dependencias
import pt.ipp.estg.dockin.ui.components.ComprovativoMovimento
import pt.ipp.estg.dockin.ui.features.inventario.stock.PesquisaExistenciasScreen
import pt.ipp.estg.dockin.ui.features.inventario.stock.PesquisaExistenciasViewModel

@Composable
fun MovimentoStockScreen(
    tipo: TipoRegisto,
    model: MovimentoStockViewModel = viewModel { MovimentoStockViewModel(tipo, Dependencias.operacoesRepository) },
    pesquisa: PesquisaExistenciasViewModel = viewModel {
        PesquisaExistenciasViewModel(Dependencias.inventarioRepository)
    },
) {
    val estado by model.estado.collectAsStateWithLifecycle()
    val existencia = estado.existencia
    if (existencia == null) {
        PesquisaExistenciasScreen(pesquisa, "${tipo.titulo} — escolher existência", model::selecionar)
        return
    }
    val voltar = {
        pesquisa.atualizar()
        model.limpar()
    }
    BackHandler { if (!estado.aEnviar) voltar() }
    Column(
        Modifier.fillMaxSize().verticalScroll(rememberScrollState()).padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
        val comprovativo = estado.comprovativo
        if (comprovativo != null) {
            ComprovativoMovimento(comprovativo, tipo.sucesso, "Voltar às existências", voltar)
            return@Column
        }
        Text(tipo.titulo, style = MaterialTheme.typography.headlineSmall)
        Text(existencia.nomeArtigo, style = MaterialTheme.typography.titleMedium)
        Text("Lote: ${existencia.referenciaLote} · Localização: ${existencia.codigoLocalizacao}")
        Text("Saldo consultado: ${existencia.quantidade} ${existencia.unidade}")
        val editavel = !estado.aEnviar && !estado.consultarNovamente
        OutlinedTextField(
            value = estado.quantidade, onValueChange = model::alterarQuantidade,
            label = { Text(if (tipo == TipoRegisto.Saida) "Quantidade a retirar" else "Quantidade contada") },
            suffix = { Text(existencia.unidade) }, singleLine = true, enabled = editavel,
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Decimal),
            modifier = Modifier.fillMaxWidth().testTag("movimento-quantidade"),
        )
        if (tipo == TipoRegisto.Ajuste) {
            OutlinedTextField(
                value = estado.justificacao, onValueChange = model::alterarJustificacao,
                label = { Text("Justificação do ajuste") }, enabled = editavel,
                modifier = Modifier.fillMaxWidth().testTag("movimento-justificacao"),
            )
        }
        estado.erro?.let {
            Text(it, color = MaterialTheme.colorScheme.error, modifier = Modifier.testTag("movimento-erro"))
        }
        Button(onClick = model::registar, enabled = editavel, modifier = Modifier.testTag("movimento-registar")) {
            val textoBotao = when {
                estado.aEnviar -> "A registar…"
                tipo == TipoRegisto.Saida -> "Registar saída"
                else -> "Registar ajuste"
            }
            Text(textoBotao)
        }
        TextButton(onClick = voltar, enabled = !estado.aEnviar) { Text("Voltar a consultar") }
    }
}
