package pt.ipp.estg.dockin.ui.navigation

enum class InternalRoutes(val label: String) {
    Home("Início"),
    Stock("Consulta de stock"),
    Movements("Movimentos"),
    StockManagement("Gestão de stock"),
    Alerts("Alertas"),
    Inventory("Inventário"),
}

enum class DemoProfile(val label: String, val areas: List<InternalRoutes>) {
    Operator("Operador", listOf(InternalRoutes.Stock, InternalRoutes.Movements)),
    StockManager(
        "Gestor de Stock",
        listOf(InternalRoutes.StockManagement, InternalRoutes.Alerts, InternalRoutes.Inventory),
    ),
}
