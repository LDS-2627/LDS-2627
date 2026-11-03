using System.Globalization;
using DockIn.Domain.Enums;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using Xunit;
using FluentAssertions;

namespace DockIn.Domain.UnitTests.Models;

public class LicitacaoTests
{
    private static readonly DateTimeOffset DataCriacao =
        new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    [Trait("TestCase", "TC-UT-LIC-46008")]
    [Fact]
    public void Criar_ComDadosValidos_ConservaDadosEEstadoAberto()
    {
        var prazoSubmissao = DataCriacao.AddDays(1);

        var licitacao = Licitacao.Criar(
            5,
            UnidadeMedida.Quilograma,
            12.500m,
            7,
            DataCriacao,
            prazoSubmissao);

        licitacao.ArtigoId.Should().Be(5L);
        licitacao.QuantidadePretendida.Should().Be(12.500m);
        licitacao.CriadaPorId.Should().Be(7L);
        licitacao.DataCriacao.Should().Be(DataCriacao);
        licitacao.PrazoSubmissao.Should().Be(prazoSubmissao);
        licitacao.Estado.Should().Be(EstadoLicitacao.Aberto);
    }

    [Trait("TestCase", "TC-UT-LIC-46007")]
    [Theory]
    [InlineData(0, 7)]
    [InlineData(-1, 7)]
    [InlineData(5, 0)]
    [InlineData(5, -1)]
    public void Criar_ComIdentificadorInvalido_Rejeita(
        long artigoId,
        long criadaPorId)
    {
        FluentActions.Invoking(() =>
            Licitacao.Criar(
                artigoId,
                UnidadeMedida.Unidade,
                1m,
                criadaPorId,
                DataCriacao,
                DataCriacao.AddDays(1))).Should().ThrowExactly<ArgumentOutOfRangeException>();
    }

