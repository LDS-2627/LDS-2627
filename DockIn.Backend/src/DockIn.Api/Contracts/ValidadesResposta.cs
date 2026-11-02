
using System.Globalization;
using DockIn.Application.Models;
using DockIn.Application.Models.Consultas;

namespace DockIn.Api.Contracts;

public sealed record ValidadeResposta(
    string LoteId,
    string ArtigoId,
    string NomeArtigo,
    string ReferenciaLote,
    DateOnly Validade,
    string ArmazemId,
    string LocalizacaoId,
    string CodigoLocalizacao,
    string Unidade,
    string Quantidade,
    string Classificacao
);

public sealed record PaginaValidadesResposta(
    IReadOnlyList<ValidadeResposta> Itens,
    int NumeroPagina,
    int TamanhoPagina,
    string Total,
    DateOnly DataReferencia,
    int AntecedenciaDias,
    bool IncluirExpirados,
    bool IncluirQuantidadeZero
);

public static class ValidadesContrato
{
    public static PaginaValidadesResposta ToResposta(
        this PaginaValidades pagina)
    {
        var cultura = CultureInfo.InvariantCulture;

        var itens = pagina.Itens
            .Select(item => new ValidadeResposta(
                LoteId: item.LoteId.ToString(cultura),
                ArtigoId: item.ArtigoId.ToString(cultura),
                NomeArtigo: item.NomeArtigo,
                ReferenciaLote: item.ReferenciaLote,
                Validade: item.Validade,
                ArmazemId: item.ArmazemId.ToString(cultura),
                LocalizacaoId: item.LocalizacaoId.ToString(cultura),
                CodigoLocalizacao: item.CodigoLocalizacao,
                Unidade: item.Unidade.ToString(),
                Quantidade: item.Quantidade.ToString(cultura),
                Classificacao: item.Expirado ? "Expirado" : "Proximo"
            ))
            .ToArray();

        return new PaginaValidadesResposta(
            Itens: itens,
            NumeroPagina: pagina.NumeroPagina,
            TamanhoPagina: pagina.TamanhoPagina,
            Total: pagina.Total.ToString(cultura),
            DataReferencia: pagina.DataReferencia,
            AntecedenciaDias: pagina.AntecedenciaDias,
            IncluirExpirados: pagina.IncluirExpirados,
            IncluirQuantidadeZero: pagina.IncluirQuantidadeZero
        );
    }
}
