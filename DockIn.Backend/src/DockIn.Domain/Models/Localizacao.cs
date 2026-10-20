using DockIn.Domain.Exceptions;

namespace DockIn.Domain.Models;

public class Localizacao
{
    public long Id { get; private set; }

    public long ArmazemId { get; private set; }

    public string Codigo { get; private set; } = string.Empty;

    public string Tipo { get; private set; } = string.Empty;

    public bool Ativo { get; private set; }

    private Localizacao()
    {
    }

    public static Localizacao Criar(long armazemId, string codigo, string tipo)
    {
        if (armazemId <= 0)
        {
            throw new LocalizacaoInvalidaException("O armazém associado é obrigatório.");
        }

        var localizacao = new Localizacao { ArmazemId = armazemId };
        localizacao.AlterarDados(codigo, tipo);
        localizacao.Ativar();

        return localizacao;
    }

    public void AlterarDados(string codigo, string tipo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
        {
            throw new LocalizacaoInvalidaException("O código da localização é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(tipo))
        {
            throw new LocalizacaoInvalidaException("O tipo da localização é obrigatório.");
        }

        Codigo = codigo.Trim();
        Tipo = tipo.Trim();
    }

    public void Ativar()
    {
        Ativo = true;
    }

    public void Inativar()
    {
        Ativo = false;
    }
}
