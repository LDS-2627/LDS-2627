package pt.ipp.estg.dockin.ui.features.operador.entrada

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.FilterChip
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import pt.ipp.estg.dockin.di.Dependencias
import pt.ipp.estg.dockin.model.Movimento

/**
 * Ecrã de entrada de stock do Operador (M-OP-03 do protótipo), aberto na área "Movimentos".
 *
 * Cria o ViewModel (um por entrada na navegação, por isso o estado sobrevive a rodar o ecrã),
 * observa o estado e passa-o ao desenho. O collectAsStateWithLifecycle deixa de observar
 * quando a aplicação vai para segundo plano, como no resto do Mobile (I065).
 */
@Composable
fun EntradaStockScreen() {
    val model = viewModel { EntradaStockViewModel(Dependencias.operacoesRepository) }
    val estado by model.estado.collectAsStateWithLifecycle()

    EntradaStockConteudo(estado = estado, acoes = model)
}

/**
 * Desenho do ecrã, sem lógica: recebe o estado e avisa as [acoes] quando o utilizador faz alguma coisa.
 *
 * Antes do registo mostra o formulário; depois de a API confirmar a entrada mostra o comprovativo.
 * Os testTag identificam os elementos para testes de UI e para as evidências da issue.
 */
@Composable
fun EntradaStockConteudo(estado: EntradaStockEstado, acoes: AcoesEntradaStock) {
    Column(
        modifier = Modifier
            .fillMaxSize()
            .verticalScroll(rememberScrollState()) // o teclado pode tapar o botão em ecrãs pequenos
            .padding(horizontal = 16.dp, vertical = 12.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
        Text("Entrada de stock", style = MaterialTheme.typography.headlineSmall)
        HorizontalDivider()

        val comprovativo = estado.comprovativo
        if (comprovativo != null) {
            Comprovativo(movimento = comprovativo, aoNovaEntrada = acoes::novaEntrada)
        } else {
            Formulario(estado = estado, acoes = acoes)
        }
    }
}

/**
 * Formulário da entrada: localização, quantidade e o lote (existente ou novo).
 * Enquanto o pedido está a decorrer, os campos e o botão ficam desativados.
 */
@Composable
private fun Formulario(estado: EntradaStockEstado, acoes: AcoesEntradaStock) {
    val ativo = !estado.aEnviar

    // Teclado numérico nos ids e decimal na quantidade, para o Operador escrever mais depressa no terreno.
    CampoTexto(
        estado.localizacaoId,
        acoes::alterarLocalizacaoId,
        CampoConfig("Localização (id)", "localizacao", KeyboardType.Number),
        ativo,
    )
    CampoTexto(
        estado.quantidade,
        acoes::alterarQuantidade,
        CampoConfig("Quantidade", "quantidade", KeyboardType.Decimal),
        ativo,
    )

    SeletorModoLote(estado.modo, ativo, acoes::escolherModo)
    CamposLote(estado, acoes, ativo)

    Button(onClick = acoes::registar, enabled = ativo, modifier = Modifier.fillMaxWidth().testTag("registar")) {
        Text(if (estado.aEnviar) "A registar…" else "Registar entrada")
    }

    // Campo em falta ou erro devolvido pela API (incluindo o conflito de versão).
    estado.mensagemErro?.let { mensagem ->
        Text(mensagem, color = MaterialTheme.colorScheme.error, modifier = Modifier.testTag("mensagem-erro"))
    }
}

@Composable
private fun SeletorModoLote(modo: ModoLote, ativo: Boolean, aoEscolher: (ModoLote) -> Unit) {
    // Escolha entre lote existente e lote novo: só um pode estar selecionado.
    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
        FilterChip(
            selected = modo == ModoLote.Existente,
            onClick = { aoEscolher(ModoLote.Existente) },
            label = { Text("Lote existente") },
            enabled = ativo,
            modifier = Modifier.testTag("modo-existente"),
        )
        FilterChip(
            selected = modo == ModoLote.Novo,
            onClick = { aoEscolher(ModoLote.Novo) },
            label = { Text("Lote novo") },
            enabled = ativo,
            modifier = Modifier.testTag("modo-novo"),
        )
    }
}

