package pt.ipp.estg.dockin.ui.features.inventario

import pt.ipp.estg.dockin.data.remote.dto.PaginaArtigoDto
import pt.ipp.estg.dockin.data.remote.dto.PaginaExistenciasDto
import pt.ipp.estg.dockin.data.remote.retrofit.InventarioApi
import retrofit2.Response

// API de inventário a fingir, partilhada pelos testes de existências e de artigos:
// devolve o que cada teste definir e regista o que recebeu.
internal class InventarioFalso : InventarioApi {
    var pesquisas = 0
    var termoRecebido: String? = null
    var paginaRecebida: Int? = null
    var autorizacaoRecebida: String? = null
    var consultasArtigos = 0
    var termoArtigosRecebido: String? = null
    var respostaPesquisa: suspend () -> Response<PaginaExistenciasDto> = {
        Response.success(PaginaExistenciasDto(emptyList(), 1, 10, 0))
    }

    override suspend fun pesquisarExistencias(
        autorizacao: String, pesquisa: String, pagina: Int, tamanho: Int,
    ): Response<PaginaExistenciasDto> {
        pesquisas++
        termoRecebido = pesquisa
        paginaRecebida = pagina
        autorizacaoRecebida = autorizacao
        return respostaPesquisa()
    }


    var respostaArtigos: suspend () -> Response<PaginaArtigoDto> = {
        Response.success(PaginaArtigoDto(1, 10, 0, emptyList()))
    }

    override suspend fun consultarArtigos(
        autorizacao: String,
        pagina: Int,
        tamanho: Int,
        pesquisa: String?,
        ativo: Boolean?
    ): Response<PaginaArtigoDto> {
        consultasArtigos++
        termoArtigosRecebido = pesquisa
        paginaRecebida = pagina
        autorizacaoRecebida = autorizacao
        return respostaArtigos()
    }
}
