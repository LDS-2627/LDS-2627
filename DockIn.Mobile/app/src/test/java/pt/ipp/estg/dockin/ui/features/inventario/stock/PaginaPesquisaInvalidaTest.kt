package pt.ipp.estg.dockin.ui.features.inventario.stock

import org.junit.Assert.assertEquals
import org.junit.Test
import org.junit.runner.RunWith
import org.junit.runners.Parameterized
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.data.repository.InventarioRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.ui.features.inventario.InventarioFalso

@RunWith(Parameterized::class)
class PaginaPesquisaInvalidaTest(private val pagina: Int) {
    companion object {
        @JvmStatic
        @Parameterized.Parameters(name = "pagina={0}")
        fun valores() = listOf(Int.MIN_VALUE, -1, 0)
    }

    @Test
    fun `TC-UT-MOB-STK-037 pesquisar pagina inferior ao minimo nao envia pedido`() {
        // Arrange
        val api = InventarioFalso()
        val model = PesquisaExistenciasViewModel(InventarioRepository(api, SessaoRepository(ApiFalsa())))
        // Act
        model.pesquisar("C01", pagina)
        // Assert
        assertEquals(0, api.pesquisas)
        assertEquals(PesquisaExistenciasEstado(), model.estado.value)
    }
}
