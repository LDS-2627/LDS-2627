using System.Globalization;
using System.Text.RegularExpressions;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Models;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class PropostaMapper
{
    public static SubmeterPropostaPedido ParaPedido(long licitacaoId, SubmeterPropostaDto dto)
    {
        if (dto.ValorTotal is null || dto.ValorTotal.TrimStart('0').Length > 18 ||
            !Regex.IsMatch(dto.ValorTotal, @"\A[0-9]+(?:\.[0-9]{1,2})?\z", RegexOptions.CultureInvariant) ||
            !decimal.TryParse(dto.ValorTotal, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
                out var valor))

            throw new ArgumentException("valorTotal deve ser uma string decimal com até duas casas decimais.");

        if (valor <= 0 || valor >= 1000000000000000m || dto.PrazoEntregaDias is null or <= 0)

            throw new PedidoInvalidoException("Valor ou prazo de entrega fora dos limites permitidos.");

        return new SubmeterPropostaPedido(licitacaoId, valor, dto.PrazoEntregaDias.Value);
    }

    public static PropostaDto ParaDto(PropostaResultado proposta) => new(
        proposta.Id.ToString(CultureInfo.InvariantCulture),
        proposta.LicitacaoId.ToString(CultureInfo.InvariantCulture),
        proposta.LicitadorId.ToString(CultureInfo.InvariantCulture),
        proposta.ValorTotal.ToString("0.00", CultureInfo.InvariantCulture), proposta.PrazoEntregaDias,
        proposta.DataSubmissao.UtcDateTime.ToString("O", CultureInfo.InvariantCulture), proposta.Selecionada);

    public static PropostaResultado ParaResultado(Proposta proposta) => new(proposta.Id,
        proposta.LicitacaoId, proposta.LicitadorId, proposta.ValorTotal, proposta.PrazoEntregaDias,
        proposta.DataSubmissao, false);
}