using DockIn.Domain.Exceptions;
using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Localizacao;
using DockIn.Application.Mappers;
using DockIn.Domain.Entities;

public class LocalizacaoService
{
    private readonly ILocalizacaoRepository _localizacoes;
    private readonly IArmazemRepository _armazens;

    public LocalizacaoService(ILocalizacaoRepository localizacoes, IArmazemRepository armazens)
    {
        _localizacoes = localizacoes;
        _armazens = armazens;
    }

    public async Task<LocalizacaoDto> ObterAsync(long armazemId, long localizacaoId)
    {
        return (await ExigirLocalizacao(armazemId, localizacaoId)).ToDto();
    }

    public async Task<IEnumerable<LocalizacaoDto>> ListarAsync(int pagina = 1, int tamanho = 5)
    {
        if (pagina < 1 || tamanho < 1 || tamanho > 100 || ((long)pagina - 1) * tamanho > int.MaxValue)
            throw new LocalizacaoInvalidaException("Página positiva e tamanho entre 1 e 100 obrigatórios.");
        return (await _localizacoes.ObterLocalizacaoPaginada(pagina, tamanho))
            .Select(localizacao => localizacao.ToDto()).ToList();
    }

    public async Task<LocalizacaoDto> CriarAsync(CriarLocalizacaoDto dto)
    {
        if (dto is null) throw new LocalizacaoInvalidaException("Os dados são obrigatórios.");
        await ExigirArmazemAtivo(dto.ArmazemId);
        var localizacao = new Localizacao(dto.ArmazemId, dto.Codigo, dto.Tipo);
        if (await _localizacoes.CodigoExiste(dto.ArmazemId, localizacao.Codigo))
            throw new CodigoLocalizacaoDuplicadoException("O código já existe neste armazém.");
        var criada = await _localizacoes.CriarLocalizacao(localizacao);
        return criada.ToDto();
    }

    public async Task<LocalizacaoDto> AlterarAsync(long armazemId, long id, AlterarLocalizacaoDto dto)
    {
        if (dto is null) throw new LocalizacaoInvalidaException("Os dados são obrigatórios.");
        var localizacao = await ExigirLocalizacao(armazemId, id);
        await ExigirArmazemAtivo(armazemId);
        // Validar todos os dados antes de alterar o objeto existente.
        var dados = new Localizacao(armazemId, dto.Codigo, dto.Tipo);
        if (await _localizacoes.CodigoExiste(armazemId, dados.Codigo, id))
            throw new CodigoLocalizacaoDuplicadoException("O código já existe neste armazém.");
        localizacao.AlterarDados(dados.Codigo, dados.Tipo);
        await _localizacoes.GuardarAlteracoes();
        return localizacao.ToDto();
    }

    public async Task<LocalizacaoDto> AlterarEstadoAsync(long armazemId, long id, bool ativo)
    {
        var localizacao = await ExigirLocalizacao(armazemId, id);
        await ExigirArmazemAtivo(armazemId);
        if (ativo) localizacao.Ativar(); else localizacao.Desativar();
        await _localizacoes.GuardarAlteracoes();
        return localizacao.ToDto();
    }

    private async Task<Localizacao> ExigirLocalizacao(long armazemId, long id)
    {
        if (armazemId <= 0 || id <= 0) throw new LocalizacaoInvalidaException("Identificadores inválidos.");
        return await _localizacoes.ObterLocalizacao(armazemId, id)
            ?? throw new LocalizacaoNaoEncontradaException("Localização não encontrada.");
    }

    private async Task ExigirArmazemAtivo(long id)
    {
        if (id <= 0) throw new DomainException("Armazém inválido.");
        var armazem = await _armazens.ObterArmazemPorId(id)
            ?? throw new NotFoundException("Armazém não encontrado.");
        if (!armazem.Ativo) throw new DomainException("O armazém está inativo.");
    }
}
