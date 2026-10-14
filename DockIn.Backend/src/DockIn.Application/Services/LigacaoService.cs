using DockIn.Domain.Exceptions;
using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Ligacao;
using DockIn.Application.Dtos.Localizacao;
using DockIn.Application.Mappers;
using DockIn.Domain.Entities;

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
}
