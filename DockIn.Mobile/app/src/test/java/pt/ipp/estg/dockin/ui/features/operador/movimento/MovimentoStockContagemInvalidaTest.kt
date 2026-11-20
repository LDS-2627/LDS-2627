package pt.ipp.estg.dockin.ui.features.operador.movimento

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.UnconfinedTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Before
import org.junit.Test
import org.junit.runner.RunWith
import org.junit.runners.Parameterized
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.core.network.MovimentosApiFalsa
import pt.ipp.estg.dockin.data.remote.dto.PesquisaExistenciaDto
import pt.ipp.estg.dockin.data.repository.OperacoesRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository

@OptIn(ExperimentalCoroutinesApi::class)
@RunWith(Parameterized::class)
class MovimentoStockContagemInvalidaTest(
    private val quantidade: String,
    private val mensagem: String,
) {
    private val api = MovimentosApiFalsa()
    private val sessoes = SessaoRepository(ApiFalsa())

    @Before
    fun preparar() {
        Dispatchers.setMain(UnconfinedTestDispatcher())
        runTest { sessoes.autenticar("operador@dockin.local", "segredo") }
    }

    @After
    fun limpar() = Dispatchers.resetMain()

    @Test
    fun `TC-UT-MOB-STK-068 contagem fora do intervalo ou da precisao nao e enviada`() {
        // Arrange — cada variante tem API, sessão e ViewModel próprios.
        val model = MovimentoStockViewModel(TipoRegisto.Ajuste, OperacoesRepository(api, sessoes))
        model.selecionar(
            PesquisaExistenciaDto(
                "30", "1", "101", "A", true, "5", "Óleo", "302", "L1", null,
                "Litro", "1.200", "9007199254740993",
            ),
        )
        model.alterarQuantidade(quantidade)
        model.alterarJustificacao("Contagem")

        // Act
        model.registar()

        // Assert
        assertEquals(mensagem, model.estado.value.erro)
        assertNull(api.ajusteRecebido)
        assertNull(model.estado.value.comprovativo)
    }

    companion object {
        @JvmStatic
        @Parameterized.Parameters(name = "quantidade={0}")
        fun contagensInvalidas(): Collection<Array<String>> = listOf(
            arrayOf("-1", "Indique uma quantidade numérica não negativa."),
            arrayOf("0,0001", "Para Litro, a quantidade admite até 3 casas decimais."),
            arrayOf("1000000000000000", "A quantidade deve ser inferior a 1 000 000 000 000 000."),
        )
    }
}
