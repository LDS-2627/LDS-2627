package pt.ipp.estg.dockin.ui.navigation

import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import pt.ipp.estg.dockin.domain.model.Perfil

class AreasDoPerfilTest {
    @Test
    fun `o Operador ve a consulta de stock e os movimentos`() {
        assertEquals(listOf(InternalRoutes.Stock, InternalRoutes.Movements), Perfil.Operador.areas)
        assertEquals("Operador", Perfil.Operador.label)
    }

    @Test
    fun `o Gestor de Stock ve a gestao de stock, os alertas e o inventario`() {
        assertEquals(
            listOf(InternalRoutes.StockManagement, InternalRoutes.Alerts, InternalRoutes.Inventory),
            Perfil.GestorStock.areas,
        )
        assertEquals("Gestor de Stock", Perfil.GestorStock.label)
    }

    @Test
    fun `nenhum perfil ve as areas do outro`() {
        assertTrue(Perfil.Operador.areas.intersect(Perfil.GestorStock.areas.toSet()).isEmpty())
    }
}
