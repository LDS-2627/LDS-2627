using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Domain.UnitTests.Apoio;
using FluentAssertions;

namespace DockIn.Domain.UnitTests.Models;

[Trait("Issue", "I036")]
[Trait("Area", "LIC")]
public sealed class PropostaTests
{
    private static readonly DateTimeOffset Prazo = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);

    private static Licitacao CriarLicitacao() => Licitacao.Criar(
        5, UnidadeMedida.Quilograma, 10m, 7, Prazo.AddDays(-1), Prazo).ComId(42);

    public static TheoryData<decimal> ValoresValidos => new() { 0.01m, 1m, 4850.00m, 999999999999999.99m };
    public static TheoryData<decimal> ValoresInvalidos => new() { -1m, 0m, 0.001m, 1.999m, 1000000000000000m, decimal.MaxValue };

    [Theory, MemberData(nameof(ValoresValidos))]
    [Trait("TestCase", "TC-UT-LIC-3601")]
    public void ReceberProposta_ComValorValido_ConservaDadosSemArredondar(decimal valor)
    {
        // Arrange
        var licitacao = CriarLicitacao();
        var agora = Prazo.AddTicks(-1);
        // Act
        var proposta = licitacao.ReceberProposta(9, valor, 15, agora);
        // Assert
        proposta.LicitacaoId.Should().Be(42);
        proposta.LicitadorId.Should().Be(9);
        proposta.ValorTotal.Should().Be(valor);
        proposta.PrazoEntregaDias.Should().Be(15);
        proposta.DataSubmissao.Should().Be(agora);
        licitacao.Estado.Should().Be(EstadoLicitacao.Aberto);
        licitacao.QuantidadePretendida.Should().Be(10m);
    }

    [Theory, MemberData(nameof(ValoresInvalidos))]
    [Trait("TestCase", "TC-UT-LIC-3602")]
    public void ReceberProposta_ComValorInvalido_Recusa(decimal valor)
    {
        // Arrange
        var licitacao = CriarLicitacao();
        // Act
        Action act = () => licitacao.ReceberProposta(9, valor, 15, Prazo.AddTicks(-1));
        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Theory, InlineData(0), InlineData(-1), InlineData(int.MinValue)]
    [Trait("TestCase", "TC-UT-LIC-3603")]
    public void ReceberProposta_ComEntregaInvalida_Recusa(int dias)
    {
        // Arrange
        var licitacao = CriarLicitacao();
        // Act
        Action act = () => licitacao.ReceberProposta(9, 1m, dias, Prazo.AddTicks(-1));
        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Theory, InlineData(1), InlineData(int.MaxValue)]
    [Trait("TestCase", "TC-UT-LIC-3604")]
    public void ReceberProposta_ComEntregaNosLimites_Aceita(int dias)
    {
        // Arrange
        var licitacao = CriarLicitacao();
        // Act
        var proposta = licitacao.ReceberProposta(9, 1m, dias, Prazo.AddTicks(-1));
        // Assert
        proposta.PrazoEntregaDias.Should().Be(dias);
    }

    [Theory, InlineData(0L), InlineData(1L), InlineData(10000000L)]
    [Trait("TestCase", "TC-UT-LIC-3605")]
    public void ReceberProposta_NoPrazoOuDepois_Recusa(long ticks)
    {
        // Arrange
        var licitacao = CriarLicitacao();
        // Act
        Action act = () => licitacao.ReceberProposta(9, 1m, 1, Prazo.AddTicks(ticks));
        // Assert
        act.Should().Throw<InvalidOperationException>();
        licitacao.Estado.Should().Be(EstadoLicitacao.Aberto);
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3606")]
    public void ReceberProposta_ComEstadoEncerrado_Recusa()
    {
        // Arrange: materializa estado persistido; nao exercita o encerramento da I037.
        var licitacao = CriarLicitacao().Com(nameof(Licitacao.Estado), EstadoLicitacao.Encerrado);
        // Act
        Action act = () => licitacao.ReceberProposta(9, 1m, 1, Prazo.AddTicks(-1));
        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3607")]
    public void ReceberProposta_ComMesmoLicitador_AceitaVariasPropostas()
    {
        // Arrange
        var licitacao = CriarLicitacao();
        // Act
        var primeira = licitacao.ReceberProposta(9, 10m, 1, Prazo.AddMinutes(-2));
        var segunda = licitacao.ReceberProposta(9, 9m, 2, Prazo.AddMinutes(-1));
        // Assert
        segunda.Should().NotBeSameAs(primeira);
        segunda.LicitadorId.Should().Be(primeira.LicitadorId);
        segunda.LicitacaoId.Should().Be(primeira.LicitacaoId);
        primeira.ValorTotal.Should().Be(10m);
        segunda.ValorTotal.Should().Be(9m);
    }

    [Theory, InlineData(0L), InlineData(-1L)]
    [Trait("TestCase", "TC-UT-LIC-3608")]
    public void ReceberProposta_ComLicitadorInvalido_Recusa(long id)
    {
        // Arrange
        var licitacao = CriarLicitacao();
        // Act
        Action act = () => licitacao.ReceberProposta(id, 1m, 1, Prazo.AddTicks(-1));
        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3609")]
    public void ReceberProposta_UmSegundoAntesDoPrazo_Aceita()
    {
        // Arrange
        var licitacao = CriarLicitacao();
        var agora = Prazo.AddSeconds(-1);
        // Act
        var proposta = licitacao.ReceberProposta(9, 1m, 1, agora);
        // Assert
        proposta.LicitacaoId.Should().Be(42);
        proposta.LicitadorId.Should().Be(9);
        proposta.DataSubmissao.Should().Be(agora);
    }
}
