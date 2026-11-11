package pt.ipp.estg.dockin.di

import pt.ipp.estg.dockin.data.remote.retrofit.RetrofitHelper
import pt.ipp.estg.dockin.data.repository.InventarioRepository
import pt.ipp.estg.dockin.data.repository.auth.SessaoRepository
import pt.ipp.estg.dockin.data.repository.GestorStockRepository

// Objetos partilhados por toda a aplicação. A sessão tem de ser uma só,
// para todos os ecrãs verem o mesmo utilizador autenticado.
object Dependencias {
    // Pesquisa de inventário do Operador (I065).
    val inventarioRepository by lazy { InventarioRepository(RetrofitHelper.inventarioApi, sessaoRepository) }
    val sessaoRepository: SessaoRepository by lazy { SessaoRepository(RetrofitHelper.api) }
    val gestorStockRepository by lazy { GestorStockRepository(RetrofitHelper.gestorStockApi, sessaoRepository) }
}
