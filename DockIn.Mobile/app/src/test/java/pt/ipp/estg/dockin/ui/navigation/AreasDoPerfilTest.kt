package pt.ipp.estg.dockin.ui.navigation

import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import pt.ipp.estg.dockin.model.Perfil

class AreasDoPerfilTest {
    @Test
    fun `TC-UT-MOB-ACC-024 o Operador ve a consulta de stock primeiro e a pesquisa de artigos`() {
        // Arrange
        val esperado = listOf(InternalRoutes.Stock, InternalRoutes.Articles)
        // Act
        val areas = Perfil.Operador.areas
        // Assert
        assertEquals(esperado, areas)
        assertEquals("Operador", Perfil.Operador.label)
    }

    @Test
    fun `TC-UT-MOB-ACC-020 o Gestor ve apenas existencias por localizacao`() {
        // Arrange
        val esperado = listOf(InternalRoutes.StockManagement)
        // Act
        val areas = Perfil.GestorStock.areas
        // Assert
        assertEquals(
            esperado,
            areas,
        )
        assertEquals("Gestor de Stock", Perfil.GestorStock.label)
    }

    @Test
    fun `nenhum perfil ve as areas do outro`() {
        assertTrue(Perfil.Operador.areas.intersect(Perfil.GestorStock.areas.toSet()).isEmpty())
    }
}
