using DockIn.Domain.Exceptions;
using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Ligacao;
using DockIn.Application.Dtos.Localizacao;
using DockIn.Application.Mappers;
using DockIn.Domain.Models;

public class LigacaoService
{
    private readonly ILigacaoRepository _ligacoes;
    private readonly ILocalizacaoRepository _localizacoes;
    private readonly IArmazemRepository _armazens;

    public LigacaoService(ILigacaoRepository ligacoes, ILocalizacaoRepository localizacoes,
        IArmazemRepository armazens)
    {
        _ligacoes = ligacoes;
        _localizacoes = localizacoes;
        _armazens = armazens;
    }

    public async Task<LigacaoDto> CriarAsync(CriarLigacaoDto dto)
    {
        if (dto is null) throw new LigacaoInvalidaException("Os dados são obrigatórios.");
        await ExigirArmazem(dto.ArmazemId, exigirAtivo: true);
        var origem = await ExigirLocalizacao(dto.ArmazemId, dto.LocalizacaoAId);
        var destino = await ExigirLocalizacao(dto.ArmazemId, dto.LocalizacaoBId);
        var ligacao = new LigacaoLocalizacao(origem, destino);
        if (await _ligacoes.ObterLigacao(ligacao.LocalizacaoAId, ligacao.LocalizacaoBId) != null)
            throw new LigacaoDuplicadaException("A ligação já existe.");
        await _ligacoes.CriarLigacao(ligacao);
        return ligacao.ToDto();
    }

    public async Task<IEnumerable<LigacaoDto>> ListarAsync(long armazemId)
    {
        await ExigirArmazem(armazemId, exigirAtivo: false);
        return (await _ligacoes.ObterLigacoes(armazemId)).Select(ligacao => ligacao.ToDto()).ToList();
    }

    public async Task RemoverAsync(long armazemId, long origemId, long destinoId)
    {
        await ExigirArmazem(armazemId, exigirAtivo: true);
        var origem = await ExigirLocalizacao(armazemId, origemId);
        var destino = await ExigirLocalizacao(armazemId, destinoId);
        var par = new LigacaoLocalizacao(origem, destino);
        var ligacao = await _ligacoes.ObterLigacao(par.LocalizacaoAId, par.LocalizacaoBId)
            ?? throw new LigacaoNaoEncontradaException("Ligação não encontrada.");
        await _ligacoes.RemoverLigacao(ligacao);
    }

    public async Task<IEnumerable<LocalizacaoDto>> ObterAdjacentesAsync(long armazemId, long id)
    {
        await ExigirArmazem(armazemId, exigirAtivo: false);
        await ExigirLocalizacao(armazemId, id);
        var ligacoes = await _ligacoes.ObterLigacoes(armazemId);
        var ids = ligacoes.Where(l => l.LocalizacaoAId == id || l.LocalizacaoBId == id)
            .Select(l => l.LocalizacaoAId == id ? l.LocalizacaoBId : l.LocalizacaoAId).Distinct();
        var resultado = new List<LocalizacaoDto>();
        foreach (var vizinho in ids)
            resultado.Add((await ExigirLocalizacao(armazemId, vizinho)).ToDto());
        return resultado;
    }

    private async Task<Localizacao> ExigirLocalizacao(long armazemId, long id)
    {
        if (id <= 0) throw new LocalizacaoInvalidaException("Localização inválida.");
        return await _localizacoes.ObterLocalizacao(armazemId, id)
            ?? throw new LocalizacaoNaoEncontradaException("Localização não encontrada neste armazém.");
    }

    private async Task ExigirArmazem(long id, bool exigirAtivo)
    {
        if (id <= 0) throw new DomainException("Armazém inválido.");
        var armazem = await _armazens.ObterArmazemPorId(id)
            ?? throw new NotFoundException("Armazém não encontrado.");
        if (exigirAtivo && !armazem.Ativo) throw new DomainException("O armazém está inativo.");
    }

    public async Task<(IReadOnlyList<LigacaoDto> Itens, long Total)> ListarContratoAsync(
        int numeroPagina, int tamanhoPagina, long? armazemId)
    {
        if (numeroPagina < 1 || tamanhoPagina < 1 || tamanhoPagina > 100)
            throw new LigacaoInvalidaException("Paginação inválida.");
        if (armazemId.HasValue) await ExigirArmazem(armazemId.Value, false);
        var todas = (await _ligacoes.ObterLigacoes(armazemId ?? 0))
            .OrderBy(l => l.LocalizacaoAId).ThenBy(l => l.LocalizacaoBId).ToArray();
        var inicio = ((long)numeroPagina - 1) * tamanhoPagina;
        return (inicio >= todas.LongLength ? Array.Empty<LigacaoDto>() :
            todas.Skip((int)inicio).Take(tamanhoPagina).Select(l => l.ToDto()).ToArray(), todas.LongLength);
    }
    public async Task<LigacaoDto> AssegurarAsync(long a, long b)
    {
        if (a <= 0 || b <= a) throw new LigacaoInvalidaException("O par deve ser canónico: A < B.");
        var origem = await _localizacoes.ObterPorIdAsync(a)
            ?? throw new LocalizacaoNaoEncontradaException("Origem não encontrada.");
        var destino = await _localizacoes.ObterPorIdAsync(b)
            ?? throw new LocalizacaoNaoEncontradaException("Destino não encontrado.");
        if (origem.ArmazemId != destino.ArmazemId)
            throw new LigacaoInvalidaException("Os extremos devem pertencer ao mesmo armazém.");
        await ExigirArmazem(origem.ArmazemId, true);
        var existente = await _ligacoes.ObterLigacao(a, b);
        if (existente is not null) return existente.ToDto();
        try { return await CriarAsync(new(origem.ArmazemId, a, b)); }
        catch (LigacaoDuplicadaException)
        {
            return (await _ligacoes.ObterLigacao(a, b)
                ?? throw new LigacaoNaoEncontradaException("Ligação não encontrada.")).ToDto();
        }
    }
    public async Task RemoverContratoAsync(long a, long b)
    {
        if (a <= 0 || b <= a) throw new LigacaoInvalidaException("O par deve ser canónico: A < B.");
        var origem = await _localizacoes.ObterPorIdAsync(a)
            ?? throw new LocalizacaoNaoEncontradaException("Origem não encontrada.");
        await RemoverAsync(origem.ArmazemId, a, b);
    }
}
