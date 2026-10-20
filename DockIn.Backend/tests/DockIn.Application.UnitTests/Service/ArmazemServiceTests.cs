using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Armazem;
using DockIn.Application.Exceptions;
using DockIn.Application.Service;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using Moq;
using Xunit;

namespace DockIn.Application.UnitTests.Service;

public sealed class ArmazemServiceTests
{
    [Fact]
    public async Task CriarAsync_DevePersistirAntesDeDevolverResposta()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var persistencia = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        Armazem? entidadeRecebida = null;

        repository
            .Setup(r => r.AdicionarAsync(It.IsAny<Armazem>()))
            .Callback<Armazem>(armazem => entidadeRecebida = armazem)
            .Returns(persistencia.Task);

        var service = new ArmazemService(repository.Object);

        var tarefa = service.CriarAsync(
            new CriarArmazemDto(
                "  Armazém Norte  ",
                "  Material de manutenção  "));

        Assert.False(tarefa.IsCompleted);

        var entidade = Assert.IsType<Armazem>(entidadeRecebida);

        Assert.Equal("Armazém Norte", entidade.Nome);
        Assert.Equal("Material de manutenção", entidade.Descricao);
        Assert.True(entidade.Ativo);

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(entidade, 42L);
        persistencia.SetResult(true);

        var resultado = await tarefa;

        Assert.Equal("42", resultado.Id);
        Assert.Equal("Armazém Norte", resultado.Nome);
        Assert.Equal("Material de manutenção", resultado.Descricao);
        Assert.True(resultado.Ativo);

