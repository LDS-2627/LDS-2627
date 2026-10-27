namespace DockIn.Application.Interfaces.Auth;

public interface IAutorizacao
{
    void ExigirGestaoUtilizadores();
    void ExigirConsultaExistencias();
    void ExigirAlocacaoStock();
    long ExigirOperadorMobile();
}
