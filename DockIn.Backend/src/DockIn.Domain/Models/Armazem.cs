namespace DockIn.Domain.Models;

public sealed class Armazem
{
    public long Id { get; private set; }

    public long ArmazemId { get; private set; }

    public string Nome { get; private set; } = string.Empty;

    public string? Descricao { get; private set; }

    public bool Ativo { get; private set; }

    public Armazem(string nome, string? descricao = null)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new DomainException("O nome do armazém é obrigatório.");
        }

        Nome = nome.Trim();
        Descricao = descricao?.Trim();
        Ativo = true;
    }

    internal Armazem(long armazemId, string nome, string? descricao = null, bool ativo = true)
    : this(nome, descricao)
    {
        ArmazemId = armazemId;
        Ativo = ativo;
    }

    public static Armazem Criar(string? nome, string? descricao)
    {
        var armazem = new Armazem();

        armazem.AlterarDados(nome, descricao);
        armazem.Ativar();

        return armazem;
    }

    public void AlterarDados(string? nome, string? descricao)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ArgumentException(
                "O nome do armazém é obrigatório.",
                nameof(nome));
        }

        if (descricao is not null &&
            string.IsNullOrWhiteSpace(descricao))
        {
            throw new ArgumentException(
                "A descrição, quando fornecida, não pode estar vazia.",
                nameof(descricao));
        }

        Nome = nome.Trim();
        Descricao = descricao?.Trim();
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