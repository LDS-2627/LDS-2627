namespace DockIn.Application.Interfaces.Auth;

/// <summary>
/// Contrato de autorização e controlo de acessos por perfil e plataforma de execução.
/// </summary>
public interface IAutorizacao
{
    /// <summary>
    /// Exige que o utilizador autenticado tenha o perfil Administrador na plataforma Web.
    /// </summary>
    void ExigirGestaoUtilizadores();

    /// <summary>
    /// Exige que o utilizador autenticado tenha o perfil GestorStock na plataforma Web ou Mobile.
    /// </summary>
    void ExigirConsultaExistencias();

    /// <summary>
    /// Exige perfil GestorStock na plataforma Web OU Operador na plataforma Mobile.
    /// </summary>
    void ExigirPesquisaInventario();

    /// <summary>
    /// Exige que o utilizador autenticado tenha o perfil GestorStock na plataforma Web.
    /// </summary>
    void ExigirAlocacaoStock();

    /// <summary>
    /// Exige que o utilizador autenticado seja um Operador na plataforma Mobile.
    /// </summary>
    /// <returns>O identificador (Id) do operador responsável.</returns>
    long ExigirOperadorMobile();

    /// <summary>
    /// Exige que o utilizador autenticado seja um GestorStock na plataforma Web para gestão de licitações.
    /// </summary>
    /// <returns>O identificador (Id) do gestor de stock responsável.</returns>
    long ExigirGestaoLicitacoes();

    /// <summary>
    /// Exige que o utilizador autenticado seja um Licitador na plataforma Web.
    /// </summary>
    /// <returns>O identificador (Id) do licitador responsável.</returns>
    long ExigirLicitador();
}
