package pt.ipp.estg.dockin.ui.navigation

import pt.ipp.estg.dockin.model.Perfil

// Áreas da aplicação. O nome (name) é a rota de navegação; o label é o texto do menu.
enum class InternalRoutes(val label: String) {
    OperatorHome("Início"),
    StockEntry("Entrada de stock"),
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
// A primeira área é o ecrã inicial do perfil e é para lá que o botão "voltar" leva
// a partir das outras áreas (o menu navega com popUpTo até ela).
val Perfil.areas: List<InternalRoutes>
    get() = when (this) {
        Perfil.Operador -> listOf(
            InternalRoutes.OperatorHome,
            InternalRoutes.StockEntry,
            InternalRoutes.Stock,
            InternalRoutes.Articles,
        )
        Perfil.GestorStock -> listOf(
            InternalRoutes.StockManagement,
        )
    }
