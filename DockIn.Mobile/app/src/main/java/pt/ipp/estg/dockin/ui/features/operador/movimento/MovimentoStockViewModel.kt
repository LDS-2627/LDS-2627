package pt.ipp.estg.dockin.ui.features.operador.movimento

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.data.remote.dto.PesquisaExistenciaDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarAjusteDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarSaidaDto
import pt.ipp.estg.dockin.data.repository.OperacoesRepository
import pt.ipp.estg.dockin.model.ErroApi
import pt.ipp.estg.dockin.model.Movimento
import java.math.BigDecimal

enum class TipoRegisto(val titulo: String, val sucesso: String) {
    Saida("Saída de stock", "Saída registada"),
    Ajuste("Ajuste de inventário", "Ajuste registado"),
}

data class MovimentoStockEstado(
    val existencia: PesquisaExistenciaDto? = null,
    val quantidade: String = "",
    val justificacao: String = "",
    val aEnviar: Boolean = false,
    val consultarNovamente: Boolean = false,
    val erro: String? = null,
    val comprovativo: Movimento? = null,
)

class MovimentoStockViewModel(
    private val tipo: TipoRegisto,
    private val operacoes: OperacoesRepository,
) : ViewModel() {
    private val _estado = MutableStateFlow(MovimentoStockEstado())
    val estado = _estado.asStateFlow()

    fun selecionar(existencia: PesquisaExistenciaDto) {
        if (!_estado.value.aEnviar) _estado.value = MovimentoStockEstado(existencia = existencia)
    }

    fun limpar() {
        if (!_estado.value.aEnviar) _estado.value = MovimentoStockEstado()
    }

    fun alterarQuantidade(valor: String) {
        _estado.value = _estado.value.copy(quantidade = valor, erro = null)
    }

    fun alterarJustificacao(valor: String) {
        _estado.value = _estado.value.copy(justificacao = valor, erro = null)
    }

    fun registar() {
        val atual = _estado.value
        val existencia = atual.existencia
        if (existencia == null || !podeRegistar(atual)) return
        val texto = atual.quantidade.trim().replace(',', '.')
        val erro = validar(texto, existencia, atual.justificacao)
        if (erro != null) {
            _estado.value = atual.copy(erro = erro)
        } else {
            _estado.value = atual.copy(aEnviar = true, erro = null)
            viewModelScope.launch { executarRegisto(atual, existencia, texto) }
        }
    }

    private fun podeRegistar(atual: MovimentoStockEstado): Boolean =
        !atual.aEnviar && !atual.consultarNovamente && atual.comprovativo == null

    private suspend fun executarRegisto(
        atual: MovimentoStockEstado,
        existencia: PesquisaExistenciaDto,
        texto: String,
    ) {
        try {
            val movimento = when (tipo) {
                TipoRegisto.Saida -> operacoes.registarSaida(
                    RegistarSaidaDto(existencia.localizacaoId, existencia.loteId, texto)
                )
                TipoRegisto.Ajuste -> operacoes.registarAjuste(
                    RegistarAjusteDto(
                        existencia.localizacaoId,
                        existencia.loteId,
                        texto,
                        atual.justificacao.trim(),
                        existencia.versao,
                    )
                )
            }
            _estado.value = atual.copy(aEnviar = false, erro = null, comprovativo = movimento)
        } catch (erroApi: ErroApi) {
            _estado.value = tratarErroApi(atual, erroApi)
        }
    }

    private fun tratarErroApi(atual: MovimentoStockEstado, erroApi: ErroApi): MovimentoStockEstado {
        val conflito = erroApi.status == HTTP_CONFLICT
        val incerto = erroApi.status == HTTP_SEM_RESPOSTA || erroApi.status >= HTTP_ERRO_SERVIDOR
        val mensagem = when {
            conflito && !erroApi.message.orEmpty().contains("Volte a consultar", ignoreCase = true) ->
                "${erroApi.message} Volte a consultar a existência."
            incerto -> "Confirme o saldo antes de repetir o registo. ${erroApi.message}"
            else -> erroApi.message
        }
        return atual.copy(erro = mensagem, consultarNovamente = conflito || incerto)
    }

    private fun validar(texto: String, existencia: PesquisaExistenciaDto, motivo: String): String? {
        val quantidade = if (texto.matches(REGEX_QUANTIDADE)) BigDecimal(texto) else null
        val saldo = existencia.quantidade.toBigDecimalOrNull()
        val casas = CASAS_POR_UNIDADE[existencia.unidade]
        return when {
            quantidade == null -> "Indique uma quantidade numérica não negativa."
            saldo == null -> "Saldo inválido. Volte a consultar."
            casas == null -> "Unidade de medida desconhecida."
            else -> validarRegras(quantidade, saldo, casas, existencia.unidade, motivo)
        }
    }

    private fun validarRegras(
        quantidade: BigDecimal,
        saldo: BigDecimal,
        casas: Int,
        unidade: String,
        motivo: String,
    ): String? = when {
        quantidade >= LIMITE_QUANTIDADE -> "A quantidade deve ser inferior a 1 000 000 000 000 000."
        quantidade.stripTrailingZeros().scale() > casas ->
            "Para $unidade, a quantidade admite até $casas casas decimais."
        tipo == TipoRegisto.Saida && quantidade.signum() == 0 -> "A quantidade a retirar deve ser positiva."
        tipo == TipoRegisto.Saida && quantidade > saldo -> "A quantidade é superior à disponível nesta localização."
        tipo == TipoRegisto.Ajuste && motivo.isBlank() -> "Indique a justificação do ajuste."
        tipo == TipoRegisto.Ajuste && quantidade.compareTo(saldo) == 0 ->
            "A quantidade contada deve ser diferente da quantidade atual."
        else -> null
    }

    private companion object {
        const val HTTP_SEM_RESPOSTA = 0
        const val HTTP_CONFLICT = 409
        const val HTTP_ERRO_SERVIDOR = 500
        const val EXPOENTE_LIMITE_QUANTIDADE = 15
        const val CASAS_DECIMAIS_PESO_VOLUME = 3
        val REGEX_QUANTIDADE = Regex("[0-9]+([.][0-9]+)?")
        val LIMITE_QUANTIDADE: BigDecimal = BigDecimal.TEN.pow(EXPOENTE_LIMITE_QUANTIDADE)
        val CASAS_POR_UNIDADE = mapOf(
            "Unidade" to 0,
            "Caixa" to 0,
            "Quilograma" to CASAS_DECIMAIS_PESO_VOLUME,
            "Litro" to CASAS_DECIMAIS_PESO_VOLUME,
        )
    }
}
