namespace DockIn.Domain.Entidades;

// Não depende do catálogo: recebe apenas a unidade e a regra já resolvidas.
public static class EntradaStock
{
    public const decimal LimiteQuantidade = 1_000_000_000_000_000m;

    public static decimal Somar(string unidade, decimal anterior, decimal entrada)
    {
        ValidarQuantidade(unidade, entrada, false);
        ValidarQuantidade(unidade, anterior, true);
        var nova = anterior + entrada;
        ValidarQuantidade(unidade, nova, true);
        return nova;
    }

    public static void ValidarQuantidade(string unidade, decimal quantidade, bool permiteZero = false)
    {
        int casas = unidade switch
        {
            "Unidade" or "Caixa" => 0,
            "Quilograma" or "Litro" => 3,
            _ => throw new ArgumentException("Unidade de medida desconhecida.")
        };
        if (quantidade < 0 || (!permiteZero && quantidade == 0) || quantidade >= LimiteQuantidade)
            throw new ArgumentException("Quantidade fora dos limites permitidos.");
        if (decimal.Round(quantidade, casas) != quantidade)
            throw new ArgumentException($"A unidade {unidade} permite até {casas} casas decimais.");
    }

    public static void ValidarValidade(DateOnly? validade, bool obrigatoria, DateOnly hoje)
    {
        if (obrigatoria && validade is null)
            throw new ArgumentException("A validade é obrigatória para este artigo.");
        if (validade < hoje)
            throw new ArgumentException("Não é possível dar entrada num lote expirado.");
    }
}