    [Trait("TestCase", "TC-UT-LIC-46006")]
    [Theory]
    [InlineData(UnidadeMedida.Unidade, "0")]
    [InlineData(UnidadeMedida.Quilograma, "-0.001")]
    [InlineData(UnidadeMedida.Unidade, "1.5")]
    [InlineData(UnidadeMedida.Caixa, "2.25")]
    [InlineData(UnidadeMedida.Quilograma, "0.0001")]
    [InlineData(UnidadeMedida.Litro, "1.1234")]
    [InlineData(UnidadeMedida.Quilograma, "1000000000000000")]
    public void Criar_ComQuantidadeInvalida_Rejeita(
        UnidadeMedida unidade,
        string valor)
    {
        decimal quantidade = decimal.Parse(
            valor,
            CultureInfo.InvariantCulture);

        FluentActions.Invoking(() =>
            Licitacao.Criar(
                5,
                unidade,
                quantidade,
                7,
                DataCriacao,
                DataCriacao.AddDays(1))).Should().Throw<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-LIC-46005")]
    [Theory]
    [InlineData(UnidadeMedida.Unidade, "1")]
    [InlineData(UnidadeMedida.Caixa, "1")]
    [InlineData(UnidadeMedida.Quilograma, "0.001")]
    [InlineData(UnidadeMedida.Litro, "0.001")]
    [InlineData(UnidadeMedida.Unidade, "999999999999999")]
    [InlineData(UnidadeMedida.Quilograma, "999999999999999.999")]
    public void Criar_ComQuantidadeValida_ConservaValor(
        UnidadeMedida unidade,
        string valor)
    {
        decimal quantidade = decimal.Parse(
            valor,
            CultureInfo.InvariantCulture);

        var licitacao = Licitacao.Criar(
            5,
            unidade,
            quantidade,
            7,
            DataCriacao,
            DataCriacao.AddDays(1));

        licitacao.QuantidadePretendida.Should().Be(quantidade);
    }

    [Trait("TestCase", "TC-UT-LIC-46004")]
    [Fact]
    public void Criar_ComUnidadeInvalida_Rejeita()
    {
        FluentActions.Invoking(() =>
            Licitacao.Criar(
                5,
                (UnidadeMedida)int.MaxValue,
                1m,
                7,
                DataCriacao,
                DataCriacao.AddDays(1))).Should().ThrowExactly<ArgumentOutOfRangeException>();
    }

    [Trait("TestCase", "TC-UT-LIC-46003")]
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void Criar_ComPrazoNaoPosteriorACriacao_Rejeita(
        int diferencaSegundos)
    {
        var prazoSubmissao =
            DataCriacao.AddSeconds(diferencaSegundos);

        FluentActions.Invoking(() =>
            Licitacao.Criar(
                5,
                UnidadeMedida.Unidade,
                1m,
                7,
                DataCriacao,
                prazoSubmissao)).Should().ThrowExactly<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-LIC-46002")]
    [Fact]
    public void Criar_ComPrazoUmSegundoDepois_Aceita()
    {
        var prazoSubmissao = DataCriacao.AddSeconds(1);

        var licitacao = Licitacao.Criar(
            5,
            UnidadeMedida.Unidade,
            1m,
            7,
            DataCriacao,
            prazoSubmissao);

        licitacao.PrazoSubmissao.Should().Be(prazoSubmissao);
    }

    [Trait("TestCase", "TC-UT-LIC-46001")]
    [Fact]
    public void Criar_ComInstantesNoutroOffset_ConservaEmUtc()
    {
        var dataComOffset = DataCriacao.ToOffset(
            TimeSpan.FromHours(1));

        var prazoComOffset = DataCriacao.AddHours(1).ToOffset(
            TimeSpan.FromHours(2));

        var licitacao = Licitacao.Criar(
            5,
            UnidadeMedida.Unidade,
            1m,
            7,
            dataComOffset,
            prazoComOffset);

        licitacao.DataCriacao.Should().Be(DataCriacao);
        licitacao.PrazoSubmissao.Should().Be(DataCriacao.AddHours(1));
        licitacao.DataCriacao.Offset.Should().Be(TimeSpan.Zero);
        licitacao.PrazoSubmissao.Offset.Should().Be(TimeSpan.Zero);
    }

    private static Licitacao CriarValida(long id = 1L)
    {
        var licitacao = Licitacao.Criar(
            5,
            UnidadeMedida.Quilograma,
            12.500m,
            7,
            DataCriacao,
            DataCriacao.AddDays(1));
        typeof(Licitacao).GetProperty(nameof(Licitacao.Id))!.SetValue(licitacao, id);
        return licitacao;
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3701")]
    public void Encerrar_LicitacaoAbertaComProposta_TransitaParaEncerrado()
    {
        // Arrange
        var licitacao = CriarValida();
        var proposta = licitacao.ReceberProposta(10, 150.50m, 5, DataCriacao.AddMinutes(10));
        var agora = DataCriacao.AddMinutes(20);

        // Act
        licitacao.Encerrar(proposta, "Melhor proposta apresentada", 1, agora);

        // Assert
        licitacao.Estado.Should().Be(EstadoLicitacao.Encerrado);
        licitacao.EncerradaPorId.Should().Be(1);
        licitacao.JustificacaoEncerramento.Should().Be("Melhor proposta apresentada");
        licitacao.PropostaSelecionadaId.Should().Be(proposta.Id);
        licitacao.DataEncerramento.Should().Be(agora.ToUniversalTime());
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3702")]
    public void Encerrar_LicitacaoAbertaSemProposta_TransitaParaEncerrado()
    {
        // Arrange
        var licitacao = CriarValida();
        var agora = DataCriacao.AddMinutes(20);

        // Act
        licitacao.Encerrar(null, "Concurso deserto", 1, agora);

        // Assert
        licitacao.Estado.Should().Be(EstadoLicitacao.Encerrado);
        licitacao.EncerradaPorId.Should().Be(1);
        licitacao.JustificacaoEncerramento.Should().Be("Concurso deserto");
        licitacao.PropostaSelecionadaId.Should().BeNull();
        licitacao.DataEncerramento.Should().Be(agora.ToUniversalTime());
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3703")]
    public void Encerrar_LicitacaoJaEncerrada_LancaDomainException()
    {
        // Arrange
        var licitacao = CriarValida();
        licitacao.Encerrar(null, "Primeiro encerramento", 1, DataCriacao.AddMinutes(10));

        // Act & Assert
        var ex = FluentActions.Invoking(() =>
            licitacao.Encerrar(null, "Segundo encerramento", 1, DataCriacao.AddMinutes(15))).Should().ThrowExactly<DomainException>().Which;

        ex.Message.Should().Be("Apenas licitações abertas podem ser encerradas");
    }

    [Theory]
    [Trait("TestCase", "TC-UT-LIC-3704")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Encerrar_JustificacaoInvalida_LancaDomainException(string? justificacao)
    {
        // Arrange
        var licitacao = CriarValida();

        // Act & Assert
        var ex = FluentActions.Invoking(() =>
            licitacao.Encerrar(null, justificacao!, 1, DataCriacao.AddMinutes(10))).Should().ThrowExactly<DomainException>().Which;

        ex.Message.Should().Be("Justificação inválida");
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3705")]
    public void Encerrar_PropostaDeOutraLicitacao_LancaDomainException()
    {
        // Arrange
        var licitacao1 = CriarValida();
        typeof(Licitacao).GetProperty(nameof(Licitacao.Id))!.SetValue(licitacao1, 100L);

        var licitacao2 = CriarValida();
        typeof(Licitacao).GetProperty(nameof(Licitacao.Id))!.SetValue(licitacao2, 200L);

        var propostaOutra = licitacao2.ReceberProposta(10, 100m, 3, DataCriacao.AddMinutes(5));

        // Act & Assert
        var ex = FluentActions.Invoking(() =>
            licitacao1.Encerrar(propostaOutra, "Justificacao valida", 1, DataCriacao.AddMinutes(10))).Should().ThrowExactly<DomainException>().Which;

        ex.Message.Should().Be("A proposta não pertence a esta licitação");
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3706")]
    public void Encerrar_DataEncerramentoAnteriorACriacao_LancaDomainException()
    {
        // Arrange
        var licitacao = CriarValida();
        var dataAnterior = DataCriacao.AddMinutes(-5);

        // Act & Assert
        var ex = FluentActions.Invoking(() =>
            licitacao.Encerrar(null, "Justificacao", 1, dataAnterior)).Should().ThrowExactly<DomainException>().Which;

        ex.Message.Should().Be("A data de encerramento não pode ser anterior à data de criação");
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3707")]
    public void Encerrar_DataEncerramentoIgualACriacao_TransitaParaEncerrado()
    {
        // Arrange
        var licitacao = CriarValida();

        // Act
        licitacao.Encerrar(null, "Encerrada no instante da criação", 1, DataCriacao);

        // Assert
        licitacao.Estado.Should().Be(EstadoLicitacao.Encerrado);
        licitacao.DataEncerramento.Should().Be(DataCriacao);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3708")]
    public void ReceberProposta_LicitacaoEncerrada_LancaLicitacaoEncerradaException()
    {
        // Arrange
        var licitacao = CriarValida();
        licitacao.Encerrar(null, "Encerrada antes do prazo", 1, DataCriacao.AddMinutes(10));

        // Act
        var receber = () => licitacao.ReceberProposta(10, 100m, 3, DataCriacao.AddMinutes(20));

        // Assert
        FluentActions.Invoking(receber).Should().ThrowExactly<LicitacaoEncerradaException>();
    }
}