@Composable
private fun CamposLote(estado: EntradaStockEstado, acoes: AcoesEntradaStock, ativo: Boolean) {
    // Os campos do lote mudam conforme a escolha acima (loteId ou novoLote no pedido).
    when (estado.modo) {
        ModoLote.Existente -> {
            CampoTexto(
                estado.loteId,
                acoes::alterarLoteId,
                CampoConfig("Lote (id)", "lote", KeyboardType.Number),
                ativo,
            )
        }
        ModoLote.Novo -> {
            CampoTexto(
                estado.artigoId,
                acoes::alterarArtigoId,
                CampoConfig("Artigo (id)", "artigo", KeyboardType.Number),
                ativo,
            )
            CampoTexto(
                estado.referenciaLote,
                acoes::alterarReferenciaLote,
                CampoConfig("Referência do lote", "referencia"),
                ativo,
            )
            CampoTexto(
                estado.validade,
                acoes::alterarValidade,
                CampoConfig("Validade (AAAA-MM-DD), se o artigo exigir", "validade"),
                ativo,
            )
        }
    }
}

private data class CampoConfig(
    val rotulo: String,
    val etiqueta: String,
    val teclado: KeyboardType = KeyboardType.Text,
)

/**
 * Comprovativo do movimento registado, com os dados devolvidos pela API.
 * Destaca a quantidade resultante, que é o que os critérios de aceitação da I059 pedem para mostrar.
 */
@Composable
private fun Comprovativo(movimento: Movimento, aoNovaEntrada: () -> Unit) {
    Text("Entrada registada", style = MaterialTheme.typography.titleMedium)
    Card(modifier = Modifier.fillMaxWidth().testTag("comprovativo")) {
        Column(modifier = Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Text("Movimento n.º: ${movimento.id}")
            Text("Tipo: ${movimento.tipo}")
            Text("Posição de stock: ${movimento.stockLocalizacaoId}")
            Text(
                text = "Quantidade resultante: ${movimento.quantidadeResultante}",
                style = MaterialTheme.typography.titleMedium,
                modifier = Modifier.testTag("quantidade-resultante"),
            )
            Text("Registado em: ${formatarInstante(movimento.data)}")
        }
    }
    Button(onClick = aoNovaEntrada, modifier = Modifier.fillMaxWidth().testTag("nova-entrada")) {
        Text("Registar nova entrada")
    }
}

/**
 * Campo de texto de uma linha usado em todo o formulário, para todos os campos terem o mesmo aspeto.
 *
 * @param config rótulo, testTag (usada nos testes de UI) e tipo de teclado do campo.
 */
@Composable
private fun CampoTexto(
    valor: String,
    aoAlterar: (String) -> Unit,
    config: CampoConfig,
    ativo: Boolean,
) {
    OutlinedTextField(
        value = valor,
        onValueChange = aoAlterar,
        label = { Text(config.rotulo) },
        singleLine = true,
        enabled = ativo,
        keyboardOptions = KeyboardOptions(keyboardType = config.teclado),
        modifier = Modifier.fillMaxWidth().testTag(config.etiqueta),
    )
}

/**
 * Torna legível o instante enviado pela API.
 * Ex.: "2026-11-11T14:00:00.1234567Z" → "2026-11-11 14:00:00 UTC" (sem as frações de segundo).
 * Não usa java.time porque o minSdk 24 da aplicação não o inclui.
 */
private fun formatarInstante(instante: String): String {
    val semZona = instante.removeSuffix("Z").replace('T', ' ')
    return semZona.take("yyyy-MM-dd HH:mm:ss".length) + " UTC"
}
