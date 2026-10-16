using DockIn.Domain.Exceptions;
namespace DockIn.Domain.Entities;

public class Localizacao
{
    public long LocalizacaoId { get; private set; }
    public long ArmazemId { get; private set; }
    public string Codigo { get; private set; }
    public string Tipo { get; private set; }
    public bool Ativo { get; private set; }

    protected Localizacao() { Codigo = null!; Tipo = null!; }

    public Localizacao(long armazemId, string codigo, string tipo)
    {
        if (armazemId <= 0) throw new LocalizacaoInvalidaException("O armazém associado é obrigatório.");
        ValidarDados(codigo, tipo);
        ArmazemId = armazemId;
        Codigo = codigo.Trim();
        Tipo = tipo.Trim();
        Ativo = true;
    }

    internal Localizacao(long localizacaoId, long armazemId, string codigo, string tipo, bool ativo)
        : this(armazemId, codigo, tipo)
    {
        if (localizacaoId <= 0) throw new LocalizacaoInvalidaException("Identificador inválido.");
        LocalizacaoId = localizacaoId;
        Ativo = ativo;
    }

    public void AlterarDados(string codigo, string tipo)
    {
        ValidarDados(codigo, tipo);
        Codigo = codigo.Trim();
        Tipo = tipo.Trim();
    }

    public void Ativar() => Ativo = true;
    public void Desativar() => Ativo = false;

    private static void ValidarDados(string codigo, string tipo)
    {
        if (string.IsNullOrWhiteSpace(codigo)) throw new LocalizacaoInvalidaException("O código da localização é obrigatório.");
        if (string.IsNullOrWhiteSpace(tipo)) throw new LocalizacaoInvalidaException("O tipo da localização é obrigatório.");
    }
}
