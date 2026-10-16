using DockIn.Domain.Exceptions;
namespace DockIn.Domain.Models;

public class LigacaoLocalizacao
{
    private LigacaoLocalizacao() { }
    public long ArmazemId { get; private set; }
    public long LocalizacaoAId { get; private set; }
    public long LocalizacaoBId { get; private set; }

    public LigacaoLocalizacao(Localizacao origem, Localizacao destino)
    {
        if (origem is null || destino is null)
            throw new LigacaoInvalidaException("As duas localizações são obrigatórias.");
        if (origem.LocalizacaoId <= 0 || destino.LocalizacaoId <= 0)
            throw new LigacaoInvalidaException("As localizações têm de existir.");
        if (origem.LocalizacaoId == destino.LocalizacaoId)
            throw new LigacaoInvalidaException("Uma localização não pode ligar a si própria.");
        if (origem.ArmazemId != destino.ArmazemId)
            throw new LigacaoInvalidaException("As localizações devem pertencer ao mesmo armazém.");

        ArmazemId = origem.ArmazemId;
        LocalizacaoAId = Math.Min(origem.LocalizacaoId, destino.LocalizacaoId);
        LocalizacaoBId = Math.Max(origem.LocalizacaoId, destino.LocalizacaoId);
    }
}
