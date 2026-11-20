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
import pt.ipp.estg.dockin.core.network.MOVIMENTO_ENTRADA
import pt.ipp.estg.dockin.core.network.MovimentosApiFalsa
import pt.ipp.estg.dockin.data.remote.dto.PesquisaExistenciaDto
import pt.ipp.estg.dockin.data.remote.dto.RegistarSaidaDto
import pt.ipp.estg.dockin.data.repository.OperacoesRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import retrofit2.Response

@OptIn(ExperimentalCoroutinesApi::class)
@RunWith(Parameterized::class)
class MovimentoStockSaldoLimiteTest(
    private val quantidade: String,
    private val saldoResultante: String,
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
    fun `TC-UT-MOB-STK-069 saida no limite do saldo apresenta comprovativo`() {
        // Arrange — fronteiras imediatamente inferior e igual ao saldo de 1,200 L.
        val model = MovimentoStockViewModel(TipoRegisto.Saida, OperacoesRepository(api, sessoes))
        model.selecionar(
            PesquisaExistenciaDto(
                "30", "1", "101", "A", true, "5", "Óleo", "302", "L1", null,
                "Litro", "1.200", "9007199254740993",
            ),
        )
        model.alterarQuantidade(quantidade)
        var pedidos = 0
        api.respostaMovimento = {
            pedidos++
            Response.success(MOVIMENTO_ENTRADA.copy(tipo = "Saida", quantidadeResultante = saldoResultante))
        }

        // Act
        model.registar()

        // Assert
        assertEquals(1, pedidos)
        assertEquals(RegistarSaidaDto("101", "302", quantidade.replace(',', '.')), api.saidaRecebida)
        assertNull(model.estado.value.erro)
        assertEquals("Saida", model.estado.value.comprovativo?.tipo)
        assertEquals(saldoResultante, model.estado.value.comprovativo?.quantidadeResultante)
    }

    companion object {
        @JvmStatic
        @Parameterized.Parameters(name = "quantidade={0}, saldoResultante={1}")
        fun limitesDoSaldo(): Collection<Array<String>> = listOf(
            arrayOf("1,199", "0.001"),
            arrayOf("1,200", "0.000"),
        )
    }
}
