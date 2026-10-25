namespace DockIn.Domain.Models;

public class Lote
{
    public long Id { get; private set; }

    public long ArtigoId { get; private set; }

    public long ArmazemId { get; private set; }

    public string Referencia { get; private set; } = string.Empty;

    public DateOnly? Validade { get; private set; }

    private Lote()
    {
    }

    public static Lote Criar(Artigo artigo,
        Armazem armazem,
        string referencia,
        DateOnly? validade,
        DateOnly hoje)
    {
        if (string.IsNullOrWhiteSpace(referencia))
        {
            throw new ArgumentException("A referência do lote é obrigatória.", nameof(referencia));
        }

        if (!artigo.Ativo)
        {
            throw new ArgumentException("O artigo está inativo.", nameof(artigo));
        }

        if (!armazem.Ativo)
        {
            throw new ArgumentException("O armazém está inativo.", nameof(armazem));
        }

        //Precisamos de RequerValidade no Artigo
        // if (artigo.RequerValidade && validade == null)
        // {
        //     throw new ArgumentException("A validade é obrigatória para este artigo.", nameof(validade));
        // }

        // Um lote que expira hoje ainda não está expirado.
        if (validade < hoje)
        {
            throw new ArgumentException("Não é possível criar um lote expirado.", nameof(validade));
        }

        return new Lote
        {
            ArtigoId = artigo.Id,
            ArmazemId = armazem.Id,
            Referencia = referencia.Trim(),
            Validade = validade
        };
    }
}
