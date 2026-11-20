using DockIn.Application.DTOs.Armazem;
using DockIn.Application.Mappers;
using DockIn.Domain.Models;
using FluentAssertions;
using Xunit;

namespace DockIn.Application.UnitTests.Mappers;

public sealed class ArmazemMapperTests
{
    [Trait("TestCase", "TC-UT-ARM-46018")]
    [Theory]
    [InlineData(null, null)]
    [InlineData("  Material de manutenção  ", "Material de manutenção")]
    public void ParaModelo_ComDadosValidos_DeveCriarArmazemAtivo(
        string? descricao,
        string? descricaoEsperada)
    {
        var dto = new CriarArmazemDTO(
            "  Armazém Norte  ",
            descricao);

        var armazem = ArmazemMapper.ParaModelo(dto);

        armazem.Nome.Should().Be("Armazém Norte");
        armazem.Descricao.Should().Be(descricaoEsperada);
        armazem.Ativo.Should().BeTrue();
    }

    [Trait("TestCase", "TC-UT-ARM-46017")]
    [Theory]
    [InlineData(null, null, "nome")]
    [InlineData("   ", null, "nome")]
    [InlineData("Armazém Norte", "   ", "descricao")]
    public void ParaModelo_ComDadosInvalidos_DeveAplicarRegrasDoDomain(
        string? nome,
        string? descricao,
        string campoEsperado)
    {
        var dto = new CriarArmazemDTO(nome, descricao);

        var erro = FluentActions.Invoking(() => ArmazemMapper.ParaModelo(dto)).Should().ThrowExactly<ArgumentException>().Which;

        erro.ParamName.Should().Be(campoEsperado);
    }

    [Trait("TestCase", "TC-UT-ARM-46016")]
    [Fact]
    public void ParaModelo_ComMesmoDTO_CriaEntidadesIndependentes()
    {
        var dto = new CriarArmazemDTO("Armazém Norte", null);

        var primeiro = ArmazemMapper.ParaModelo(dto);
        var segundo = ArmazemMapper.ParaModelo(dto);

        primeiro.AlterarDados("Armazém Sul", "Dados alterados");
        primeiro.Inativar();

        segundo.Should().NotBeSameAs(primeiro);
        segundo.Nome.Should().Be("Armazém Norte");
        segundo.Descricao.Should().BeNull();
        segundo.Ativo.Should().BeTrue();
        dto.Nome.Should().Be("Armazém Norte");
        dto.Descricao.Should().BeNull();
    }

    [Trait("TestCase", "TC-UT-ARM-46015")]
    [Theory]
    [InlineData(null)]
    [InlineData("Material de manutenção")]
    public void ParaDTO_ComArmazemAtivo_PreservaDadosEEstado(string? descricao)
    {
        var armazem = Armazem.Criar("Armazém Norte", descricao);

        var dto = armazem.ParaDTO();

        dto.Nome.Should().Be("Armazém Norte");
        dto.Descricao.Should().Be(descricao);
        dto.Ativo.Should().Be(true);

        armazem.Nome.Should().Be("Armazém Norte");
        armazem.Descricao.Should().Be(descricao);
        armazem.Ativo.Should().Be(true);
    }

    [Trait("TestCase", "TC-UT-ARM-46014")]
    [Theory]
    [InlineData(null)]
    [InlineData("Material de manutenção")]
    public void ParaDTO_ComArmazemInativo_PreservaDadosEEstado(string? descricao)
    {
        var armazem = Armazem.Criar("Armazém Norte", descricao);

        armazem.Inativar();

        var dto = armazem.ParaDTO();

        dto.Nome.Should().Be("Armazém Norte");
        dto.Descricao.Should().Be(descricao);
        dto.Ativo.Should().Be(false);

        armazem.Nome.Should().Be("Armazém Norte");
        armazem.Descricao.Should().Be(descricao);
        armazem.Ativo.Should().Be(false);
    }

    [Trait("TestCase", "TC-UT-ARM-46013")]
    [Fact]
    public void ParaDTO_ComIdMaximo_DevePreservarTodosOsDigitos()
    {
        var armazem = Armazem.Criar("Armazém Norte", null);

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(armazem, long.MaxValue);

        var dto = armazem.ParaDTO();

        dto.Id.Should().Be("9223372036854775807");
    }

    [Trait("TestCase", "TC-UT-ARM-46012")]
    [Fact]
    public void ParaDTO_ComAlteracaoPosteriorDaEntidade_PreservaResposta()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        var dto = armazem.ParaDTO();

        armazem.AlterarDados(
            "Armazém Sul",
            "Descrição atualizada");
        armazem.Inativar();

        dto.Nome.Should().Be("Armazém Norte");
        dto.Descricao.Should().Be("Descrição inicial");
        dto.Ativo.Should().BeTrue();
    }
}