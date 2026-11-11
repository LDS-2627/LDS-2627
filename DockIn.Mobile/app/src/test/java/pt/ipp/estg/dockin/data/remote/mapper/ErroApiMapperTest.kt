package pt.ipp.estg.dockin.data.remote.mapper

import okhttp3.MediaType
import okhttp3.ResponseBody
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertSame
import org.junit.Test
import pt.ipp.estg.dockin.domain.model.ErroApi
import retrofit2.Response
import java.io.IOException

class ErroApiMapperTest {
    private fun respostaDeErro(status: Int, corpo: String): Response<Unit> {
        return Response.error(status, ResponseBody.create(MediaType.parse("application/json"), corpo))
    }

    @Test
    fun `usa o codigo e a mensagem do Problema devolvido pela API`() {
        val resposta = respostaDeErro(
            401,
            """{"codigo":"NAO_AUTENTICADO","mensagem":"Credenciais inválidas.","traceId":"abc"}""",
        )

        val erro = paraErroApi(resposta)

        assertEquals(401, erro.status)
        assertEquals("NAO_AUTENTICADO", erro.codigo)
        assertEquals("Credenciais inválidas.", erro.message)
        assertEquals("abc", erro.traceId)
        assertNull(erro.erros)
    }

    @Test
    fun `le os erros de validacao por campo`() {
        val resposta = respostaDeErro(
            400,
            """{"codigo":"PEDIDO_INVALIDO","mensagem":"Pedido inválido.","erros":{"email":["Obrigatório."]}}""",
        )

        val erro = paraErroApi(resposta)

        assertEquals(mapOf("email" to listOf("Obrigatório.")), erro.erros)
    }

    @Test
    fun `num erro 5xx mostra uma mensagem generica sem expor o detalhe`() {
        val resposta = respostaDeErro(
            500,
            """{"codigo":"ERRO_INTERNO","mensagem":"NullReferenceException em ...","traceId":"t1"}""",
        )

        val erro = paraErroApi(resposta)

        assertEquals("ERRO_INTERNO", erro.codigo)
        assertFalse(erro.message!!.contains("NullReferenceException"))
        assertEquals("t1", erro.traceId)
    }

    @Test
    fun `usa uma mensagem generica quando o corpo nao segue o formato Problema`() {
        val erro = paraErroApi(respostaDeErro(404, "<html>Not Found</html>"))

        assertEquals(404, erro.status)
        assertEquals(CODIGO_DESCONHECIDO, erro.codigo)
    }

    @Test
    fun `usa uma mensagem generica quando o corpo vem vazio`() {
        val erro = paraErroApi(respostaDeErro(403, ""))

        assertEquals(403, erro.status)
        assertEquals(CODIGO_DESCONHECIDO, erro.codigo)
    }

    @Test
    fun `identifica a falta de ligacao ao servidor`() {
        val erro = paraErroApi(IOException("timeout"))

        assertEquals(0, erro.status)
        assertEquals(CODIGO_SEM_LIGACAO, erro.codigo)
        assertEquals("Não foi possível contactar o servidor.", erro.message)
    }

    @Test
    fun `devolve o proprio ErroApi quando ja foi convertido`() {
        val original = ErroApi(403, "ACESSO_NEGADO", "Conta desativada.")

        assertSame(original, paraErroApi(original))
    }

    @Test
    fun `converte outras excecoes num erro desconhecido`() {
        val erro = paraErroApi(IllegalStateException("falha"))

        assertEquals(CODIGO_DESCONHECIDO, erro.codigo)
    }
}
