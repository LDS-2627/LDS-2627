package pt.ipp.estg.dockin.data.repository

import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock

data class StockItem(
    val id: Long,
    val name: String,
    val reference: String,
    val location: String,
    val quantity: Int,
    val minimum: Int,
    val unit: String,
    val validity: String,
    val expiresSoon: Boolean = false,
) {
    val lowStock: Boolean get() = quantity < minimum
}

enum class MovementType(val label: String) { Entry("Entrada"), Exit("Saída") }

data class StockMovement(val item: String, val type: MovementType, val quantity: Int)

// O contrato permite substituir a implementação de demonstração por Retrofit.
interface StockRepository {
    val stock: StateFlow<List<StockItem>>
    val movements: StateFlow<List<StockMovement>>
    suspend fun refresh()
    suspend fun registerMovement(itemId: Long, type: MovementType, quantity: Int)
}

object DemoStockRepository : StockRepository {
    private val mutex = Mutex()
    // Valores de exemplo do catálogo de demonstração, sem significado como limites de negócio.
    @Suppress("MagicNumber")
    private val items = MutableStateFlow(
        listOf(
            StockItem(1, "Luvas de proteção", "LUV-2026-01", "A01 · Prateleira 1", 120, 50, "un", "Sem validade"),
            StockItem(2, "Máscaras de proteção", "MAS-2026-04", "A01 · Prateleira 2", 18, 30, "un", "30/11/2026", true),
            StockItem(3, "Fita de embalagem", "FIT-2026-02", "B02 · Prateleira 1", 45, 20, "un", "Sem validade"),
            StockItem(4, "Desinfetante", "DES-2026-03", "B02 · Prateleira 3", 8, 15, "L", "30/11/2026", true),
        ),
    )
    private val history = MutableStateFlow<List<StockMovement>>(emptyList())
    override val stock: StateFlow<List<StockItem>> = items
    override val movements: StateFlow<List<StockMovement>> = history

    override suspend fun refresh() = Unit

    override suspend fun registerMovement(itemId: Long, type: MovementType, quantity: Int) {
        mutex.withLock {
            require(quantity > 0) { "Introduza uma quantidade superior a zero." }
            val item = items.value.firstOrNull { it.id == itemId }
                ?: error("O artigo selecionado já não existe.")
            val next = if (type == MovementType.Entry) {
                require(quantity <= Int.MAX_VALUE - item.quantity) { "Quantidade demasiado elevada." }
                item.quantity + quantity
            } else {
                require(quantity <= item.quantity) { "A quantidade excede o stock disponível." }
                item.quantity - quantity
            }
            items.value = items.value.map { if (it.id == itemId) it.copy(quantity = next) else it }
            history.value = listOf(StockMovement(item.name, type, quantity)) + history.value
        }
    }
}
