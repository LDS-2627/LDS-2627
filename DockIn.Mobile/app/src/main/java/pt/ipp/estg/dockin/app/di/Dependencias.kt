package pt.ipp.estg.dockin.app.di

import pt.ipp.estg.dockin.core.network.RetrofitHelper
import pt.ipp.estg.dockin.data.repository.SessaoRepository

// Objetos partilhados por toda a aplicação. A sessão tem de ser uma só,
// para todos os ecrãs verem o mesmo utilizador autenticado.
object Dependencias {
    val sessaoRepository: SessaoRepository by lazy { SessaoRepository(RetrofitHelper.api) }
}
