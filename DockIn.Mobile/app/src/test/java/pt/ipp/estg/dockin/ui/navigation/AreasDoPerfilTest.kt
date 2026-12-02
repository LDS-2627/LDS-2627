package pt.ipp.estg.dockin.ui.navigation

import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import pt.ipp.estg.dockin.model.Perfil

class AreasDoPerfilTest {
    @Test
    fun `o Operador ve o inicio, os movimentos, a consulta de stock e a pesquisa de artigos`() {
        assertEquals(
            listOf(
                InternalRoutes.OperatorHome,
                InternalRoutes.StockEntry,
                InternalRoutes.StockExit,
                InternalRoutes.StockAdjustment,
                InternalRoutes.Stock,
                InternalRoutes.Articles,
            ),
            Perfil.Operador.areas,
        )
        assertEquals("Operador", Perfil.Operador.label)
    }

    @Test
    fun `o inicio e o ecra de partida do Operador e o destino do voltar`() {
        // A primeira área é o startDestination e o alvo do popUpTo do menu.
        assertEquals(InternalRoutes.OperatorHome, Perfil.Operador.areas.first())
    }

    @Test
    fun `TC-UT-MOB-ACC-020 o Gestor ve apenas existencias por localizacao e alertas`() {
        // Arrange
        val esperado = listOf(
            InternalRoutes.StockManagement,
            InternalRoutes.ExpiryAlerts,
            InternalRoutes.LowStockAlerts,
        )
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
