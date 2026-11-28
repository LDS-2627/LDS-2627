package pt.ipp.estg.dockin.ui.features.gestorstock.alertas

import org.junit.Assert.assertEquals
import org.junit.Test
import org.junit.runner.RunWith
import org.junit.runners.Parameterized
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.data.remote.dto.PaginaStockBaixoDto
import pt.ipp.estg.dockin.data.repository.AlertasRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository

@RunWith(Parameterized::class)
class PaginaAlertasInvalidaTest(private val pagina: Int) {
    companion object {
        @JvmStatic
        @Parameterized.Parameters(name = "pagina={0}")
        fun valores() = listOf(Int.MIN_VALUE, -1, 0)
    }

    @Test
    fun `TC-UT-MOB-STK-081 ir para pagina inferior ao minimo nao envia pedido`() {
        // Arrange
        val api = AlertasFalsos()
        val repository = AlertasRepository(api, SessaoRepository(ApiFalsa()))
        val model = AlertasViewModel(repository::consultarStockBaixo)
        // Act
        model.irParaPagina(pagina)
        // Assert
        assertEquals(0, api.pedidos)
        assertEquals(AlertasEstado<PaginaStockBaixoDto>(), model.estado.value)
    }
}
