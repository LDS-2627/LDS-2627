package pt.ipp.estg.dockin.ui.features.gestorstock.alertas

import org.junit.Assert.assertEquals
import org.junit.Test
import org.junit.runner.RunWith
import org.junit.runners.Parameterized

@RunWith(Parameterized::class)
class QuantidadeComUnidadeTest(
    private val quantidade: String,
    private val unidade: String,
    private val esperado: String,
) {
    companion object {
        @JvmStatic
        @Parameterized.Parameters(name = "{0} {1}")
        fun valores() = listOf(
            arrayOf("0.000", "Unidade", "0 Unidade"),
            arrayOf("10.000", "Unidade", "10 Unidade"),
            arrayOf("10", "Caixa", "10 Caixa"),
            arrayOf("0.001", "Litro", "0.001 Litro"),
            arrayOf("5.000", "Quilograma", "5.000 Quilograma"),
            arrayOf("999999999999999.999", "Litro", "999999999999999.999 Litro"),
        )
    }

    @Test
    fun `TC-UT-MOB-STK-080 quantidade e apresentada com a unidade e sem arredondar`() {
        // Arrange — quantidade e unidade vindas dos parâmetros
        // Act
        val resultado = quantidadeComUnidade(quantidade, unidade)
        // Assert
        assertEquals(esperado, resultado)
    }
}
