using DockIn.Domain.Exceptions;

namespace DockIn.Domain.Models;

public class LigacaoLocalizacao
{
    public long ArmazemId { get; private set; }

    public long LocalizacaoAId { get; private set; }

    public long LocalizacaoBId { get; private set; }

    private LigacaoLocalizacao()
    {
    }

    public static LigacaoLocalizacao Criar(Localizacao a, Localizacao b)
    {
        if (a.Id <= 0 || b.Id <= 0)
        {
            throw new LigacaoInvalidaException("As localizações têm de existir.");
        }

        if (a.Id == b.Id)
        {
            throw new LigacaoInvalidaException("Uma localização não pode ligar a si própria.");
        }

        if (a.ArmazemId != b.ArmazemId)
        {
            throw new LigacaoInvalidaException("As localizações devem pertencer ao mesmo armazém.");
        }

        return new LigacaoLocalizacao
        {
            ArmazemId = a.ArmazemId,
            LocalizacaoAId = Math.Min(a.Id, b.Id),
            LocalizacaoBId = Math.Max(a.Id, b.Id)
        };
    }
}
