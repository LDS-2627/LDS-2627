using DockIn.Application.Dtos.Armazem;
using DockIn.Application.Mappers;
using DockIn.Domain.Models;
using Xunit;

namespace DockIn.Application.UnitTests.Mapper;

public sealed class ArmazemMapperTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("  Material de manutenção  ", "Material de manutenção")]
    public void ParaModelo_ComDadosValidos_DeveCriarArmazemAtivo(
        string? descricao,
        string? descricaoEsperada)
    {
        var dto = new CriarArmazemDto(
            "  Armazém Norte  ",
            descricao);

        var armazem = ArmazemMapper.ParaModelo(dto);

        Assert.Equal("Armazém Norte", armazem.Nome);
        Assert.Equal(descricaoEsperada, armazem.Descricao);
        Assert.True(armazem.Ativo);
    }

    [Theory]
    [InlineData(null, null, "nome")]
    [InlineData("   ", null, "nome")]
    [InlineData("Armazém Norte", "   ", "descricao")]
    public void ParaModelo_ComDadosInvalidos_DeveAplicarRegrasDoDomain(
        string? nome,
        string? descricao,
        string campoEsperado)
    {
        var dto = new CriarArmazemDto(nome, descricao);

        var erro = Assert.Throws<ArgumentException>(
            () => ArmazemMapper.ParaModelo(dto));

        Assert.Equal(campoEsperado, erro.ParamName);
    }

    [Fact]
    public void ParaModelo_DeveCriarEntidadesIndependentes()
    {
        var dto = new CriarArmazemDto("Armazém Norte", null);

        var primeiro = ArmazemMapper.ParaModelo(dto);
        var segundo = ArmazemMapper.ParaModelo(dto);

        primeiro.AlterarDados("Armazém Sul", "Dados alterados");
        primeiro.Inativar();

        Assert.NotSame(primeiro, segundo);
        Assert.Equal("Armazém Norte", segundo.Nome);
        Assert.Null(segundo.Descricao);
        Assert.True(segundo.Ativo);
        Assert.Equal("Armazém Norte", dto.Nome);
        Assert.Null(dto.Descricao);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(null, false)]
    [InlineData("Material de manutenção", true)]
    [InlineData("Material de manutenção", false)]
    public void ParaDto_DevePreservarDadosEEstado(
        string? descricao,
        bool ativo)
    {
        var armazem = Armazem.Criar("Armazém Norte", descricao);

        if (!ativo)
        {
            armazem.Inativar();
        }

        var dto = armazem.ParaDto();

        Assert.Equal("Armazém Norte", dto.Nome);
        Assert.Equal(descricao, dto.Descricao);
        Assert.Equal(ativo, dto.Ativo);

        Assert.Equal("Armazém Norte", armazem.Nome);
        Assert.Equal(descricao, armazem.Descricao);
        Assert.Equal(ativo, armazem.Ativo);
    }

    [Fact]
    public void ParaDto_ComIdMaximo_DevePreservarTodosOsDigitos()
    {
        var armazem = Armazem.Criar("Armazém Norte", null);

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(armazem, long.MaxValue);

        var dto = armazem.ParaDto();

        Assert.Equal("9223372036854775807", dto.Id);
    }

    [Fact]
    public void ParaDto_DeveProduzirRespostaIndependenteDaEntidade()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        var dto = armazem.ParaDto();

        armazem.AlterarDados(
            "Armazém Sul",
            "Descrição atualizada");
        armazem.Inativar();

        Assert.Equal("Armazém Norte", dto.Nome);
        Assert.Equal("Descrição inicial", dto.Descricao);
        Assert.True(dto.Ativo);
    }
}