using DockIn.Application.Dtos.Armazem;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Service;
using DockIn.Domain.Models;
using Moq;
using FluentAssertions;

namespace DockIn.Application.UnitTests.Services;

public sealed class ArmazemServiceTests
{
    [Trait("TestCase", "TC-UT-ARM-46046")]
    [Fact]
    public async Task CriarAsync_ComPedidoValido_PersisteAntesDeDevolverResposta()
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

        tarefa.IsCompleted.Should().BeFalse();

        var entidade = entidadeRecebida.Should().BeOfType<Armazem>().Which;

        entidade.Nome.Should().Be("Armazém Norte");
        entidade.Descricao.Should().Be("Material de manutenção");
        entidade.Ativo.Should().BeTrue();

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(entidade, 42L);
        persistencia.SetResult(true);

        var resultado = await tarefa;

        resultado.Id.Should().Be("42");
        resultado.Nome.Should().Be("Armazém Norte");
        resultado.Descricao.Should().Be("Material de manutenção");
        resultado.Ativo.Should().BeTrue();

        repository.Verify(
            r => r.AdicionarAsync(entidade),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46045")]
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

        var erro = (await FluentActions.Awaiting(() => service.CriarAsync(dto)).Should().ThrowExactlyAsync<ErroAplicacaoException>()).Which;

        erro.Tipo.Should().Be(TipoErroAplicacao.Validacao);
        erro.Campo.Should().Be(campoEsperado);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46044")]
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

        var erro = (await FluentActions.Awaiting(() => service.CriarAsync(
                new CriarArmazemDto("Armazém Norte", null))).Should().ThrowExactlyAsync<ArgumentException>()).Which;

        erro.Should().BeSameAs(falha);

        repository.Verify(
            r => r.AdicionarAsync(It.IsAny<Armazem>()),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46043")]
    [Fact]
    public async Task CriarAsync_ComDtoNulo_NaoDevePersistir()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var erro = (await FluentActions.Awaiting(() => service.CriarAsync(null)).Should().ThrowExactlyAsync<ArgumentNullException>()).Which;

        erro.ParamName.Should().Be("dto");
        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46042")]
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

        var erro = (await FluentActions.Awaiting(() => service.CriarAsync(
                new CriarArmazemDto("Armazém Norte", null))).Should().ThrowExactlyAsync<InvalidOperationException>()).Which;

        erro.Should().BeSameAs(falha);

        repository.Verify(
            r => r.AdicionarAsync(It.IsAny<Armazem>()),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46041")]
    [Fact]
    public async Task ObterPorIdAsync_ComRegistoAtivo_DevolveDados()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Material de manutenção");

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(armazem, 42L);

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync(armazem);

        var service = new ArmazemService(repository.Object);

        var resultado = await service.ObterPorIdAsync(42L);

        resultado.Id.Should().Be("42");
        resultado.Nome.Should().Be("Armazém Norte");
        resultado.Descricao.Should().Be("Material de manutenção");
        resultado.Ativo.Should().Be(true);
        armazem.Ativo.Should().Be(true);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46040")]
    [Fact]
    public async Task ObterPorIdAsync_ComRegistoInativo_DevolveDados()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Material de manutenção");

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(armazem, 42L);

        armazem.Inativar();

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync(armazem);

        var service = new ArmazemService(repository.Object);

        var resultado = await service.ObterPorIdAsync(42L);

        resultado.Id.Should().Be("42");
        resultado.Nome.Should().Be("Armazém Norte");
        resultado.Descricao.Should().Be("Material de manutenção");
        resultado.Ativo.Should().Be(false);
        armazem.Ativo.Should().Be(false);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46039")]
    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task ObterPorIdAsync_ComIdInvalido_NaoDeveConsultar(
        long id)
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var erro = (await FluentActions.Awaiting(() => service.ObterPorIdAsync(id)).Should().ThrowExactlyAsync<ErroAplicacaoException>()).Which;

        erro.Tipo.Should().Be(TipoErroAplicacao.PedidoInvalido);
        erro.Campo.Should().Be("id");
        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46038")]
    [Fact]
    public async Task ObterPorIdAsync_SemRegisto_DeveSinalizarAusencia()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync((Armazem?)null);

        var service = new ArmazemService(repository.Object);

        var erro = (await FluentActions.Awaiting(() => service.ObterPorIdAsync(42L)).Should().ThrowExactlyAsync<ErroAplicacaoException>()).Which;

        erro.Tipo.Should().Be(TipoErroAplicacao.NaoEncontrado);
        erro.Campo.Should().BeNull();

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46037")]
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

        var erro = (await FluentActions.Awaiting(() => service.ObterPorIdAsync(42L)).Should().ThrowExactlyAsync<InvalidOperationException>()).Which;

        erro.Should().BeSameAs(falha);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46036")]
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

        var erro = (await FluentActions.Awaiting(() => service.ListarAsync(filtro)).Should().ThrowExactlyAsync<ErroAplicacaoException>()).Which;

        erro.Tipo.Should().Be(TipoErroAplicacao.PedidoInvalido);
        erro.Campo.Should().Be(campoEsperado);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46035")]
    [Fact]
    public async Task ListarAsync_SemFiltroDeEstado_EncaminhaFiltrosEConservaTotal()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Material de manutenção");

        IEnumerable<Armazem> entidades = new[] { armazem };

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ListarAsync(2, 30, "Norte", null))
            .ReturnsAsync((entidades, 65L));

        var service = new ArmazemService(repository.Object);

        var filtro = new FiltroArmazensDto
        {
            NumeroPagina = 2,
            TamanhoPagina = 30,
            Pesquisa = "  Norte  ",
            Ativo = null
        };

        var resultado = await service.ListarAsync(filtro);

        resultado.NumeroPagina.Should().Be(2);
        resultado.TamanhoPagina.Should().Be(30);
        resultado.Total.Should().Be("65");

        var item = resultado.Itens.Should().ContainSingle().Which;

        item.Nome.Should().Be("Armazém Norte");
        item.Descricao.Should().Be("Material de manutenção");
        item.Ativo.Should().Be(armazem.Ativo);

        filtro.Pesquisa.Should().Be("  Norte  ");

        repository.Verify(
            r => r.ListarAsync(2, 30, "Norte", null),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46034")]
    [Fact]
    public async Task ListarAsync_ComFiltroAtivo_EncaminhaFiltrosEConservaTotal()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Material de manutenção");

        IEnumerable<Armazem> entidades = new[] { armazem };

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ListarAsync(2, 30, "Norte", true))
            .ReturnsAsync((entidades, 65L));

        var service = new ArmazemService(repository.Object);

        var filtro = new FiltroArmazensDto
        {
            NumeroPagina = 2,
            TamanhoPagina = 30,
            Pesquisa = "  Norte  ",
            Ativo = true
        };

        var resultado = await service.ListarAsync(filtro);

        resultado.NumeroPagina.Should().Be(2);
        resultado.TamanhoPagina.Should().Be(30);
        resultado.Total.Should().Be("65");

        var item = resultado.Itens.Should().ContainSingle().Which;

        item.Nome.Should().Be("Armazém Norte");
        item.Descricao.Should().Be("Material de manutenção");
        item.Ativo.Should().Be(armazem.Ativo);

        filtro.Pesquisa.Should().Be("  Norte  ");

        repository.Verify(
            r => r.ListarAsync(2, 30, "Norte", true),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46033")]
    [Fact]
    public async Task ListarAsync_ComFiltroInativo_EncaminhaFiltrosEConservaTotal()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Material de manutenção");

        armazem.Inativar();

        IEnumerable<Armazem> entidades = new[] { armazem };

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ListarAsync(2, 30, "Norte", false))
            .ReturnsAsync((entidades, 65L));

        var service = new ArmazemService(repository.Object);

        var filtro = new FiltroArmazensDto
        {
            NumeroPagina = 2,
            TamanhoPagina = 30,
            Pesquisa = "  Norte  ",
            Ativo = false
        };

        var resultado = await service.ListarAsync(filtro);

        resultado.NumeroPagina.Should().Be(2);
        resultado.TamanhoPagina.Should().Be(30);
        resultado.Total.Should().Be("65");

        var item = resultado.Itens.Should().ContainSingle().Which;

        item.Nome.Should().Be("Armazém Norte");
        item.Descricao.Should().Be("Material de manutenção");
        item.Ativo.Should().Be(armazem.Ativo);

        filtro.Pesquisa.Should().Be("  Norte  ");

        repository.Verify(
            r => r.ListarAsync(2, 30, "Norte", false),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46032")]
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

        resultado.Itens.Should().BeEmpty();
        resultado.Total.Should().Be(totalEsperado);
        resultado.NumeroPagina.Should().Be(4);
        resultado.TamanhoPagina.Should().Be(30);

        repository.Verify(
            r => r.ListarAsync(4, 30, null, null),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46031")]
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

        resultado.NumeroPagina.Should().Be(1);
        resultado.TamanhoPagina.Should().Be(30);
        resultado.Total.Should().Be("0");
        resultado.Itens.Should().BeEmpty();

        repository.Verify(
            r => r.ListarAsync(1, 30, null, null),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46030")]
    [Theory]
    [InlineData("  Nova descrição  ", "Nova descrição")]
    public async Task AtualizarAsync_ComArmazemAtivo_PreservaIdentidadeEEstado(string? descricao, string? descricaoEsperada)
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(armazem, 42L);

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync(armazem);

        repository
            .Setup(r => r.AtualizarAsync(armazem))
            .Callback<Armazem>(entidade =>
            {
                entidade.Nome.Should().Be("Armazém Sul");
                entidade.Descricao.Should().Be(descricaoEsperada);
                entidade.Ativo.Should().Be(true);
                entidade.Id.Should().Be(42L);
            })
            .Returns(Task.CompletedTask);

        var service = new ArmazemService(repository.Object);

        var resultado = await service.AtualizarAsync(
            42L,
            new AtualizarArmazemDto("  Armazém Sul  ", descricao));

        resultado.Id.Should().Be("42");
        resultado.Nome.Should().Be("Armazém Sul");
        resultado.Descricao.Should().Be(descricaoEsperada);
        resultado.Ativo.Should().Be(true);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.Verify(
            r => r.AtualizarAsync(armazem),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46029")]
    [Theory]
    [InlineData(null, null)]
    public async Task AtualizarAsync_ComArmazemInativo_PreservaIdentidadeEEstado(string? descricao, string? descricaoEsperada)
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(armazem, 42L);

        armazem.Inativar();

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync(armazem);

        repository
            .Setup(r => r.AtualizarAsync(armazem))
            .Callback<Armazem>(entidade =>
            {
                entidade.Nome.Should().Be("Armazém Sul");
                entidade.Descricao.Should().Be(descricaoEsperada);
                entidade.Ativo.Should().Be(false);
                entidade.Id.Should().Be(42L);
            })
            .Returns(Task.CompletedTask);

        var service = new ArmazemService(repository.Object);

        var resultado = await service.AtualizarAsync(
            42L,
            new AtualizarArmazemDto("  Armazém Sul  ", descricao));

        resultado.Id.Should().Be("42");
        resultado.Nome.Should().Be("Armazém Sul");
        resultado.Descricao.Should().Be(descricaoEsperada);
        resultado.Ativo.Should().Be(false);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.Verify(
            r => r.AtualizarAsync(armazem),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46028")]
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

        var erro = (await FluentActions.Awaiting(() => service.AtualizarAsync(
                42L,
                new AtualizarArmazemDto(nome, descricao))).Should().ThrowExactlyAsync<ErroAplicacaoException>()).Which;

        erro.Tipo.Should().Be(TipoErroAplicacao.Validacao);
        erro.Campo.Should().Be(campoEsperado);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46027")]
    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task AtualizarAsync_ComIdInvalido_NaoDeveConsultar(
        long id)
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var erro = (await FluentActions.Awaiting(() => service.AtualizarAsync(
                id,
                new AtualizarArmazemDto("Armazém Sul", null))).Should().ThrowExactlyAsync<ErroAplicacaoException>()).Which;

        erro.Tipo.Should().Be(TipoErroAplicacao.PedidoInvalido);
        erro.Campo.Should().Be("id");
        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46026")]
    [Fact]
    public async Task AtualizarAsync_SemRegisto_NaoDeveGuardar()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync((Armazem?)null);

        var service = new ArmazemService(repository.Object);

        var erro = (await FluentActions.Awaiting(() => service.AtualizarAsync(
                42L,
                new AtualizarArmazemDto("Armazém Sul", null))).Should().ThrowExactlyAsync<ErroAplicacaoException>()).Which;

        erro.Tipo.Should().Be(TipoErroAplicacao.NaoEncontrado);
        erro.Campo.Should().BeNull();

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46025")]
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

        var erro = (await FluentActions.Awaiting(() => service.AtualizarAsync(
                42L,
                new AtualizarArmazemDto("Armazém Sul", null))).Should().ThrowExactlyAsync<InvalidOperationException>()).Which;

        erro.Should().BeSameAs(falha);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.Verify(
            r => r.AtualizarAsync(armazem),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46024")]
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AlterarEstadoAsync_ComArmazemInicialmenteAtivo_AplicaEstadoSolicitado(bool estadoSolicitado)
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Material de manutenção");

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(armazem, 42L);

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync(armazem);

        repository
            .Setup(r => r.AtualizarAsync(armazem))
            .Callback<Armazem>(entidade =>
            {
                entidade.Ativo.Should().Be(estadoSolicitado);
                entidade.Id.Should().Be(42L);
                entidade.Nome.Should().Be("Armazém Norte");
                entidade.Descricao.Should().Be("Material de manutenção");
            })
            .Returns(Task.CompletedTask);

        IArmazemService service =
            new ArmazemService(repository.Object);

        var resultado = await service.AlterarEstadoAsync(
            42L,
            new AlterarEstadoArmazemDto(estadoSolicitado));

        resultado.Ativo.Should().Be(estadoSolicitado);
        resultado.Id.Should().Be("42");
        resultado.Nome.Should().Be("Armazém Norte");
        resultado.Descricao.Should().Be("Material de manutenção");

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.Verify(
            r => r.AtualizarAsync(armazem),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46023")]
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AlterarEstadoAsync_ComArmazemInicialmenteInativo_AplicaEstadoSolicitado(bool estadoSolicitado)
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Material de manutenção");

        var propriedadeId = typeof(Armazem).GetProperty(
            nameof(Armazem.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Armazem não foi encontrada.");

        propriedadeId.SetValue(armazem, 42L);

        armazem.Inativar();

        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync(armazem);

        repository
            .Setup(r => r.AtualizarAsync(armazem))
            .Callback<Armazem>(entidade =>
            {
                entidade.Ativo.Should().Be(estadoSolicitado);
                entidade.Id.Should().Be(42L);
                entidade.Nome.Should().Be("Armazém Norte");
                entidade.Descricao.Should().Be("Material de manutenção");
            })
            .Returns(Task.CompletedTask);

        IArmazemService service =
            new ArmazemService(repository.Object);

        var resultado = await service.AlterarEstadoAsync(
            42L,
            new AlterarEstadoArmazemDto(estadoSolicitado));

        resultado.Ativo.Should().Be(estadoSolicitado);
        resultado.Id.Should().Be("42");
        resultado.Nome.Should().Be("Armazém Norte");
        resultado.Descricao.Should().Be("Material de manutenção");

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.Verify(
            r => r.AtualizarAsync(armazem),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46022")]
    [Fact]
    public async Task AlterarEstadoAsync_SemEstado_NaoDeveConsultar()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var erro = (await FluentActions.Awaiting(() => service.AlterarEstadoAsync(
                42L,
                new AlterarEstadoArmazemDto(null))).Should().ThrowExactlyAsync<ErroAplicacaoException>()).Which;

        erro.Tipo.Should().Be(TipoErroAplicacao.PedidoInvalido);
        erro.Campo.Should().Be("ativo");

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46021")]
    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task AlterarEstadoAsync_ComIdInvalido_NaoDeveConsultar(
        long id)
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        var service = new ArmazemService(repository.Object);

        var erro = (await FluentActions.Awaiting(() => service.AlterarEstadoAsync(
                id,
                new AlterarEstadoArmazemDto(false))).Should().ThrowExactlyAsync<ErroAplicacaoException>()).Which;

        erro.Tipo.Should().Be(TipoErroAplicacao.PedidoInvalido);
        erro.Campo.Should().Be("id");
        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46020")]
    [Fact]
    public async Task AlterarEstadoAsync_SemRegisto_NaoDeveGuardar()
    {
        var repository = new Mock<IArmazemRepository>(
            MockBehavior.Strict);

        repository
            .Setup(r => r.ObterPorIdAsync(42L))
            .ReturnsAsync((Armazem?)null);

        var service = new ArmazemService(repository.Object);

        var erro = (await FluentActions.Awaiting(() => service.AlterarEstadoAsync(
                42L,
                new AlterarEstadoArmazemDto(false))).Should().ThrowExactlyAsync<ErroAplicacaoException>()).Which;

        erro.Tipo.Should().Be(TipoErroAplicacao.NaoEncontrado);
        erro.Campo.Should().BeNull();

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-ARM-46019")]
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

        var erro = (await FluentActions.Awaiting(() => service.AlterarEstadoAsync(
                42L,
                new AlterarEstadoArmazemDto(false))).Should().ThrowExactlyAsync<InvalidOperationException>()).Which;

        erro.Should().BeSameAs(falha);

        repository.Verify(
            r => r.ObterPorIdAsync(42L),
            Times.Once);

        repository.Verify(
            r => r.AtualizarAsync(armazem),
            Times.Once);

        repository.VerifyNoOtherCalls();
    }
}