package pt.ipp.estg.dockin.ui.features.acesso

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.UnconfinedTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Before
import org.junit.Test
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.core.network.OPERADOR
import pt.ipp.estg.dockin.core.network.respostaDeErro
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import java.io.IOException

@OptIn(ExperimentalCoroutinesApi::class)
class AcessoViewModelTest {
    private val api = ApiFalsa()
    private lateinit var viewModel: AcessoViewModel

    @Before
    fun preparar() {
        // O ViewModel trabalha na thread principal do Android; nos testes usa-se uma a fingir.
        Dispatchers.setMain(UnconfinedTestDispatcher())
        viewModel = AcessoViewModel(SessaoRepository(api))
    }

    @After
    fun limpar() {
        Dispatchers.resetMain()
    }

    private fun preencher(identificacao: String = "operador@dockin.local", palavraPasse: String = "segredo") {
        viewModel.alterarIdentificacao(identificacao)
        viewModel.alterarPalavraPasse(palavraPasse)
    }

    @Test
    fun `comeca vazio e sem sessao`() {
        assertEquals(AcessoEstado(), viewModel.estado.value)
        assertNull(viewModel.sessao.value)
    }

    @Test
    fun `sem campos preenchidos mostra aviso e nao chama a API`() {
        viewModel.autenticar()

        assertEquals("Indique a identificação e a palavra-passe.", viewModel.estado.value.mensagemErro)
        assertNull(api.pedidoRecebido)
    }

    @Test
    fun `autenticar com sucesso cria a sessao e limpa as credenciais`() {
        preencher(identificacao = "  operador@dockin.local  ")

        viewModel.autenticar()

        assertEquals("operador@dockin.local", api.pedidoRecebido?.email)
        assertEquals("segredo", api.pedidoRecebido?.palavraPasse)
        assertEquals(OPERADOR, viewModel.sessao.value?.utilizador)
        assertEquals(AcessoEstado(), viewModel.estado.value)
    }

    @Test
    fun `credenciais invalidas mostram a mensagem da API e apagam a palavra-passe`() {
        api.respostaLogin = {
            respostaDeErro(401, """{"codigo":"NAO_AUTENTICADO","mensagem":"Credenciais inválidas."}""")
        }
        preencher()

        viewModel.autenticar()

        val estado = viewModel.estado.value
        assertEquals("Credenciais inválidas.", estado.mensagemErro)
        assertEquals("operador@dockin.local", estado.identificacao)
        assertEquals("", estado.palavraPasse)
        assertFalse(estado.aEnviar)
        assertNull(viewModel.sessao.value)
    }

    @Test
    fun `perfil sem acesso ao Mobile mostra a mensagem da API`() {
        api.respostaLogin = {
            respostaDeErro(403, """{"codigo":"ACESSO_NEGADO","mensagem":"Perfil sem acesso à plataforma indicada."}""")
        }
        preencher()

        viewModel.autenticar()

        assertEquals("Perfil sem acesso à plataforma indicada.", viewModel.estado.value.mensagemErro)
        assertNull(viewModel.sessao.value)
    }

    @Test
    fun `sem ligacao mostra a mensagem de falta de ligacao`() {
        api.respostaLogin = { throw IOException("timeout") }
        preencher()

        viewModel.autenticar()

        assertEquals("Não foi possível contactar o servidor.", viewModel.estado.value.mensagemErro)
        assertFalse(viewModel.estado.value.aEnviar)
    }

    @Test
    fun `alterar um campo apaga a mensagem de erro`() {
        viewModel.autenticar()
        assertNotNull(viewModel.estado.value.mensagemErro)

        viewModel.alterarIdentificacao("o")

        assertNull(viewModel.estado.value.mensagemErro)
    }

    @Test
    fun `terminar sessao limpa a sessao`() {
        preencher()
        viewModel.autenticar()
        assertNotNull(viewModel.sessao.value)

        viewModel.terminarSessao()

        assertNull(viewModel.sessao.value)
        assertEquals("Bearer token-123", api.autorizacaoRecebida)
    }

    @Test
    fun `o estado nao mostra as credenciais quando e escrito como texto`() {
        preencher()

        val texto = viewModel.estado.value.toString()

        assertFalse(texto.contains("segredo"))
        assertFalse(texto.contains("operador@dockin.local"))
    }
}
