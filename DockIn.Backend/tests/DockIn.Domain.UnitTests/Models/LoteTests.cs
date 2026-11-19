using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Domain.UnitTests.Apoio;
using FluentAssertions;

namespace DockIn.Domain.UnitTests.Models;

public class LoteTests
{
    private static readonly DateOnly Hoje = new(2026, 10, 16);

    private readonly Artigo _artigo = Artigo.Criar("Artigo",
            null,
            UnidadeMedida.Unidade,
            false,
            0m)
        .ComId(5);

    private readonly Armazem _armazem = Armazem.Criar("Central",
            null)
        .ComId(1);

    [Trait("TestCase", "TC-UT-STK-46007")]
    [Fact]
    public void Criar_ComDadosValidos_GuardaArtigoArmazemEReferencia()
    {
        var lote = Lote.Criar(_artigo,
            _armazem,
            "L-001",
            null,
            Hoje);

        lote.ArtigoId.Should().Be(5);
        lote.ArmazemId.Should().Be(1);
        lote.Referencia.Should().Be("L-001");
        lote.Validade.Should().BeNull();
    }

    [Trait("TestCase", "TC-UT-STK-46006")]
    [Fact]
    public void Criar_ReferenciaComEspacos_GuardaSemEspacos()
    {
        var lote = Lote.Criar(_artigo,
            _armazem,
            "  L-001  ",
            null,
            Hoje);

        lote.Referencia.Should().Be("L-001");
    }

    [Trait("TestCase", "TC-UT-STK-46005")]
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Criar_ReferenciaVazia_Recusa(string? referencia)
    {
        FluentActions.Invoking(() => Lote.Criar(_artigo,
            _armazem,
            referencia!,
            null,
            Hoje)).Should().ThrowExactly<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-STK-46004")]
    [Fact]
    public void Criar_ArtigoInativo_Recusa()
    {
        _artigo.Desativar();

        FluentActions.Invoking(() => Lote.Criar(_artigo,
            _armazem,
            "L-001",
            null,
            Hoje)).Should().ThrowExactly<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-STK-46003")]
    [Fact]
    public void Criar_ArmazemInativo_Recusa()
    {
        _armazem.Inativar();

        FluentActions.Invoking(() => Lote.Criar(_artigo,
            _armazem,
            "L-001",
            null,
            Hoje)).Should().ThrowExactly<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-STK-46002")]
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Criar_ComValidadeHojeOuAmanha_Aceita(int diasRelativosAHoje)
    {
        var validade = Hoje.AddDays(diasRelativosAHoje);

        var lote = Lote.Criar(_artigo,
            _armazem,
            "L-001",
            validade,
            Hoje);

        lote.Validade.Should().Be(validade);
    }

    [Trait("TestCase", "TC-UT-STK-46001")]
    [Theory]
    [InlineData(-1)]
    public void Criar_ComValidadeOntem_Recusa(int diasRelativosAHoje)
    {
        var validade = Hoje.AddDays(diasRelativosAHoje);

        FluentActions.Invoking(() => Lote.Criar(_artigo,
            _armazem,
            "L-001",
            validade,
            Hoje)).Should().ThrowExactly<ArgumentException>();
    }
}
