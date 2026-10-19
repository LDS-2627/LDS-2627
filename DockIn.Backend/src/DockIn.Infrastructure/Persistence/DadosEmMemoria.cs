using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Models.Consultas;

namespace DockIn.Infrastructure.Persistence;

/// <summary>Dados de leitura isolados da I024. São temporários e não usam base de dados.</summary>
public class DadosEmMemoria
{
    internal IdentificacaoConsultaDto[] Localizacoes { get; }
    internal ExistenciaConsulta[] Existencias { get; }
    internal (long ArmazemId, long LocalizacaoAId, long LocalizacaoBId)[] Ligacoes { get; }

    public DadosEmMemoria(IEnumerable<IdentificacaoConsultaDto>? localizacoes = null,
        IEnumerable<ExistenciaConsulta>? existencias = null, IEnumerable<(long ArmazemId, long LocalizacaoAId, long LocalizacaoBId)>? ligacoes = null)
    {
        Localizacoes = localizacoes?.ToArray() ?? [];
        Existencias = existencias?.ToArray() ?? [];
        Ligacoes = ligacoes?.ToArray() ?? [];
    }
}
