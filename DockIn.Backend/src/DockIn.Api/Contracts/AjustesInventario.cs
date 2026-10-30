using System.Globalization;
using DockIn.Application.DTOs;

namespace DockIn.Api.Contracts;

public sealed record RegistarAjustePedido(
    string StockLocalizacaoId,
    string Quantidade,
    string? Justificacao,
    string VersaoObservada);

public static class AjustesInventarioContrato
{
    public static RegistarAjusteDto ToDto(this RegistarAjustePedido pedido, long localizacaoId, long loteId)
    {
        var textoVersao = pedido.VersaoObservada;
        if (string.IsNullOrEmpty(textoVersao) || !textoVersao.All(c => c is >= '0' and <= '9') ||
            !long.TryParse(textoVersao, NumberStyles.None, CultureInfo.InvariantCulture, out var versao))
            throw new ArgumentException("A versão observada deve ser uma string com um inteiro não negativo.");

        return new RegistarAjusteDto(localizacaoId, loteId,
            Contratos.Quantidade(pedido.Quantidade), pedido.Justificacao, versao);
    }
}
