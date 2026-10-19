using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Models.Consultas;
using DockIn.Domain.Models;

namespace DockIn.Infrastructure.Persistence;

/// <summary>Dados de leitura isolados da I024. São temporários e não usam base de dados.</summary>
public class DadosEmMemoria
{
    internal IdentificacaoConsultaDto[] Localizacoes { get; }
    internal ExistenciaConsulta[] Existencias { get; }
    internal (long ArmazemId, long LocalizacaoAId, long LocalizacaoBId)[] Ligacoes { get; }
    internal object Sincronizacao { get; } = new();
    internal List<Localizacao> Localizacoes { get; } = new();
    internal List<LigacaoLocalizacao> Ligacoes { get; } = new();
    internal List<Armazem> Armazens { get; }
    internal long ProximoId { get; set; } = 1;

    public DadosEmMemoria(IEnumerable<IdentificacaoConsultaDto>? localizacoes = null,
        IEnumerable<ExistenciaConsulta>? existencias = null, IEnumerable<(long ArmazemId, long LocalizacaoAId, long LocalizacaoBId)>? ligacoes = null)
    {
        Localizacoes = localizacoes?.ToArray() ?? [];
        Existencias = existencias?.ToArray() ?? [];
        Ligacoes = ligacoes?.ToArray() ?? [];

        var referencias = (armazens ?? []).ToArray();
        if (referencias.Any(a => a.Id <= 0) || referencias.GroupBy(a => a.Id).Any(g => g.Count() > 1))
            throw new ArgumentException("Identificadores de armazém inválidos ou duplicados.");
        Armazens = referencias.Select(a => new Armazem(a.Id, a.Nome, ativo: a.Ativo)).ToList();
    }
}
