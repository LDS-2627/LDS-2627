package pt.ipp.estg.dockin.ui.features.gestorstock.alertas

private val UNIDADES_INTEIRAS = setOf("Unidade", "Caixa")
private val CASAS_NULAS = Regex("""\.0+$""")

// Remove só as casas decimais nulas das unidades inteiras, sem arredondar nem converter para número.
internal fun quantidadeComUnidade(quantidade: String, unidade: String): String {
    val valor = if (unidade in UNIDADES_INTEIRAS) quantidade.replace(CASAS_NULAS, "") else quantidade
    return "$valor $unidade"
}
