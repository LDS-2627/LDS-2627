package pt.ipp.estg.dockin.ui.features.gestorstock.alertas

import pt.ipp.estg.dockin.data.remote.dto.AlertaStockBaixoDto
import pt.ipp.estg.dockin.data.remote.dto.PaginaStockBaixoDto
import pt.ipp.estg.dockin.data.remote.dto.PaginaValidadesDto
import pt.ipp.estg.dockin.data.remote.retrofit.AlertasApi
import retrofit2.Response

// API de alertas a fingir: devolve o que cada teste definir e regista o que recebeu.
internal class AlertasFalsos : AlertasApi {
    var pedidos = 0
    var pesquisaRecebida: String? = null
    var paginaRecebida: Int? = null
    var autorizacaoRecebida: String? = null
    var respostaValidades: suspend () -> Response<PaginaValidadesDto> = {
        Response.success(PaginaValidadesDto(emptyList(), 1, 10, 0, "2026-11-23", 30))
    }
    var respostaStockBaixo: suspend () -> Response<PaginaStockBaixoDto> = {
        Response.success(paginaStockBaixo())
    }

    override suspend fun consultarValidades(
        autorizacao: String, pesquisa: String, pagina: Int, tamanho: Int,
    ): Response<PaginaValidadesDto> {
        registar(autorizacao, pesquisa, pagina)
        return respostaValidades()
    }

    override suspend fun consultarStockBaixo(
        autorizacao: String, pesquisa: String, pagina: Int, tamanho: Int,
    ): Response<PaginaStockBaixoDto> {
        registar(autorizacao, pesquisa, pagina)
        return respostaStockBaixo()
    }

    private fun registar(autorizacao: String, pesquisa: String, pagina: Int) {
        pedidos++
        autorizacaoRecebida = autorizacao
        pesquisaRecebida = pesquisa
        paginaRecebida = pagina
    }
}

internal fun paginaStockBaixo(numeroPagina: Int = 1, total: Long = 1) = PaginaStockBaixoDto(
    listOf(AlertaStockBaixoDto("9007199254740993", "Detergente", "Litro", "4.999", "5.000")),
    numeroPagina, 10, total,
)
