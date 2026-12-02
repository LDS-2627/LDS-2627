package pt.ipp.estg.dockin.data.remote.dto

import com.google.gson.Gson
import com.google.gson.JsonObject
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import pt.ipp.estg.dockin.data.remote.dto.acesso.PedidoSessao
import pt.ipp.estg.dockin.data.remote.dto.acesso.RespostaSessao
import pt.ipp.estg.dockin.model.Perfil
import pt.ipp.estg.dockin.model.Utilizador

// Confirma que os nomes dos campos coincidem com o JSON do contrato da API.
class SessaoDtoTest {
    private val gson = Gson()

    @Test
    fun `o pedido de sessao segue o contrato e indica a plataforma Mobile`() {
        val json = gson.toJson(PedidoSessao("operador@dockin.local", "segredo"))

        val corpo = gson.fromJson(json, JsonObject::class.java)
        assertEquals(setOf("email", "palavraPasse", "plataforma"), corpo.keySet())
        assertEquals("operador@dockin.local", corpo["email"].asString)
        assertEquals("segredo", corpo["palavraPasse"].asString)
        assertEquals("Mobile", corpo["plataforma"].asString)
    }

    @Test
    fun `a resposta de sessao e lida a partir do JSON da API`() {
        val json = """
            {
              "accessToken": "abc.def.ghi",
              "tokenType": "Bearer",
              "expiraEm": "2026-11-11T15:30:00Z",
              "utilizador": {
                "id": "7",
                "nome": "Operador de Teste",
                "email": "operador@dockin.local",
                "perfil": "Operador",
                "ativo": true
              }
            }
        """.trimIndent()

        val resposta = gson.fromJson(json, RespostaSessao::class.java)

        assertEquals("abc.def.ghi", resposta.accessToken)
        assertEquals("Bearer", resposta.tokenType)
        assertEquals("2026-11-11T15:30:00Z", resposta.expiraEm)
        assertEquals("7", resposta.utilizador.id)
        assertEquals("Operador de Teste", resposta.utilizador.nome)
        assertEquals(Perfil.Operador, resposta.utilizador.perfil)
        assertTrue(resposta.utilizador.ativo)
    }

    @Test
    fun `o perfil GestorStock tambem e reconhecido`() {
        val json = """{"id":"8","nome":"Gestor","email":"g@dockin.local","perfil":"GestorStock","ativo":true}"""

        val utilizador = gson.fromJson(json, Utilizador::class.java)

        assertEquals(Perfil.GestorStock, utilizador.perfil)
    }
}
