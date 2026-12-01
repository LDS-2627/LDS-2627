package pt.ipp.estg.dockin.ui.features.operador.inicio

import pt.ipp.estg.dockin.data.remote.dto.PaginaExistenciasDto
import pt.ipp.estg.dockin.data.remote.dto.PesquisaExistenciaDto
import retrofit2.Response

// Existências partilhadas pelos testes do ecrã inicial do Operador.
internal fun existencia(id: Int = 1, quantidade: String = "10") = PesquisaExistenciaDto(
    stockLocalizacaoId = "$id",
    armazemId = "1",
    localizacaoId = "1",
    codigoLocalizacao = "A0$id",
    localizacaoAtiva = true,
    artigoId = "$id",
    nomeArtigo = "Artigo $id",
    loteId = "$id",
    referenciaLote = "L-$id",
    validade = null,
    unidade = "Unidade",
    quantidade = quantidade,
    versao = "0",
)

internal fun respostaCom(itens: List<PesquisaExistenciaDto>): Response<PaginaExistenciasDto> =
    Response.success(PaginaExistenciasDto(itens, 1, 10, itens.size.toLong()))
