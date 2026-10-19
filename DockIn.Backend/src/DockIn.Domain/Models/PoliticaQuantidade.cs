
using DockIn.Domain.Enums;

namespace DockIn.Domain.Models;

public static class PoliticaQuantidade
{
    private const decimal LimiteQuantidade =
        1_000_000_000_000_000m;

    public static int ObterCasasDecimais(UnidadeMedida unidade)
    {
        return unidade switch
        {
            UnidadeMedida.Unidade => 0,
            UnidadeMedida.Caixa => 0,
            UnidadeMedida.Quilograma => 3,
            UnidadeMedida.Litro => 3,
            _ => throw new ArgumentOutOfRangeException(
                nameof(unidade),
                unidade,
                "Unidade de medida inválida.")
        };
    }

    public static void ValidarQuantidade(
        UnidadeMedida unidade,
        decimal quantidade)
    {
        int casasDecimais = ObterCasasDecimais(unidade);

        if (quantidade < 0 || quantidade >= LimiteQuantidade)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantidade),
                "A quantidade deve estar entre 0 e 10^15 (exclusivo).");
        }

        decimal fator = casasDecimais switch
        {
            0 => 1m,
            3 => 1000m,
            _ => throw new InvalidOperationException(
                "Precisão não suportada.")
        };

        if (decimal.Truncate(quantidade * fator)
            != quantidade * fator)
        {
            throw new ArgumentException(
                "A quantidade excede a precisão permitida.",
                nameof(quantidade));
        }
    }
}
