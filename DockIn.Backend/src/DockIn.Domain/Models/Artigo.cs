
using DockIn.Domain.Enums;

namespace DockIn.Domain.Models;

public class Artigo
{
    public long Id { get; private set; }

    public string Nome { get; private set; } = string.Empty;

    public string? Descricao { get; private set; }

    public UnidadeMedida Unidade { get; private set; }

    public bool RequerValidade { get; private set; }

    public decimal NivelMinimoStock { get; private set; }

    public bool Ativo { get; private set; }

    private Artigo()
    {
    }

    public static Artigo Criar(
        string nome,
        string? descricao,
        UnidadeMedida unidade,
        bool requerValidade,
        decimal nivelMinimoStock)
    {
        var artigo = new Artigo
        {
            Ativo = true,
            Unidade = unidade,
            RequerValidade = requerValidade
        };

        artigo.AlterarDados(nome, descricao);
        artigo.DefinirMinimo(nivelMinimoStock);

        return artigo;
    }

    public void AlterarDados(string nome, string? descricao)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ArgumentException(
                "O nome do artigo é obrigatório.",
                nameof(nome));
        }

        Nome = nome.Trim();

        Descricao = string.IsNullOrWhiteSpace(descricao)
            ? null
            : descricao.Trim();
    }

    public void DefinirMinimo(decimal quantidade)
    {
        PoliticaQuantidade.ValidarQuantidade(Unidade, quantidade);

        NivelMinimoStock = quantidade;
    }

    public void AlterarUnidade(UnidadeMedida unidade)
    {
        PoliticaQuantidade.ValidarQuantidade(
            unidade,
            NivelMinimoStock);

        Unidade = unidade;
    }

    public void AlterarExigenciaValidade(bool requerValidade)
    {
        RequerValidade = requerValidade;
    }

    public void Ativar()
    {
        Ativo = true;
    }

    public void Desativar()
    {
        Ativo = false;
    }
}
