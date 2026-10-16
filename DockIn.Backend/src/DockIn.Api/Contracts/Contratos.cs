using System.Globalization;
using DockIn.Application.Dtos.Localizacao;
using DockIn.Application.Dtos.Ligacao;
namespace DockIn.Api.Contracts.I022;

public record CriarLocalizacaoPedido(string ArmazemId, string Codigo, string Tipo);
public record AlterarLocalizacaoPedido(string Codigo, string Tipo);
public record EstadoLocalizacaoPedido(bool? Ativa);
public record LocalizacaoResposta(string Id, string ArmazemId, string Codigo, string Tipo, bool Ativa);
public record LigacaoResposta(string ArmazemId, string LocalizacaoAId, string LocalizacaoBId);
public record PaginaResposta<T>(IReadOnlyList<T> Itens, int NumeroPagina, int TamanhoPagina, string Total);
public static class ContratoI022
{
    public static long Id(string? valor)
    {
        if (string.IsNullOrEmpty(valor) || !valor.All(c => c is >= '0' and <= '9') ||
            !long.TryParse(valor, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
            throw new ArgumentException("O identificador deve ser uma string com um inteiro positivo.");
        return id;
    }
    public static LocalizacaoResposta Resposta(this LocalizacaoDto l) => new(
        l.LocalizacaoId.ToString(CultureInfo.InvariantCulture), l.ArmazemId.ToString(CultureInfo.InvariantCulture),
        l.Codigo, l.Tipo, l.Ativo);
    public static LigacaoResposta Resposta(this LigacaoDto l) => new(l.ArmazemId.ToString(CultureInfo.InvariantCulture),
        l.LocalizacaoAId.ToString(CultureInfo.InvariantCulture), l.LocalizacaoBId.ToString(CultureInfo.InvariantCulture));
}
