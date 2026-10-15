namespace DockIn.Application.Interfaces;
// A Application exige autorização; não conhece HTTP nem ClaimsPrincipal.
public interface IAutorizacao
{
    void ExigirGestaoUtilizadores();
}
