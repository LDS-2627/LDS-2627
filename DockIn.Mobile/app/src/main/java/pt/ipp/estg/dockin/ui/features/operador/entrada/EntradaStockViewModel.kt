package pt.ipp.estg.dockin.ui.features.operador.entrada

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.data.repository.OperacoesRepository
import pt.ipp.estg.dockin.model.ErroApi
import pt.ipp.estg.dockin.model.LoteDaEntrada
import pt.ipp.estg.dockin.model.Movimento
import pt.ipp.estg.dockin.model.PedidoEntrada

/** Código de erro que o backend devolve (409) quando o stock foi alterado por outro registo entretanto. */
const val CODIGO_VERSAO_DIVERGENTE = "VERSAO_STOCK_DIVERGENTE"

// Critério de aceitação da I059: "um conflito de versão pede ao utilizador que volte a consultar".
private const val MENSAGEM_CONFLITO_VERSAO =
    "O stock foi alterado por outro registo entretanto. Volte a consultar o stock antes de registar."

/** Tipo de lote escolhido no formulário; decide que campos aparecem e o que é enviado à API. */
enum class ModoLote {
    /** Entrada num lote que já existe: pede o id do lote. */
    Existente,

    /** Entrada que cria um lote: pede o artigo, a referência e a validade. */
    Novo,
}

/**
 * Tudo o que o ecrã de entrada de stock (M-OP-03 do protótipo) mostra num dado momento.
 *
 * É imutável: cada alteração cria uma cópia nova e o Compose redesenha o ecrã.
 * Os campos de texto guardam o que o utilizador escreveu, tal e qual; só são limpos
 * e convertidos quando o pedido é montado (ver [paraPedido]).
 *
 * As regras de negócio (precisão da unidade, validade exigida pelo artigo, lote expirado)
 * são validadas pelo backend; o ecrã garante só que o pedido vai completo e mostra a
 * mensagem que a API devolver.
 *
 * @property mensagemErro mensagem a vermelho por baixo do botão (campo em falta ou erro da API).
 * @property conflitoVersao true quando a API respondeu 409 VERSAO_STOCK_DIVERGENTE.
 * @property aEnviar true enquanto o pedido está a decorrer; bloqueia o formulário e evita registos repetidos.
 * @property comprovativo preenchido quando a entrada fica registada; o ecrã troca o formulário pelo comprovativo.
 */
data class EntradaStockEstado(
    val modo: ModoLote = ModoLote.Existente,
    val localizacaoId: String = "",
    val quantidade: String = "",
    val loteId: String = "",
    val artigoId: String = "",
    val referenciaLote: String = "",
    val validade: String = "",
    val mensagemErro: String? = null,
    val conflitoVersao: Boolean = false,
    val aEnviar: Boolean = false,
    val comprovativo: Movimento? = null,
)

/**
 * Ações que o utilizador pode fazer no ecrã.
 *
 * O ecrã depende desta interface e não do ViewModel diretamente, para poder ser desenhado
 * (pré-visualização ou testes de UI) com uma implementação a fingir.
 */
interface AcoesEntradaStock {
    fun escolherModo(modo: ModoLote)
    fun alterarLocalizacaoId(texto: String)
    fun alterarQuantidade(texto: String)
    fun alterarLoteId(texto: String)
    fun alterarArtigoId(texto: String)
    fun alterarReferenciaLote(texto: String)
    fun alterarValidade(texto: String)
    fun registar()
    fun novaEntrada()
}

/**
 * Lógica do ecrã de entrada de stock (F012): guarda o estado do formulário, envia o pedido
 * a POST /movimentos/entradas através do [OperacoesRepository] e mostra o comprovativo ou o erro.
 *
 * Por ser um ViewModel, o estado sobrevive a rodar o ecrã: uma entrada a meio não se perde
 * nem é enviada duas vezes.
 */
class EntradaStockViewModel(private val operacoes: OperacoesRepository) : ViewModel(), AcoesEntradaStock {
    // O MutableStateFlow só é alterado aqui dentro; o ecrã recebe a versão só de leitura.
    private val _estado = MutableStateFlow(EntradaStockEstado())
    val estado: StateFlow<EntradaStockEstado> = _estado.asStateFlow()

