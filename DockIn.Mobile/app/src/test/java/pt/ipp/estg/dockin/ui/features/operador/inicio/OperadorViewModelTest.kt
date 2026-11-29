package pt.ipp.estg.dockin.ui.features.operador.inicio

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.test.UnconfinedTestDispatcher
import kotlinx.coroutines.test.resetMain
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.test.setMain
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test
import pt.ipp.estg.dockin.core.network.ApiFalsa
import pt.ipp.estg.dockin.core.network.respostaDeErro
import pt.ipp.estg.dockin.data.remote.dto.PaginaExistenciasDto
import pt.ipp.estg.dockin.data.remote.dto.PesquisaExistenciaDto
import pt.ipp.estg.dockin.data.repository.InventarioRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.ui.features.inventario.InventarioFalso
import retrofit2.Response
import java.io.IOException

// Testes do ecrã inicial do Operador: mostra só alguns itens do stock, para não abrir vazio.
@OptIn(ExperimentalCoroutinesApi::class)
class OperadorViewModelTest {
    private lateinit var apiFalsa: InventarioFalso
    private lateinit var sessoes: SessaoRepository
    private lateinit var repository: InventarioRepository


    @Before
    fun preparar() = runTest {
        Dispatchers.setMain(UnconfinedTestDispatcher(testScheduler))

        apiFalsa = InventarioFalso()
        sessoes = SessaoRepository(ApiFalsa())
        sessoes.autenticar("operador@dockin.local", "segredo")
        repository = InventarioRepository(apiFalsa, sessoes)
    }

    @After
    fun limpar() {
        Dispatchers.resetMain()
    }

    private fun existencia(id: Int = 1) = PesquisaExistenciaDto(
        stockLocalizacaoId = "$id",
        armazemId = "1",
        localizacaoId = "1",
        codigoLocalizacao = "A0$id",
        localizacaoAtiva = true,
        artigoId = "$id",
        nomeArtigo = "Artigo $id",
        loteId = "$id",
        referenciaLote = "L-$id",
        validade = null,
        unidade = "un",
        quantidade = "10",
        versao = "0",
    )

    @Test
    fun `mostra no maximo tres itens`() {
        apiFalsa.respostaPesquisa = {
            Response.success(
                PaginaExistenciasDto(
                    (1..6).map {
                        existencia(it)
                    }, 1,
                    10,
                    6
                )
            )
        }
        val model = OperadorViewModel(repository)

        assertEquals(listOf("1", "2", "3"), model.estado.value.itens.map {
            it.stockLocalizacaoId
        })
        assertTrue(model.estado.value.carregamentoConcluido)
        assertNull(model.estado.value.erro)
    }

    @Test
    fun `mostra todos itens com menos de 3`() {
        apiFalsa.respostaPesquisa = {
            Response.success(
                PaginaExistenciasDto(
                    (1..2).map {
                        existencia(it)
                    },
                    1,
                    10,
                    2
                )
            )
        }

        val model = OperadorViewModel(repository)

        assertEquals(listOf("1", "2"), model.estado.value.itens.map {
            it.stockLocalizacaoId
        })

        assertTrue(model.estado.value.carregamentoConcluido)
    }

    @Test
    fun `mostra lista vazia sem erros`() {
        apiFalsa.respostaPesquisa = {
            Response.success(
                PaginaExistenciasDto(
                    listOf(),
                    1,
                    10,
                    0
                )
            )
        }

        val model = OperadorViewModel(repository)
        assertTrue(model.estado.value.itens.isEmpty())

        assertTrue(model.estado.value.carregamentoConcluido)
        assertNull(model.estado.value.erro)
    }

    @Test
    fun `erro de mensagem da API`() {
        apiFalsa.respostaPesquisa = { throw IOException() }

        val model = OperadorViewModel(repository)

        assertNotNull(model.estado.value.erro)
        assertFalse(model.estado.value.carregamentoConcluido)

        apiFalsa.respostaPesquisa = {
            Response.success(
                PaginaExistenciasDto(
                    listOf(existencia(1)),
                    1,
                    10,
                    1
                )
            )
        }
        model.atualizar()

        assertNull(model.estado.value.erro)
        assertTrue(model.estado.value.carregamentoConcluido)
        assertEquals(listOf("1"), model.estado.value.itens.map {
            it.stockLocalizacaoId
        })
    }

    @Test
    fun `sessao revogada limpa a sessao e apresenta erro`() {
        apiFalsa.respostaPesquisa = {
            respostaDeErro(401, """{"codigo":"SEM_SESSAO","mensagem":"Sessão expirada."}""")
        }

        val model = OperadorViewModel(repository)

        assertNull(sessoes.sessao.value)
        assertNotNull(model.estado.value.erro)
    }
}

