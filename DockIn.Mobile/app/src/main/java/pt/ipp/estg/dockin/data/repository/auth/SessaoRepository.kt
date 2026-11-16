package pt.ipp.estg.dockin.data.repository.auth

import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import pt.ipp.estg.dockin.data.remote.retrofit.AuthApi
import pt.ipp.estg.dockin.data.remote.dto.acesso.PedidoSessao
import pt.ipp.estg.dockin.data.remote.mapper.paraErroApi
import pt.ipp.estg.dockin.data.repository.executarPedidoApi
import pt.ipp.estg.dockin.model.Sessao
import java.io.IOException
import java.text.ParseException
import java.text.SimpleDateFormat
import java.util.Locale
import java.util.TimeZone

// Guarda a sessão atual e fala com a API para a iniciar e terminar
// (modelo de classes do frontend mobile: SessaoRepository).
// A sessão local acaba em três casos: logout, expiração (expiraEm) e recusa do servidor (401).
class SessaoRepository(
    private val api: AuthApi,
    // Onde corre o temporizador da expiração; vive enquanto a aplicação estiver aberta.
    private val ambito: CoroutineScope = CoroutineScope(SupervisorJob() + Dispatchers.Default),
    // Hora atual em milissegundos; os testes substituem-na por um relógio a fingir.
    private val agora: () -> Long = System::currentTimeMillis,
) {
    private val _sessao = MutableStateFlow<Sessao?>(null)
    private var temporizador: Job? = null

    // null = sem sessão. Os ecrãs observam este valor para saber se há utilizador autenticado.
    val sessao: StateFlow<Sessao?> = _sessao.asStateFlow()

    // Chamado quando o servidor recusa o token (401): a sessão expirou ou foi revogada.
    // Só atua se o token recusado ainda for o da sessão atual.
    fun invalidarSessao(token: String) {
        if (_sessao.value?.token == token) limparSessao()
    }

    // Termina a sessão local se o expiraEm já passou. O temporizador trata do caso normal;
    // isto cobre o regresso à aplicação depois de o dispositivo ter estado suspenso
    // e é chamado antes de cada pedido autenticado.
    fun verificarExpiracao() {
        val atual = _sessao.value ?: return
        val fim = instanteDe(atual.expiraEm) ?: return
        if (agora() >= fim) invalidarSessao(atual.token)
    }

    // Inicia a sessão. Em caso de falha lança ErroApi, com a mensagem pronta a mostrar.
    suspend fun autenticar(email: String, palavraPasse: String) {
        val resposta = executarPedidoApi {
            api.iniciarSessao(PedidoSessao(email, palavraPasse))
        }

        val corpo = resposta.body()
        if (!resposta.isSuccessful || corpo == null) {
            throw paraErroApi(resposta)
        }

        val nova = Sessao(corpo.accessToken, corpo.expiraEm, corpo.utilizador)
        _sessao.value = nova
        agendarExpiracao(nova)
    }

    // Termina a sessão. A sessão local acaba sempre, mesmo que o servidor não responda:
    // o token deixa de estar no dispositivo e expira sozinho no servidor.
    suspend fun terminarSessao() {
        val atual = _sessao.value ?: return
        limparSessao()

        try {
            api.terminarSessao("Bearer ${atual.token}")
        } catch (_: IOException) {
            // Sem ligação: não há nada a fazer nem a mostrar.
        }
    }

    // Programa o fim da sessão local para o instante indicado pelo servidor.
    // Se o expiraEm não for legível não há temporizador; fica a recusa do servidor (401).
    private fun agendarExpiracao(sessao: Sessao) {
        temporizador?.cancel()
        val fim = instanteDe(sessao.expiraEm) ?: return

        temporizador = ambito.launch {
            delay((fim - agora()).coerceAtLeast(0))
            invalidarSessao(sessao.token)
        }
    }

    private fun limparSessao() {
        temporizador?.cancel()
        temporizador = null
        _sessao.value = null
    }
}

private const val COMPRIMENTO_DATA_HORA = 19
private const val COMPRIMENTO_INSTANTE_UTC = COMPRIMENTO_DATA_HORA + 1

// Converte o expiraEm da API (UTC, por exemplo "2026-11-11T15:30:00Z" ou com frações de segundo)
// em milissegundos. Devolve null se o texto não tiver esse formato.
// Não se usa java.time porque a versão mínima do Android (API 24) não o tem.
internal fun instanteDe(expiraEm: String): Long? {
    if (expiraEm.length < COMPRIMENTO_INSTANTE_UTC || !expiraEm.endsWith("Z")) return null

    val formato = SimpleDateFormat("yyyy-MM-dd'T'HH:mm:ss", Locale.US)
    formato.timeZone = TimeZone.getTimeZone("UTC")
    formato.isLenient = false

    return try {
        formato.parse(expiraEm.substring(0, COMPRIMENTO_DATA_HORA))?.time
    } catch (_: ParseException) {
        null
    }
}
