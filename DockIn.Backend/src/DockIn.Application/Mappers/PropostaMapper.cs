using DockIn.Application.Models;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class PropostaMapper
{
    public static PropostaResultado ParaResultado(Proposta proposta) => new(proposta.Id,
        proposta.LicitacaoId, proposta.LicitadorId, proposta.ValorTotal, proposta.PrazoEntregaDias,
        proposta.DataSubmissao, false);
}
