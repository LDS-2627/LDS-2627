package pt.ipp.estg.dockin.data.repository.auth

import com.google.gson.JsonParseException
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import pt.ipp.estg.dockin.data.remote.retrofit.AuthApi
import pt.ipp.estg.dockin.data.remote.dto.acesso.PedidoSessao
import pt.ipp.estg.dockin.data.remote.mapper.paraErroApi
import pt.ipp.estg.dockin.model.Sessao
import java.io.IOException

// Guarda a sessão atual e fala com a API para a iniciar e terminar
// (modelo de classes do frontend mobile: SessaoRepository).
class SessaoRepository(private val api: AuthApi) {
    private val _sessao = MutableStateFlow<Sessao?>(null)

    // null = sem sessão. Os ecrãs observam este valor para saber se há utilizador autenticado.
    val sessao: StateFlow<Sessao?> = _sessao.asStateFlow()

    fun invalidarSessao(token: String) {
        if (_sessao.value?.token == token) _sessao.value = null
    }

    // Inicia a sessão. Em caso de falha lança ErroApi, com a mensagem pronta a mostrar.
    suspend fun autenticar(email: String, palavraPasse: String) {
        val resposta = try {
            api.iniciarSessao(PedidoSessao(email, palavraPasse))
        } catch (erro: IOException) {
            throw paraErroApi(erro)
        } catch (erro: JsonParseException) {
            throw paraErroApi(erro)
        }

        val corpo = resposta.body()
        if (!resposta.isSuccessful || corpo == null) {
            throw paraErroApi(resposta)
        }

        _sessao.value = Sessao(corpo.accessToken, corpo.expiraEm, corpo.utilizador)
    }

    // Termina a sessão. A sessão local acaba sempre, mesmo que o servidor não responda:
    // o token deixa de estar no dispositivo e expira sozinho no servidor.
    suspend fun terminarSessao() {
        val atual = _sessao.value ?: return
        _sessao.value = null

        try {
            api.terminarSessao("Bearer ${atual.token}")
        } catch (erro: IOException) {
            // Sem ligação: não há nada a fazer nem a mostrar.
        }
    }
}
