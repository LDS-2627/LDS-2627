namespace DockIn.Api.Contratos.Utilizadores;

/// <summary>
/// Perfis aceites no contrato HTTP. Tem os mesmos nomes do enum Perfil do domínio,
/// para que o JSON aceite e recusado se mantenha igual.
/// </summary>
public enum PerfilUtilizador
{
    Administrador,
    GestorStock,
    Operador,
    Licitador
}
