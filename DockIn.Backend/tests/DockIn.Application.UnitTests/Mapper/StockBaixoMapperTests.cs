using DockIn.Application.Dtos;
using DockIn.Application.Mappers;
using DockIn.Application.Models.Consultas;
using DockIn.Domain.Enums;
using FluentAssertions;

namespace DockIn.Application.UnitTests.Mapper;

[Trait("Issue", "I029")]
[Trait("Area", "API")]
public sealed class StockBaixoMapperTests
{
    public static TheoryData<UnidadeMedida, decimal, string> Quantidades => new()
    {
        { UnidadeMedida.Unidade, 1.000m, "1" },
        { UnidadeMedida.Caixa, 0.000m, "0" },
        { UnidadeMedida.Quilograma, 1.251m, "1.251" },
        { UnidadeMedida.Litro, 1.250m, "1.25" }
    };

    [Theory]
    [MemberData(nameof(Quantidades))]
    [Trait("TestCase", "TC-UT-API-2901")]
    public void ToResposta_QuantidadesPorUnidade_PreservaPrecisaoEFormato(
        UnidadeMedida unidade, decimal quantidade, string texto)
    {
        // Arrange
        var pagina = new PaginaDto<StockBaixoResultado>([new(9007199254740993L, "Artigo", unidade, quantidade, 2.000m)], 1, 30, "1");

        // Act
        var resposta = pagina.ToResposta();

        // Assert
        resposta.Total.Should().Be("1");
        resposta.Itens.Should().ContainSingle();
        resposta.Itens.Single().ArtigoId.Should().Be("9007199254740993");
        resposta.Itens.Single().Unidade.Should().Be(unidade.ToString());
        resposta.Itens.Single().TotalDisponivel.Should().Be(texto);
        resposta.Itens.Single().NivelMinimoStock.Should().Be("2");
    }
}
