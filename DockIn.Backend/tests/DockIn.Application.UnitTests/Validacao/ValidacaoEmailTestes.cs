using DockIn.Application.Validacao;
using FluentAssertions;

namespace DockIn.Application.UnitTests.Validacao;

public class ValidacaoEmailTestes
{
    [Trait("TestCase", "TC-UT-ACC-46032")]
    [Trait("Area", "ACC")]
    [Theory]
    [InlineData("ana@dockin.local")]
    [InlineData("a@b")]
    [InlineData("ANA.Silva+1@dockin.pt")]
    public void TemFormatoValido_ComUmArrobaNoMeio_DeveDevolverVerdadeiro(string email)
    {
        // Arrange (o email vem do InlineData)

        // Act
        var valido = ValidacaoEmail.TemFormatoValido(email);

        // Assert
        valido.Should().BeTrue();
    }

    [Trait("TestCase", "TC-UT-ACC-46040")]
    [Trait("Area", "ACC")]
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ana.dockin.local")]
    [InlineData("@dockin.local")]
    [InlineData("ana@")]
    [InlineData("ana@@dockin.local")]
    [InlineData("ana@dock@in.local")]
    [InlineData("ana@dockin\n.local")]
    [InlineData("ana@dockin\r.local")]
    public void TemFormatoValido_SemArrobaUnicoNoMeioOuComQuebraDeLinha_DeveDevolverFalso(string? email)
    {
        // Arrange (o email vem do InlineData)

        // Act
        var valido = ValidacaoEmail.TemFormatoValido(email);

        // Assert
        valido.Should().BeFalse();
    }
}
