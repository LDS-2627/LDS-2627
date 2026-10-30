using DockIn.Domain.Enums;
using DockIn.Domain.Exceptions;

namespace DockIn.Domain.Models;

public sealed class Licitacao
{
    public bool PodeReceberProposta(DateTimeOffset agora)
    {
        return Estado == EstadoLicitacao.Aberto
               && agora < PrazoSubmissao;
    }

    public Proposta ReceberProposta(
        long licitadorId,
        decimal valorTotal,
        int prazoEntregaDias,
        DateTimeOffset agora)
    {
        if (Estado != EstadoLicitacao.Aberto)
        {
            throw new LicitacaoEncerradaException();
        }

        if (!PodeReceberProposta(agora))
        {
            throw new PrazoSubmissaoTerminadoException();
        }

        return Proposta.Criar(
            Id,
            licitadorId,
            valorTotal,
            prazoEntregaDias,
            agora);
    }

    public long Id { get; private set; }

    public long ArtigoId { get; private set; }

    public decimal QuantidadePretendida { get; private set; }

    public long CriadaPorId { get; private set; }

    public DateTimeOffset DataCriacao { get; private set; }

    public DateTimeOffset PrazoSubmissao { get; private set; }

    public EstadoLicitacao Estado { get; private set; }

    public long? EncerradaPor { get; private set; }

    public DateTimeOffset? DataEncerramento { get; private set; }

    public string? JustificacaoEncerramento { get; private set; }

    public long? PropostaId { get; private set; }

    public Proposta? Proposta { get; private set; }


    private Licitacao()
    {
    }

    public static Licitacao Criar(
        long artigoId,
        UnidadeMedida unidadeArtigo,
        decimal quantidadePretendida,
        long criadaPorId,
        DateTimeOffset dataCriacao,
        DateTimeOffset prazoSubmissao)
    {
        if (artigoId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(artigoId),
                "O identificador do artigo deve ser positivo.");
        }

        if (criadaPorId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(criadaPorId),
                "O identificador do autor deve ser positivo.");
        }

        if (quantidadePretendida <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantidadePretendida),
                "A quantidade pretendida deve ser superior a zero.");
        }

        PoliticaQuantidade.ValidarQuantidade(
            unidadeArtigo,
            quantidadePretendida);

        if (prazoSubmissao <= dataCriacao)
        {
            throw new ArgumentException(
                "O prazo de submissão deve ser posterior à data de criação.",
                nameof(prazoSubmissao));
        }

        return new Licitacao
        {
            ArtigoId = artigoId,
            QuantidadePretendida = quantidadePretendida,
            CriadaPorId = criadaPorId,
            DataCriacao = dataCriacao.ToUniversalTime(),
            PrazoSubmissao = prazoSubmissao.ToUniversalTime(),
            Estado = EstadoLicitacao.Aberto
        };
    }

    public void Encerrar(Proposta? proposta, string justificacao, long gestorId, DateTimeOffset agora)
    {
        if (Estado != EstadoLicitacao.Aberto)
        {
            throw new DomainException("Apenas licitações abertas podem ser encerradas");
        }

        if (string.IsNullOrWhiteSpace(justificacao))
        {
            throw new DomainException("Justificação inválida");
        }

        if (proposta != null && proposta.LicitacaoId != Id)
        {
            throw new DomainException("A proposta não pertence a esta licitação");
        }

        if (agora < DataCriacao)
        {
            throw new DomainException("A data de encerramento não pode ser anterior à data de criação");
        }

        Estado = EstadoLicitacao.Encerrado;
        EncerradaPor = gestorId;
        JustificacaoEncerramento = justificacao;
        Proposta = proposta;
        DataEncerramento = agora.ToUniversalTime();
        PropostaId = proposta?.Id;
    }
}