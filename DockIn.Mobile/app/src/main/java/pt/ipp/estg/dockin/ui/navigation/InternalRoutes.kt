package pt.ipp.estg.dockin.ui.navigation

import pt.ipp.estg.dockin.model.Perfil

enum class InternalRoutes(val label: String) {
    Stock("Consulta de stock"),
    Movements("Movimentos"),
    StockManagement("Existências por localização"),
}

// Nome do perfil como aparece no ecrã.
val Perfil.label: String
    get() = when (this) {
        Perfil.Operador -> "Operador"
        Perfil.GestorStock -> "Gestor de Stock"
    }

// Áreas a que cada perfil tem acesso; o menu e as rotas são construídos a partir daqui.
val Perfil.areas: List<InternalRoutes>
    get() = when (this) {
        Perfil.Operador -> listOf(InternalRoutes.Stock, InternalRoutes.Movements)
        Perfil.GestorStock -> listOf(
            InternalRoutes.StockManagement,
        )
    }
