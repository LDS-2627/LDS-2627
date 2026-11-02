using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Models;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class PropostaMapper
{
    public static SubmeterPropostaPedido ParaPedido(long licitacaoId, SubmeterPropostaDto dto)
    {
        if (dto.ValorTotal is not > 0 || dto.ValorTotal >= 1000000000000000m || dto.PrazoEntregaDias is not > 0)
            throw new PedidoInvalidoException("Valor ou prazo de entrega fora dos limites permitidos.");

        if (decimal.Round(dto.ValorTotal.Value, 2) != dto.ValorTotal)
            throw new ArgumentException("valorTotal deve ter até duas casas decimais.");

        return new SubmeterPropostaPedido(licitacaoId, dto.ValorTotal.Value, dto.PrazoEntregaDias.Value);
    }

    public static PropostaResultado ParaResultado(Proposta proposta) => new(proposta.Id,
        proposta.LicitacaoId, proposta.LicitadorId, proposta.ValorTotal, proposta.PrazoEntregaDias,
        proposta.DataSubmissao, false);
}
