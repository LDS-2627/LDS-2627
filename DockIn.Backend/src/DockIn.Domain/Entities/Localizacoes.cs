namespace DockIn.Domain;

public sealed class RegraException(int status, string codigo, string mensagem) : Exception(mensagem)
{
    public int Status { get; } = status;
    public string Codigo { get; } = codigo;
}

public static class Guard
{
    public static long Id(long id)
    {
        if (id <= 0) throw new RegraException(400, "ID_INVALIDO", "O identificador deve ser positivo.");
        return id;
    }
    public static string Texto(string? texto, string campo)
    {
        if (string.IsNullOrWhiteSpace(texto))
            throw new RegraException(400, "DADOS_INVALIDOS", $"O campo {campo} é obrigatório.");
        return texto.Trim();
    }
}

public sealed class Armazem
{
    public long Id { get; private set; }
    public string Nome { get; private set; } = "";
    public string? Descricao { get; private set; }
    public bool Ativo { get; private set; }
    private Armazem() { }
    public void ExigirAtivo()
    {
        if (!Ativo) throw new RegraException(409, "ARMAZEM_INATIVO", "O armazém inativo não admite alterações de organização.");
    }
}

public sealed class Localizacao
{
    public long Id { get; private set; }
    public long ArmazemId { get; private set; }
    public string Codigo { get; private set; } = "";
    public string Tipo { get; private set; } = "";
    public bool Ativa { get; private set; }
    private Localizacao() { }
    public static Localizacao Criar(long armazemId, string codigo, string tipo) => new()
    {
        ArmazemId = Guard.Id(armazemId), Codigo = Guard.Texto(codigo, "codigo"),
        Tipo = Guard.Texto(tipo, "tipo"), Ativa = true
    };
    public void AlterarDados(string codigo, string tipo)
    {
        var novoCodigo = Guard.Texto(codigo, "codigo");
        var novoTipo = Guard.Texto(tipo, "tipo");
        Codigo = novoCodigo; Tipo = novoTipo;
    }
    public void Ativar() => Ativa = true;
    public void Inativar() => Ativa = false;
}

public sealed class LigacaoLocalizacao
{
    public long ArmazemId { get; private set; }
    public long LocalizacaoAId { get; private set; }
    public long LocalizacaoBId { get; private set; }
    private LigacaoLocalizacao() { }
    public static (long A, long B) Canonizar(long a, long b)
    {
        Guard.Id(a); Guard.Id(b);
        if (a == b) throw new RegraException(400, "EXTREMOS_IGUAIS", "Uma localização não pode ligar-se a si própria.");
        return (Math.Min(a, b), Math.Max(a, b));
    }
    public static LigacaoLocalizacao Criar(Localizacao a, Localizacao b)
    {
        if (a.ArmazemId != b.ArmazemId)
            throw new RegraException(409, "ARMAZENS_DIFERENTES", "Os extremos devem pertencer ao mesmo armazém.");
        var ids = Canonizar(a.Id, b.Id);
        return new() { ArmazemId = a.ArmazemId, LocalizacaoAId = ids.A, LocalizacaoBId = ids.B };
    }
}
