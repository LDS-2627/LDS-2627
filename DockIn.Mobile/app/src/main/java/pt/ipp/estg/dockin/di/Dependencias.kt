package pt.ipp.estg.dockin.di

import pt.ipp.estg.dockin.data.remote.retrofit.RetrofitHelper
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.data.repository.GestorStockRepository
import pt.ipp.estg.dockin.data.repository.OperacoesRepository

// Objetos partilhados por toda a aplicação. A sessão tem de ser uma só,
// para todos os ecrãs verem o mesmo utilizador autenticado.
object Dependencias {
    val sessaoRepository: SessaoRepository by lazy { SessaoRepository(RetrofitHelper.api) }
    val gestorStockRepository by lazy { GestorStockRepository(RetrofitHelper.gestorStockApi, sessaoRepository) }
    // Operações de stock do Operador (I059). Recebe a mesma sessão, para usar o token de quem iniciou sessão.
    val operacoesRepository by lazy { OperacoesRepository(RetrofitHelper.movimentosApi, sessaoRepository) }
}
