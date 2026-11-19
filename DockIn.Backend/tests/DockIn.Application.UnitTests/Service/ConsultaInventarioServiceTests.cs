using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Artigos;
using DockIn.Application.DTOs.Existencias;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models.Consultas;
using DockIn.Application.Service;
using DockIn.Application.UnitTests.Apoio;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Service;

[Trait("Issue", "I030")]
[Trait("Area", "STK")]
public sealed class ConsultaInventarioServiceTests
{
    private readonly Mock<IConsultaInventario> _inventario = new(MockBehavior.Strict);
    private readonly Mock<IArtigoRepository> _artigos = new(MockBehavior.Strict);
    private readonly Mock<IAutorizacao> _autorizacao = new(MockBehavior.Strict);
    private readonly ConsultaInventarioService _service;

    public ConsultaInventarioServiceTests()
    {
        _autorizacao.Setup(a => a.ExigirPesquisaInventario());
        _service = new(_inventario.Object, _artigos.Object, _autorizacao.Object);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3001")]
    public async Task ConsultarExistenciasAsync_FiltrosValidos_ConstroiCriterioEDevolvePaginaDoRepositorio()
    {
        // Arrange
        var pedido = new PesquisaExistenciasDTO
        {
            ArmazemId = 1,
            LocalizacaoId = 2,
            ArtigoId = 3,
            LoteId = 4,
            Pesquisa = " Caixa ",
            NumeroPagina = 2,
            TamanhoPagina = 10
        };
        var criterioEsperado = new FiltroInventario
        {
            ArmazemId = 1,
            LocalizacaoId = 2,
            ArtigoId = 3,
            LoteId = 4,
            Pesquisa = " Caixa ",
            NumeroPagina = 2,
            TamanhoPagina = 10
        };
        var pagina = new PaginaPesquisa<PesquisaExistenciaResultado>([], 2, 10, 0);
        _inventario.Setup(r => r.ConsultarAsync(criterioEsperado)).ReturnsAsync(pagina);

        // Act
        var resultado = await _service.ConsultarExistenciasAsync(pedido);

        // Assert
        resultado.Should().BeSameAs(pagina);
        _autorizacao.Verify(a => a.ExigirPesquisaInventario(), Times.Once);
        _inventario.Verify(r => r.ConsultarAsync(criterioEsperado), Times.Once);
        _artigos.VerifyNoOtherCalls();
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3002")]
    [InlineData(1, 1)]
    [InlineData(1, 30)]
    [InlineData(1, 100)]
    [InlineData(int.MaxValue, 1)]
    public async Task ConsultarExistenciasAsync_PaginacaoNosLimites_Aceita(int numero, int tamanho)
    {
        // Arrange
        var filtro = new PesquisaExistenciasDTO { NumeroPagina = numero, TamanhoPagina = tamanho };
        _inventario.Setup(r => r.ConsultarAsync(new FiltroInventario { NumeroPagina = numero, TamanhoPagina = tamanho }))
            .ReturnsAsync(new PaginaPesquisa<PesquisaExistenciaResultado>([], numero, tamanho, 0));

        // Act
        var resultado = await _service.ConsultarExistenciasAsync(filtro);

        // Assert
        resultado.NumeroPagina.Should().Be(numero);
        resultado.TamanhoPagina.Should().Be(tamanho);
        resultado.Itens.Should().BeEmpty();
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3003")]
    [InlineData(0, 30)]
    [InlineData(-1, 30)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public async Task ConsultarExistenciasAsync_PaginacaoInvalida_RecusaSemConsultar(int numero, int tamanho)
    {
        // Arrange
        var filtro = new PesquisaExistenciasDTO { NumeroPagina = numero, TamanhoPagina = tamanho };

        // Act
        var executar = () => _service.ConsultarExistenciasAsync(filtro);

        // Assert
        await executar.Should().ThrowAsync<ConsultaExistenciasInvalidaException>();
        _inventario.VerifyNoOtherCalls();
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3004")]
    [InlineData(0L, null, null, null)]
    [InlineData(-1L, null, null, null)]
    [InlineData(null, 0L, null, null)]
    [InlineData(null, -1L, null, null)]
    [InlineData(null, null, 0L, null)]
    [InlineData(null, null, -1L, null)]
    [InlineData(null, null, null, 0L)]
    [InlineData(null, null, null, -1L)]
    public async Task ConsultarExistenciasAsync_IdentificadorInvalido_RecusaSemConsultar(
        long? armazem, long? local, long? artigo, long? lote)
    {
        // Arrange
        var filtro = new PesquisaExistenciasDTO { ArmazemId = armazem, LocalizacaoId = local, ArtigoId = artigo, LoteId = lote };

        // Act
        var executar = () => _service.ConsultarExistenciasAsync(filtro);

        // Assert
        await executar.Should().ThrowAsync<ConsultaExistenciasInvalidaException>();
        _inventario.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3005")]
    public async Task ConsultarExistenciasAsync_SemPermissao_RecusaAntesDeValidarOuConsultar()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirPesquisaInventario()).Throws(new AcessoNegadoException("Sem acesso."));

        // Act
        var executar = () => _service.ConsultarExistenciasAsync(new PesquisaExistenciasDTO { LocalizacaoId = -1 });

        // Assert
        await executar.Should().ThrowAsync<AcessoNegadoException>();
        _inventario.VerifyNoOtherCalls();
        _artigos.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3006")]
    public async Task PesquisarArtigosAsync_SemSessao_NaoConsultaCatalogo()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirPesquisaInventario()).Throws(new UnauthorizedAccessException());

        // Act
        var executar = () => _service.PesquisarArtigosAsync(new());

        // Assert
        await executar.Should().ThrowAsync<UnauthorizedAccessException>();
        _inventario.VerifyNoOtherCalls();
        _artigos.VerifyNoOtherCalls();
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3007")]
    [InlineData(0, 30)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public async Task PesquisarArtigosAsync_PaginacaoInvalida_RecusaSemConsultar(int numero, int tamanho)
    {
        // Arrange
        var filtro = new FiltroArtigosDTO(numero, tamanho);

        // Act
        var executar = () => _service.PesquisarArtigosAsync(filtro);

        // Assert
        await executar.Should().ThrowAsync<ConsultaExistenciasInvalidaException>();
        _artigos.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3008")]
    public async Task PesquisarArtigosAsync_ArtigoSemExistencias_PreservaDadosDoCatalogo()
    {
        // Arrange
        var artigo = Artigo.Criar("Óleo", "Alimentar", UnidadeMedida.Litro, true, 1.125m).ComId(9007199254740993);
        artigo.Desativar();
        _artigos.Setup(r => r.ListarAsync(1, 30, "Óleo", false)).ReturnsAsync((new[] { artigo }, 1L));

        // Act
        var resultado = await _service.PesquisarArtigosAsync(new(Pesquisa: "Óleo", Ativo: false));

        // Assert
        resultado.Total.Should().Be(1L);
        resultado.Itens.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new ArtigoDTO("9007199254740993", "Óleo", "Alimentar", "Litro", true, "1.125", false));
        _inventario.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3009")]
    public async Task ConsultarExistenciasAsync_FiltroNulo_RecusaSemConsultar()
    {
        // Arrange
        PesquisaExistenciasDTO filtro = null!;

        // Act
        var executar = () => _service.ConsultarExistenciasAsync(filtro);

        // Assert
        await executar.Should().ThrowAsync<ArgumentNullException>();
        _inventario.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3010")]
    public async Task PesquisarArtigosAsync_FiltroNulo_RecusaSemConsultar()
    {
        // Arrange
        FiltroArtigosDTO filtro = null!;

        // Act
        var executar = () => _service.PesquisarArtigosAsync(filtro);

        // Assert
        await executar.Should().ThrowAsync<ArgumentNullException>();
        _artigos.VerifyNoOtherCalls();
    }
}
