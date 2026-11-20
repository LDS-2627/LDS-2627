package pt.ipp.estg.dockin.ui.navigation

import pt.ipp.estg.dockin.model.Perfil


enum class InternalRoutes(val label: String) {
    OperatorHome("Início"),
    StockEntry("Entrada de stock"),
    StockExit("Saída de stock"),
    StockAdjustment("Ajuste de inventário"),
    Stock("Consulta de stock"),
    Articles("Pesquisa de artigos"),
    StockManagement("Existências por localização"),
}


val Perfil.label: String
    get() = when (this) {
        Perfil.Operador -> "Operador"
        Perfil.GestorStock -> "Gestor de Stock"
    }

val Perfil.areas: List<InternalRoutes>
    get() = when (this) {
        Perfil.Operador -> listOf(
            InternalRoutes.OperatorHome,
            InternalRoutes.StockEntry,
            InternalRoutes.StockExit,
            InternalRoutes.StockAdjustment,
            InternalRoutes.Stock,
            InternalRoutes.Articles,
        )
        Perfil.GestorStock -> listOf(
            InternalRoutes.StockManagement,
        )
    }