    // Cada campo do formulário só atualiza o seu valor no estado (ver alterar()).
    override fun escolherModo(modo: ModoLote) = _estado.alterar { copy(modo = modo) }
    override fun alterarLocalizacaoId(texto: String) = _estado.alterar { copy(localizacaoId = texto) }
    override fun alterarQuantidade(texto: String) = _estado.alterar { copy(quantidade = texto) }
    override fun alterarLoteId(texto: String) = _estado.alterar { copy(loteId = texto) }
    override fun alterarArtigoId(texto: String) = _estado.alterar { copy(artigoId = texto) }
    override fun alterarReferenciaLote(texto: String) = _estado.alterar { copy(referenciaLote = texto) }
    override fun alterarValidade(texto: String) = _estado.alterar { copy(validade = texto) }

    /**
     * Valida o formulário e, se estiver completo, envia a entrada à API.
     *
     * Não faz nada se já houver um pedido a decorrer, para um duplo toque no botão
     * não registar a mesma entrada duas vezes.
     */
    override fun registar() {
        val atual = _estado.value
        if (atual.aEnviar) {
            return
        }

        // Campos obrigatórios em falta: avisa logo, sem gastar um pedido à API.
        val campoEmFalta = campoEmFalta(atual)
        if (campoEmFalta != null) {
            _estado.update { it.copy(mensagemErro = campoEmFalta) }
            return
        }

        _estado.update { it.copy(aEnviar = true, mensagemErro = null, conflitoVersao = false) }
        // viewModelScope cancela o pedido se o ViewModel for destruído (o Operador sai da área).
        viewModelScope.launch { enviar(paraPedido(atual)) }
    }

    /** Volta ao formulário vazio para registar outra entrada (botão do comprovativo). */
    override fun novaEntrada() {
        _estado.value = EntradaStockEstado()
    }

    // Envia o pedido e guarda o resultado no estado: o comprovativo em caso de sucesso, a mensagem em caso de erro.
    private suspend fun enviar(pedido: PedidoEntrada) {
        try {
            val movimento = operacoes.registarEntrada(pedido)
            _estado.update { it.copy(aEnviar = false, comprovativo = movimento) }
        } catch (erro: ErroApi) {
            // O conflito de versão tem uma mensagem própria (critério de aceitação);
            // nos outros erros mostra-se a mensagem que a API enviou.
            val conflito = erro.codigo == CODIGO_VERSAO_DIVERGENTE
            _estado.update {
                it.copy(
                    aEnviar = false,
                    conflitoVersao = conflito,
                    mensagemErro = if (conflito) MENSAGEM_CONFLITO_VERSAO else erro.message,
                )
            }
        }
    }
}

/**
 * Devolve a mensagem do primeiro campo obrigatório em falta, ou null se o formulário estiver completo.
 * Os campos obrigatórios dependem do modo: lote existente pede o id do lote; lote novo pede artigo e referência.
 * A validade não é verificada aqui porque só o backend sabe se o artigo a exige.
 */
private fun campoEmFalta(estado: EntradaStockEstado): String? {
    return when {
        estado.localizacaoId.isBlank() -> "Indique a localização."
        estado.quantidade.isBlank() -> "Indique a quantidade."
        estado.modo == ModoLote.Existente && estado.loteId.isBlank() -> "Indique o lote."
        estado.modo == ModoLote.Novo && estado.artigoId.isBlank() -> "Indique o artigo do lote novo."
        estado.modo == ModoLote.Novo && estado.referenciaLote.isBlank() -> "Indique a referência do lote novo."
        else -> null
    }
}

/**
 * Converte o formulário no pedido a enviar à API.
 * - Retira espaços no início e no fim de todos os campos.
 * - Troca a vírgula da quantidade por ponto: em português escreve-se "2,5", mas a API espera "2.5".
 * - Validade vazia vai como null, para não ser enviada quando o artigo não a exige.
 */
private fun paraPedido(estado: EntradaStockEstado): PedidoEntrada {
    val lote = when (estado.modo) {
        ModoLote.Existente -> LoteDaEntrada.Existente(estado.loteId.trim())
        ModoLote.Novo -> LoteDaEntrada.Novo(
            artigoId = estado.artigoId.trim(),
            referencia = estado.referenciaLote.trim(),
            validade = estado.validade.trim().ifEmpty { null },
        )
    }

    return PedidoEntrada(
        localizacaoId = estado.localizacaoId.trim(),
        quantidade = estado.quantidade.trim().replace(',', '.'),
        lote = lote,
    )
}

// Aplica a alteração de um campo e limpa o erro que deixou de se aplicar.
private fun MutableStateFlow<EntradaStockEstado>.alterar(mudanca: EntradaStockEstado.() -> EntradaStockEstado) {
    update { it.mudanca().copy(mensagemErro = null, conflitoVersao = false) }
}
