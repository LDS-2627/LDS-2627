using DockIn.Application.Exceptions;
using DockIn.Application.Models;

namespace DockIn.Application.Interfaces.Auth;

public interface IAutorizacao
{
    // Implementações anteriores conservam os seus contratos e recusam as novas operações por omissão.
    Task ExigirAsync(IdentidadeUtilizador identidade, OperacaoAutorizada operacao, long? recursoId) =>
        throw new AcessoNegadoException("Operação não autorizada.");

    Task ExigirConsultaPropostasPropriasAsync(IdentidadeUtilizador identidade) =>
        throw new AcessoNegadoException("Operação não autorizada.");

    Task ExigirConsultaPropostasRecebidasAsync(IdentidadeUtilizador identidade,
        long licitacaoId) =>
        throw new AcessoNegadoException("Operação não autorizada.");

    void ExigirGestaoUtilizadores();
    void ExigirConsultaExistencias();
    void ExigirPesquisaInventario();
    void ExigirAlocacaoStock();
    long ExigirOperadorMobile();
    long ExigirGestaoLicitacoes();
}
