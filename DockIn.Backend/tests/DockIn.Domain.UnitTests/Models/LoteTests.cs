using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using Domain.Tests;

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

    [Fact]
    public void Criar_ComDadosValidos_GuardaArtigoArmazemEReferencia()
    {
        var lote = Lote.Criar(_artigo,
            _armazem,
            "L-001",
            null,
            Hoje);

        Assert.Equal(5, lote.ArtigoId);
        Assert.Equal(1, lote.ArmazemId);
        Assert.Equal("L-001", lote.Referencia);
        Assert.Null(lote.Validade);
    }

    [Fact]
    public void Criar_ReferenciaComEspacos_GuardaSemEspacos()
    {
        var lote = Lote.Criar(_artigo,
            _armazem,
            "  L-001  ",
            null,
            Hoje);

        Assert.Equal("L-001", lote.Referencia);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Criar_ReferenciaVazia_Recusa(string? referencia)
    {
        Assert.Throws<ArgumentException>(() => Lote.Criar(_artigo,
            _armazem,
            referencia!,
            null,
            Hoje));
    }

    [Fact]
    public void Criar_ArtigoInativo_Recusa()
    {
        _artigo.Desativar();

        Assert.Throws<ArgumentException>(() => Lote.Criar(_artigo,
            _armazem,
            "L-001",
            null,
            Hoje));
    }

    [Fact]
    public void Criar_ArmazemInativo_Recusa()
    {
        _armazem.Inativar();

        Assert.Throws<ArgumentException>(() => Lote.Criar(_artigo,
            _armazem,
            "L-001",
            null,
            Hoje));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    public void Criar_ValidadeNaFronteiraDeHoje(int diasRelativosAHoje, bool aceita)
    {
        var validade = Hoje.AddDays(diasRelativosAHoje);

        if (aceita)
        {
            var lote = Lote.Criar(_artigo,
                _armazem,
                "L-001",
                validade,
                Hoje);

            Assert.Equal(validade, lote.Validade);
        }
        else
        {
            Assert.Throws<ArgumentException>(() => Lote.Criar(_artigo,
                _armazem,
                "L-001",
                validade,
                Hoje));
        }
    }
}