package pt.ipp.estg.dockin.ui.navigation

import pt.ipp.estg.dockin.model.Perfil

enum class InternalRoutes(val label: String) {
    Stock("Consulta de stock"),
    Articles("Pesquisa de artigos"),
    StockManagement("Existências por localização"),
}

// Nome do perfil como aparece no ecrã.
val Perfil.label: String
    get() = when (this) {
        Perfil.Operador -> "Operador"
        Perfil.GestorStock -> "Gestor de Stock"
    }

// Áreas a que cada perfil tem acesso; o menu e as rotas são construídos a partir daqui.
// Segue o acesso da I015: o Operador pesquisa o inventário (F011) e o Gestor consulta uma localização (F005).
val Perfil.areas: List<InternalRoutes>
    get() = when (this) {
        Perfil.Operador -> listOf(InternalRoutes.Stock, InternalRoutes.Articles)
        Perfil.GestorStock -> listOf(
            InternalRoutes.StockManagement,
        )
    }
