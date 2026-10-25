namespace DockIn.Application.Interfaces;

public interface IAutorizacao
{
    void ExigirGestaoUtilizadores();
    void ExigirConsultaExistencias();
    void ExigirAlocacaoStock();
}