        repository.Verify(
            r => r.AdicionarAsync(entidade),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, null, "nome")]
    [InlineData("", null, "nome")]
    [InlineData("   ", null, "nome")]
    [InlineData("Armazém Norte", "", "descricao")]
    [InlineData("Armazém Norte", "   ", "descricao")]
    public async Task CriarAsync_ComDadosInvalidos_NaoDevePersistir(
        string? nome,
        string? descricao,
        string campoEsperado)
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);
        var dto = new CriarArmazemDto(nome, descricao);

        var erro = await Assert.ThrowsAsync<ErroAplicacaoException>(
            () => service.CriarAsync(dto));

        Assert.Equal(TipoErroAplicacao.Validacao, erro.Tipo);
        Assert.Equal(campoEsperado, erro.Campo);

        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CriarAsync_ComErroDeArgumentoNoRepositorio_DevePropagarFalha()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var falha = new ArgumentException(
            "Erro interno simulado no repositório.");

        repository
            .Setup(r => r.AdicionarAsync(It.IsAny<Armazem>()))
            .ThrowsAsync(falha);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CriarAsync(
                new CriarArmazemDto("Armazém Norte", null)));

        Assert.Same(falha, erro);

        repository.Verify(
            r => r.AdicionarAsync(It.IsAny<Armazem>()),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CriarAsync_ComDtoNulo_NaoDevePersistir()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<ArgumentNullException>(
            () => service.CriarAsync(null));

        Assert.Equal("dto", erro.ParamName);
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CriarAsync_ComFalhaDePersistencia_DevePropagarFalha()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var falha = new InvalidOperationException(
            "Falha de persistência simulada no teste.");

        repository
            .Setup(r => r.AdicionarAsync(It.IsAny<Armazem>()))
            .ThrowsAsync(falha);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CriarAsync(
                new CriarArmazemDto("Armazém Norte", null)));

        Assert.Same(falha, erro);

        repository.Verify(
            r => r.AdicionarAsync(It.IsAny<Armazem>()),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ObterPorIdAsync_ComRegisto_DeveDevolverDados(
        bool ativo)
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Material de manutenção");

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(armazem, 42L);

        if (!ativo)
        {
            armazem.Inativar();
        }

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync(armazem);

        var service = new ArmazemService(repository.Object);

        var resultado = await service.ObterPorIdAsync(42L);

        Assert.Equal("42", resultado.Id);
        Assert.Equal("Armazém Norte", resultado.Nome);
        Assert.Equal("Material de manutenção", resultado.Descricao);
        Assert.Equal(ativo, resultado.Ativo);
        Assert.Equal(ativo, armazem.Ativo);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task ObterPorIdAsync_ComIdInvalido_NaoDeveConsultar(
        long id)
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<ErroAplicacaoException>(
            () => service.ObterPorIdAsync(id));

        Assert.Equal(TipoErroAplicacao.PedidoInvalido, erro.Tipo);
        Assert.Equal("id", erro.Campo);
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ObterPorIdAsync_SemRegisto_DeveSinalizarAusencia()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync((Armazem?)null);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<ErroAplicacaoException>(
            () => service.ObterPorIdAsync(42L));

        Assert.Equal(TipoErroAplicacao.NaoEncontrado, erro.Tipo);
        Assert.Null(erro.Campo);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ObterPorIdAsync_ComFalhaTecnica_DevePropagarFalha()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var falha = new InvalidOperationException(
            "Falha de consulta simulada no teste.");

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ThrowsAsync(falha);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ObterPorIdAsync(42L));

        Assert.Same(falha, erro);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0, 30, "numeroPagina")]
    [InlineData(-1, 30, "numeroPagina")]
    [InlineData(1, 0, "tamanhoPagina")]
    [InlineData(1, -1, "tamanhoPagina")]
    [InlineData(1, 101, "tamanhoPagina")]
    public async Task ListarAsync_ComPaginacaoInvalida_NaoDeveConsultar(
        int numeroPagina,
        int tamanhoPagina,
        string campoEsperado)
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var filtro = new FiltroArmazensDto
        {
            NumeroPagina = numeroPagina,
            TamanhoPagina = tamanhoPagina
        };

        var erro = await Assert.ThrowsAsync<ErroAplicacaoException>(
            () => service.ListarAsync(filtro));

        Assert.Equal(TipoErroAplicacao.PedidoInvalido, erro.Tipo);
        Assert.Equal(campoEsperado, erro.Campo);

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ListarAsync_DeveEncaminharFiltrosEManterTotal(
        bool? ativo)
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Material de manutenção");

        if (ativo == false)
        {
            armazem.Inativar();
        }

        IEnumerable<Armazem> entidades = new[] { armazem };

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ListarAsync(2, 30, "Norte", ativo))
            .ReturnsAsync((entidades, 65L));

        var service = new ArmazemService(repository.Object);

        var filtro = new FiltroArmazensDto
        {
            NumeroPagina = 2,
            TamanhoPagina = 30,
            Pesquisa = "  Norte  ",
            Ativo = ativo
        };

        var resultado = await service.ListarAsync(filtro);

        Assert.Equal(2, resultado.NumeroPagina);
        Assert.Equal(30, resultado.TamanhoPagina);
        Assert.Equal("65", resultado.Total);

        var item = Assert.Single(resultado.Itens);

        Assert.Equal("Armazém Norte", item.Nome);
        Assert.Equal("Material de manutenção", item.Descricao);
        Assert.Equal(armazem.Ativo, item.Ativo);

        Assert.Equal("  Norte  ", filtro.Pesquisa);

        repository.Verify(
            r => r.ListarAsync(2, 30, "Norte", ativo),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0L, "0")]
    [InlineData(65L, "65")]
    public async Task ListarAsync_ComPaginaVazia_DevePreservarTotal(
        long total,
        string totalEsperado)
    {
        IEnumerable<Armazem> entidades = Array.Empty<Armazem>();

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ListarAsync(4, 30, null, null))
            .ReturnsAsync((entidades, total));

        var service = new ArmazemService(repository.Object);

        var filtro = new FiltroArmazensDto
        {
            NumeroPagina = 4,
            Pesquisa = "   "
        };

        var resultado = await service.ListarAsync(filtro);

        Assert.Empty(resultado.Itens);
        Assert.Equal(totalEsperado, resultado.Total);
        Assert.Equal(4, resultado.NumeroPagina);
        Assert.Equal(30, resultado.TamanhoPagina);

        repository.Verify(
            r => r.ListarAsync(4, 30, null, null),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ListarAsync_ComFiltroInicial_DeveUsarValoresPadrao()
    {
        IEnumerable<Armazem> entidades = Array.Empty<Armazem>();

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ListarAsync(1, 30, null, null))
            .ReturnsAsync((entidades, 0L));

        var service = new ArmazemService(repository.Object);

        var resultado = await service.ListarAsync(
            new FiltroArmazensDto());

        Assert.Equal(1, resultado.NumeroPagina);
        Assert.Equal(30, resultado.TamanhoPagina);
        Assert.Equal("0", resultado.Total);
        Assert.Empty(resultado.Itens);

        repository.Verify(
            r => r.ListarAsync(1, 30, null, null),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true, "  Nova descrição  ", "Nova descrição")]
    [InlineData(false, null, null)]
    public async Task AtualizarAsync_DevePreservarIdentidadeEEstado(
        bool ativo,
        string? descricao,
        string? descricaoEsperada)
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(armazem, 42L);

        if (!ativo)
        {
            armazem.Inativar();
        }

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync(armazem);

        repository
            .Setup(r => r.AtualizarAsync(armazem))
            .Callback<Armazem>(entidade =>
            {
                Assert.Equal("Armazém Sul", entidade.Nome);
                Assert.Equal(descricaoEsperada, entidade.Descricao);
                Assert.Equal(ativo, entidade.Ativo);
                Assert.Equal(42L, entidade.Id);
            })
            .Returns(Task.CompletedTask);

        var service = new ArmazemService(repository.Object);

        var resultado = await service.AtualizarAsync(
            42L,
            new AtualizarArmazemDto("  Armazém Sul  ", descricao));

        Assert.Equal("42", resultado.Id);
        Assert.Equal("Armazém Sul", resultado.Nome);
        Assert.Equal(descricaoEsperada, resultado.Descricao);
        Assert.Equal(ativo, resultado.Ativo);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.Verify(
            r => r.AtualizarAsync(armazem),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, null, "nome")]
    [InlineData("", null, "nome")]
    [InlineData("   ", null, "nome")]
    [InlineData("Armazém Sul", "", "descricao")]
    [InlineData("Armazém Sul", "   ", "descricao")]
    public async Task AtualizarAsync_ComDadosInvalidos_NaoDeveConsultar(
        string? nome,
        string? descricao,
        string campoEsperado)
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<ErroAplicacaoException>(
            () => service.AtualizarAsync(
                42L,
                new AtualizarArmazemDto(nome, descricao)));

        Assert.Equal(TipoErroAplicacao.Validacao, erro.Tipo);
        Assert.Equal(campoEsperado, erro.Campo);

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task AtualizarAsync_ComIdInvalido_NaoDeveConsultar(
        long id)
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<ErroAplicacaoException>(
            () => service.AtualizarAsync(
                id,
                new AtualizarArmazemDto("Armazém Sul", null)));

        Assert.Equal(TipoErroAplicacao.PedidoInvalido, erro.Tipo);
        Assert.Equal("id", erro.Campo);
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AtualizarAsync_SemRegisto_NaoDeveGuardar()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync((Armazem?)null);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<ErroAplicacaoException>(
            () => service.AtualizarAsync(
                42L,
                new AtualizarArmazemDto("Armazém Sul", null)));

        Assert.Equal(TipoErroAplicacao.NaoEncontrado, erro.Tipo);
        Assert.Null(erro.Campo);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AtualizarAsync_ComFalhaAoGuardar_DevePropagarFalha()
    {
        var armazem = Armazem.Criar("Armazém Norte", null);

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var falha = new InvalidOperationException(
            "Falha de persistência simulada no teste.");

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync(armazem);

        repository
            .Setup(r => r.AtualizarAsync(armazem))
            .ThrowsAsync(falha);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AtualizarAsync(
                42L,
                new AtualizarArmazemDto("Armazém Sul", null)));

        Assert.Same(falha, erro);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.Verify(
            r => r.AtualizarAsync(armazem),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task AlterarEstadoAsync_DeveAplicarEstadoSolicitado(
        bool estadoInicial,
        bool estadoSolicitado)
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Material de manutenção");

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(armazem, 42L);

        if (!estadoInicial)
        {
            armazem.Inativar();
        }

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync(armazem);

        repository
            .Setup(r => r.AtualizarAsync(armazem))
            .Callback<Armazem>(entidade =>
            {
                Assert.Equal(estadoSolicitado, entidade.Ativo);
                Assert.Equal(42L, entidade.Id);
                Assert.Equal("Armazém Norte", entidade.Nome);
                Assert.Equal(
                    "Material de manutenção",
                    entidade.Descricao);
            })
            .Returns(Task.CompletedTask);

        IArmazemService service =
            new ArmazemService(repository.Object);

        var resultado = await service.AlterarEstadoAsync(
            42L,
            new AlterarEstadoArmazemDto(estadoSolicitado));

        Assert.Equal(estadoSolicitado, resultado.Ativo);
        Assert.Equal("42", resultado.Id);
        Assert.Equal("Armazém Norte", resultado.Nome);
        Assert.Equal("Material de manutenção", resultado.Descricao);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.Verify(
            r => r.AtualizarAsync(armazem),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AlterarEstadoAsync_SemEstado_NaoDeveConsultar()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<ErroAplicacaoException>(
            () => service.AlterarEstadoAsync(
                42L,
                new AlterarEstadoArmazemDto(null)));

        Assert.Equal(TipoErroAplicacao.PedidoInvalido, erro.Tipo);
        Assert.Equal("ativo", erro.Campo);

        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task AlterarEstadoAsync_ComIdInvalido_NaoDeveConsultar(
        long id)
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<ErroAplicacaoException>(
            () => service.AlterarEstadoAsync(
                id,
                new AlterarEstadoArmazemDto(false)));

        Assert.Equal(TipoErroAplicacao.PedidoInvalido, erro.Tipo);
        Assert.Equal("id", erro.Campo);
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AlterarEstadoAsync_SemRegisto_NaoDeveGuardar()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync((Armazem?)null);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<ErroAplicacaoException>(
            () => service.AlterarEstadoAsync(
                42L,
                new AlterarEstadoArmazemDto(false)));

        Assert.Equal(TipoErroAplicacao.NaoEncontrado, erro.Tipo);
        Assert.Null(erro.Campo);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AlterarEstadoAsync_ComFalhaAoGuardar_DevePropagarFalha()
    {
        var armazem = Armazem.Criar("Armazém Norte", null);

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var falha = new InvalidOperationException(
            "Falha de persistência simulada no teste.");

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync(armazem);

        repository
            .Setup(r => r.AtualizarAsync(armazem))
            .ThrowsAsync(falha);

        var service = new ArmazemService(repository.Object);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AlterarEstadoAsync(
                42L,
                new AlterarEstadoArmazemDto(false)));

        Assert.Same(falha, erro);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.Verify(
            r => r.AtualizarAsync(armazem),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }
}